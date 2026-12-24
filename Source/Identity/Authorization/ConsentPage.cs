// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text;
using System.Text.Encodings.Web;
using Cratis.Identity.Accounts;
using Cratis.Identity.Clients.MetadataDocuments;
using Cratis.Identity.Upstream;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Cratis.Identity.Authorization;

/// <summary>
/// Renders the consent page as self-contained HTML with no scripts.
/// </summary>
internal static class ConsentPage
{
    /// <summary>
    /// Gets the client name to show, sanitized when it came from a metadata document.
    /// </summary>
    /// <param name="consent">The <see cref="Consent"/>.</param>
    /// <returns>The plain-text name.</returns>
    public static string ClientName(Consent consent) =>
        consent.ClientIdentityHost is null ? consent.ClientName : MetadataClientName.Sanitize(consent.ClientName, consent.ClientIdentityHost);

    /// <summary>
    /// Names the provider of an upstream issuer for a person to read.
    /// </summary>
    /// <param name="issuer">The issuer.</param>
    /// <returns>The name, such as GitHub, Google or Microsoft; the host of the issuer for any other.</returns>
    public static string ProviderName(string issuer) => issuer switch
    {
        GitHubConnection.Issuer => "GitHub",
        "https://accounts.google.com" => "Google",
        _ when issuer.StartsWith("https://login.microsoftonline.com", StringComparison.Ordinal) => "Microsoft",
        _ => Uri.TryCreate(issuer, UriKind.Absolute, out var uri) ? uri.Host : issuer
    };

    /// <summary>
    /// Renders the consent page.
    /// </summary>
    /// <param name="consent">The <see cref="Consent"/> to render.</param>
    /// <param name="antiforgeryToken">The antiforgery request token.</param>
    /// <returns>The HTML.</returns>
    public static string Render(Consent consent, string antiforgeryToken)
    {
        var clientName = ClientName(consent);
        var html = new StringBuilder()
            .Append("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\"><meta name=\"referrer\" content=\"no-referrer\">")
            .Append("<h1>Authorize ").Append(E(clientName)).Append("?</h1>");

        AppendClientIdentity(html, consent, clientName);
        var link = consent.SignedInWith;
        html.Append("<p>Signed in as <strong>").Append(E(LoginName(link, consent.Account))).Append(link is null ? "</strong>.</p>" : "</strong> (" + E(ProviderName(link.IdpIssuer.Value)) + ").</p>")
            .Append(consent.SwitchAccountUrl is null ? string.Empty : "<p>Not you? <a href=\"" + E(consent.SwitchAccountUrl) + "\">Sign in with another account</a>.</p>")
            .Append("<p class=\"identity-warning\">Only continue if you started this sign-in yourself. The client identifies itself as <code>")
            .Append(E(consent.ClientId)).Append("</code>; Identity cannot prove which program is asking.</p>")
            .Append("<dl><dt>Access will be sent to</dt><dd>").Append(E(DescribeRedirect(consent.RedirectUri))).Append("</dd>")
            .Append("<dt>Access to</dt><dd>").Append(E(consent.Grant.Resource.DisplayName))
            .Append(" <code>").Append(E(consent.Grant.Resource.Audience)).Append("</code></dd>")
            .Append("<dt>Permissions</dt><dd><ul>");

        foreach (var scope in consent.Grant.Resource.Scopes.Where(_ => consent.Grant.Scopes.Contains(_.Name, StringComparer.Ordinal)))
        {
            html.Append("<li><code>").Append(E(scope.Name)).Append("</code> ").Append(E(scope.Description)).Append("</li>");
        }

        if (consent.Grant.Scopes.Contains(Scopes.OfflineAccess, StringComparer.Ordinal))
        {
            html.Append("<li>Stay signed in until you sign out or revoke access</li>");
        }

        html.Append("</ul></dd></dl><form method=\"post\">");

        foreach (var (name, value) in consent.Parameters)
        {
            Hidden(html, name, value);
        }

        Hidden(html, ConsentForm.AntiforgeryField, antiforgeryToken);
        AppendTenants(html, consent);

        html.Append("<button class=\"identity-button identity-button-primary\" type=\"submit\" name=\"").Append(ConsentForm.Decision).Append("\" value=\"").Append(ConsentForm.Allow).Append("\">Allow</button>")
            .Append("<button class=\"identity-button\" type=\"submit\" name=\"").Append(ConsentForm.Decision).Append("\" value=\"").Append(ConsentForm.Deny).Append("\" formnovalidate>Deny</button>")
            .Append("</form>");

        return html.ToString();
    }

    /// <summary>
    /// Describes where the authorization code will be sent, so the user can tell a local program from a website.
    /// </summary>
    /// <param name="redirectUri">The redirect URI.</param>
    /// <returns>The description.</returns>
    public static string DescribeRedirect(Uri redirectUri) =>
        redirectUri.IsLoopback
            ? $"a program on this computer ({redirectUri.Authority})"
            : redirectUri.Authority;

    static void AppendClientIdentity(StringBuilder html, Consent consent, string clientName)
    {
        if (consent.ClientIdentityHost is null) return;
        html.Append("<p><strong>Client identity: ").Append(E(consent.ClientIdentityHost)).Append("</strong> (from <code>").Append(E(consent.ClientId)).Append("</code>)</p>")
            .Append("<p>Name provided by the client (not verified): ").Append(E(clientName)).Append("</p>");
        if (consent.RedirectUri.IsLoopback)
        {
            html.Append("<p class=\"identity-warning\">Any local program can use this loopback client identity. The hostname and name do not identify the program on this computer.</p>");
        }
    }

    static void AppendTenants(StringBuilder html, Consent consent)
    {
        var only = consent.Tenants.ToArray();
        if (only.Length == 1 && consent.Error is null)
        {
            // Nothing to choose: the one tenant is submitted without asking.
            Hidden(html, ConsentForm.Tenant, only[0].Id);
            return;
        }

        html.Append("<fieldset><legend>Tenant</legend>");
        if (consent.Error is not null)
        {
            html.Append("<p class=\"identity-error\">").Append(E(consent.Error)).Append("</p>");
        }

        var tenants = consent.Tenants.ToArray();
        var hints = consent.Parameters.Where(_ => string.Equals(_.Key, "tenant", StringComparison.Ordinal)).Select(_ => _.Value).ToArray();
        var hintedTenant = hints.Length == 1 && tenants.Any(_ => string.Equals(_.Id, hints[0], StringComparison.Ordinal)) ? hints[0] : null;
        var selectedTenant = hintedTenant ?? (tenants.Length == 1 ? tenants[0].Id : null);
        foreach (var tenant in tenants)
        {
            html.Append("<label><input type=\"radio\" name=\"").Append(ConsentForm.Tenant)
                .Append("\" value=\"").Append(E(tenant.Id)).Append('"')
                .Append(string.Equals(tenant.Id, selectedTenant, StringComparison.Ordinal) ? " checked" : string.Empty)
                .Append(" required> ").Append(E(tenant.Name)).Append("</label><br>");
        }

        html.Append("</fieldset>");
    }

    static void Hidden(StringBuilder html, string name, string value) =>
        html.Append("<input type=\"hidden\" name=\"").Append(E(name)).Append("\" value=\"").Append(E(value)).Append("\">");

    static string E(string value) => HtmlEncoder.Default.Encode(value);

    static string LoginName(LinkedUpstreamKey? link, Account account) =>
        link is not null && !string.IsNullOrWhiteSpace(link.Login.Value) ? link.Login.Value : account.Name.Value;
}
