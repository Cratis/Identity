// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.for_ValidateDPoPProof;

public class when_validating_a_token_exchange_request : given.a_token_exchange_request
{
    [Fact]
    async Task should_bind_the_proven_key_and_reserve_the_jti_once()
    {
        var request = NewRequest(nonce: "valid");
        await request.Handler.HandleAsync(request.Context);
        request.Context.IsRejected.ShouldBeFalse();
        request.Binding.Jkt.ShouldEqual(request.Jkt);
        await request.Replay.Received(1).TryReserve("as", Origin, request.Jkt, "proof-1", DateTimeOffset.FromUnixTimeSeconds(Now + 390), Arg.Any<CancellationToken>());
    }

    [Fact]
    async Task should_allow_an_optional_client_without_a_proof_to_proceed_unbound()
    {
        var request = NewRequest(includeProof: false);
        await request.Handler.HandleAsync(request.Context);
        request.Context.IsRejected.ShouldBeFalse();
        request.Binding.Jkt.ShouldBeNull();
        await ShouldNotReserve(request);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    async Task should_refuse_a_missing_proof_when_binding_is_required(bool requireForAllClients)
    {
        var request = NewRequest(includeProof: false);
        request.Policy.RequireForAllClients = requireForAllClients;
        if (!requireForAllClients) request.Policy.RequiredClients.Add(ClientId);

        await request.Handler.HandleAsync(request.Context);
        request.Context.Error.ShouldEqual("invalid_dpop_proof");
        request.Binding.Jkt.ShouldBeNull();
        await ShouldNotReserve(request);
    }

    [Fact]
    async Task should_refuse_an_invalid_signature_without_reserving_the_jti()
    {
        var request = NewRequest(validSignature: false, nonce: "valid");
        await request.Handler.HandleAsync(request.Context);
        request.Context.Error.ShouldEqual("invalid_dpop_proof");
        request.Binding.Jkt.ShouldBeNull();
        await ShouldNotReserve(request);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("wrong-nonce")]
    async Task should_challenge_a_missing_or_wrong_nonce_without_reserving_the_jti(string? nonce)
    {
        var request = NewRequest(nonce: nonce);
        await request.Handler.HandleAsync(request.Context);
        request.Context.Error.ShouldEqual("use_dpop_nonce");
        request.Http.Response.Headers.ContainsKey("DPoP-Nonce").ShouldBeTrue();
        request.Binding.Jkt.ShouldBeNull();
        await ShouldNotReserve(request);
    }

    [Fact]
    async Task should_refuse_a_previously_reserved_jti()
    {
        var request = NewRequest(nonce: "valid", reserve: false);
        await request.Handler.HandleAsync(request.Context);
        request.Context.Error.ShouldEqual("invalid_dpop_proof");
        request.Binding.Jkt.ShouldBeNull();
    }

    [Theory]
    [InlineData("refresh_token")]
    [InlineData("authorization_code")]
    [InlineData("client_credentials")]
    async Task should_leave_other_grants_to_their_own_handlers(string grant)
    {
        var request = NewRequest(grant);
        await request.Handler.HandleAsync(request.Context);
        request.Context.IsRejected.ShouldBeFalse();
        request.Binding.Jkt.ShouldBeNull();
        await ShouldNotReserve(request);
    }

    static async Task ShouldNotReserve(Request request) =>
        await request.Replay.DidNotReceiveWithAnyArgs().TryReserve(default!, default!, default!, default!, default, Arg.Any<CancellationToken>());
}
