// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.Configuration;

namespace Cratis.Identity.AccessControl.Authority;

/// <summary>
/// Answers which roles are effective for a caller of a product.
/// </summary>
/// <param name="records">What is recorded in the product's event store.</param>
public class RoleAuthority(IAccessControlRecords records)
{
    /// <summary>
    /// Gets the roles that are effective for a caller: what the person holds in the tenant directly and through groups, together
    /// with what they hold in the product's owner tenant, which is carried into every tenant, what
    /// every machine caller and the caller's client hold when it is a machine client, expanded with what the roles carry
    /// and restricted to the declared roles and Cratis Identity's own.
    /// </summary>
    /// <param name="product">The product.</param>
    /// <param name="caller">The caller.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>The effective roles, ordered by name.</returns>
    public async Task<IReadOnlyList<RoleName>> RolesFor(AccessControlProductOptions product, AccessCaller caller, CancellationToken cancellationToken = default)
    {
        var held = new List<RoleName>();
        if (!string.IsNullOrEmpty(caller.Tenant.Value))
        {
            held.AddRange((await records.Tenant(product, caller.Tenant, cancellationToken)).HeldBy(caller.Member));
        }

        // What a person is assigned in the owner tenant goes with them into every tenant, and into a request that names none.
        if (!caller.IsMachine && product.Owner() is { } owner && owner != caller.Tenant)
        {
            held.AddRange((await records.Tenant(product, owner, cancellationToken)).HeldBy(caller.Member));
        }

        if (caller.IsMachine)
        {
            held.AddRange((await records.Machines(product, cancellationToken)).HeldBy(caller.Client));
        }

        if (held.Count == 0)
        {
            return [];
        }

        return EffectiveRoles.Of(held, await records.DeclaredRoles(product, cancellationToken));
    }
}
