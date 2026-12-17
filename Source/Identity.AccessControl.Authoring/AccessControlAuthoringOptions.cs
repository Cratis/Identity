// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Authoring;

/// <summary>
/// Represents how a host configures access control authoring.
/// </summary>
public class AccessControlAuthoringOptions
{
    /// <summary>
    /// Gets or sets, for each product, the tenants it has, as the host knows them from configuration. When a product is in
    /// the dictionary, a decision about a tenant that is not in its list is refused. It is the source of the default
    /// <see cref="IKnownTenants"/>; a host with a register of tenants replaces that instead.
    /// </summary>
    public IDictionary<Guid, IEnumerable<string>> Tenants { get; set; } = new Dictionary<Guid, IEnumerable<string>>();

    /// <summary>
    /// Gets or sets the event stores of the products whose outbox publishes <see cref="AccessControlDeclared"/>. The
    /// operator's store is subscribed to each, and what a product declares is recorded for the product.
    /// </summary>
    public IList<string> DeclarationStores { get; set; } = [];

    /// <summary>
    /// Gets or sets the environment whose declaration counts: a product reports what it declares per environment, and the
    /// declared roles, the declared operations, the undeclared assignments and the guards use the latest declaration of this
    /// environment. The declarations of other environments are kept and can be queried. Defaults to
    /// <see cref="ProductAccess.DefaultEnvironment"/>.
    /// </summary>
    public string Environment { get; set; } = ProductAccess.DefaultEnvironment;

    /// <summary>
    /// Gets or sets, for each product that runs in another environment than <see cref="Environment"/>, the environment whose
    /// declaration counts for it.
    /// </summary>
    public IDictionary<Guid, string> Environments { get; set; } = new Dictionary<Guid, string>();

    /// <summary>
    /// Gets or sets, for each product, the tenant of the organization that owns the solution. A role the product declares as a
    /// system owner role is assigned only in this tenant; for a product without one, it is assigned nowhere. It is the same
    /// tenant the product's Identity host has as its <c language="text">OwnerTenant</c>.
    /// </summary>
    public IDictionary<Guid, string> OwnerTenants { get; set; } = new Dictionary<Guid, string>();

    /// <summary>
    /// Gets or sets how often the background work makes sure the subscriptions and observers are in place.
    /// </summary>
    public TimeSpan PollingInterval { get; set; } = TimeSpan.FromMinutes(1);

    /// <summary>
    /// Gets the system owner tenant of a product.
    /// </summary>
    /// <param name="product">The product.</param>
    /// <returns>The tenant, or <see langword="null"/> when the product has none.</returns>
    public TenantId? OwnerTenantOf(AccessControlProductId product) =>
        OwnerTenants.TryGetValue(product.Value, out var tenant) && !string.IsNullOrWhiteSpace(tenant) ? new TenantId(tenant.Trim()) : null;

    /// <summary>
    /// Gets the environment whose declaration counts for a product.
    /// </summary>
    /// <param name="product">The product.</param>
    /// <returns>The environment configured for the product, otherwise <see cref="Environment"/>.</returns>
    public string EnvironmentOf(AccessControlProductId product) =>
        Environments.TryGetValue(product.Value, out var environment) && !string.IsNullOrWhiteSpace(environment) ? environment
            : string.IsNullOrWhiteSpace(Environment) ? ProductAccess.DefaultEnvironment : Environment;
}
