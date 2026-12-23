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
        if (!proxy.Enabled)
        {
            return ValidateOptionsResult.Success;
        }

        List<string> failures = [];

        // A host that trusts forwarded headers it does not verify would sign in anyone who can reach it.
        if (!arc.Value.TrustForwardedIdentityHeaders || !arc.Value.ForwardedIdentity.Enabled)
        {
            failures.Add("Identity:ProxyLogin:Enabled requires Cratis:Arc:TrustForwardedIdentityHeaders and Cratis:Arc:ForwardedIdentity:Enabled, so the forwarded identity is verified before it signs anyone in.");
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
