// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.Ante;
using Cratis.Identity.AccessControl.Authoring.Invitations;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Extension methods for adding Ante invitations to access control authoring.
/// </summary>
public static class AccessControlAnteServiceCollectionExtensions
{
    /// <summary>
    /// Lists a person who accepts an invitation as a member with the invitation's roles, and makes, revokes, sends again and lists
    /// invitations through Ante. Call it with <c language="csharp">AddAccessControlAuthoring</c>, in either order.
    /// </summary>
    /// <param name="services">The <see cref="IServiceCollection"/> to add to.</param>
    /// <param name="configure">Configures the lobbies.</param>
    /// <returns>The service collection for continuation.</returns>
    public static IServiceCollection AddAccessControlAnte(this IServiceCollection services, Action<AccessControlAnteOptions> configure)
    {
        services.AddOptions<AccessControlAnteOptions>().Configure(configure);
        services.TryAddSingleton(TimeProvider.System);
        services.RemoveAll<IMemberInvitations>();
        services.AddSingleton<IMemberInvitations, AnteMemberInvitations>();
        services.TryAddSingleton<AcceptedInvitationsReactor>();
        services.AddHostedService<AccessControlAnteWorker>();
        return services;
    }
}
