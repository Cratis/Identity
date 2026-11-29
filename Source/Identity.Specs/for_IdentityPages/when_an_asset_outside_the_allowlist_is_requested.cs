// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.for_IdentityPages;

public class when_an_asset_outside_the_allowlist_is_requested : given.pages_with_a_directory
{
    string[] _served;

    void Because()
    {
        Write("secret.txt", "secret");
        Write("consent.html", "template");
        Write("logo.svg", "<svg xmlns=\"http://www.w3.org/2000/svg\"/>");
        _served = new[] { "../secret.txt", "..%2fsecret.txt", "..\\secret.txt", "secret.txt", "consent.html", "styles.css/..", "/etc/passwd", "LOGO.SVG", "logo.svg/", string.Empty, "styles.css\0.png" }
            .Where(Serves)
            .ToArray();
    }

    [Fact] void should_serve_nothing() => _served.ShouldBeEmpty();
    [Fact] void should_still_serve_the_allowlisted_logo() => Serves("logo.svg").ShouldBeTrue();
}
