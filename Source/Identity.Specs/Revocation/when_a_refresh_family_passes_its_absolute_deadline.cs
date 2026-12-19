// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Revocation;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Cratis.Identity.RevocationSpecs;

public class when_a_refresh_family_passes_its_absolute_deadline : for_RedeemRefreshTokenOnce.given.a_refresh_token_request
{
    void Establish()
    {
        var paired = _time.Now.AddHours(-2);
        var expires = paired.AddHours(1);
        var start = OutboxEntry.Create(FactKind.FamilyStarted, AuthorizationId, FenceDoubles.Subject, paired, expires);
        _fences.Read(AuthorizationId, Arg.Any<CancellationToken>()).Returns(new GrantState(AuthorizationId, 1, TokenId, null, [start]) { IdleExpiresAt = expires });
        _tokens.HasStatusAsync(_token, Statuses.Valid, Arg.Any<CancellationToken>()).Returns(true);
    }

    async Task Because() => await Refresh(_handler, _context);

    [Fact] void should_refuse_the_refresh_even_if_the_token_entry_is_still_valid() => _context.Error.ShouldEqual(Errors.InvalidGrant);
    [Fact] async Task should_not_consume_the_token() => await _tokens.DidNotReceive().TryRedeemAsync(_token, Arg.Any<CancellationToken>());
}
