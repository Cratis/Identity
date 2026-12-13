// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Contracts;

/// <summary>
/// The roles Cratis Identity defines for itself. A product does not declare them; its declared roles may carry them.
/// </summary>
public static class AccessControlRoles
{
    /// <summary>
    /// The prefix of every role Cratis Identity defines for itself.
    /// </summary>
    public const string Prefix = "cratis-identity:";

    /// <summary>
    /// The role that administers access in a tenant: assigns and withdraws roles and manages groups.
    /// </summary>
    public const string AccessAdministrator = Prefix + "access-administrator";

    /// <summary>
    /// The role that reads access in a tenant: members, groups, roles and history.
    /// </summary>
    public const string AccessReader = Prefix + "access-reader";

    /// <summary>
    /// Gets every role Cratis Identity defines for itself.
    /// </summary>
    public static IReadOnlyList<RoleName> All { get; } = [AccessAdministrator, AccessReader];

    /// <summary>
    /// Gets whether a role is one of the roles Cratis Identity defines for itself.
    /// </summary>
    /// <param name="role">The role.</param>
    /// <returns><see langword="true"/> when it is; otherwise <see langword="false"/>.</returns>
    public static bool IsOwn(RoleName role) => All.Contains(role);
}
