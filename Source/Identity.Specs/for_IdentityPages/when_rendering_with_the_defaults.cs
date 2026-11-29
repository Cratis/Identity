// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Pages;

namespace Cratis.Identity.for_IdentityPages;

public class when_rendering_with_the_defaults : Specification
{
    string _html;
    string _policy;

    void Because()
    {
        var pages = IdentityPages.Default;
        _html = pages.Render(new PageResult(PageScreens.Consent, "Authorize App", "<h1>Built-in body</h1>", new Dictionary<string, string>()), "/base");
        _policy = pages.ContentSecurityPolicy("default-src 'none'; style-src 'unsafe-inline'; form-action 'self'");
    }

    [Fact] void should_include_the_body() => _html.ShouldContain("<h1>Built-in body</h1>");
    [Fact] void should_use_the_card_hook() => _html.ShouldContain("class=\"identity-card\"");
    [Fact] void should_name_the_screen_for_styling() => _html.ShouldContain("identity-screen-consent");
    [Fact] void should_show_the_wordmark_without_a_logo() => _html.ShouldContain("identity-wordmark");
    [Fact] void should_link_the_built_in_stylesheet_below_the_path_base() => _html.ShouldContain("href=\"/base/pages/");
    [Fact] void should_not_link_custom_css() => _html.Split("rel=\"stylesheet\"").Length.ShouldEqual(2);
    [Fact] void should_replace_inline_style_permission_with_self() => _policy.ShouldContain("style-src 'self'");
    [Fact] void should_drop_inline_styles() => _policy.ShouldNotContain("unsafe-inline");
    [Fact] void should_keep_the_other_directives() => _policy.ShouldContain("form-action 'self'");
}
