// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Claims;
using Cratis.Identity.AccessControl.given;
using Microsoft.AspNetCore.Http;

namespace Cratis.Identity.AccessControl.Authority.for_AccessCallers.when_reading_the_caller;

public class and_a_client_calls_for_itself : Specification
{
    AccessCaller? _caller;

    void Because() => _caller = AccessCallers.From(
        new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", Examples.Ci.Value)], "bearer")),
        new HeaderDictionary { [AccessCallers.ClientIdHeader] = Examples.Ci.Value, [AccessCallers.LegacyTenantHeader] = "ACME" });

    [Fact] void should_be_a_machine_client() => _caller!.IsMachine.ShouldBeTrue();

    [Fact] void should_be_the_named_client() => _caller!.Client.ShouldEqual(Examples.Ci);

    [Fact] void should_read_the_tenant_from_the_legacy_header_in_lower_case() => _caller!.Tenant.ShouldEqual(Examples.Acme);
}
