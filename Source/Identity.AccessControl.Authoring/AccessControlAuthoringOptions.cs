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
    /// <see cref="Tenancy.IKnownTenants"/>; a host with a register of tenants replaces that instead.
    /// </summary>
    public IDictionary<Guid, IEnumerable<string>> Tenants { get; set; } = new Dictionary<Guid, IEnumerable<string>>();

    /// <summary>
    /// Gets or sets the event stores of the products whose outbox publishes <see cref="AccessControlDeclared"/>. The
    /// operator's store is subscribed to each, and what a product declares is recorded for the product.
    /// </summary>
    public IList<string> DeclarationStores { get; set; } = [];

    /// <summary>
    /// Gets or sets how often the background work makes sure the subscriptions and observers are in place.
    /// </summary>
    public TimeSpan PollingInterval { get; set; } = TimeSpan.FromMinutes(1);
}
