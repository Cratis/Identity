// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Authorization;
using Cratis.Identity.Revocation;
using OpenIddict.Abstractions;

namespace Cratis.Identity.RevocationSpecs;

public class when_the_first_reuse_reservation_fails : Specification
{
    SharedFenceStore _store;
    GrantRevocation _grants;
    DispatchRevocationOutbox _outbox;
    IRevocationFactWriter _writer;
    Exception? _error;
    RedeemOutcome _attempt;
    GrantState _final;

    async Task Establish()
    {
        _store = new SharedFenceStore { BeforeRevoke = () => Task.FromException(new RevocationPending()) };
        await _store.RecordFamilyStart("grant", "entry", FenceDoubles.Subject, DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch.AddDays(30), CancellationToken.None);
        var confirm = FenceDoubles.Confirmation(_store);
        _writer = Substitute.For<IRevocationFactWriter>();
        _grants = new(Substitute.For<IOpenIddictTokenManager>(), Substitute.For<IOpenIddictAuthorizationManager>(), _store, confirm);
        _outbox = new(_store, confirm, _writer);
    }

    async Task Because()
    {
        _error = await Catch.Exception(() => _grants.RevokeAfterReuse("grant", CancellationToken.None));
        var marked = await _store.Read("grant", CancellationToken.None);
        _attempt = await _store.RedeemAndInstall("grant", "entry", "next", marked.Version, CancellationToken.None);
        _store.BeforeRevoke = null;
        await _outbox.Dispatch(CancellationToken.None);
        await _outbox.Dispatch(CancellationToken.None);
        _final = await _store.Read("grant", CancellationToken.None);
    }

    [Fact] void should_not_acknowledge_a_failed_reservation() => _error.ShouldBeOfExactType<RevocationPending>();
    [Fact] void should_deny_rotation_while_the_marker_is_pending() => _attempt.ShouldEqual(RedeemOutcome.Fenced);
    [Fact] void should_complete_the_existing_denial() => _final.Fence!.Reason.ShouldEqual(RevocationReason.RefreshTokenReused);
    [Fact] void should_publish_reuse_once() => _writer.Received(1).Append(Arg.Is<OutboxEntry>(entry => entry.Kind == FactKind.Reuse), Arg.Any<CancellationToken>());
}
