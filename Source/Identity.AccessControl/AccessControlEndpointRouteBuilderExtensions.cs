// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.Authority;
using Cratis.Identity.AccessControl.Shell;
using Microsoft.AspNetCore.Routing;

namespace Microsoft.AspNetCore.Builder;

/// <summary>
/// Extension methods for mapping the role authority endpoint and the standalone shell.
/// </summary>
public static class AccessControlEndpointRouteBuilderExtensions
{
    /// <summary>
    /// Maps the role authority endpoint, <c language="text">GET /.cratis/access/{product}/me</c>.
    /// </summary>
    /// <param name="endpoints">The <see cref="IEndpointRouteBuilder"/>.</param>
    /// <returns>The builder of the endpoint, for continuation.</returns>
    public static RouteHandlerBuilder MapCratisIdentityAccessControl(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet(TenantsEndpoint.Route, TenantsEndpoint.Handle)
            .AllowAnonymous()
            .ExcludeFromDescription();

        return endpoints.MapGet(AccessAuthorityEndpoint.Route, AccessAuthorityEndpoint.Handle)
            .AllowAnonymous()
            .ExcludeFromDescription();
    }

    /// <summary>
    /// Maps the Cratis-branded access control shell at <c language="text">/access/</c>, for signed-in callers. The shell is the
    /// build of <c language="text">@cratis/identity.access-control.shell</c> in the host's <c language="text">wwwroot/access</c>.
    /// </summary>
    /// <param name="endpoints">The <see cref="IEndpointRouteBuilder"/>.</param>
    /// <returns>The builder, for continuation.</returns>
    public static IEndpointRouteBuilder MapCratisIdentityAccessControlShell(this IEndpointRouteBuilder endpoints) => AccessControlShell.Map(endpoints);
}
