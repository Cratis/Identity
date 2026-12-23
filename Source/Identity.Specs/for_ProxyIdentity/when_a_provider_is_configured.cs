// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.for_ProxyIdentity;

public class when_a_provider_is_configured : given.a_forwarded_identity
{
    string _entra;
    string _google;

    void Establish() => _options.Providers["Entra"] = "https://login.microsoftonline.com/11111111-1111-1111-1111-111111111111/v2.0";

    void Because()
    {
        _entra = Read(Forwarded("Entra", "abc", _now)).Authentication.IdpIssuer.Value;
        _google = Read(Forwarded("Google", "abc", _now)).Authentication.IdpIssuer.Value;
    }

    [Fact] void should_use_the_configured_issuer() => _entra.ShouldEqual("https://login.microsoftonline.com/11111111-1111-1111-1111-111111111111/v2.0");
    [Fact] void should_keep_the_default_providers() => _google.ShouldEqual("https://accounts.google.com");
}
