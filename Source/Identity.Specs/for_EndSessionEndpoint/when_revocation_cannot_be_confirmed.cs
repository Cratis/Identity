// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Accounts;
using Cratis.Identity.Authorization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;

namespace Cratis.Identity.for_EndSessionEndpoint;

public class when_revocation_cannot_be_confirmed : given.an_end_session_endpoint
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    async Task should_refuse_to_redirect_or_clear_the_cookie(bool readFailed)
    {
        var context = Context(Sign(), RedirectUri, post: true);
        sessions.Unavailable = !readFailed;
        if (readFailed)
        {
            authentication.AuthenticateAsync(context, IdentitySchemes.Session).Returns(AuthenticateResult.NoResult());
            context.Features.Set(new RejectedBrowserCookie(null, Unavailable: true));
        }

        var result = await endpoint.Handle(context);
        Status(result).ShouldEqual(StatusCodes.Status503ServiceUnavailable);
        context.Response.Headers.CacheControl.ToString().ShouldEqual("no-store");
        SignOutCount().ShouldEqual(0);
    }
}
