// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.Configuration;

/// <summary>
/// Represents the configuration of the login Identity takes from a trusted AuthProxy.
/// </summary>
/// <remarks>
/// With proxy login enabled Identity runs no upstream of its own. The person is signed in by the product's AuthProxy,
/// which forwards a signed identity (Arc signed forwarded identity). Identity trusts that identity only after Arc has verified
/// its signature, its binding to the request and that it has not been replayed, so the host must also enable
/// <c language="text">Cratis:Arc:TrustForwardedIdentityHeaders</c> and <c language="text">Cratis:Arc:ForwardedIdentity:Enabled</c>.
/// </remarks>
public class ProxyLoginOptions
{
    /// <summary>
    /// Gets the issuer an account link is recorded under for each provider AuthProxy can forward, keyed by the provider name.
    /// </summary>
    /// <remarks>
    /// The issuer is chosen here, never taken from the forwarded identity, so a provider name cannot invent an issuer.
    /// A provider that is not listed is refused.
    /// </remarks>
    public static readonly IReadOnlyDictionary<string, string> DefaultProviders = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["GitHub"] = "https://github.com",
        ["Google"] = "https://accounts.google.com",
        ["Microsoft"] = "https://login.microsoftonline.com/common/v2.0",
    };

    /// <summary>
    /// Gets or sets a value indicating whether the forwarded identity is accepted without a signature, because the host is reachable only from AuthProxy.
    /// </summary>
    /// <remarks>
    /// Off by default: the identity is then verified, which needs <c language="text">Cratis:Arc:ForwardedIdentity:Enabled</c>. Turn it on only when the network lets nothing
    /// but AuthProxy reach the host, as a deployment whose AuthProxy cannot sign the hop to Identity has to; anything that can reach the host could sign in as anybody.
    /// </remarks>
    public bool AcceptUnsignedForwardedIdentity { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether every request is taken to arrive at the origin of <c language="text">Identity:Issuer</c>, whatever address a proxy used to reach Identity.
    /// </summary>
    /// <remarks>
    /// Turn it on when Identity is served on a public origin through AuthProxy, which reaches it by its in-cluster address: the endpoints in the metadata
    /// and the addresses Identity redirects to are then the public ones. Off by default, so a host reached directly at its issuer is unchanged.
    /// </remarks>
    public bool PinRequestOriginToIssuer { get; set; }

    /// <summary>
    /// Gets or sets the issuer per provider name, added to <see cref="DefaultProviders"/>. A configured name replaces the default for that name.
    /// </summary>
    public IDictionary<string, string> Providers { get; set; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Gets the issuer for a provider name.
    /// </summary>
    /// <param name="provider">The provider name AuthProxy forwarded.</param>
    /// <param name="issuer">The issuer, when the provider is known.</param>
    /// <returns>True when the provider is known.</returns>
    public bool TryGetIssuer(string provider, out string issuer)
    {
        if (Providers.TryGetValue(provider, out var configured) || DefaultProviders.TryGetValue(provider, out configured))
        {
            issuer = configured;
            return true;
        }

        issuer = string.Empty;
        return false;
    }
}
