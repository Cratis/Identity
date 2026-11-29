// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Pages;

namespace Cratis.Identity.for_IdentityPages.given;

public class pages_with_a_directory : Specification
{
    string _directory;
    IdentityPages _pages;

    protected string Render(string screen = PageScreens.Consent, string clientName = "App") =>
        _pages.Render(new PageResult(screen, "Title", "<h1>Built-in body</h1>", new Dictionary<string, string> { ["clientName"] = clientName }), default);

    protected bool Serves(string name) => _pages.TryGetAsset(name, out _);

    protected void Write(string name, string content) => File.WriteAllText(System.IO.Path.Combine(_directory, name), content);

    void Establish()
    {
        _directory = Directory.CreateTempSubdirectory("identity-pages").FullName;
        _pages = new IdentityPages(Microsoft.Extensions.Options.Options.Create(new PageOptions { Path = _directory }));
    }

    void Destroy() => Directory.Delete(_directory, true);
}
