// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Microsoft.Extensions.Options;

namespace Cratis.Identity.AccessControl.Authoring.Tenancy;

/// <summary>
/// Represents the default <see cref="IKnownTenants"/>: the tenants configured in <see cref="AccessControlAuthoringOptions.Tenants"/>.
/// </summary>
/// <remarks>
/// When a product has a configured list, only its tenants are known and any other is refused. A product without a list has
/// no source of tenants, so any named tenant is accepted, and the product skips a tenant it does not have when it receives
/// the decision.
/// </remarks>
/// <param name="options">The authoring options.</param>
public class ConfiguredKnownTenants(IOptionsMonitor<AccessControlAuthoringOptions> options) : IKnownTenants
{
    /// <inheritdoc/>
    public Task<bool> Exists(AccessControlProductId product, TenantId tenant, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(tenant.Value))
        {
            return Task.FromResult(false);
        }

        return Task.FromResult(!options.CurrentValue.Tenants.TryGetValue(product.Value, out var tenants) ||
            tenants.Any(known => new TenantId(known) == tenant));
    }

    /// <inheritdoc/>
    public Task<IEnumerable<TenantId>> All(AccessControlProductId product, CancellationToken cancellationToken = default) =>
        Task.FromResult<IEnumerable<TenantId>>(options.CurrentValue.Tenants.TryGetValue(product.Value, out var tenants)
            ? [.. tenants.Select(tenant => new TenantId(tenant)).Distinct().OrderBy(tenant => tenant.Value, StringComparer.Ordinal)]
            : []);
}
