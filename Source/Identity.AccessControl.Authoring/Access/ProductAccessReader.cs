// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.ReadModels;

namespace Cratis.Identity.AccessControl.Authoring.Access;

/// <summary>
/// Reads the <see cref="ProductAccess"/> of a product, with the declaration of the right environment counting.
/// </summary>
public static class ProductAccessReader
{
    /// <summary>
    /// Gets what is held for a product as a command decides against it: empty when nothing is, with the declaration of the
    /// environment configured for the product counting.
    /// </summary>
    /// <param name="access">What is held, as read for the command; <see langword="null"/> when nothing is.</param>
    /// <param name="product">The product.</param>
    /// <param name="options">The authoring options.</param>
    /// <returns>The <see cref="ProductAccess"/>.</returns>
    public static ProductAccess Of(ProductAccess? access, AccessControlProductId product, AccessControlAuthoringOptions options) =>
        (access ?? ProductAccess.Empty(product)).In(options.EnvironmentOf(product)) with { OwnerTenant = options.OwnerTenantOf(product) };

    /// <summary>
    /// Reads what is held for a product; empty when nothing is.
    /// </summary>
    /// <param name="readModels">The <see cref="IReadModels"/> of the operator's namespace.</param>
    /// <param name="product">The product.</param>
    /// <param name="environment">The environment whose declaration counts.</param>
    /// <param name="ownerTenant">The system owner tenant of the product, if it has one.</param>
    /// <returns>The <see cref="ProductAccess"/>.</returns>
    public static async Task<ProductAccess> Read(IReadModels readModels, AccessControlProductId product, string environment, TenantId? ownerTenant = null) =>
        (await readModels.GetInstanceById<ProductAccess?>(new ReadModelKey(product.Value.ToString())) ?? ProductAccess.Empty(product)).In(environment) with { OwnerTenant = ownerTenant };
}
