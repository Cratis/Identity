// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Claims;
using Cratis.Identity.Accounts;

namespace Cratis.Identity.for_ProxyIdentity;

[PerFactSpecificationLifecycle]
public class when_the_forwarded_identity_cannot_be_trusted : given.a_forwarded_identity
{
    [Fact] void should_refuse_a_provider_that_is_not_configured() => Refusal(Forwarded("Facebook", "42", _now)).Message.ShouldEqual("unsupported_upstream_provider");
    [Fact] void should_refuse_with_an_account_operation_refusal() => (Refusal(Forwarded("Facebook", "42", _now)) is AccountOperationRefused).ShouldBeTrue();
    [Fact] void should_refuse_a_missing_provider() => Refusal(Forwarded(null, "42", _now)).Message.ShouldEqual("unsupported_upstream_provider");
    [Fact] void should_refuse_a_missing_subject() => Refusal(Forwarded("GitHub", null, _now)).Message.ShouldEqual("invalid_upstream_subject");
    [Fact] void should_refuse_a_blank_subject() => Refusal(Forwarded("GitHub", "  ", _now)).Message.ShouldEqual("invalid_upstream_subject");
    [Fact] void should_refuse_two_different_subjects() => Refusal(Forwarded("GitHub", "42", _now, extra: new Claim(ClaimTypes.NameIdentifier, "43"))).Message.ShouldEqual("invalid_upstream_subject");
    [Fact] void should_refuse_an_authentication_time_that_cannot_be_read() => Refusal(Forwarded("GitHub", "42", extra: new Claim("auth_time", "yesterday"))).Message.ShouldEqual("invalid_authentication_time");
    [Fact] void should_refuse_an_authentication_time_in_the_future() => Refusal(Forwarded("GitHub", "42", _now.AddHours(1))).Message.ShouldEqual("invalid_authentication_time");

    [Fact]
    void should_not_let_the_forwarded_identity_name_an_issuer_of_its_own()
    {
        var forwarded = Forwarded("GitHub", "42", _now, extra: [new Claim("iss", "https://evil.example"), new Claim("idp_iss", "https://evil.example")]);
        Read(forwarded).Authentication.IdpIssuer.Value.ShouldEqual("https://github.com");
    }

    [Fact]
    void should_not_find_the_person_by_the_e_mail_address()
    {
        var first = Read(Forwarded("Google", "1001", _now, email: "someone@example.com"));
        var second = Read(Forwarded("Google", "2002", _now, email: "someone@example.com"));
        first.Authentication.Subject.ShouldNotEqual(second.Authentication.Subject);
    }
}
