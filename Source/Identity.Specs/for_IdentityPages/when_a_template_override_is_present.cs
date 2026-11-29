// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Pages;

namespace Cratis.Identity.for_IdentityPages;

public class when_a_template_override_is_present : given.pages_with_a_directory
{
    string _consent;
    string _device;

    void Because()
    {
        Write("consent.html", "<main id=\"mine\">Hello {{clientName}} {{{content}}}</main>");
        _consent = Render();
        _device = Render(PageScreens.DeviceComplete);
    }

    [Fact] void should_use_the_template() => _consent.ShouldContain("<main id=\"mine\">Hello App <h1>Built-in body</h1></main>");
    [Fact] void should_not_use_the_built_in_shell() => _consent.ShouldNotContain("identity-card");
    [Fact] void should_leave_other_screens_on_the_default() => _device.ShouldContain("identity-card");
}
