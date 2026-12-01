// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Revocation;
using Cratis.Identity.RevocationSpecs;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Cratis.Identity.for_RedeemRefreshTokenOnce.when_handling_a_refresh;

public class and_the_legacy_family_has_reached_its_deadline : given.a_refresh_token_request
{
    [Theory]
    [InlineData(7, 1)]
    [InlineData(4, 0)]
    public async Task should_refuse_at_the_earlier_of_idle_or_absolute_expiry(int ageDays, int daysUntilAbsoluteExpiry)
    {
        var start = OutboxEntry.Create(FactKind.FamilyStarted, AuthorizationId, FenceDoubles.Subject, _time.Now.AddDays(-ageDays), _time.Now.AddDays(daysUntilAbsoluteExpiry));
        _fences.Read(AuthorizationId, Arg.Any<CancellationToken>()).Returns(new GrantState(AuthorizationId, 1, TokenId, null, [start]));
        _tokens.HasStatusAsync(_token, Statuses.Valid, Arg.Any<CancellationToken>()).Returns(true);

        await Refresh(_handler, _context);

        _context.Error.ShouldEqual(Errors.InvalidGrant);
        _issuance.Admission.ShouldBeNull();
        await _tokens.DidNotReceive().TryRedeemAsync(_token, Arg.Any<CancellationToken>());
    }
}
