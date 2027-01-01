// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Claims;
using Cratis.Arc.Identity;
using Cratis.Identity.AccessControl.Authority;
using Cratis.Identity.AccessControl.Configuration;
using Cratis.Identity.AccessControl.Receiving;
using Cratis.Identity.AccessControl.Shell;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Extension methods for adding the receiving side of access control and its role authority to a Cratis Identity host.
/// </summary>
public static class AccessControlServiceCollectionExtensions
{
    /// <summary>
    /// Adds the receiving side of access control: the inbox that records the operator's decisions in each configured
    /// product's event store, and the role authority. Map the endpoint with
    /// <see cref="AspNetCore.Builder.AccessControlEndpointRouteBuilderExtensions.MapCratisIdentityAccessControl"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The products are configured in <c language="text">Identity:AccessControl:Products</c>. The endpoint's callers are verified
    /// with Arc's forwarded identity verification, under the scheme <see cref="AccessAuthorityEndpoint.Scheme"/>: signed forwarded
    /// identity when Arc's <c language="text">ForwardedIdentity</c> is enabled, otherwise the forwarded headers when Arc trusts them,
    /// the same verification Arc applies to <c language="text">/.cratis/me</c>.
    /// </para>
    /// <para>
    /// It also registers the policy of the standalone shell, <see cref="AccessControlShellPolicy.Name"/>: a caller the host's
    /// default authentication signs in, unless the host registered it already.
    /// </para>
    /// </remarks>
    /// <param name="services">The <see cref="IServiceCollection"/> to add to.</param>
    /// <param name="configuration">The configuration holding <c language="text">Identity:AccessControl</c>.</param>
    /// <param name="configure">Configures access control further; optional.</param>
    /// <returns>The service collection for continuation.</returns>
    public static IServiceCollection AddCratisIdentityAccessControl(this IServiceCollection services, IConfiguration configuration, Action<AccessControlOptions>? configure = null)
    {
        var options = services.AddOptions<AccessControlOptions>().Bind(configuration.GetSection(AccessControlOptions.Section));
        if (configure is not null)
        {
            options.Configure(configure);
        }

        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<ProductChronicle>();
        services.TryAddSingleton<InitialAccess>();
        services.TryAddSingleton(provider => new AccessControlInbox(
            provider.GetRequiredService<ProductChronicle>().Client,
            provider.GetRequiredService<ILogger<AccessControlInbox>>()));
        services.TryAddSingleton<IAccessControlRecords>(provider => new AccessControlRecords(
            provider.GetRequiredService<ProductChronicle>().Client,
            provider.GetRequiredService<IOptionsMonitor<AccessControlOptions>>(),
            provider.GetRequiredService<TimeProvider>()));
        services.TryAddSingleton<RoleAuthority>();
        services.TryAddSingleton<TenantsAuthority>();
        services.AddHostedService<AccessControlWorker>();
        services.AddAuthentication()
            .AddScheme<AuthenticationSchemeOptions, MicrosoftIDentityPlatformAuthHandler>(AccessAuthorityEndpoint.Scheme, _ => { });

        services.AddAuthorization(authorization =>
        {
            if (authorization.GetPolicy(AccessControlShellPolicy.Name) is null)
            {
                authorization.AddPolicy(AccessControlShellPolicy.Name, policy => policy.RequireAuthenticatedUser());
            }
        });
        return services;
    }

    /// <summary>
    /// Gets whether a principal is one of the operators in <see cref="AccessControlOptions.Operators"/>.
    /// </summary>
    /// <param name="principal">The principal.</param>
    /// <param name="options">The access control options.</param>
    /// <returns><see langword="true"/> when its subject is configured as an operator; otherwise <see langword="false"/>.</returns>
    public static bool IsOperator(ClaimsPrincipal principal, AccessControlOptions options) =>
        principal.Identities
            .Where(identity => identity.IsAuthenticated)
            .SelectMany(identity => identity.FindAll("sub").Concat(identity.FindAll(ClaimTypes.NameIdentifier)))
            .Any(subject => options.Operators.Contains(subject.Value, StringComparer.Ordinal));
}
