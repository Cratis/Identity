// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Receiving;

/// <summary>
/// Maps between the public decisions and the events a product records them as. Chronicle keeps public event types out of
/// the event log, so the product records each decision it receives as its own event carrying the public one.
/// </summary>
public static class ReceivedDecisions
{
    /// <summary>
    /// Gets the events about a tenant.
    /// </summary>
    public static IReadOnlyList<Type> AboutTenants { get; } =
    [
        typeof(RoleAssignedToMemberReceived),
        typeof(RoleWithdrawnFromMemberReceived),
        typeof(GroupDefinedReceived),
        typeof(GroupRenamedReceived),
        typeof(GroupRemovedReceived),
        typeof(MemberAddedToGroupReceived),
        typeof(MemberRemovedFromGroupReceived),
        typeof(RoleAssignedToGroupReceived),
        typeof(RoleWithdrawnFromGroupReceived)
    ];

    /// <summary>
    /// Gets the events about machine callers.
    /// </summary>
    public static IReadOnlyList<Type> AboutMachines { get; } =
    [
        typeof(RoleAssignedToSystemReceived),
        typeof(RoleWithdrawnFromSystemReceived)
    ];

    /// <summary>
    /// Gets the events about the product itself: who owns it.
    /// </summary>
    public static IReadOnlyList<Type> AboutProduct { get; } =
    [
        typeof(ProductOwnerSetReceived)
    ];

    /// <summary>
    /// Gets the event a public decision is recorded as.
    /// </summary>
    /// <param name="decision">The public decision.</param>
    /// <returns>The event to record.</returns>
    /// <exception cref="ArgumentException">It is not a public decision.</exception>
    public static object Record(object decision) => decision switch
    {
        RoleAssignedToMember e => new RoleAssignedToMemberReceived(e),
        RoleWithdrawnFromMember e => new RoleWithdrawnFromMemberReceived(e),
        GroupDefined e => new GroupDefinedReceived(e),
        GroupRenamed e => new GroupRenamedReceived(e),
        GroupRemoved e => new GroupRemovedReceived(e),
        MemberAddedToGroup e => new MemberAddedToGroupReceived(e),
        MemberRemovedFromGroup e => new MemberRemovedFromGroupReceived(e),
        RoleAssignedToGroup e => new RoleAssignedToGroupReceived(e),
        RoleWithdrawnFromGroup e => new RoleWithdrawnFromGroupReceived(e),
        RoleAssignedToSystem e => new RoleAssignedToSystemReceived(e),
        RoleWithdrawnFromSystem e => new RoleWithdrawnFromSystemReceived(e),
        ProductOwnerSet e => new ProductOwnerSetReceived(e),
        _ => throw new ArgumentException($"'{decision.GetType().Name}' is not an access control decision.", nameof(decision))
    };

    /// <summary>
    /// Gets the public decision a recorded event carries.
    /// </summary>
    /// <param name="recorded">The recorded event.</param>
    /// <returns>The public decision, or <see langword="null"/> when it is not a received decision.</returns>
    public static object? PublicOf(object recorded) => recorded switch
    {
        RoleAssignedToMemberReceived e => e.Decision,
        RoleWithdrawnFromMemberReceived e => e.Decision,
        GroupDefinedReceived e => e.Decision,
        GroupRenamedReceived e => e.Decision,
        GroupRemovedReceived e => e.Decision,
        MemberAddedToGroupReceived e => e.Decision,
        MemberRemovedFromGroupReceived e => e.Decision,
        RoleAssignedToGroupReceived e => e.Decision,
        RoleWithdrawnFromGroupReceived e => e.Decision,
        RoleAssignedToSystemReceived e => e.Decision,
        RoleWithdrawnFromSystemReceived e => e.Decision,
        ProductOwnerSetReceived e => e.Decision,
        _ => null
    };
}
