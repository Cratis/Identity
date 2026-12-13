// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Declaration;

/// <summary>
/// Represents how a product reports what it declares about access.
/// </summary>
public class AccessControlDeclarationOptions
{
    /// <summary>
    /// The configuration section the options are bound from.
    /// </summary>
    public const string Section = "Cratis:Identity:AccessControl:Declaration";

    /// <summary>
    /// Gets or sets the product: the same identifier the operator (for example Cratis Direct) uses for it. Required.
    /// </summary>
    public Guid Product { get; set; }

    /// <summary>
    /// Gets or sets the environment the product reports from. Defaults to the host's environment name.
    /// </summary>
    public string Environment { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the event store whose outbox the declaration is reported to. Defaults to the event store the Chronicle client
    /// is configured for.
    /// </summary>
    public string EventStore { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets how long to wait before trying again when the declaration could not be reported.
    /// </summary>
    public TimeSpan RetryInterval { get; set; } = TimeSpan.FromSeconds(30);
}
