// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Configuration;
using Cratis.Identity.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace Cratis.Identity.for_IssuerOriginMiddleware;

[PerFactSpecificationLifecycle]
public class when_a_proxy_reaches_identity_by_its_own_address : Specification
{
    static async Task<HttpRequest> Run(string issuer)
    {
        var context = new DefaultHttpContext();
        context.Request.Scheme = "http";
        context.Request.Host = new HostString("identity.internal.svc");
        var middleware = new IssuerOriginMiddleware(_ => Task.CompletedTask, Options.Create(new IdentityOptions { Issuer = issuer }));
        await middleware.InvokeAsync(context);
        return context.Request;
    }

    [Fact] async Task should_name_the_public_scheme() => (await Run("https://app.example.com/")).Scheme.ShouldEqual("https");
    [Fact] async Task should_name_the_public_host() => (await Run("https://app.example.com/")).Host.Value.ShouldEqual("app.example.com");
    [Fact] async Task should_keep_a_port_of_the_issuer() => (await Run("https://app.example.com:8443/")).Host.Value.ShouldEqual("app.example.com:8443");
    [Fact] async Task should_leave_the_request_when_the_issuer_is_not_https() => (await Run("http://app.example.com/")).Host.Value.ShouldEqual("identity.internal.svc");
    [Fact] async Task should_leave_the_request_when_there_is_no_issuer() => (await Run(string.Empty)).Scheme.ShouldEqual("http");
}
