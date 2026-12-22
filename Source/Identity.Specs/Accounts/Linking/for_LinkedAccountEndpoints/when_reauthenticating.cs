// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Upstream;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Options;

namespace Cratis.Identity.Accounts.Linking.for_LinkedAccountEndpoints;

[PerFactSpecificationLifecycle]
public class when_reauthenticating : given.a_linked_account_request
{
    readonly IOptions<UpstreamLoginOptions> _upstream = Options.Create(new UpstreamLoginOptions { Scheme = "example-upstream" });

    [Theory]
    [InlineData("/")]
    [InlineData("/linked-accounts?tab=pending")]
    public async Task should_challenge_the_upstream_and_preserve_the_local_return_path(string url)
    {
        var result = (ChallengeHttpResult)await LinkedAccountEndpoints.Reauthenticate(_context, url, _upstream);

        result.AuthenticationSchemes.Single().ShouldEqual(_upstream.Value.Scheme);
        result.Properties!.RedirectUri.ShouldEqual(url);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("https://example.test/")]
    [InlineData("//example.test/")]
    [InlineData("/\\example.test/")]
    [InlineData("/\texample.test/")]
    [InlineData("/\t/example.test/")]
    [InlineData("/%2fexample.test/")]
    [InlineData("/%5cexample.test/")]
    [InlineData("/%09/example.test/")]
    public async Task should_refuse_unsafe_return_paths(string? url)
    {
        var result = await LinkedAccountEndpoints.Reauthenticate(_context, url, _upstream);

        ((Microsoft.AspNetCore.Http.IStatusCodeHttpResult)result).StatusCode.ShouldEqual(400);
    }
}
