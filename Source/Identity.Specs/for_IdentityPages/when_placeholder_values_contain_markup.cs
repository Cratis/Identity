// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.for_IdentityPages;

public class when_placeholder_values_contain_markup : given.pages_with_a_directory
{
    string _html;

    void Because()
    {
        Write("consent.html", "<p title=\"{{clientName}}\">{{clientName}}</p>");
        _html = Render(clientName: "\"><script>alert(1)</script>{{{content}}}");
    }

    [Fact] void should_not_contain_a_script_element() => _html.ShouldNotContain("<script");
    [Fact] void should_encode_in_text_and_attributes() => _html.ShouldContain("&quot;&gt;&lt;script&gt;alert(1)&lt;/script&gt;");
    [Fact] void should_not_expand_placeholders_inside_a_value() => _html.ShouldNotContain("Built-in body");
}
