// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Authorization;
using Microsoft.AspNetCore.Authentication;

namespace Cratis.Identity.Accounts.Linking.for_LinkedAccountEndpoints;

[PerFactSpecificationLifecycle]
public class when_the_caller_is_anonymous : given.a_linked_account_request
{
    void Establish() => _authentication.AuthenticateAsync(_context, IdentitySchemes.Session).Returns(AuthenticateResult.NoResult());

    [Theory]
    [InlineData("unlink")]
    [InlineData("reject")]
    [InlineData("confirm")]
    public async Task should_refuse_even_with_an_ambient_principal(string action)
    {
        await Send(action);

        _context.Response.StatusCode.ShouldEqual(401);
        ResponseBody.ShouldEqual("{\"error\":\"authentication_required\"}");
        _commands.ReceivedCalls().ShouldBeEmpty();
    }
}
