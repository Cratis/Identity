// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Authorization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Cratis.Identity.for_EndSessionEndpoint;

public class when_the_session_cookie_cannot_be_read : given.an_end_session_endpoint
{
    [Theory]
    [InlineData(SessionCookieName + "=unreadable", false)]
    [InlineData("unrelated=fixture", true)]
    [InlineData(null, true)]
    async Task should_redirect_only_when_the_session_cookie_is_absent(string? cookie, bool redirects)
    {
        var context = Context(Sign(), RedirectUri, post: true);
        context.Request.Headers.Cookie = cookie;
        authentication.AuthenticateAsync(context, IdentitySchemes.Session).Returns(redirects
            ? AuthenticateResult.NoResult()
            : AuthenticateResult.Fail("Unreadable test cookie"));

        var result = await endpoint.Handle(context);
        if (redirects)
        {
            ((RedirectHttpResult)result).Url.ShouldEqual(RedirectUri);
        }
        else
        {
            Status(result).ShouldEqual(StatusCodes.Status503ServiceUnavailable);
        }

        SignOutCount().ShouldEqual(redirects ? 1 : 0);
    }
}
