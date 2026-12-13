// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Claims;
using Cratis.Identity.AccessControl.given;
using Microsoft.AspNetCore.Http;

namespace Cratis.Identity.AccessControl.Authority.for_AccessCallers.when_reading_the_caller;

public class and_a_person_calls_through_a_client : Specification
{
    AccessCaller? _caller;

    void Because() => _caller = AccessCallers.From(
        new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", Examples.Ada.Subject)], "bearer")),
        new HeaderDictionary
        {
            [AccessCallers.ClientIdHeader] = Examples.Ci.Value,
            [AccessCallers.IdentityProviderHeader] = Examples.Ada.IdentityProvider,
            [AccessCallers.TenantHeader] = Examples.Acme.Value
        });

    [Fact] void should_be_a_person() => _caller!.IsMachine.ShouldBeFalse();

    [Fact] void should_be_the_member() => _caller!.Member.ShouldEqual(Examples.Ada);
}
