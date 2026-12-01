// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Revocation;
using Cratis.Identity.Revocation.Operational;

namespace Cratis.Identity.Integration.for_GrantFences;

[Collection(IdentityCollection.Name)]
public class when_resuming_a_pending_family_denial(IdentityHost host) : IAsyncLifetime
{
    RedeemOutcome _outcome;
    GrantState _state;
    bool _wasDiscoverable;

    public async ValueTask InitializeAsync()
    {
        var cancellation = TestContext.Current.CancellationToken;
        var log = await FenceLogDatabase.Create(host);
        var operational = FenceLogDatabase.Operational(host);
        var store = new MongoFenceStore(operational, TimeProvider.System, log);
        var grant = Guid.NewGuid().ToString("D");
        var subject = Guid.NewGuid().ToString("D");
        var start = DateTimeOffset.UtcNow;
        var initial = await store.RecordFamilyStart(new FamilyStart(grant, "initial", subject, start, start.AddDays(30)), cancellation);
        await store.Delivered(grant, initial.Outbox.Single().Id, cancellation);
        await store.MarkReusePending(grant, cancellation);
        await store.MarkReusePending(grant, cancellation);

        var restarted = new MongoFenceStore(operational, TimeProvider.System, log);
        var marked = await restarted.Read(grant, cancellation);
        _outcome = await restarted.RedeemAndInstall(grant, "initial", "successor", marked.Version, cancellation);
        _wasDiscoverable = (await restarted.Undelivered(10, cancellation)).Any(state => state.GrantId == grant);
        await restarted.Commit(grant, subject, RevocationReason.RefreshTokenReused, cancellation);
        await restarted.Commit(grant, subject, RevocationReason.RefreshTokenReused, cancellation);
        _state = await restarted.Read(grant, cancellation);
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact] void should_deny_refresh_after_restart() => _outcome.ShouldEqual(RedeemOutcome.Fenced);
    [Fact] void should_be_discoverable_by_the_outbox() => _wasDiscoverable.ShouldBeTrue();
    [Fact] void should_replace_pending_intent_with_one_terminal_fact() => _state.Outbox.Count(entry => entry.Kind == FactKind.Reuse).ShouldEqual(1);
    [Fact] void should_replace_the_marker() => _state.ReusePending.ShouldBeFalse();
}
