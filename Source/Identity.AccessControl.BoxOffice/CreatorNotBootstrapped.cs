// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.BoxOffice;

/// <summary>
/// The exception that is thrown when the creator of a tenant could not be given their roles. It fails the partition, so the
/// registration is delivered again.
/// </summary>
/// <param name="tenant">The tenant.</param>
/// <param name="product">The product.</param>
public class CreatorNotBootstrapped(string tenant, Guid product)
    : Exception($"The creator of tenant '{tenant}' of product '{product:D}' could not be given their roles.");
