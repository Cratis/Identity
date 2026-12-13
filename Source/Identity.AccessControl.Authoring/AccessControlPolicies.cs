// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Authoring;

/// <summary>
/// The authorization policies of access control authoring.
/// </summary>
/// <remarks>
/// <see cref="Microsoft.Extensions.DependencyInjection.AccessControlAuthoringServiceCollectionExtensions.AddAccessControlAuthoring"/> registers a default for each:
/// <see cref="Manage"/> admits a caller holding <see cref="AccessControlRoles.AccessAdministrator"/>, <see cref="Read"/>
/// a caller holding the administrator or <see cref="AccessControlRoles.AccessReader"/> role, and <see cref="Operate"/>
/// admits nobody. The roles are the ones the caller holds in the tenant of the request. A host replaces or widens a
/// policy by registering an ASP.NET Core authorization policy of the same name after adding authoring.
/// </remarks>
public static class AccessControlPolicies
{
    /// <summary>
    /// The policy every command that changes access in a tenant requires.
    /// </summary>
    public const string Manage = "AccessControl.Manage";

    /// <summary>
    /// The policy every query requires.
    /// </summary>
    public const string Read = "AccessControl.Read";

    /// <summary>
    /// The policy of the operator: required by the commands about machine callers and to assign a role the product marks
    /// operator only. It has no default grant.
    /// </summary>
    public const string Operate = "AccessControl.Operate";
}
