// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.Pages;

/// <summary>
/// Customization of every screen Identity renders to a person, bound from Identity:Pages.
/// </summary>
public class PageOptions
{
    /// <summary>The configuration section, below Identity.</summary>
    public const string SectionName = "Pages";

    /// <summary>
    /// Gets or sets the logo shown on every screen: a same-origin path such as /branding/logo.svg, or an https URL.
    /// Empty uses logo.svg from <see cref="Path"/> when present, otherwise a text wordmark.
    /// </summary>
    public string LogoUrl { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets a stylesheet linked after the built-in one on every screen: a same-origin path or an https URL.
    /// </summary>
    public string CustomCssUrl { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets a directory of replaceable screen templates (consent.html and so on) plus an optional
    /// styles.css and logo.svg. A file that is absent falls back to the built-in default.
    /// </summary>
    public string Path { get; set; } = string.Empty;
}
