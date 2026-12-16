// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Authoring.Members;

/// <summary>
/// Records how a member is shown, their name and email address. Recording what is recorded already records nothing. The caller
/// must be allowed to manage the tenant the member belongs to.
/// </summary>
/// <param name="Product">The product.</param>
/// <param name="Tenant">The tenant the member belongs to.</param>
/// <param name="Member">The member, by identity provider and subject.</param>
/// <param name="Name">The name.</param>
/// <param name="Email">The email address.</param>
[Command]
[Authorize(Policy = AccessControlPolicies.Manage)]
public record RecordMemberProfile(AccessControlProductId Product, TenantId Tenant, Member Member, MemberName Name, MemberEmail Email) : ITenantDecisionCommand
{
    /// <inheritdoc/>
    public EventSourceId GetEventSourceId() => MemberProfile.StreamOf(Product, Member);

    /// <summary>
    /// Handles the command.
    /// </summary>
    /// <param name="current">The profile held now.</param>
    /// <param name="caller">Who decides.</param>
    /// <returns>The decision.</returns>
    public async Task<AccessDecision> Handle(MemberProfile? current, IAccessControlCaller caller) =>
        AccessDecisions.RecordMemberProfile(await caller.Current(), Tenant, current, new MemberProfileRecorded(Member, Name, Email));
}
