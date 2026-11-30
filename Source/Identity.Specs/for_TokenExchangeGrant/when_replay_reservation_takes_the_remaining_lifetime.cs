// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Authorization.TokenExchange;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Cratis.Identity.for_TokenExchangeGrant;

public class when_replay_reservation_takes_the_remaining_lifetime : given.a_token_exchange_request
{
    void Establish()
    {
        _subject = _subject with { Expiry = _time.Now.AddSeconds(10) };
        _validator.Validate(default!, default!, default).ReturnsForAnyArgs(Task.FromResult(SubjectTokenResult.Accepted(_subject)));
        _replayGuard = Substitute.For<ISubjectTokenReplayGuard>();
        _replayGuard.Record(Arg.Any<string>(), Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>()).Returns(_ =>
        {
            _time.Now = _subject.Expiry;
            return ReplayRecordResult.Recorded;
        });
    }

    async Task Because() => await Handle();

    [Fact] void should_refuse_without_issuing_a_token() => Error.ShouldEqual(Errors.InvalidGrant);
}
