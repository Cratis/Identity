// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Upstream;

namespace Cratis.Identity.for_ProxyIdentity;

public class when_reading_a_github_identity : given.a_forwarded_identity
{
    VerifiedAuthentication _authentication;

    void Because() => (_authentication, _) = Read(Forwarded("GitHub", "42", _now.AddMinutes(-5)));

    [Fact] void should_use_the_github_issuer() => _authentication.IdpIssuer.Value.ShouldEqual("https://github.com");
    [Fact] void should_use_the_github_subject() => _authentication.Subject.Value.ShouldEqual("42");
    [Fact] void should_keep_the_connection_existing_github_accounts_were_recorded_under() => _authentication.ConnectionId.ShouldEqual(GitHubConnection.FixedConnectionId);
    [Fact] void should_use_the_time_the_person_authenticated() => _authentication.AuthTime.ShouldEqual(_now.AddMinutes(-5));
}
