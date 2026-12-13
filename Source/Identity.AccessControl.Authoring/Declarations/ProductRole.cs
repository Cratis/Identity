// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.ReadModels;

namespace Cratis.Identity.AccessControl.Authoring.Declarations;

/// <summary>
/// A role that can be assigned for a product: one the product declares, or one of Cratis Identity's own.
/// </summary>
/// <param name="Name">The name of the role.</param>
/// <param name="Description">What the role is for.</param>
/// <param name="Carries">The roles holding it also gives.</param>
/// <param name="OperatorOnly">Whether only the operator assigns it.</param>
/// <param name="IsAccessControlRole">Whether it is one of Cratis Identity's own roles rather than one the product declares.</param>
[ReadModel]
public record ProductRole(RoleName Name, string Description, IEnumerable<RoleName> Carries, bool OperatorOnly, bool IsAccessControlRole)
{
    /// <summary>
    /// Gets the roles that can be assigned for a product: the declared ones in order, then Cratis Identity's own.
    /// </summary>
    /// <param name="product">The product.</param>
    /// <param name="readModels">The <see cref="IReadModels"/> of the operator's namespace.</param>
    /// <returns>The roles.</returns>
    [Authorize(Policy = AccessControlPolicies.Read)]
    public static async Task<IEnumerable<ProductRole>> DeclaredRoles(AccessControlProductId product, IReadModels readModels)
    {
        var access = await ProductAccessReader.Read(readModels, product);
        return
        [
            .. access.DeclaredRoles
                .Where(role => !AccessControlRoles.IsOwn(role.Name))
                .OrderBy(role => role.Name.Value, StringComparer.Ordinal)
                .Select(role => new ProductRole(role.Name, role.Description, role.Carries ?? [], role.OperatorOnly, false)),
            new ProductRole(AccessControlRoles.AccessAdministrator, "Administers access in a tenant: assigns roles and manages groups.", [], false, true),
            new ProductRole(AccessControlRoles.AccessReader, "Reads access in a tenant: members, groups, roles and history.", [], false, true)
        ];
    }
}
