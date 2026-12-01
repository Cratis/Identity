// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Revocation;

namespace Cratis.Identity.RevocationSpecs;

public class when_a_prepared_restore_outlives_its_owner : given.a_recovery_pass
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task should_admit_only_after_the_matching_owner_completes_replay(bool restrictionsReestablished)
    {
        const string id = "prepared-restore";
        Prepare(new PendingRestore(id, RestoreKind.Both));
        var followerGate = new RecoveryGate();
        var follower = Replica(followerGate, new RecoverySession(), new FenceLogOptions { InstanceId = _options.InstanceId });
        var unrelatedGate = new RecoveryGate();
        var unrelated = Replica(unrelatedGate, new RecoverySession(), OwnerOptions("other-restore", restrictionsReestablished));
        await RevocationOutboxWorker.RecoverAndDeliver(follower, _dispatch, CancellationToken.None);
        await unrelated.Run(CancellationToken.None);
        followerGate.Allows(RestrictionClass.Tokens).ShouldBeFalse();
        unrelatedGate.Allows(RestrictionClass.Tokens).ShouldBeFalse();
        _applied.ShouldBeEmpty();

        _options.RestoreId = id;
        _options.RestoreKind = RestoreKind.Both;
        _facts.Bind(_options.InstanceId, Arg.Any<CancellationToken>()).Returns(Task.FromException(new RevocationPending()));
        _session.Bound = false;
        await Run();
        _failure.ShouldBeOfExactType<RevocationPending>();
        _custody.PendingRestore?.Id.ShouldEqual(id);
        await follower.Run(CancellationToken.None);
        followerGate.Allows(RestrictionClass.Tokens).ShouldBeFalse();

        _facts.Bind(_options.InstanceId, Arg.Any<CancellationToken>()).Returns(Task.CompletedTask);
        var successorGate = new RecoveryGate();
        var successor = Replica(successorGate, new RecoverySession(), OwnerOptions(id, restrictionsReestablished));
        await successor.Run(CancellationToken.None);
        _custody.PendingRestore.ShouldBeNull();
        successorGate.Epoch.ShouldEqual(1L);
        successorGate.Allows(RestrictionClass.Tokens).ShouldBeTrue();
        successorGate.Allows(RestrictionClass.Accounts).ShouldEqual(restrictionsReestablished);
    }

    private FenceLogOptions OwnerOptions(string id, bool restrictionsReestablished) => new()
    {
        InstanceId = _options.InstanceId,
        RestoreId = id,
        RestoreKind = RestoreKind.Both,
        RestrictionsReestablished = restrictionsReestablished
    };
}
