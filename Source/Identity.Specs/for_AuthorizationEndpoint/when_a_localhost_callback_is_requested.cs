// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Authorization;
using Cratis.Identity.for_SignedInAccounts.given;
using Cratis.Identity.given;
using Cratis.Identity.Resources;
using Cratis.Identity.Tenants;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Logging.Abstractions;
using OpenIddict.Abstractions;
using OpenIddict.Server;
using OpenIddict.Server.AspNetCore;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Cratis.Identity.for_AuthorizationEndpoint;

public class when_a_localhost_callback_is_requested : a_session
{
    const string Client = "https://client.example/cimd.json";
    AuthorizationEndpoint _endpoint;
    string _localhostForApproved;
    string _localhostForOther;
    List<string> _ipLiteralOutcomes;

    void Establish()
    {
        var configuration = Configurations.TwoResourceServers();
        var metadata = configuration.Clients.MetadataDocuments;
        metadata.AllowLocalhostLoopback = true;
        metadata.LocalhostLoopbackClientIds = [Client];
        metadata.LocalhostLoopbackResources = [Configurations.DirectMcp];
        var options = configuration.AsOptions();
        var policy = new GrantPolicy(new ResourceCatalog(options), options);
        var tenants = Substitute.For<ITenantDirectory>();
        tenants.SelectableTenants(default!, default!, default)
            .ReturnsForAnyArgs(Task.FromResult<TenantLookup>(new TenantsListed([new SelectableTenant("public", "Public")])));
        _endpoint = new(_finder, policy, tenants, null!, null!, NullLogger<AuthorizationEndpoint>.Instance, options);
    }

    async Task Because()
    {
        _localhostForApproved = await Authorize("localhost", Configurations.DirectMcp, "direct:read");
        _localhostForOther = await Authorize("localhost", Configurations.StudioMcp, "studio:read");
        _ipLiteralOutcomes = [];
        foreach (var host in new[] { "127.0.0.1", "[::1]" })
        {
            _ipLiteralOutcomes.Add(await Authorize(host, Configurations.DirectMcp, "direct:read"));
            _ipLiteralOutcomes.Add(await Authorize(host, Configurations.StudioMcp, "studio:read"));
        }
    }

    [Fact] void should_continue_to_consent_for_the_approved_resource() => _localhostForApproved.ShouldEqual(Errors.ConsentRequired);
    [Fact] void should_refuse_another_resource() => _localhostForOther.ShouldEqual(Errors.InvalidTarget);
    [Fact] void should_continue_to_consent_with_ip_literals_for_either_resource() => _ipLiteralOutcomes.TrueForAll(result => result == Errors.ConsentRequired).ShouldBeTrue();

    async Task<string> Authorize(string host, string resource, string scope)
    {
        var request = new OpenIddictRequest
        {
            ClientId = Client,
            RedirectUri = $"http://{host}:49152/callback",
            Scope = scope,
            Prompt = PromptValues.None
        };
        request.SetParameter(Parameters.Resource, resource);
        _http.Features.Set(new OpenIddictServerAspNetCoreFeature { Transaction = new OpenIddictServerTransaction { Request = request } });
        var result = (ForbidHttpResult)await _endpoint.Handle(_http);
        return result.Properties.Items[OpenIddictServerAspNetCoreConstants.Properties.Error]!;
    }
}
