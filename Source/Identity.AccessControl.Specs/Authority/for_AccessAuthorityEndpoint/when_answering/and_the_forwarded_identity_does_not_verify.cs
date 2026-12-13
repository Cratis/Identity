// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;
using Cratis.Identity.AccessControl.given;
using Microsoft.AspNetCore.Authentication;

namespace Cratis.Identity.AccessControl.Authority.for_AccessAuthorityEndpoint.when_answering;

public class and_the_forwarded_identity_does_not_verify : given.an_authority_endpoint
{
    JsonElement? _body;

    async Task Because()
    {
        _authentication.AuthenticateAsync(_context, AccessAuthorityEndpoint.Scheme).Returns(AuthenticateResult.Fail("unsigned"));
        (_, _body) = await Run(await AccessAuthorityEndpoint.Handle(_context, Examples.Product.Value.ToString("D")));
    }

    [Fact] void should_give_no_roles() => _body!.Value.GetProperty("roles").GetArrayLength().ShouldEqual(0);

    [Fact] void should_say_the_caller_is_not_authenticated() => _body!.Value.GetProperty("isAuthenticated").GetBoolean().ShouldBeFalse();
}
