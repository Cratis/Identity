// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Configuration;

/// <summary>
/// Represents the configuration of access control in a Cratis Identity host (<c language="text">Identity:AccessControl</c>).
/// </summary>
public class AccessControlOptions
{
    /// <summary>
    /// The configuration section.
    /// </summary>
    public const string Section = "Identity:AccessControl";

    /// <summary>
    /// Gets or sets the products the host controls access for, by a name of the host's choosing.
    /// </summary>
    public IDictionary<string, AccessControlProductOptions> Products { get; set; } = new Dictionary<string, AccessControlProductOptions>(StringComparer.Ordinal);

    /// <summary>
    /// Gets or sets the subjects that operate access control from this host's standalone shell: they decide about every tenant
    /// and the machine callers of every configured product. Empty by default: nobody operates.
    /// </summary>
    public IList<string> Operators { get; set; } = [];

    /// <summary>
    /// Gets or sets how often the background work makes sure the subscriptions and inboxes are in place.
    /// </summary>
    public TimeSpan PollingInterval { get; set; } = TimeSpan.FromMinutes(1);

    /// <summary>
    /// Gets or sets how long what a product declares is kept before it is read again.
    /// </summary>
    public TimeSpan DeclarationCacheDuration { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Gets the configuration of a product by its identifier.
    /// </summary>
    /// <param name="product">The product.</param>
    /// <returns>The configuration, or <see langword="null"/> when the host does not control access for the product.</returns>
    public AccessControlProductOptions? For(Guid product) =>
        Products.Values.FirstOrDefault(candidate => candidate.Product == product && product != Guid.Empty);
}
