// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Accounts;
using Cratis.Identity.Contracts.Accounts;
using Cratis.Identity.Upstream;

namespace Cratis.Identity.for_ProxyLoginHandler;

public class when_a_verified_person_is_challenged : given.a_proxy_login
{
    VerifiedAuthentication _signedInWith;

    void Establish()
    {
        var account = Identity.given.GitHubAccounts.Create(AccountSubject.New(), "Synthetic Person", null, "42", "synthetic-login");
        _accounts.SignIn(Arg.Do<VerifiedAuthentication>(authentication => _signedInWith = authentication), Arg.Any<ObservedProfile>(), Arg.Any<CancellationToken>()).Returns(account);
        ForwardedIdentityIs(Verified("GitHub", "42"));
    }

    Task Because() => Challenge("/connect/authorize?client_id=x");

    [Fact] void should_sign_the_account_in_with_the_forwarded_issuer_and_subject() => (_signedInWith.IdpIssuer.Value, _signedInWith.Subject.Value).ShouldEqual(("https://github.com", "42"));
    [Fact] void should_create_the_identity_session() => SignedInToTheSession().ShouldBeTrue();
    [Fact] void should_return_to_the_authorization_request() => _context.Response.Headers.Location.ToString().ShouldEqual("/connect/authorize?client_id=x");
}
