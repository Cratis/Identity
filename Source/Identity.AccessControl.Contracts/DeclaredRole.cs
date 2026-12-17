// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Contracts;

/// <summary>
/// Represents a role a product declares.
/// </summary>
/// <param name="Name">The name of the role.</param>
/// <param name="Description">What the role is for.</param>
/// <param name="Carries">The roles that holding this role also gives, such as <see cref="AccessControlRoles.AccessAdministrator"/>.</param>
/// <param name="OperatorOnly">Whether only the operator may assign the role.</param>
/// <param name="SystemOwner">
/// Whether the role is for the organization that owns the solution: it is surfaced and assigned only in the system owner tenant,
/// and a person who holds it there holds it in every tenant they enter. A declaration made before this existed has none.
/// </param>
public record DeclaredRole(RoleName Name, string Description, IReadOnlyList<RoleName> Carries, bool OperatorOnly, bool SystemOwner = false);
