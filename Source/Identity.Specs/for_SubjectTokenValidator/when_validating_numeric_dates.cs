// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;
using Cratis.Identity.Authorization.TokenExchange;
using Cratis.Identity.given;

namespace Cratis.Identity.for_SubjectTokenValidator;

public class when_validating_numeric_dates : given.a_subject_token_validator
{
    const long UpperBound = 253402300799;

    static readonly string[] _malformedDates = ["-1", "253402300800", "9223372036854775808", "1e999", "1700000000.5", "\"1700000000\"", "null", "true", "{}", "[]"];

    List<SubjectTokenRefusal> _issuedAtRefusals;
    List<SubjectTokenRefusal> _expiryRefusals;
    List<SubjectTokenRefusal> _notBeforeRefusals;
    string _epochToken;
    string _upperBoundToken;
    SubjectTokenRefusal _atEpoch;
    SubjectTokenRefusal _atUpperBound;

    void Establish()
    {
        _epochToken = SignWithDates(0);
        _upperBoundToken = SignWithDates(UpperBound);
    }

    async Task Because()
    {
        _issuedAtRefusals = await RefusalsForMalformedDates("iat");
        _expiryRefusals = await RefusalsForMalformedDates("exp");
        _notBeforeRefusals = await RefusalsForMalformedDates("nbf");

        time.Now = DateTimeOffset.UnixEpoch.AddSeconds(1);
        _atEpoch = await RefusalOf(_epochToken);
        time.Now = DateTimeOffset.FromUnixTimeSeconds(UpperBound - 1);
        _atUpperBound = await RefusalOf(_upperBoundToken);
    }

    [Fact] void should_refuse_malformed_issued_at_dates() => ShouldBeMalformed(_issuedAtRefusals);
    [Fact] void should_refuse_malformed_expiry_dates() => ShouldBeMalformed(_expiryRefusals);
    [Fact] void should_refuse_malformed_not_before_dates() => ShouldBeMalformed(_notBeforeRefusals);
    [Fact] void should_accept_zero_for_all_dates_within_clock_skew() => _atEpoch.ShouldEqual(SubjectTokenRefusal.None);
    [Fact] void should_accept_the_upper_bound_for_all_dates_within_clock_skew() => _atUpperBound.ShouldEqual(SubjectTokenRefusal.None);

    static void ShouldBeMalformed(IEnumerable<SubjectTokenRefusal> refusals) =>
        Assert.All(refusals, _ => _.ShouldEqual(SubjectTokenRefusal.Malformed));

    async Task<List<SubjectTokenRefusal>> RefusalsForMalformedDates(string claim)
    {
        var refusals = new List<SubjectTokenRefusal>();
        foreach (var rawValue in _malformedDates)
        {
            var payload = Payload();
            payload[claim] = JsonSerializer.Deserialize<JsonElement>(rawValue);
            refusals.Add(await RefusalOf(ExternalIssuerFixture.Sign(payload, issuer.RsaCredentials)));
        }

        return refusals;
    }

    string SignWithDates(long value)
    {
        var payload = Payload();
        payload["iat"] = value;
        payload["exp"] = value;
        payload["nbf"] = value;
        return ExternalIssuerFixture.Sign(payload, issuer.RsaCredentials);
    }
}
