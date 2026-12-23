// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Arc;
using Cratis.Identity.Configuration;
using Microsoft.Extensions.Options;

namespace Cratis.Identity.for_ProxyLoginOptionsValidation;

[PerFactSpecificationLifecycle]
public class when_proxy_login_is_enabled_without_verification : Specification
{
    static ValidateOptionsResult Validate(ArcOptions arc, ProxyLoginOptions? proxy = null) =>
        new ProxyLoginOptionsValidation(Options.Create(arc)).Validate(null, new IdentityOptions { ProxyLogin = proxy ?? new() { Enabled = true } });

    [Fact] void should_not_start_when_forwarded_identity_is_not_verified() => Validate(new() { TrustForwardedIdentityHeaders = true }).Failed.ShouldBeTrue();
    [Fact] void should_not_start_when_forwarded_headers_are_not_trusted() => Validate(new() { ForwardedIdentity = { Enabled = true } }).Failed.ShouldBeTrue();
    [Fact] void should_start_when_forwarded_identity_is_verified() => Validate(new() { TrustForwardedIdentityHeaders = true, ForwardedIdentity = { Enabled = true } }).Succeeded.ShouldBeTrue();
    [Fact] void should_not_ask_for_anything_when_proxy_login_is_off() => Validate(new(), new() { Enabled = false }).Succeeded.ShouldBeTrue();
    [Fact] void should_not_start_with_an_issuer_that_is_not_https() => Validate(new() { TrustForwardedIdentityHeaders = true, ForwardedIdentity = { Enabled = true } }, new() { Enabled = true, Providers = { ["Entra"] = "http://login.example" } }).Failed.ShouldBeTrue();
}
