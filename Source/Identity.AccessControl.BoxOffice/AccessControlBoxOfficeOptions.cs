// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.BoxOffice;

/// <summary>
/// Represents how the Box Office tenant source is configured.
/// </summary>
public class AccessControlBoxOfficeOptions
{
    /// <summary>
    /// The store that publishes Box Office's tenant events when none is configured.
    /// </summary>
    public const string DefaultStore = "Direct";

    /// <summary>
    /// Gets or sets the stores whose outbox publishes Box Office's tenant events (<c language="text">TenantRegistered</c>,
    /// <c language="text">TenantProvisioned</c>, ...), addressed to the product. Defaults to <see cref="DefaultStore"/>.
    /// </summary>
    public IList<string> Stores { get; set; } = [];

    /// <summary>
    /// Gets or sets how long the known tenants are kept before they are read again.
    /// </summary>
    public TimeSpan CacheDuration { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Gets or sets whether the creator of a registered tenant becomes its first access administrator.
    /// </summary>
    public bool BootstrapCreator { get; set; } = true;

    /// <summary>
    /// Gets the stores to read.
    /// </summary>
    /// <returns>The configured stores, or <see cref="DefaultStore"/>.</returns>
    public IReadOnlyList<string> StoresOrDefault()
    {
        var stores = Stores.Where(store => !string.IsNullOrWhiteSpace(store)).Distinct(StringComparer.Ordinal).ToArray();
        return stores.Length == 0 ? [DefaultStore] : stores;
    }
}
