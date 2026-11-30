// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Revocation;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Cratis.Identity.for_RedeemRefreshTokenOnce.when_handling_a_refresh;

public class and_the_reuse_marker_cannot_be_persisted : given.a_refresh_token_request
{
    Exception? _error;

    void Establish()
    {
        _tokens.HasStatusAsync(_token, Statuses.Redeemed, Arg.Any<CancellationToken>()).Returns(true);
        _fences.MarkReusePending(AuthorizationId, Arg.Any<CancellationToken>()).Returns(Task.FromException(new RevocationPending()));
    }

    async Task Because() => _error = await Catch.Exception(async () => await Refresh(_handler, _context));

    [Fact] void should_fail_the_request() => _error.ShouldBeOfExactType<RevocationPending>();
    [Fact] void should_not_confirm_a_revocation() => _fences.DidNotReceive().Commit(AuthorizationId, Arg.Any<string>(), Arg.Any<RevocationReason>(), Arg.Any<CancellationToken>());
    [Fact] void should_not_admit_a_successor() => _issuance.Admission.ShouldBeNull();
}
