// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Authorization;

namespace Cratis.Identity.for_ConsentPage;

public class when_naming_the_provider_of_a_sign_in
{
    [Fact] void should_name_github() => ConsentPage.ProviderName("https://github.com").ShouldEqual("GitHub");
    [Fact] void should_name_google() => ConsentPage.ProviderName("https://accounts.google.com").ShouldEqual("Google");
    [Fact] void should_name_microsoft() => ConsentPage.ProviderName("https://login.microsoftonline.com/common/v2.0").ShouldEqual("Microsoft");
    [Fact] void should_name_any_other_by_its_host() => ConsentPage.ProviderName("https://idp.example.test/realm").ShouldEqual("idp.example.test");
}
