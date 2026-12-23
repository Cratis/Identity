// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Claims;
using Cratis.Identity.Authorization;
using Cratis.Identity.Contracts;
using Cratis.Identity.Tenants;
using Cratis.Identity.Upstream;
using OpenIddict.Abstractions;

namespace Cratis.Identity.for_AccessTokenIdentity;

public class when_authenticating_through_another_provider : given.an_account_and_a_grant
{
    const string Google = "https://accounts.google.com";
    ClaimsIdentity _identity;

    void Because()
    {
        var link = _account.LinkedUpstreamKeys.Single() with { ConnectionId = ProxyIdentity.ConnectionFor(new(Google)), IdpIssuer = new(Google), IdpSub = new("109876543210"), Login = new("Synthetic Person") };
        _account = _account with { LinkedUpstreamKeys = [link] };
        _identity = AccessTokenIdentity.Create(_account, ClientId, _grant, new SelectableTenant("cratis", "Cratis"), AuthTime, link.LinkId.Value);
    }

    [Fact] void should_carry_the_issuer_of_the_provider() => _identity.GetClaim(IdentityClaims.Idp).ShouldEqual(Google);
    [Fact] void should_carry_the_subject_at_the_provider() => _identity.GetClaim(IdentityClaims.IdpSub).ShouldEqual("109876543210");
    [Fact] void should_not_pretend_the_person_has_a_github_id() => _identity.GetClaim(IdentityClaims.GitHubId).ShouldBeNull();
    [Fact] void should_not_pretend_the_person_has_a_github_login() => _identity.GetClaim(IdentityClaims.GitHubLogin).ShouldBeNull();
}
