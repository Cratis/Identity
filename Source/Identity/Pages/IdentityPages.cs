// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.RegularExpressions;
using Cratis.Identity.Hosting;
using Microsoft.Extensions.Options;

namespace Cratis.Identity.Pages;

/// <summary>
/// Renders screens from the built-in or operator-supplied templates and serves the fixed set of page assets.
/// </summary>
/// <param name="options">The page customization.</param>
/// <param name="endpoints">The endpoint settings, for the asset route prefix.</param>
internal sealed partial class IdentityPages(IOptions<PageOptions> options, IOptions<IdentityEndpointOptions>? endpoints = null)
{
    /// <summary>The stylesheet asset name.</summary>
    internal const string StylesAsset = "styles.css";

    /// <summary>The logo asset name.</summary>
    internal const string LogoAsset = "logo.svg";

    static readonly string[] _assetNames = [StylesAsset, LogoAsset];
    readonly ConcurrentDictionary<string, CachedFile> _files = new(StringComparer.Ordinal);

    /// <summary>Gets an instance with no customization.</summary>
    internal static IdentityPages Default { get; } = new(Microsoft.Extensions.Options.Options.Create(new PageOptions()));

    [GeneratedRegex(@"\{\{\{(?<raw>[A-Za-z][A-Za-z0-9]*)\}\}\}|\{\{(?<text>[A-Za-z][A-Za-z0-9]*)\}\}", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex Placeholder { get; }

    PageOptions Options => options.Value;

    string Prefix => endpoints?.Value.RoutePrefix.Value ?? string.Empty;

    /// <summary>Renders a page.</summary>
    /// <param name="page">The page.</param>
    /// <param name="pathBase">The request's path base.</param>
    /// <returns>The HTML.</returns>
    internal string Render(PageResult page, PathString pathBase)
    {
        var styles = AssetUrl(StylesAsset, pathBase);
        var logoUrl = LogoUrl(pathBase);
        var customCss = Options.CustomCssUrl;
        var head = $"<link rel=\"stylesheet\" href=\"{Encode(styles)}\">" +
            (customCss.Length == 0 ? string.Empty : $"<link rel=\"stylesheet\" href=\"{Encode(customCss)}\">");
        var logo = logoUrl is null ? "<span class=\"identity-wordmark\">Cratis</span>" : $"<img class=\"identity-logo\" src=\"{Encode(logoUrl)}\" alt=\"\">";

        var text = new Dictionary<string, string>(page.Values, StringComparer.Ordinal)
        {
            ["screen"] = page.Screen,
            ["title"] = page.Title,
            ["logoUrl"] = logoUrl ?? string.Empty,
            ["stylesUrl"] = styles,
            ["customCssUrl"] = customCss,
        };
        var raw = new Dictionary<string, string>(StringComparer.Ordinal) { ["head"] = head, ["logo"] = logo, ["content"] = page.Content };
        return Fill(Template(page.Screen), text, raw);
    }

    /// <summary>Writes a page, with the cache and content-security headers it needs.</summary>
    /// <param name="context">The HTTP context.</param>
    /// <param name="page">The page.</param>
    /// <returns>A task.</returns>
    internal Task WriteAsync(HttpContext context, PageResult page)
    {
        var headers = context.Response.Headers;
        if (!headers.ContainsKey("Cache-Control")) headers.CacheControl = "no-store";
        headers.ContentSecurityPolicy = ContentSecurityPolicy(headers.ContentSecurityPolicy.ToString());
        context.Response.StatusCode = page.StatusCode;
        context.Response.ContentType = "text/html; charset=utf-8";
        return context.Response.WriteAsync(Render(page, context.Request.PathBase));
    }

    /// <summary>Adds the style and image sources the page needs to a content-security policy.</summary>
    /// <param name="existing">The policy already set, or empty.</param>
    /// <returns>The policy to send.</returns>
    internal string ContentSecurityPolicy(string existing)
    {
        var directives = (existing.Length == 0 ? "default-src 'none'; form-action 'self'; frame-ancestors 'none'; base-uri 'none'" : existing)
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(_ => !_.StartsWith("style-src", StringComparison.Ordinal) && !_.StartsWith("img-src", StringComparison.Ordinal))
            .ToList();
        directives.Add($"style-src 'self'{Origin(Options.CustomCssUrl)}");
        directives.Add($"img-src 'self'{Origin(Options.LogoUrl)}");
        return string.Join("; ", directives);
    }

    /// <summary>Gets an asset by name. Only the fixed allowlist is ever resolved; anything else is refused.</summary>
    /// <param name="name">The requested file name.</param>
    /// <param name="asset">The asset.</param>
    /// <returns><see langword="true"/> when the asset exists.</returns>
    internal bool TryGetAsset(string name, out PageAsset asset)
    {
        asset = default!;
        var allowed = _assetNames.FirstOrDefault(_ => string.Equals(_, name, StringComparison.Ordinal));
        if (allowed is null) return false;
        var bytes = ReadOverride(allowed) ?? (allowed == StylesAsset ? Encoding.UTF8.GetBytes(PageDefaults.Styles) : null);
        if (bytes is null) return false;
        asset = new PageAsset(bytes, allowed == StylesAsset ? "text/css; charset=utf-8" : "image/svg+xml", Version(bytes));
        return true;
    }

    static string Encode(string value) => HtmlEncoder.Default.Encode(value);

    static string Version(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes))[..16].ToLowerInvariant();

    static string Origin(string url) => Uri.TryCreate(url, UriKind.Absolute, out var uri) ? $" {uri.GetLeftPart(UriPartial.Authority)}" : string.Empty;

    static string Fill(string template, Dictionary<string, string> text, Dictionary<string, string> raw) =>
        Placeholder.Replace(template, match =>
        {
            if (match.Groups["raw"].Success) return raw.GetValueOrDefault(match.Groups["raw"].Value, string.Empty);
            return Encode(text.GetValueOrDefault(match.Groups["text"].Value, string.Empty));
        });

    string Template(string screen)
    {
        if (!PageScreens.All.Contains(screen, StringComparer.Ordinal)) return PageDefaults.Template;
        var bytes = ReadOverride($"{screen}.html");
        return bytes is null ? PageDefaults.Template : Encoding.UTF8.GetString(bytes);
    }

    string? LogoUrl(PathString pathBase)
    {
        if (Options.LogoUrl.Length > 0) return Options.LogoUrl;
        return ReadOverride(LogoAsset) is null ? null : AssetUrl(LogoAsset, pathBase);
    }

    string AssetUrl(string name, PathString pathBase)
    {
        TryGetAsset(name, out var asset);
        return $"{pathBase}{Prefix}/pages/{asset?.Version ?? "0"}/{name}";
    }

    byte[]? ReadOverride(string fileName)
    {
        // fileName is always a constant from the allowlist or a PageScreens name, never request input.
        if (string.IsNullOrEmpty(Options.Path)) return null;
        var info = new FileInfo(System.IO.Path.Combine(Options.Path, fileName));
        if (!info.Exists) return null;
        var cached = _files.GetValueOrDefault(info.FullName);
        if (cached is not null && cached.LastWrite == info.LastWriteTimeUtc && cached.Length == info.Length) return cached.Bytes;
        var bytes = File.ReadAllBytes(info.FullName);
        _files[info.FullName] = new CachedFile(info.LastWriteTimeUtc, info.Length, bytes);
        return bytes;
    }

    sealed record CachedFile(DateTime LastWrite, long Length, byte[] Bytes);
}
