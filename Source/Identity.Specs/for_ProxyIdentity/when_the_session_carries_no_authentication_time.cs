// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Upstream;

namespace Cratis.Identity.for_ProxyIdentity;

public class when_the_session_carries_no_authentication_time : given.a_forwarded_identity
{
    VerifiedAuthentication _authentication;

    void Because() => (_authentication, _) = Read(Forwarded("Google", "109876543210"));

    [Fact] void should_take_the_time_of_the_sign_in_as_the_time_of_authentication() => _authentication.AuthTime.ShouldEqual(_now);
    [Fact] void should_still_sign_the_person_in() => _authentication.Subject.Value.ShouldEqual("109876543210");
}
