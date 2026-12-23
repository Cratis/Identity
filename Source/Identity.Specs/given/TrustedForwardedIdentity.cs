// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Arc;
using Microsoft.Extensions.DependencyInjection;

namespace Cratis.Identity.given;

/// <summary>
/// Gives a host built from the library alone the trust in the forwarded identity that Identity's login requires, which the
/// application hosts get from Arc.
/// </summary>
internal static class TrustedForwardedIdentity
{
    /// <summary>Trusts the verified forwarded identity.</summary>
    /// <param name="services">The services.</param>
    /// <returns>The services, for chaining.</returns>
    public static IServiceCollection TrustForwardedIdentity(this IServiceCollection services) =>
        services.Configure<ArcOptions>(options =>
        {
            options.TrustForwardedIdentityHeaders = true;
            options.ForwardedIdentity.Enabled = true;
        });
}
