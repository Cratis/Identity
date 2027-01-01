// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Configuration;

/// <summary>
/// Represents the configuration of one product whose access a Cratis Identity host controls
/// (<c language="text">Identity:AccessControl:Products:&lt;name&gt;</c>).
/// </summary>
public class AccessControlProductOptions
{
    /// <summary>
    /// The operator store subscribed when none is configured.
    /// </summary>
    public const string DefaultOperatorStore = "Direct";

    /// <summary>
    /// The environment whose declaration counts when none is configured.
    /// </summary>
    public const string DefaultEnvironment = "Production";

    /// <summary>
    /// Gets or sets the identifier of the product: the one the operator uses for it.
    /// </summary>
    public Guid Product { get; set; }

    /// <summary>
    /// Gets or sets the product's event store. The decisions are recorded there: a tenant's in the namespace of the tenant,
    /// the machine callers' in the default namespace. What the product declares is read from its outbox.
    /// </summary>
    public string EventStore { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the stores of the operators whose outbox publishes decisions for the product. Defaults to
    /// <see cref="DefaultOperatorStore"/> when empty.
    /// </summary>
    public IList<string> OperatorStores { get; set; } = [];

    /// <summary>
    /// Gets or sets the environment whose declaration counts. A product reports what it declares per environment; the latest
    /// declaration of this environment restricts the effective roles. Defaults to <see cref="DefaultEnvironment"/>.
    /// </summary>
    public string Environment { get; set; } = DefaultEnvironment;

    /// <summary>
    /// Gets or sets the Identity resource the product's tokens are for; optional.
    /// </summary>
    public string? Audience { get; set; }

    /// <summary>
    /// Gets or sets the tenant of the organization that owns the solution, for example the company running a service for its
    /// customers. It is fixed at startup, never decided at runtime. The system owner roles a person holds in this tenant are
    /// carried with them into every tenant they have access to, together with the roles they hold there; every other role
    /// stays in this tenant. Empty when the product has no owner tenant.
    /// </summary>
    public string? OwnerTenant { get; set; }

    /// <summary>
    /// Gets or sets whether the people who hold a system owner role in the <see cref="OwnerTenant"/>, directly or through a
    /// group, may enter every other tenant without having been invited to it. Any other role in the owner tenant gives a place
    /// in the owner tenant only. Off unless configured.
    /// </summary>
    public bool OwnerMembersMayEnterAnyTenant { get; set; }

    /// <summary>
    /// Gets or sets the places in tenants the product is given when it is deployed. They are recorded once in the event store of
    /// the product, as if the operator had decided them, so a product has its first administrators without anything of its own
    /// that deals with access. An entry that is not complete is ignored.
    /// </summary>
    public IList<InitialAccessOptions> InitialAccess { get; set; } = [];

    /// <summary>
    /// Gets the owner tenant.
    /// </summary>
    /// <returns>The owner tenant, or <see langword="null"/> when the product has none.</returns>
    public TenantId? Owner() => string.IsNullOrWhiteSpace(OwnerTenant) ? null : new TenantId(OwnerTenant.Trim());

    /// <summary>
    /// Gets the environment whose declaration counts.
    /// </summary>
    /// <returns>The configured environment, or <see cref="DefaultEnvironment"/>.</returns>
    public string EnvironmentOrDefault() => string.IsNullOrWhiteSpace(Environment) ? DefaultEnvironment : Environment;

    /// <summary>
    /// Gets the operator stores to subscribe to.
    /// </summary>
    /// <returns>The configured stores, or <see cref="DefaultOperatorStore"/>.</returns>
    public IReadOnlyList<string> OperatorStoresOrDefault()
    {
        var stores = OperatorStores.Where(store => !string.IsNullOrWhiteSpace(store)).Distinct(StringComparer.Ordinal).ToArray();
        return stores.Length == 0 ? [DefaultOperatorStore] : stores;
    }
}
