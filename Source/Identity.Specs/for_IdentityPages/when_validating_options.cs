// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Pages;

namespace Cratis.Identity.for_IdentityPages;

public class when_validating_options : Specification
{
    [Theory]
    [InlineData("")]
    [InlineData("/branding/logo.svg")]
    [InlineData("https://cdn.example.com/logo.svg")]
    public void should_accept(string url) => PageOptionsValidation.IsAcceptable(url).ShouldBeTrue();

    [Theory]
    [InlineData("http://cdn.example.com/logo.svg")]
    [InlineData("//evil.example.com/logo.svg")]
    [InlineData("javascript:alert(1)")]
    [InlineData("data:image/svg+xml,<svg/>")]
    [InlineData("branding/logo.svg")]
    [InlineData("/a\\b")]
    public void should_refuse(string url) => PageOptionsValidation.IsAcceptable(url).ShouldBeFalse();

    [Fact]
    public void should_refuse_a_missing_pages_directory() =>
        new PageOptionsValidation().Validate(null, new PageOptions { Path = "/does/not/exist" }).Failed.ShouldBeTrue();
}
