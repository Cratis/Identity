// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Server;
using Microsoft.Extensions.Configuration;

namespace Cratis.Identity.for_AccessControlLauncher;

public class when_deciding_what_to_run : Specification
{
    const string Product = "Identity:AccessControl:Products:shop:Product";

    [Theory]
    [InlineData(true, false, true)]
    [InlineData(true, true, false)]
    [InlineData(false, false, false)]
    [InlineData(false, true, false)]
    public void should_run_access_control_only_when_products_are_configured_and_no_issuer_is(bool products, bool issuer, bool expected)
    {
        var settings = new Dictionary<string, string?>();
        if (products)
        {
            settings[Product] = "6b1c1a43-4a0e-4c8a-9d55-3a1d2b8e7f10";
        }

        if (issuer)
        {
            settings["Identity:Issuer"] = "https://identity.example/";
        }

        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        AccessControlLauncher.IsRequested(configuration).ShouldEqual(expected);
    }
}
