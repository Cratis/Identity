// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.Configuration;

/// <summary>
/// The person the local-development profile signs in, standing in for the person AuthProxy forwards.
/// </summary>
internal class DevelopmentPersonOptions
{
    /// <summary>
    /// Gets or sets the provider name, as AuthProxy would forward it. Defaults to GitHub.
    /// </summary>
    public string Provider { get; set; } = "GitHub";

    /// <summary>
    /// Gets or sets the person's immutable subject at the provider, for GitHub the numeric user id (<c language="text">gh api user -q .id</c>).
    /// </summary>
    public string Subject { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the display name.
    /// </summary>
    public string Name { get; set; } = "Local developer";
}
