// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Accounts;
using Cratis.Identity.Authorization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Cratis.Identity.for_EndSessionEndpoint;

public class when_the_local_session_is_already_gone : given.an_end_session_endpoint
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    async Task should_complete_without_revoking_the_session_named_in_the_hint(bool alreadyRevoked)
    {
        var token = TestContext.Current.CancellationToken;
        var context = Context(Sign(), RedirectUri, post: true);
        authentication.AuthenticateAsync(context, IdentitySchemes.Session).Returns(AuthenticateResult.NoResult());
        await sessions.Record(new(SessionId, Subject, Guid.NewGuid(), time.Now), token);
        if (alreadyRevoked)
        {
            var cookie = await authentication.AuthenticateAsync(Context(), IdentitySchemes.Session);
            context.Features.Set(new RejectedBrowserCookie(cookie.Principal, Unavailable: false));
            await sessions.Revoke(SessionId, Subject, token);
        }

        var result = await endpoint.Handle(context);
        ((RedirectHttpResult)result).Url.ShouldEqual(RedirectUri);
        SignOutCount().ShouldEqual(1);
        (await sessions.Find(SessionId, token))!.RevokedAt.HasValue.ShouldEqual(alreadyRevoked);
    }
}
