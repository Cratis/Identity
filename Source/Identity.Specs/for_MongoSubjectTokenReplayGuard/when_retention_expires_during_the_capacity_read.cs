// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Authorization.TokenExchange;
using MongoDB.Driver;

namespace Cratis.Identity.for_MongoSubjectTokenReplayGuard;

public class when_retention_expires_during_the_capacity_read : given.a_replay_guard
{
    void Establish() => _collection.EstimatedDocumentCountAsync(Arg.Any<EstimatedDocumentCountOptions>(), Arg.Any<CancellationToken>()).Returns(_ =>
    {
        _time.Now = _until;
        return 0L;
    });

    async Task Because() => _result = await Record();

    [Fact] void should_distinguish_stale_retention() => _result.ShouldEqual(ReplayRecordResult.Stale);
    [Fact] void should_not_persist_an_expired_record() => _update.ShouldBeNull();
}
