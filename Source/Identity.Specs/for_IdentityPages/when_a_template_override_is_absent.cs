// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.for_IdentityPages;

public class when_a_template_override_is_absent : given.pages_with_a_directory
{
    string _html;

    void Because()
    {
        Write("unrelated.html", "<p>not a screen</p>");
        _html = Render();
    }

    [Fact] void should_fall_back_to_the_built_in_shell() => _html.ShouldContain("identity-card");
    [Fact] void should_still_show_the_body() => _html.ShouldContain("<h1>Built-in body</h1>");
    [Fact] void should_serve_the_built_in_stylesheet() => Serves("styles.css").ShouldBeTrue();
    [Fact] void should_not_serve_a_logo() => Serves("logo.svg").ShouldBeFalse();
}
