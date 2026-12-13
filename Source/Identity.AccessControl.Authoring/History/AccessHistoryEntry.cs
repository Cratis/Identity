// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle;

namespace Cratis.Identity.AccessControl.Authoring.History;

/// <summary>
/// One decision about access in a tenant, as the history shows it.
/// </summary>
/// <param name="DecidedAt">When it was decided.</param>
/// <param name="DecidedBy">Who decided.</param>
/// <param name="Decision">What was decided: the name of the decision, such as <c language="text">RoleAssignedToMember</c>.</param>
/// <param name="Member">The member the decision is about, if any.</param>
/// <param name="Group">The group the decision is about, if any.</param>
/// <param name="GroupName">The name the group was given, if the decision named it.</param>
/// <param name="Role">The role the decision is about, if any.</param>
[ReadModel]
public record AccessHistoryEntry(DateTimeOffset DecidedAt, Decider DecidedBy, string Decision, Member? Member, GroupId? Group, GroupName? GroupName, RoleName? Role)
{
    /// <summary>
    /// The recorded decisions the history shows.
    /// </summary>
    public static readonly IReadOnlyList<Type> Decisions =
    [
        typeof(RoleAssignedToMemberDecided),
        typeof(RoleWithdrawnFromMemberDecided),
        typeof(GroupDefinedDecided),
        typeof(GroupRenamedDecided),
        typeof(GroupRemovedDecided),
        typeof(MemberAddedToGroupDecided),
        typeof(MemberRemovedFromGroupDecided),
        typeof(RoleAssignedToGroupDecided),
        typeof(RoleWithdrawnFromGroupDecided)
    ];

    /// <summary>
    /// Gets the history of access in a tenant of a product, newest first.
    /// </summary>
    /// <param name="product">The product.</param>
    /// <param name="tenant">The tenant.</param>
    /// <param name="eventStore">The operator's <see cref="IEventStore"/>.</param>
    /// <param name="caller">Who reads; only the operator reads another tenant than the one of the request.</param>
    /// <returns>The decisions, newest first.</returns>
    [Authorize(Policy = AccessControlPolicies.Read)]
    public static async Task<IEnumerable<AccessHistoryEntry>> AccessHistory(AccessControlProductId product, TenantId tenant, IEventStore eventStore, IAccessControlCaller caller)
    {
        if (!AccessDecisions.MayRead(await caller.Current(), tenant))
        {
            return [];
        }

        var events = await eventStore.EventLog.GetForEventSourceIdAndEventTypes(
            new EventSourceId(product.Value.ToString()),
            [.. Decisions.Select(eventStore.EventTypes.GetEventTypeFor)]);
        return
        [
            .. events
                .Select(appended => DecisionEvents.PublicOf(appended.Content) is { } decision ? AccessHistoryDecisions.EntryFor(decision) : null)
                .OfType<(TenantId Tenant, AccessHistoryEntry Entry)>()
                .Where(entry => entry.Tenant == tenant)
                .Select(entry => entry.Entry)
                .Reverse()
        ];
    }
}
