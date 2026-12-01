// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Revocation;
using Cratis.Identity.Revocation.Operational;

namespace Cratis.Identity.Integration.for_GrantFences;

[Collection(IdentityCollection.Name)]
public class when_the_refresh_deadline_is_checked_at_the_store(IdentityHost host)
{
    [Theory]
    [InlineData(6, true)]
    [InlineData(8, false)]
    public async Task should_only_advance_idle_deadline_for_an_admitted_rotation(int familyAgeDays, bool installed)
    {
        var cancellation = TestContext.Current.CancellationToken;
        var log = await FenceLogDatabase.Create(host);
        var operational = FenceLogDatabase.Operational(host);
        var now = DateTimeOffset.UtcNow;
        var store = new MongoFenceStore(operational, new FixedClock(now.AddDays(-2)), log);
        var grant = Guid.NewGuid().ToString("D");
        var subject = Guid.NewGuid().ToString("D");
        var started = now.AddDays(-familyAgeDays);
        var initial = await store.RecordFamilyStart(new FamilyStart(grant, "presented", subject, started, now.AddDays(3)), cancellation);
        var outcome = await store.RedeemAndInstall(grant, "presented", "successor", initial.Version, cancellation);
        var final = await store.Read(grant, cancellation);

        outcome.ShouldEqual(installed ? RedeemOutcome.Installed : RedeemOutcome.Expired);
        final.CurrentRefreshTokenId.ShouldEqual(installed ? "successor" : "presented");
        final.IdleExpiresAt.ShouldEqual(installed ? now.AddDays(3) : initial.IdleExpiresAt);
    }

    sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
