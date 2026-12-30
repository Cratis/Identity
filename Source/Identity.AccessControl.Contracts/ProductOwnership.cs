// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Contracts;

/// <summary>
/// Which tenant owns a product, and whether its people may enter every tenant, as decided or as configured.
/// </summary>
/// <param name="Tenant">The owner tenant; <see cref="TenantId.NotSet"/> when there is none.</param>
/// <param name="MembersMayEnterAnyTenant">Whether the people who hold a system owner role in the owner tenant may enter every tenant.</param>
public record ProductOwnership(TenantId Tenant, bool MembersMayEnterAnyTenant)
{
    /// <summary>
    /// Gets the ownership of a product that has none.
    /// </summary>
    public static readonly ProductOwnership None = new(TenantId.NotSet, false);

    /// <summary>
    /// Gets the owner tenant, or <see langword="null"/> when there is none.
    /// </summary>
    public TenantId? Owner => string.IsNullOrWhiteSpace(Tenant?.Value) ? null : Tenant;

    /// <summary>
    /// Gets the ownership a decision gives.
    /// </summary>
    /// <param name="decision">The decision.</param>
    /// <returns>The ownership.</returns>
    public static ProductOwnership Of(ProductOwnerSet decision) => new(decision.OwnerTenant ?? TenantId.NotSet, decision.OwnerMembersMayEnterAnyTenant);
}
