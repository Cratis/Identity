// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Authoring.Tenancy;

/// <summary>
/// A tenant of a product the operator side knows of.
/// </summary>
/// <param name="Tenant">The tenant.</param>
[ReadModel]
public record KnownTenant(TenantId Tenant)
{
    /// <summary>
    /// Gets the tenants of a product the operator side knows of.
    /// </summary>
    /// <param name="product">The product.</param>
    /// <param name="tenants">What the operator side knows of the tenants of a product.</param>
    /// <param name="caller">Who reads; the operator sees every tenant, anyone else the tenant of the request.</param>
    /// <returns>The tenants; empty when the host does not list them.</returns>
    [Authorize(Policy = AccessControlPolicies.Read)]
    public static async Task<IEnumerable<KnownTenant>> KnownTenants(AccessControlProductId product, IKnownTenants tenants, IAccessControlCaller caller)
    {
        var current = await caller.Current();
        return [.. (await tenants.All(product)).Where(tenant => AccessDecisions.MayRead(current, tenant)).Select(tenant => new KnownTenant(tenant))];
    }
}
