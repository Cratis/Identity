// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.ReadModels;

namespace Cratis.Identity.AccessControl.Authoring.Access;

/// <summary>
/// Reads the <see cref="ProductAccess"/> of a product for the queries.
/// </summary>
public static class ProductAccessReader
{
    /// <summary>
    /// Reads what is held for a product; empty when nothing is.
    /// </summary>
    /// <param name="readModels">The <see cref="IReadModels"/> of the operator's namespace.</param>
    /// <param name="product">The product.</param>
    /// <returns>The <see cref="ProductAccess"/>.</returns>
    public static async Task<ProductAccess> Read(IReadModels readModels, AccessControlProductId product) =>
        await readModels.GetInstanceById<ProductAccess?>(new ReadModelKey(product.Value.ToString())) ?? ProductAccess.Empty(product);
}
