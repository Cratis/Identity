// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Accounts;
using Cratis.Identity.Upstream;
using Microsoft.AspNetCore.Http;

namespace Cratis.Identity.for_ProxyLoginHandler;

public class when_the_forwarded_identity_is_from_a_provider_that_is_not_known : given.a_proxy_login
{
    void Establish() => ForwardedIdentityIs(Verified("Facebook", "42"));

    Task Because() => Challenge();

    [Fact] void should_refuse_the_sign_in() => _context.Response.StatusCode.ShouldEqual(StatusCodes.Status403Forbidden);
    [Fact] void should_not_sign_anyone_in_to_the_account_store() => _accounts.DidNotReceive().SignIn(Arg.Any<VerifiedAuthentication>(), Arg.Any<ObservedProfile>(), Arg.Any<CancellationToken>());
    [Fact] void should_not_create_a_session() => SignedInToTheSession().ShouldBeFalse();
}
