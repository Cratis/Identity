// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Accounts.Lookup;
using Cratis.Identity.Contracts.Accounts;

namespace Cratis.Identity.Upstream.for_VerifiedKeyGate;

public class when_checking_a_verified_key : Specification
{
    VerifiedAuthentication _authentication;
    VerifiedSignInKey _key;
    VerifiedKeyGate _gate;

    void Establish()
    {
        var keys = Substitute.For<IUpstreamLookupKeys>();
        keys.Current.Returns(new UpstreamLookupKey(7, Enumerable.Range(0, 32).Select(value => (byte)value).ToArray()));
        var digester = new UpstreamKeyDigester(keys);
        _authentication = new(GitHubConnection.FixedConnectionId, "https://github.com", "12345", DateTimeOffset.UnixEpoch, FactId.New());
        _gate = new(keys, digester);
        _key = _gate.KeyFor(_authentication);
    }

    [Fact] void should_accept_the_adapter_verified_pair() => _gate.Validate(_authentication, _key).ShouldBeNull();

    [Fact]
    void should_accept_a_pair_from_another_provider_under_its_own_connection()
    {
        var google = new VerifiedAuthentication(ProxyIdentity.ConnectionFor(new("https://accounts.google.com")), "https://accounts.google.com", "109876543210", DateTimeOffset.UnixEpoch, FactId.New());
        _gate.Validate(google, _gate.KeyFor(google)).ShouldBeNull();
    }

    [Fact]
    void should_refuse_a_pair_recorded_under_another_issuers_connection()
    {
        var mismatched = new VerifiedAuthentication(GitHubConnection.FixedConnectionId, "https://accounts.google.com", "109876543210", DateTimeOffset.UnixEpoch, FactId.New());
        _gate.Validate(mismatched, _gate.KeyFor(mismatched)).ShouldNotBeNull();
    }

    [Theory]
    [InlineData("connection")]
    [InlineData("issuer")]
    [InlineData("subject")]
    [InlineData("revision")]
    [InlineData("digest")]
    public void should_reject_any_mismatched_provenance(string changed)
    {
        var key = changed switch
        {
            "connection" => _key with { ConnectionId = new(Guid.NewGuid()) },
            "issuer" => _key with { IdpIssuer = "https://other.example.test" },
            "subject" => _key with { IdpSubject = "different" },
            "revision" => _key with { Revision = _key.Revision + 1 },
            _ => _key with { Digest = "invalid" }
        };
        _gate.Validate(_authentication, key).Message.ShouldEqual("verified_upstream_key_mismatch");
    }
}
