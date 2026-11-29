// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Microsoft.Extensions.Options;

namespace Cratis.Identity.Pages;

/// <summary>Validates <see cref="PageOptions"/> so a bad asset address fails at startup, not in front of a person.</summary>
internal sealed class PageOptionsValidation : IValidateOptions<PageOptions>
{
    /// <inheritdoc/>
    public ValidateOptionsResult Validate(string? name, PageOptions options)
    {
        var failures = new List<string>();
        if (!IsAcceptable(options.LogoUrl)) failures.Add("Identity:Pages:LogoUrl must be a path on this host or an https URL.");
        if (!IsAcceptable(options.CustomCssUrl)) failures.Add("Identity:Pages:CustomCssUrl must be a path on this host or an https URL.");
        if (!string.IsNullOrEmpty(options.Path) && !Directory.Exists(options.Path)) failures.Add("Identity:Pages:Path must be an existing directory.");
        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }

    /// <summary>Gets whether the address is empty, a same-origin path or an absolute https URL.</summary>
    /// <param name="url">The configured address.</param>
    /// <returns><see langword="true"/> when acceptable.</returns>
    internal static bool IsAcceptable(string url) =>
        string.IsNullOrEmpty(url) ||
        (url.StartsWith('/') && !url.StartsWith("//", StringComparison.Ordinal) && !url.Contains('\\') && !url.Any(char.IsControl)) ||
        (Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps && !url.Any(char.IsControl));
}
