// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Arc;
using Microsoft.Extensions.Options;

namespace Cratis.Identity.Configuration;

/// <summary>
/// Validates that a login taken from AuthProxy can only be trusted when Arc verifies the forwarded identity.
/// </summary>
/// <param name="arc">The <see cref="ArcOptions"/>.</param>
internal sealed class ProxyLoginOptionsValidation(IOptions<ArcOptions> arc) : IValidateOptions<IdentityOptions>
{
    /// <inheritdoc/>
    public ValidateOptionsResult Validate(string? name, IdentityOptions options)
    {
        var proxy = options.ProxyLogin;
        List<string> failures = [];

        // A host that trusts forwarded headers it does not verify would sign in anyone who can reach it, unless the network lets only AuthProxy reach it.
        if (!arc.Value.TrustForwardedIdentityHeaders)
        {
            failures.Add("The login is taken from AuthProxy, which requires Cratis:Arc:TrustForwardedIdentityHeaders.");
        }
        else if (!arc.Value.ForwardedIdentity.Enabled && !proxy.AcceptUnsignedForwardedIdentity)
        {
            failures.Add("The forwarded identity must be verified before it signs anyone in: set Cratis:Arc:ForwardedIdentity:Enabled, or Identity:ProxyLogin:AcceptUnsignedForwardedIdentity when only AuthProxy can reach this host.");
        }

        foreach (var (provider, issuer) in proxy.Providers)
        {
            if (string.IsNullOrWhiteSpace(provider) ||
                !Uri.TryCreate(issuer, UriKind.Absolute, out var uri) ||
                uri.Scheme != Uri.UriSchemeHttps ||
                issuer.Any(char.IsControl))
            {
                failures.Add($"Identity:ProxyLogin:Providers:{provider} must be an absolute HTTPS issuer.");
            }
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}
