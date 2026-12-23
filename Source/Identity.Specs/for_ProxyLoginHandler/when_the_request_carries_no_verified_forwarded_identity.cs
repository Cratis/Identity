// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Accounts;
using Cratis.Identity.Upstream;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;

namespace Cratis.Identity.for_ProxyLoginHandler;

public class when_the_request_carries_no_verified_forwarded_identity : given.a_proxy_login
{
    void Establish() => ForwardedIdentityIs(AuthenticateResult.Fail("signature_mismatch"));

    Task Because() => Challenge();

    [Fact] void should_refuse_the_request() => _context.Response.StatusCode.ShouldEqual(StatusCodes.Status401Unauthorized);
    [Fact] void should_not_sign_anyone_in_to_the_account_store() => _accounts.DidNotReceive().SignIn(Arg.Any<VerifiedAuthentication>(), Arg.Any<ObservedProfile>(), Arg.Any<CancellationToken>());
    [Fact] void should_not_create_a_session() => SignedInToTheSession().ShouldBeFalse();
    [Fact] void should_not_redirect() => _context.Response.Headers.Location.ToString().ShouldBeEmpty();
}
