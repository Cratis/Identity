// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Configuration;

namespace Cratis.Identity.for_DevelopmentForwardedIdentity;

public class when_no_local_person_is_configured : given.a_development_handler
{
    Task Because() => Authenticate(new DevelopmentPersonOptions());

    [Fact] void should_not_sign_anyone_in() => _result.Succeeded.ShouldBeFalse();
}
