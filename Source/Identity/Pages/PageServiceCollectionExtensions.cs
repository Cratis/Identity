// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Cratis.Identity.Pages;

/// <summary>Registers and maps the customizable screens.</summary>
internal static class PageServiceCollectionExtensions
{
    /// <summary>Registers page customization.</summary>
    /// <param name="services">The services.</param>
    /// <param name="section">The Identity configuration section.</param>
    /// <returns>The collection, for continuation.</returns>
    internal static IServiceCollection AddIdentityPages(this IServiceCollection services, IConfigurationSection section)
    {
        services.AddOptions<PageOptions>().Bind(section.GetSection(PageOptions.SectionName)).ValidateOnStart();
        services.AddSingleton<IValidateOptions<PageOptions>, PageOptionsValidation>();
        services.AddSingleton<IdentityPages>();
        return services;
    }

    /// <summary>Maps pages/{version}/{file}, which serves only the fixed asset names.</summary>
    /// <param name="group">The route group carrying the Identity prefix.</param>
    internal static void MapIdentityPageAssets(this RouteGroupBuilder group) =>
        group.MapGet("/pages/{version}/{file}", (string version, string file, HttpContext context, [FromServices] IdentityPages pages) =>
        {
            if (!pages.TryGetAsset(file, out var asset)) return Results.NotFound();
            var etag = $"\"{asset.Version}\"";
            context.Response.Headers.ETag = etag;
            context.Response.Headers.XContentTypeOptions = "nosniff";

            // The path carries the content hash, so a matching version never changes; a stale one must revalidate.
            context.Response.Headers.CacheControl = string.Equals(version, asset.Version, StringComparison.Ordinal)
                ? "public, max-age=31536000, immutable"
                : "no-cache";
            if (string.Equals(context.Request.Headers.IfNoneMatch.ToString(), etag, StringComparison.Ordinal)) return Results.StatusCode(StatusCodes.Status304NotModified);

            // SVG is served for use as an image; the sandbox stops scripts if it is opened directly.
            context.Response.Headers.ContentSecurityPolicy = "default-src 'none'; style-src 'unsafe-inline'; sandbox";
            return Results.Bytes(asset.Bytes, asset.ContentType);
        }).DisableAntiforgery();
}
