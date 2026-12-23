// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Globalization;
using Cratis.Chronicle;
using Cratis.Chronicle.Reactors;
using Cratis.Chronicle.Registrations;
using Cratis.Identity.Accounts;
using Cratis.Identity.Revocation;
using Cratis.Identity.Upstream;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Cratis.Identity.Integration.for_GrantFences;

/// <summary>One Identity incarnation over the same databases and key material as the other incarnation.</summary>
/// <param name="stores">The isolated deployments used by the restore scenario.</param>
/// <param name="fenceLog">The independent custody configuration and optional restore declaration.</param>
/// <param name="operationalDatabase">The operational grant database.</param>
/// <param name="secrets">The signing and encryption keys retained across restarts.</param>
internal sealed class RestoreIdentityHost(RestoreConsumers stores, FenceLogOptions fenceLog, string operationalDatabase, SecretStoreDirectory secrets)
    : WebApplicationFactory<Program>
{
    internal async Task Register()
    {
        await using var scope = Services.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<IEventStore>();
        var registration = await store.WaitForRegistration(TimeSpan.FromSeconds(30));
        registration.IsSuccess.ShouldBeTrue();
        await store.Reactors.WaitTillSubscribed<AccountPublications>(TimeSpan.FromSeconds(30));
    }

    internal Browser CreateBrowser()
    {
        var client = CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, BaseAddress = new(IdentityHost.Issuer) });
        client.DefaultRequestHeaders.Add(FakeUpstream.UserHeader, FakeUpstream.DefaultUser);
        return new Browser(client);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        var settings = ResourceSettings.Create(IdentityHost.MemberTenant, IdentityHost.OtherMemberTenant, FakeUpstream.DefaultUserId.ToString(CultureInfo.InvariantCulture));
        settings["Identity:Issuer"] = IdentityHost.Issuer;
        settings["Identity:Accounts:LookupKey"] = Convert.ToBase64String(new byte[32]);
        settings["Identity:Accounts:ReadModelCatchUpTimeout"] = "00:00:10";
        settings["Identity:Accounts:ConfirmNoLegacyMongoStore"] = "true";
        settings["Identity:SecretStore:Path"] = secrets.Path;
        settings["Identity:MongoDB:ConnectionString"] = stores.Operational.GetConnectionString();
        settings["Identity:MongoDB:Database"] = operationalDatabase;
        settings["Identity:FenceLog:ConnectionString"] = fenceLog.ConnectionString;
        settings["Identity:FenceLog:Database"] = fenceLog.Database;
        settings["Identity:FenceLog:InstanceId"] = fenceLog.InstanceId;
        settings["Identity:FenceLog:MinimumSequence"] = fenceLog.MinimumSequence!.Value.ToString(CultureInfo.InvariantCulture);
        settings["Identity:FenceLog:RestoreId"] = fenceLog.RestoreId;
        settings["Identity:FenceLog:RestoreKind"] = fenceLog.RestoreKind.ToString();
        settings["Identity:FenceLog:RestrictionsReestablished"] = fenceLog.RestrictionsReestablished.ToString(CultureInfo.InvariantCulture);
        settings["Cratis:Arc:TrustForwardedIdentityHeaders"] = "true";
        settings["Cratis:Arc:ForwardedIdentity:Enabled"] = "true";
        settings["Cratis:Arc:ForwardedIdentity:Audience"] = "identity";
        settings["Cratis:Arc:ForwardedIdentity:Keys:0:KeyId"] = "spec";
        settings["Cratis:Arc:ForwardedIdentity:Keys:0:SecretBase64"] = "c3BlYy1vbmx5LWZvcndhcmRlZC1pZGVudGl0eS1rZXktMDAwMDAwMA==";
        settings["Identity:TokenRateLimit:Enabled"] = "false";
        settings["ConnectionStrings:chronicle"] = stores.ChronicleConnectionString;

        foreach (var (key, value) in settings)
        {
            builder.UseSetting(key, value);
        }

        builder.UseEnvironment("Development")
            .ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(settings))
            .ConfigureTestServices(services =>
            {
                services.AddAuthentication().AddScheme<AuthenticationSchemeOptions, FakeUpstream>(FakeUpstream.Scheme, _ => { });
                services.Configure<UpstreamLoginOptions>(options => options.Scheme = FakeUpstream.Scheme);
            });
    }
}
