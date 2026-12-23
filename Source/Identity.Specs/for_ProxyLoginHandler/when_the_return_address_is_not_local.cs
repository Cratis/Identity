// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Accounts;
using Cratis.Identity.Contracts.Accounts;
using Cratis.Identity.Upstream;

namespace Cratis.Identity.for_ProxyLoginHandler;

[PerFactSpecificationLifecycle]
public class when_the_return_address_is_not_local : given.a_proxy_login
{
    void Establish()
    {
        var account = Identity.given.GitHubAccounts.Create(AccountSubject.New(), "Synthetic Person", null, "42", "synthetic-login");
        _accounts.SignIn(Arg.Any<VerifiedAuthentication>(), Arg.Any<ObservedProfile>(), Arg.Any<CancellationToken>()).Returns(account);
        ForwardedIdentityIs(Verified("GitHub", "42"));
    }

    [Theory]
    [InlineData("https://evil.example/")]
    [InlineData("//evil.example/")]
    [InlineData("/\\evil.example/")]
    [InlineData("")]
    async Task should_not_follow_it(string returnUrl)
    {
        await Challenge(returnUrl);
        _context.Response.Headers.Location.ToString().ShouldEqual("/");
    }
}
