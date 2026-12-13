// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.Authoring.Tenancy;
using Cratis.Identity.AccessControl.BoxOffice;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Extension methods for adding the Box Office tenant source to access control authoring.
/// </summary>
public static class AccessControlBoxOfficeServiceCollectionExtensions
{
    /// <summary>
    /// Makes access control authoring know the tenants Box Office registers, and makes each tenant's creator its first access
    /// administrator. Call it with <c language="csharp">AddAccessControlAuthoring</c>, in either order.
    /// </summary>
    /// <param name="services">The <see cref="IServiceCollection"/> to add to.</param>
    /// <param name="configure">Configures the tenant source; optional.</param>
    /// <returns>The service collection for continuation.</returns>
    public static IServiceCollection AddAccessControlBoxOffice(this IServiceCollection services, Action<AccessControlBoxOfficeOptions>? configure = null)
    {
        var options = services.AddOptions<AccessControlBoxOfficeOptions>();
        if (configure is not null)
        {
            options.Configure(configure);
        }

        services.TryAddSingleton(TimeProvider.System);
        services.RemoveAll<IKnownTenants>();
        services.AddSingleton<IKnownTenants, BoxOfficeKnownTenants>();
        services.TryAddSingleton<CreatorBootstrapReactor>();
        services.AddHostedService<AccessControlBoxOfficeWorker>();
        return services;
    }
}
