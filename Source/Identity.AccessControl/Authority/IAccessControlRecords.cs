// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.Configuration;
using Cratis.Identity.AccessControl.Holding;

namespace Cratis.Identity.AccessControl.Authority;

/// <summary>
/// Defines what the role authority reads from a product's event store.
/// </summary>
public interface IAccessControlRecords
{
    /// <summary>
    /// Reads what is held in a tenant of a product.
    /// </summary>
    /// <param name="product">The product.</param>
    /// <param name="tenant">The tenant.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>What is held; empty when the product does not have the tenant.</returns>
    Task<TenantAccess> Tenant(AccessControlProductOptions product, TenantId tenant, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads the tenants of a product: the namespaces of its event store, apart from the default one.
    /// </summary>
    /// <param name="product">The product.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>The tenants, ordered by name.</returns>
    Task<IReadOnlyList<TenantId>> Tenants(AccessControlProductOptions product, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads what machine callers of a product hold.
    /// </summary>
    /// <param name="product">The product.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>What is held.</returns>
    Task<MachineAccess> Machines(AccessControlProductOptions product, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads which tenant owns a product: what the operator decided, or what the product is configured with when it has not decided.
    /// </summary>
    /// <param name="product">The product.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>The ownership.</returns>
    Task<ProductOwnership> Ownership(AccessControlProductOptions product, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads the roles the product declares: the latest declaration of its configured environment in its outbox.
    /// </summary>
    /// <param name="product">The product.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>The declared roles; empty before the product declared.</returns>
    Task<IReadOnlyList<DeclaredRole>> DeclaredRoles(AccessControlProductOptions product, CancellationToken cancellationToken = default);
}
