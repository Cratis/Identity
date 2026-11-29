// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.Pages;

/// <summary>The built-in shell and stylesheet every screen uses unless an operator replaces them.</summary>
internal static class PageDefaults
{
    /// <summary>The built-in template, shared by every screen.</summary>
    internal const string Template =
        "<!DOCTYPE html><html lang=\"en\"><head><meta charset=\"utf-8\">" +
        "<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\"><meta name=\"referrer\" content=\"no-referrer\">" +
        "<title>{{title}}</title>{{{head}}}</head>" +
        "<body class=\"identity-page identity-screen-{{screen}}\"><main class=\"identity-card\">" +
        "<header class=\"identity-brand\">{{{logo}}}</header>{{{content}}}</main></body></html>";

    /// <summary>The built-in stylesheet. Override the custom properties, or restyle the identity-* classes.</summary>
    internal const string Styles =
        ":root{--identity-background:#f5f5f7;--identity-foreground:#1b1b1f;--identity-card-background:#fff;--identity-border:#ccc;" +
        "--identity-accent:#1b1b1f;--identity-accent-foreground:#fff;--identity-warning-background:#fff4e5;--identity-error:#b00020;" +
        "--identity-font:system-ui,sans-serif;--identity-logo-height:2.5rem}\n" +
        "body.identity-page{margin:0;background:var(--identity-background);color:var(--identity-foreground);font-family:var(--identity-font);line-height:1.5}\n" +
        ".identity-card{box-sizing:border-box;max-width:36rem;margin:3rem auto;padding:1.5rem;background:var(--identity-card-background);border-radius:.75rem}\n" +
        ".identity-brand{margin-bottom:1rem}.identity-logo{height:var(--identity-logo-height);max-width:100%}.identity-wordmark{font-weight:700;font-size:1.25rem}\n" +
        ".identity-card h1{font-size:1.4rem}.identity-card dt{font-weight:600;margin-top:.75rem}.identity-card dd{margin:0}\n" +
        ".identity-card fieldset{border:1px solid var(--identity-border);border-radius:.5rem;margin:1rem 0}\n" +
        ".identity-warning{background:var(--identity-warning-background);border-radius:.5rem;padding:.75rem}.identity-error{color:var(--identity-error);font-weight:600}\n" +
        ".identity-button{font-size:1rem;padding:.5rem 1.25rem;margin-right:.5rem;border-radius:.4rem;border:1px solid var(--identity-accent);background:transparent;color:inherit;cursor:pointer}\n" +
        ".identity-button-primary{background:var(--identity-accent);color:var(--identity-accent-foreground)}\n";
}
