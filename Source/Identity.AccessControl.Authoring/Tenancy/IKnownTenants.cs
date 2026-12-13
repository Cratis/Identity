// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Authoring.Tenancy;

/// <summary>
/// Defines what the operator side knows of the tenants of a product. A decision about a tenant that is not known is refused,
/// so a typo is caught where the operator types it and not when the product skips it.
/// </summary>
/// <remarks>
/// The host supplies one that fits where its tenants are kept, by registering its implementation before or after
/// <c language="csharp">AddAccessControlAuthoring</c>. The default, <see cref="ConfiguredKnownTenants"/>, uses
/// <see cref="AccessControlAuthoringOptions.Tenants"/>. <c language="csharp">Cratis.Identity.AccessControl.BoxOffice</c> provides one that
/// knows the tenants Box Office registers.
/// </remarks>
public interface IKnownTenants
{
    /// <summary>
    /// Gets whether a product has a tenant.
    /// </summary>
    /// <param name="product">The product.</param>
    /// <param name="tenant">The tenant.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns><see langword="true"/> when the product has the tenant; otherwise <see langword="false"/>.</returns>
    Task<bool> Exists(AccessControlProductId product, TenantId tenant, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the tenants of a product that are known, for choosing one.
    /// </summary>
    /// <param name="product">The product.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>The tenants, ordered; empty when the tenants are not listed.</returns>
    Task<IEnumerable<TenantId>> All(AccessControlProductId product, CancellationToken cancellationToken = default);
}
