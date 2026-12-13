// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Authoring.Declarations;

/// <summary>
/// Lists the roles assigned for a product that it does not declare.
/// </summary>
public static class UndeclaredAssignments
{
    /// <summary>
    /// Gets the undeclared assignments from what is held for a product.
    /// </summary>
    /// <param name="access">What is held for the product.</param>
    /// <returns>The undeclared assignments.</returns>
    public static IEnumerable<UndeclaredAssignment> Of(ProductAccess access)
    {
        if (!access.HasDeclared)
        {
            return [];
        }

        bool Undeclared(RoleName role) => !EffectiveRoles.IsKnown(role, access.DeclaredRoles);
        return
        [
            .. access.MemberRoles.Where(held => Undeclared(held.Role)).Select(held => new UndeclaredAssignment(held.Tenant, "member", held.Member, null, null, held.Role)),
            .. access.GroupRoles.Where(held => Undeclared(held.Role)).Select(held => new UndeclaredAssignment(held.Tenant, "group", null, held.Group, null, held.Role)),
            .. access.SystemRoles.Where(held => Undeclared(held.Role)).Select(held => new UndeclaredAssignment(TenantId.NotSet, "system", null, null, held.Client, held.Role))
        ];
    }
}
