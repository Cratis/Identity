// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle;
using Cratis.Chronicle.Events;
using Cratis.Showrunner.BoxOffice.Contracts.Tenants;
using AccessTenantId = Cratis.Identity.AccessControl.Contracts.TenantId;

namespace Cratis.Identity.AccessControl.BoxOffice;

/// <summary>
/// Folds Box Office's tenant events into the tenants of each product: a tenant is known once it is registered or provisioned,
/// and no longer once it is not provisioned or closing.
/// </summary>
public static class BoxOfficeTenants
{
    /// <summary>
    /// The tenant events the fold reads.
    /// </summary>
    public static readonly IReadOnlyList<Type> Events =
    [
        typeof(TenantRegistered),
        typeof(TenantProvisioned),
        typeof(TenantNotProvisioned),
        typeof(TenantClosing)
    ];

    /// <summary>
    /// Gets the product a published event is addressed to: its audience.
    /// </summary>
    /// <param name="context">The context of the event.</param>
    /// <returns>The product, or <see langword="null"/> when the event is not addressed to a product.</returns>
    public static Guid? ProductOf(EventContext context)
    {
        var audience = context.NamedTags.FirstOrDefault(tag => tag.Name.Value == WellKnownTags.Audience)?.Value;
        return Guid.TryParse(audience, out var product) ? product : null;
    }

    /// <summary>
    /// Folds tenant events, in the order they were published, into the tenants each product has.
    /// </summary>
    /// <param name="events">The events with their context.</param>
    /// <returns>The tenants per product.</returns>
    public static IReadOnlyDictionary<Guid, IReadOnlySet<AccessTenantId>> Fold(IEnumerable<(object Event, EventContext Context)> events)
    {
        var tenants = new Dictionary<Guid, HashSet<AccessTenantId>>();
        foreach (var (@event, context) in events)
        {
            if (ProductOf(context) is not { } product)
            {
                continue;
            }

            if (!tenants.TryGetValue(product, out var known))
            {
                known = [];
                tenants[product] = known;
            }

            _ = @event switch
            {
                TenantRegistered e => known.Add(new(e.TenantId.Value)),
                TenantProvisioned e => known.Add(new(e.TenantId.Value)),
                TenantNotProvisioned e => known.Remove(new(e.TenantId.Value)),
                TenantClosing e => known.Remove(new(e.TenantId.Value)),
                _ => false
            };
        }

        return tenants.ToDictionary(pair => pair.Key, pair => (IReadOnlySet<AccessTenantId>)pair.Value);
    }
}
