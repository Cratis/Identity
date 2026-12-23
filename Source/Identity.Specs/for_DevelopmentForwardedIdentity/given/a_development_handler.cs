// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Encodings.Web;
using Cratis.Identity.Configuration;
using Cratis.Identity.Development;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Cratis.Identity.for_DevelopmentForwardedIdentity.given;

public class a_development_handler : Specification
{
    protected AuthenticateResult _result;

    private protected async Task Authenticate(DevelopmentPersonOptions person)
    {
        var options = Substitute.For<IOptionsMonitor<AuthenticationSchemeOptions>>();
        options.Get(Arg.Any<string>()).Returns(new AuthenticationSchemeOptions());
        var handler = new DevelopmentForwardedIdentity(options, NullLoggerFactory.Instance, UrlEncoder.Default, new DevelopmentOptions { SignInAs = person }, new Identity.given.FixedTimeProvider(DateTimeOffset.FromUnixTimeSeconds(1_700_000_000)));
        await handler.InitializeAsync(new AuthenticationScheme("MicrosoftIdentityPlatform", "MicrosoftIdentityPlatform", typeof(DevelopmentForwardedIdentity)), new DefaultHttpContext());
        _result = await handler.AuthenticateAsync();
    }
}
