// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Ante.Contracts;
using Ante.Contracts.Invitations;
using Cratis.Chronicle;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.EventSequences;
using Cratis.Chronicle.ReadModels;
using Cratis.Identity.AccessControl.Authoring;
using Cratis.Identity.AccessControl.Authoring.Access;
using Cratis.Identity.AccessControl.Authoring.Invitations;
using Cratis.Identity.AccessControl.Authoring.Members;
using Cratis.Identity.AccessControl.Contracts;
using Microsoft.Extensions.Options;

namespace Cratis.Identity.AccessControl.Ante;

/// <summary>
/// Makes the invitations of a tenant through its Ante lobby: invites, revokes and sends again by appending the lobby's requests to
/// the host's outbox, addressed to the lobby and marked as coming from this host, and lists what is still pending.
/// </summary>
/// <remarks>
/// An invitation is pending until it is revoked or the person it was for is a member of the tenant with the same address.
/// </remarks>
/// <param name="client">The Chronicle client.</param>
/// <param name="chronicle">The Chronicle client options, which name the host's store.</param>
/// <param name="options">The Ante options.</param>
/// <param name="authoring">The authoring options.</param>
public class AnteMemberInvitations(
    IChronicleClient client,
    IOptions<ChronicleClientOptions> chronicle,
    IOptions<AccessControlAnteOptions> options,
    IOptions<AccessControlAuthoringOptions> authoring) : IMemberInvitations
{
    /// <inheritdoc/>
    public async Task<InvitationId> Invite(AccessControlProductId product, TenantId tenant, MemberInvitation invitation, InvitedBy invitedBy, CancellationToken cancellationToken = default)
    {
        var lobby = LobbyOf(product);
        var id = new InvitationId(Guid.NewGuid());
        var request = new UserInvitedToJoinTenant(
            new Email(invitation.Email),
            new TenantName(tenant.Value),
            [.. invitation.Roles.Select(role => new global::Ante.Contracts.Invitations.RoleName(role.Value))],
            string.IsNullOrWhiteSpace(invitation.Name) ? null : new InviteeName(invitation.Name),
            string.IsNullOrWhiteSpace(invitedBy.Name) ? null : new InviterName(invitedBy.Name));
        await Append(lobby, id, request, cancellationToken);
        return id;
    }

    /// <inheritdoc/>
    public async Task Revoke(AccessControlProductId product, TenantId tenant, InvitationId invitation, CancellationToken cancellationToken = default) =>
        await Append(LobbyOf(product), invitation, new InvitationRevoked(), cancellationToken);

    /// <inheritdoc/>
    public async Task Resend(AccessControlProductId product, TenantId tenant, InvitationId invitation, CancellationToken cancellationToken = default) =>
        await Append(LobbyOf(product), invitation, new InvitationReissueRequested(), cancellationToken);

    /// <inheritdoc/>
    public async Task<IReadOnlyList<PendingInvitation>> Pending(AccessControlProductId product, TenantId tenant, CancellationToken cancellationToken = default)
    {
        var lobby = LobbyOf(product);
        var eventStore = await client.GetEventStore(chronicle.Value.EventStore, EventStoreNamespaceName.Default).WaitAsync(cancellationToken);
        var appended = await eventStore.GetEventSequence(EventSequenceId.Outbox).GetFromSequenceNumber(EventSequenceNumber.First);

        var revoked = appended.Where(item => item.Content is InvitationRevoked).Select(item => item.Context.EventSourceId.Value).ToHashSet(StringComparer.Ordinal);
        var invited = appended
            .Where(item => item.Content is UserInvitedToJoinTenant joined && joined.TenantName.Value == tenant.Value && IsFor(item, lobby) && !revoked.Contains(item.Context.EventSourceId.Value))
            .ToList();
        if (invited.Count == 0)
        {
            return [];
        }

        var key = new EventSourceId(product.Value.ToString("D"));
        var access = ProductAccessReader.Of(await eventStore.ReadModels.GetInstanceById<ProductAccess?>(new ReadModelKey(key.Value)), product, authoring.Value);
        var profiles = await MemberProfile.Read(eventStore.ReadModels, product, access.MembersOf(tenant));
        var joinedAddresses = profiles.Values.Select(profile => profile.Email.Value).ToHashSet(StringComparer.OrdinalIgnoreCase);

        return
        [
            .. invited
                .Select(item => (Event: (UserInvitedToJoinTenant)item.Content, item.Context))
                .Where(item => !joinedAddresses.Contains(item.Event.Email.Value))
                .Select(item => new PendingInvitation(
                    new InvitationId(Guid.Parse(item.Context.EventSourceId.Value)),
                    item.Event.Email.Value,
                    item.Event.InviteeName?.Value ?? string.Empty,
                    item.Event.Roles.Select(role => new Contracts.RoleName(role.Value)),
                    item.Context.Occurred))
        ];
    }

    static bool IsFor(AppendedEvent item, AnteLobby lobby) =>
        string.IsNullOrWhiteSpace(lobby.LobbyAudience) ||
        item.Context.NamedTags.FirstOrDefault(tag => tag.Name.Value == WellKnownTags.Audience)?.Value == lobby.LobbyAudience;

    AnteLobby LobbyOf(AccessControlProductId product) =>
        options.Value.Lobbies.FirstOrDefault(lobby => lobby.Product == product.Value) ??
        throw new InvalidOperationException($"No Ante lobby is configured for product '{product.Value}'.");

    async Task Append(AnteLobby lobby, InvitationId invitation, object request, CancellationToken cancellationToken)
    {
        var eventStore = await client.GetEventStore(chronicle.Value.EventStore, EventStoreNamespaceName.Default).WaitAsync(cancellationToken);
        using var audience = string.IsNullOrWhiteSpace(lobby.LobbyAudience) ? null : EventTags.Audience(lobby.LobbyAudience);
        using var from = string.IsNullOrWhiteSpace(lobby.HostAudience) ? null : EventTags.Scope(AudienceTags.From, lobby.HostAudience);
        var result = await eventStore.GetEventSequence(EventSequenceId.Outbox).Append(invitation.Value.ToString("D"), request);
        if (!result.IsSuccess)
        {
            throw new InvitationNotSent(invitation.Value, request.GetType().Name);
        }
    }
}
