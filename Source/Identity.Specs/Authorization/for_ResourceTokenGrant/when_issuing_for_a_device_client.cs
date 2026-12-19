// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Claims;
using Cratis.Identity.Accounts;
using Cratis.Identity.Clients;
using Cratis.Identity.given;
using Cratis.Identity.Resources;
using Cratis.Identity.Tenants;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Logging.Abstractions;
using OpenIddict.Abstractions;

namespace Cratis.Identity.Authorization.for_ResourceTokenGrant;

public class when_issuing_for_a_device_client : Specification
{
    const string DeviceClient = "send-to-direct";
    const string DeviceClientWithoutLifetime = "other-device";

    [Theory]
    [InlineData(DeviceClient, true)]
    [InlineData(DeviceClientWithoutLifetime, false)]
    [InlineData(ClientDescriptors.CratisCli, false)]
    public void should_only_set_the_configured_clients_refresh_lifetime(string clientId, bool hasLifetime)
    {
        var lifetime = TimeSpan.FromHours(1);
        var options = Configurations.TwoResourceServers();
        options.DeviceGrant.Enabled = true;
        options.DeviceGrant.Clients =
        [
            new() { ClientId = DeviceClient, Scopes = ["direct:work"], RefreshTokenLifetime = lifetime },
            new() { ClientId = DeviceClientWithoutLifetime, Scopes = ["direct:work"] }
        ];
        var grant = new ResourceTokenGrant(Substitute.For<IGrantPolicy>(), new ResourceCatalog(options.AsOptions()), Substitute.For<ITenantDirectory>(), NullLogger<TokenEndpoint>.Instance, options);
        var account = GitHubAccounts.Create(new("7d9d5c9e-0000-4000-8000-000000000001"), "Test Member", null, "42", "member");
        var principal = new ClaimsPrincipal(new ClaimsIdentity()).SetResources(Configurations.DirectAudience);

        var result = (SignInHttpResult)grant.Issue(principal, account, new OpenIddictRequest { ClientId = clientId });

        result.Principal.GetRefreshTokenLifetime().ShouldEqual(hasLifetime ? lifetime : (TimeSpan?)null);
    }
}
