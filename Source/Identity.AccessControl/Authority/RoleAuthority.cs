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
    /// with the system owner roles they hold in the product's owner tenant, which are carried into every tenant, what
    /// every machine caller and the caller's client hold when it is a machine client, expanded with what the roles carry
    /// and restricted to the declared roles and Cratis Identity's own.
    /// </summary>
    /// <remarks>
    /// A role the product declares for the system owner counts only when it is held in the owner tenant: held anywhere else, or
    /// by machine callers, it is never effective. Every other role the person holds in the owner tenant stays in the owner tenant.
    /// </remarks>
    /// <param name="product">The product.</param>
    /// <param name="caller">The caller.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>The effective roles, ordered by name.</returns>
    public async Task<IReadOnlyList<RoleName>> RolesFor(AccessControlProductOptions product, AccessCaller caller, CancellationToken cancellationToken = default)
    {
        var declared = await records.DeclaredRoles(product, cancellationToken);
        var systemOwner = declared.Where(role => role.SystemOwner).Select(role => role.Name).ToHashSet();
        var owner = (await records.Ownership(product, cancellationToken)).Owner;
        var held = new List<RoleName>();
        if (!string.IsNullOrEmpty(caller.Tenant.Value))
        {
            var inTenant = (await records.Tenant(product, caller.Tenant, cancellationToken)).HeldBy(caller.Member);
            held.AddRange(owner == caller.Tenant ? inTenant : inTenant.Where(role => !systemOwner.Contains(role)));
        }

        // What a person is assigned as the system owner's own goes with them into every tenant, and into a request that names none.
        if (!caller.IsMachine && owner is { } ownerTenant && ownerTenant != caller.Tenant)
        {
            held.AddRange((await records.Tenant(product, ownerTenant, cancellationToken)).HeldBy(caller.Member).Where(systemOwner.Contains));
        }

        if (caller.IsMachine)
        {
            held.AddRange((await records.Machines(product, cancellationToken)).HeldBy(caller.Client).Where(role => !systemOwner.Contains(role)));
        }

        return held.Count == 0 ? [] : EffectiveRoles.Of(held, declared);
    }
}
