// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Authoring.Decisions;

/// <summary>
/// Maps between the public decisions of the contracts and the events the operator records them as. Chronicle keeps public
/// event types out of the event log, so the operator records each decision as its own event carrying the public one.
/// </summary>
public static class DecisionEvents
{
    /// <summary>
    /// Gets the events the operator records decisions as.
    /// </summary>
    public static IReadOnlyList<Type> Recorded { get; } =
    [
        typeof(RoleAssignedToMemberDecided),
        typeof(RoleWithdrawnFromMemberDecided),
        typeof(GroupDefinedDecided),
        typeof(GroupRenamedDecided),
        typeof(GroupRemovedDecided),
        typeof(MemberAddedToGroupDecided),
        typeof(MemberRemovedFromGroupDecided),
        typeof(RoleAssignedToGroupDecided),
        typeof(RoleWithdrawnFromGroupDecided),
        typeof(RoleAssignedToSystemDecided),
        typeof(RoleWithdrawnFromSystemDecided),
        typeof(ProductOwnerSetDecided)
    ];

    /// <summary>
    /// Gets the event a public decision is recorded as.
    /// </summary>
    /// <param name="decision">The public decision.</param>
    /// <returns>The event to record.</returns>
    /// <exception cref="ArgumentException">It is not a public decision.</exception>
    public static object Record(object decision) => decision switch
    {
        RoleAssignedToMember e => new RoleAssignedToMemberDecided(e),
        RoleWithdrawnFromMember e => new RoleWithdrawnFromMemberDecided(e),
        GroupDefined e => new GroupDefinedDecided(e),
        GroupRenamed e => new GroupRenamedDecided(e),
        GroupRemoved e => new GroupRemovedDecided(e),
        MemberAddedToGroup e => new MemberAddedToGroupDecided(e),
        MemberRemovedFromGroup e => new MemberRemovedFromGroupDecided(e),
        RoleAssignedToGroup e => new RoleAssignedToGroupDecided(e),
        RoleWithdrawnFromGroup e => new RoleWithdrawnFromGroupDecided(e),
        RoleAssignedToSystem e => new RoleAssignedToSystemDecided(e),
        RoleWithdrawnFromSystem e => new RoleWithdrawnFromSystemDecided(e),
        ProductOwnerSet e => new ProductOwnerSetDecided(e),
        _ => throw new ArgumentException($"'{decision.GetType().Name}' is not an access control decision.", nameof(decision))
    };

    /// <summary>
    /// Gets the public decision of an event, or the decision itself when it is public already.
    /// </summary>
    /// <param name="recorded">The recorded event or a public decision.</param>
    /// <returns>The public decision, or <see langword="null"/> when it is neither.</returns>
    public static object? PublicOf(object recorded) => recorded switch
    {
        RoleAssignedToMemberDecided e => e.Decision,
        RoleWithdrawnFromMemberDecided e => e.Decision,
        GroupDefinedDecided e => e.Decision,
        GroupRenamedDecided e => e.Decision,
        GroupRemovedDecided e => e.Decision,
        MemberAddedToGroupDecided e => e.Decision,
        MemberRemovedFromGroupDecided e => e.Decision,
        RoleAssignedToGroupDecided e => e.Decision,
        RoleWithdrawnFromGroupDecided e => e.Decision,
        RoleAssignedToSystemDecided e => e.Decision,
        RoleWithdrawnFromSystemDecided e => e.Decision,
        ProductOwnerSetDecided e => e.Decision,
        RoleAssignedToMember => recorded,
        RoleWithdrawnFromMember => recorded,
        GroupDefined => recorded,
        GroupRenamed => recorded,
        GroupRemoved => recorded,
        MemberAddedToGroup => recorded,
        MemberRemovedFromGroup => recorded,
        RoleAssignedToGroup => recorded,
        RoleWithdrawnFromGroup => recorded,
        RoleAssignedToSystem => recorded,
        RoleWithdrawnFromSystem => recorded,
        ProductOwnerSet => recorded,
        _ => null
    };
}
