// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Cratis.Identity.for_RedeemRefreshTokenOnce.when_handling_a_refresh;

public class and_the_presenter_does_not_match : given.a_refresh_token_request
{
    void Establish()
    {
        _context.Request.ClientId = "different-client";
        _tokens.HasStatusAsync(_token, Statuses.Redeemed, Arg.Any<CancellationToken>()).Returns(true);
    }

    async Task Because() => await Refresh(_handler, _context);

    [Fact] void should_reject_the_request() => _context.Error.ShouldEqual(Errors.InvalidGrant);
    [Fact] void should_not_mark_the_family() => _fences.DidNotReceive().MarkReusePending(AuthorizationId, Arg.Any<CancellationToken>());
    [Fact] void should_not_revoke_the_family() => _authorizations.DidNotReceive().TryRevokeAsync(_authorization, Arg.Any<CancellationToken>());
}
