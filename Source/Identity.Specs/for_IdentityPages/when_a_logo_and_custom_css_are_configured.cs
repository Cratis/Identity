// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Pages;

namespace Cratis.Identity.for_IdentityPages;

public class when_a_logo_and_custom_css_are_configured : Specification
{
    string _html;
    string _policy;

    void Because()
    {
        var pages = new IdentityPages(Microsoft.Extensions.Options.Options.Create(new PageOptions { LogoUrl = "https://cdn.example.com/logo.svg", CustomCssUrl = "/branding/lobby.css" }));
        _html = pages.Render(new PageResult(PageScreens.Error, "Title", "<p>x</p>", new Dictionary<string, string>()), default);
        _policy = pages.ContentSecurityPolicy(string.Empty);
    }

    [Fact] void should_show_the_logo() => _html.ShouldContain("<img class=\"identity-logo\" src=\"https://cdn.example.com/logo.svg\"");
    [Fact] void should_link_the_custom_css_after_the_built_in_one() => _html.IndexOf("/branding/lobby.css", StringComparison.Ordinal).ShouldBeGreaterThan(_html.IndexOf("/pages/", StringComparison.Ordinal));
    [Fact] void should_allow_the_logo_origin_for_images() => _policy.ShouldContain("img-src 'self' https://cdn.example.com");
    [Fact] void should_not_show_the_wordmark() => _html.ShouldNotContain("identity-wordmark");
}
