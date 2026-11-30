// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Claims;
using Cratis.Identity.Authorization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;

namespace Cratis.Identity.Accounts.given;

internal sealed class BrowserSessionRequest : IHttpContextAccessor
{
    public HttpContext? HttpContext { get; set; }

    internal static HttpContext Create(ClaimsPrincipal principal, string ticketScheme = IdentitySchemes.Session)
    {
        var context = new DefaultHttpContext { User = principal };
        var authentication = Substitute.For<IAuthenticationService>();
        authentication.AuthenticateAsync(context, IdentitySchemes.Session).Returns(_ =>
            context.User.Identity?.IsAuthenticated == true
                ? AuthenticateResult.Success(new AuthenticationTicket(context.User, ticketScheme))
                : AuthenticateResult.NoResult());
        var services = Substitute.For<IServiceProvider>();
        services.GetService(typeof(IAuthenticationService)).Returns(authentication);
        context.RequestServices = services;
        return context;
    }
}
