// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.Configuration;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.FileProviders;

namespace Cratis.Identity.AccessControl.Shell;

/// <summary>
/// Serves the Cratis-branded access control shell at <c language="text">/access/</c>: the built files under
/// <c language="text">wwwroot/access</c> of the host, and <c language="text">/access/products.json</c>, the configured products.
/// </summary>
public static class AccessControlShell
{
    /// <summary>
    /// The path the shell is served at.
    /// </summary>
    public const string Path = "/access";

    /// <summary>
    /// Maps the shell.
    /// </summary>
    /// <param name="endpoints">The <see cref="IEndpointRouteBuilder"/>.</param>
    /// <returns>The builder, for continuation.</returns>
    public static IEndpointRouteBuilder Map(IEndpointRouteBuilder endpoints)
    {
        var environment = endpoints.ServiceProvider.GetRequiredService<IWebHostEnvironment>();
        var files = environment.WebRootFileProvider;
        endpoints.MapGet($"{Path}/products.json", (IOptionsMonitor<AccessControlOptions> options) =>
            Results.Json(options.CurrentValue.Products
                .Where(product => product.Value.Product != Guid.Empty)
                .OrderBy(product => product.Key, StringComparer.Ordinal)
                .Select(product => new { name = product.Key, product = product.Value.Product })))
            .RequireAuthorization(AccessControlShellPolicy.Name)
            .ExcludeFromDescription();
        endpoints.MapGet($"{Path}/{{**path}}", (string? path) => Serve(files, path))
            .RequireAuthorization(AccessControlShellPolicy.Name)
            .ExcludeFromDescription();
        endpoints.MapGet(Path, () => Results.Redirect($"{Path}/"))
            .ExcludeFromDescription();
        return endpoints;
    }

    static IResult Serve(IFileProvider files, string? path)
    {
        var relative = string.IsNullOrEmpty(path) ? "index.html" : path;
        if (relative.Contains("..", StringComparison.Ordinal))
        {
            return Results.NotFound();
        }

        var file = files.GetFileInfo($"access/{relative}");
        if (!file.Exists || file.IsDirectory)
        {
            file = files.GetFileInfo("access/index.html");
            if (!file.Exists)
            {
                return Results.NotFound();
            }

            relative = "index.html";
        }

        return Results.Stream(file.CreateReadStream(), ContentTypeOf(relative));
    }

    static string ContentTypeOf(string path) => System.IO.Path.GetExtension(path).ToLowerInvariant() switch
    {
        ".html" => "text/html; charset=utf-8",
        ".js" => "text/javascript; charset=utf-8",
        ".css" => "text/css; charset=utf-8",
        ".svg" => "image/svg+xml",
        ".woff2" => "font/woff2",
        ".json" => "application/json",
        ".png" => "image/png",
        _ => "application/octet-stream"
    };
}
