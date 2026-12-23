// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Upstream;

namespace Cratis.Identity.for_ProxyIdentity;

public class when_reading_identities_of_different_providers : given.a_forwarded_identity
{
    VerifiedAuthentication _google;
    VerifiedAuthentication _googleAgain;
    VerifiedAuthentication _microsoft;

    void Because()
    {
        (_google, _) = Read(Forwarded("Google", "1001", _now));
        (_googleAgain, _) = Read(Forwarded("google", "1001", _now));
        (_microsoft, _) = Read(Forwarded("Microsoft", "1001", _now));
    }

    [Fact] void should_use_the_google_issuer() => _google.IdpIssuer.Value.ShouldEqual("https://accounts.google.com");
    [Fact] void should_use_the_microsoft_issuer() => _microsoft.IdpIssuer.Value.ShouldEqual("https://login.microsoftonline.com/common/v2.0");
    [Fact] void should_match_the_provider_name_without_regard_to_case() => _googleAgain.IdpIssuer.ShouldEqual(_google.IdpIssuer);
    [Fact] void should_use_one_connection_for_every_sign_in_with_the_same_issuer() => _googleAgain.ConnectionId.ShouldEqual(_google.ConnectionId);
    [Fact] void should_not_share_a_connection_between_issuers() => _microsoft.ConnectionId.ShouldNotEqual(_google.ConnectionId);
    [Fact] void should_not_treat_the_same_subject_of_two_providers_as_one_person() => _microsoft.IdpIssuer.ShouldNotEqual(_google.IdpIssuer);
}
