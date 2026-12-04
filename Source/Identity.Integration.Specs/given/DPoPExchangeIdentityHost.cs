// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.Integration.given;

/// <summary>Enables sender binding for the token-exchange test host.</summary>
public class DPoPExchangeIdentityHost : ExchangeIdentityHost
{
    /// <inheritdoc/>
    protected override Dictionary<string, string?> Settings()
    {
        var settings = base.Settings();
        settings["Identity:DPoP:Enabled"] = "true";
        settings["Identity:DPoP:PublicTokenEndpoint"] = Issuer + "connect/token";
        return settings;
    }
}
