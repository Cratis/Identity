// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Claims;
using Cratis.Arc.Identity;
using Cratis.Identity.Configuration;
using Cratis.Identity.Upstream;

namespace Cratis.Identity.for_DevelopmentForwardedIdentity;

public class when_a_local_person_is_configured : given.a_development_handler
{
    Task Because() => Authenticate(new DevelopmentPersonOptions { Provider = "Google", Subject = "109876543210", Name = "Local Person" });

    [Fact] void should_authenticate_the_request() => _result.Succeeded.ShouldBeTrue();
    [Fact] void should_carry_the_provider() => _result.Principal.FindFirst(MicrosoftIdentityPlatformClaims.IdentityProvider).Value.ShouldEqual("Google");
    [Fact] void should_carry_the_subject() => _result.Principal.FindFirst(ClaimTypes.NameIdentifier).Value.ShouldEqual("109876543210");
    [Fact] void should_carry_the_time_of_authentication() => _result.Principal.FindFirst(ProxyIdentity.AuthenticationTimeClaim).Value.ShouldEqual("1700000000");
}
