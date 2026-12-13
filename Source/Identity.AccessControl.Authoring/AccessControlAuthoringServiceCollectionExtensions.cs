// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.Authoring;
using Cratis.Identity.AccessControl.Authoring.Declarations;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Extension methods for adding access control authoring to a service collection.
/// </summary>
public static class AccessControlAuthoringServiceCollectionExtensions
{
    /// <summary>
    /// Adds the services the access control commands, queries and outbox use, and the default authorization policies.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The defaults of <see cref="AccessControlPolicies"/> are registered only when the host has not registered a policy of
    /// the same name; a policy the host registers afterwards replaces them.
    /// </para>
    /// <para>
    /// Register an <see cref="IKnownTenants"/> that knows the tenants of the products before or after this call and it is
    /// used; without one, <see cref="ConfiguredKnownTenants"/> uses <see cref="AccessControlAuthoringOptions.Tenants"/>.
    /// </para>
    /// <para>
    /// The commands decide against the read model of the namespace the host resolves for the request, and the products'
    /// declarations are recorded in the default namespace: host authoring in the default namespace of the operator's store.
    /// </para>
    /// </remarks>
    /// <param name="services">The <see cref="IServiceCollection"/> to add to.</param>
    /// <param name="configure">Configures authoring; optional.</param>
    /// <returns>The service collection for continuation.</returns>
    public static IServiceCollection AddAccessControlAuthoring(this IServiceCollection services, Action<AccessControlAuthoringOptions>? configure = null)
    {
        var options = services.AddOptions<AccessControlAuthoringOptions>();
        if (configure is not null)
        {
            options.Configure(configure);
        }

        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<IKnownTenants, ConfiguredKnownTenants>();
        services.TryAddTransient<IAccessControlCaller, AccessControlCaller>();
        services.TryAddSingleton<DeclarationInbox>();
        services.AddHostedService<AccessControlAuthoringWorker>();
        services.AddAuthorization(authorization =>
        {
            if (authorization.GetPolicy(AccessControlPolicies.Manage) is null)
            {
                authorization.AddPolicy(AccessControlPolicies.Manage, policy => policy.RequireRole(AccessControlRoles.AccessAdministrator));
            }

            if (authorization.GetPolicy(AccessControlPolicies.Read) is null)
            {
                authorization.AddPolicy(AccessControlPolicies.Read, policy => policy.RequireRole(AccessControlRoles.AccessAdministrator, AccessControlRoles.AccessReader));
            }

            if (authorization.GetPolicy(AccessControlPolicies.Operate) is null)
            {
                authorization.AddPolicy(AccessControlPolicies.Operate, policy => policy.RequireAssertion(_ => false));
            }
        });
        return services;
    }
}
