// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Globalization;
using Ante.Contracts.Invitations;
using Cratis.Chronicle;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.EventSequences;
using Cratis.Chronicle.Reactors;
using Cratis.Chronicle.ReadModels;
using Cratis.Identity.AccessControl.Authoring;
using Cratis.Identity.AccessControl.Authoring.Access;
using Cratis.Identity.AccessControl.Authoring.Members;
using Cratis.Identity.AccessControl.Contracts;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Cratis.Identity.AccessControl.Ante;

/// <summary>
/// Lists a person who accepted an invitation as a member of the tenant they joined or created, with their name and address,
/// and gives them the roles the invitation carried: observes the acceptances in the outbox of each configured lobby and records
/// <see cref="AcceptedInvitation"/>'s decisions in the host's store, under the lobby's product.
/// </summary>
/// <remarks>
/// Each decision is recorded once: its idempotency key is derived from the acceptance, so a redelivery records nothing. The
/// reactor is not replayable, so history is not decided again. A role the product does not declare is left out.
/// </remarks>
/// <param name="client">The Chronicle client.</param>
/// <param name="services">The service provider, which the client of the lobbies is made from.</param>
/// <param name="chronicle">The Chronicle client options, which name the host's store.</param>
/// <param name="options">The Ante options.</param>
/// <param name="authoring">The authoring options.</param>
/// <param name="logger">The logger.</param>
public partial class AcceptedInvitationsReactor(
    IChronicleClient client,
    IServiceProvider services,
    IOptions<ChronicleClientOptions> chronicle,
    IOptions<AccessControlAnteOptions> options,
    IOptions<AccessControlAuthoringOptions> authoring,
    ILogger<AcceptedInvitationsReactor> logger)
{
    readonly HashSet<string> _observed = [];
    readonly Lock _lock = new();
    readonly Lazy<IChronicleClient> _lobbyClient = new(() => new ForeignStoreChronicle(client, services, [typeof(InvitationToJoinTenantAccepted), typeof(InvitationToCreateTenantAccepted)]).Client);

    /// <summary>
    /// Gets the identity of the reactor on a store.
    /// </summary>
    /// <param name="store">The store whose outbox it observes.</param>
    /// <returns>The reactor id.</returns>
    public static ReactorId ReactorFor(string store) => new($"Cratis.Identity.AccessControl.Ante.AcceptedInvitations.{store}");

    /// <summary>
    /// Observes the outbox of every configured lobby, unless it already does.
    /// </summary>
    /// <returns>An awaitable task.</returns>
    public async Task Connect()
    {
        if (!options.Value.ListAcceptedMembers)
        {
            return;
        }

        foreach (var store in options.Value.Lobbies.Select(lobby => lobby.Store).Where(store => !string.IsNullOrWhiteSpace(store)).Distinct(StringComparer.Ordinal))
        {
            if (!Begin(store))
            {
                continue;
            }

            var eventStore = await _lobbyClient.Value.GetEventStore(store, EventStoreNamespaceName.Default, RegistrationMode.EventTypesOnly);
            await eventStore.Reactors.Register(ReactorFor(store), reactor => reactor
                .OnEventSequence(EventSequenceId.Outbox)
                .NotReplayable()
                .On<InvitationToJoinTenantAccepted>((accepted, context) => Joined(store, accepted, context))
                .On<InvitationToCreateTenantAccepted>((accepted, context) => Created(store, accepted, context)));
        }
    }

    /// <summary>
    /// Records what an acceptance of an invitation to join an organization decides.
    /// </summary>
    /// <param name="store">The lobby's store.</param>
    /// <param name="accepted">The acceptance.</param>
    /// <param name="context">Its context.</param>
    /// <returns>An awaitable task.</returns>
    public Task Joined(string store, InvitationToJoinTenantAccepted accepted, EventContext context) =>
        Record(
            store,
            context,
            accepted.TenantName.Value,
            AcceptedInvitation.MemberOf(accepted.IdentityProvider.Value, accepted.IdentityProviderKey, accepted.IdentityProviderSubject),
            AcceptedInvitation.NameOf(accepted.FirstName.Value, accepted.MiddleName.Value, accepted.LastName.Value),
            accepted.Email.Value,
            accepted.Roles.Select(role => role.Value));

    /// <summary>
    /// Records what an acceptance of an invitation to create an organization decides.
    /// </summary>
    /// <param name="store">The lobby's store.</param>
    /// <param name="accepted">The acceptance.</param>
    /// <param name="context">Its context.</param>
    /// <returns>An awaitable task.</returns>
    public Task Created(string store, InvitationToCreateTenantAccepted accepted, EventContext context) =>
        Record(
            store,
            context,
            accepted.TenantName.Value,
            AcceptedInvitation.MemberOf(accepted.IdentityProvider.Value, accepted.IdentityProviderKey, accepted.IdentityProviderSubject),
            AcceptedInvitation.NameOf(accepted.FirstName.Value, accepted.MiddleName.Value, accepted.LastName.Value),
            accepted.Email.Value,
            accepted.Roles.Select(role => role.Value));

    [LoggerMessage(LogLevel.Warning, "An accepted invitation to tenant '{Tenant}' came from store '{Store}', which is not a configured lobby; it is not listed")]
    static partial void NotALobby(ILogger logger, string tenant, string store);

    static bool AddressedTo(AnteLobby lobby, EventContext context) =>
        string.IsNullOrWhiteSpace(lobby.HostAudience) ||
        context.NamedTags.FirstOrDefault(tag => tag.Name.Value == WellKnownTags.Audience)?.Value == lobby.HostAudience;

    async Task Record(string store, EventContext context, string tenant, Member member, string name, string email, IEnumerable<string> roles)
    {
        var lobbies = options.Value.Lobbies.Where(lobby => lobby.Store == store && AddressedTo(lobby, context)).ToList();
        if (lobbies.Count == 0)
        {
            NotALobby(logger, tenant, store);
            return;
        }

        var eventStore = await client.GetEventStore(chronicle.Value.EventStore, EventStoreNamespaceName.Default);
        foreach (var lobby in lobbies)
        {
            var product = new AccessControlProductId(lobby.Product);
            var key = new EventSourceId(lobby.Product.ToString("D"));
            var access = ProductAccessReader.Of(await eventStore.ReadModels.GetInstanceById<ProductAccess?>(new ReadModelKey(key.Value)), product, authoring.Value);
            var profile = await eventStore.ReadModels.GetInstanceById<MemberProfile?>(new ReadModelKey(MemberProfile.StreamOf(product, member).Value));
            var index = 0;
            foreach (var decision in AcceptedInvitation.Decide(access, profile, tenant, member, name, email, roles, context.Occurred))
            {
                var target = decision is MemberProfileRecorded ? MemberProfile.StreamOf(product, member) : key;
                var idempotencyKey = new IdempotencyKey($"access-control-ante-{store}-{context.SequenceNumber.Value.ToString(CultureInfo.InvariantCulture)}-{lobby.Product:N}-{index++}");
                var result = await eventStore.EventLog.AppendOnce(target, decision, idempotencyKey, correlationId: context.CorrelationId);
                if (!result.IsSuccess && !result.WasAlreadyAppended && !result.HasIdempotencyConflicts)
                {
                    throw new AcceptedInvitationNotRecorded(tenant, lobby.Product);
                }
            }
        }
    }

    bool Begin(string store)
    {
        lock (_lock)
        {
            return _observed.Add(store);
        }
    }
}
