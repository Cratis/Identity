// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.Pages;

/// <summary>
/// A screen: its name, title, the built-in body fragment and the values a template can use. It is rendered
/// through the configured template when executed.
/// </summary>
/// <param name="Screen">The screen name, one of <see cref="PageScreens"/>.</param>
/// <param name="Title">The page title (plain text).</param>
/// <param name="Content">The built-in body: trusted HTML that already encodes every request-derived value.</param>
/// <param name="Values">Plain-text placeholder values; encoded when substituted.</param>
/// <param name="StatusCode">The HTTP status.</param>
internal sealed record PageResult(string Screen, string Title, string Content, IReadOnlyDictionary<string, string> Values, int StatusCode = StatusCodes.Status200OK) : IResult, IStatusCodeHttpResult
{
    /// <inheritdoc/>
    int? IStatusCodeHttpResult.StatusCode => StatusCode;

    /// <summary>Gets the page rendered with the built-in template, which is what a deployment without customization serves.</summary>
    internal string ResponseContent => IdentityPages.Default.Render(this, default);

    /// <inheritdoc/>
    public Task ExecuteAsync(HttpContext httpContext) =>
        (httpContext.RequestServices?.GetService<IdentityPages>() ?? IdentityPages.Default).WriteAsync(httpContext, this);

    /// <summary>Creates a refusal page that shows a plain-text message.</summary>
    /// <param name="message">The message.</param>
    /// <param name="status">The HTTP status.</param>
    /// <returns>The page.</returns>
    internal static PageResult Error(string message, int status = StatusCodes.Status400BadRequest) =>
        new(PageScreens.Error, "Request refused - Cratis", $"<h1>Request refused</h1><p class=\"identity-error\">{System.Text.Encodings.Web.HtmlEncoder.Default.Encode(message)}</p>", new Dictionary<string, string> { ["message"] = message }, status);

    /// <summary>Creates the page shown once a session has been ended.</summary>
    /// <returns>The page.</returns>
    internal static PageResult SignedOut() =>
        new(PageScreens.SignedOut, "Signed out - Cratis", "<h1>Signed out</h1><p>You have been signed out.</p>", new Dictionary<string, string>());
}
