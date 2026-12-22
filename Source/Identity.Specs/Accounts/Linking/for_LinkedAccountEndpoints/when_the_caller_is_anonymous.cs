// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Authorization;
using Cratis.Identity.Upstream;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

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

        ExpectAuthenticationRequired();
        _commands.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task should_refuse_to_issue_an_antiforgery_token()
    {
        var result = await LinkedAccountEndpoints.GetAntiforgery(_context, _antiforgery);
        await result.ExecuteAsync(_context);

        ExpectAuthenticationRequired();
        _antiforgery.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task should_refuse_to_challenge_the_upstream()
    {
        var result = await LinkedAccountEndpoints.Reauthenticate(_context, "/settings", Options.Create(new UpstreamLoginOptions()));
        await result.ExecuteAsync(_context);

        ExpectAuthenticationRequired();
        await _authentication.DidNotReceive().ChallengeAsync(_context, Arg.Any<string?>(), Arg.Any<AuthenticationProperties?>());
    }

    void ExpectAuthenticationRequired()
    {
        _context.Response.StatusCode.ShouldEqual(StatusCodes.Status401Unauthorized);
        ResponseBody.ShouldEqual(/*lang=json*/ """{"error":"authentication_required"}""");
    }
}
