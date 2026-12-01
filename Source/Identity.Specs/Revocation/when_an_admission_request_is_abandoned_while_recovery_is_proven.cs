// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Authorization;
using Cratis.Identity.Revocation;
using Microsoft.Extensions.Logging.Abstractions;
using OpenIddict.Abstractions;
using OpenIddict.Server;
using static OpenIddict.Server.OpenIddictServerEvents;

namespace Cratis.Identity.RevocationSpecs;

public class when_an_admission_request_is_abandoned_while_recovery_is_proven : Specification
{
    RecoveryGate _gate;
    RefuseIssuanceDuringRecovery _handler;
    ProcessRequestContext _abandoned;
    ProcessRequestContext _next;
    CancellationTokenSource _cancellation;

    void Establish()
    {
        _gate = new();
        _gate.Open(true);
        _cancellation = new();
        var log = Substitute.For<IRecoveryLog>();
        log.RecoveryEpoch(Arg.Any<CancellationToken>()).Returns(callInfo =>
        {
            callInfo.Arg<CancellationToken>().ThrowIfCancellationRequested();
            return Task.FromResult(0L);
        });
        _handler = new RefuseIssuanceDuringRecovery(_gate, log, Substitute.For<IOpenIddictTokenManager>(), Substitute.For<IOpenIddictAuthorizationManager>());
        _abandoned = new(Transaction(_cancellation.Token));
        _next = new(Transaction(CancellationToken.None));
        _cancellation.Cancel();
    }

    async Task Because()
    {
        await _handler.HandleAsync(_abandoned);
        await _handler.HandleAsync(_next);
    }

    [Fact] void should_refuse_the_abandoned_request() => _abandoned.IsRejected.ShouldBeTrue();
    [Fact] void should_keep_recovery_proven() => _gate.Ready.ShouldBeTrue();
    [Fact] void should_still_admit_the_next_request() => _next.IsRejected.ShouldBeFalse();

    static OpenIddictServerTransaction Transaction(CancellationToken cancellationToken) => new()
    {
        EndpointType = OpenIddictServerEndpointType.Authorization,
        Logger = NullLogger.Instance,
        Options = new OpenIddictServerOptions(),
        CancellationToken = cancellationToken
    };
}
