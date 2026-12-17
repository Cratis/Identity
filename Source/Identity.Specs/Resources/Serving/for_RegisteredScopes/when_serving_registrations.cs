// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Authorization;
using Cratis.Identity.Clients;
using Cratis.Identity.Clients.Serving;
using Cratis.Identity.Configuration;
using Cratis.Identity.Protocol.Stores;
using Cratis.Identity.Protocol.Stores.for_EventBackedScopes.given;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Cratis.Identity.Resources.Serving.for_RegisteredScopes;

public class when_serving_registrations : resource_facts
{
    const string Active = "api:read";
    const string Retired = "api:retired";
    const string Configured = "api:configured";
    readonly ILogger _logger = Substitute.For<ILogger>();
    ConfigurationScopeStore _store;
    ResourceCatalog _resources;

    void Establish()
    {
        _logger.IsEnabled(LogLevel.Error).Returns(true);
        var options = Options.Create(new IdentityOptions
        {
            Resources = [new()
            {
                Audience = "configured-api",
                Indicators = ["https://configured.example"],
                Scopes = [new() { Name = Configured, Description = "Configured description" }]
            }]
        });
        _resources = new(options);
        var configured = new ConfigurationProtocolCatalog(new ClientDescriptors(_resources, options), _resources);
        var registration = RegisterScope(RegisterScope(RegisterScope(Resource, Active), Retired), Configured);
        var registered = Substitute.For<IRegisteredScopes>();
        var retired = new HashSet<(Guid, string)> { (registration.Id.Value, Retired) };
        var configuredNames = new HashSet<string>([Configured], StringComparer.Ordinal);
        registered.Scopes.Returns(RegisteredScopes.Serve([registration], retired, configuredNames, _logger));
        _store = new(new ServedProtocolCatalog(configured, Substitute.For<IRegisteredClients>(), registered));
    }

    [Fact]
    async Task should_find_the_active_scope_with_its_description_and_audience()
    {
        var token = TestContext.Current.CancellationToken;
        var scope = await _store.FindByNameAsync(Active, token);
        Assert.NotNull(scope);
        (await _store.GetDescriptionAsync(scope, token)).ShouldEqual("Read API");
        (await _store.GetResourcesAsync(scope, token)).ShouldEqual(["api"]);
    }

    [Fact]
    async Task should_list_only_the_active_and_configured_scopes() =>
        (await Names(_store.ListAsync(null, null, TestContext.Current.CancellationToken))).ShouldEqual([Configured, Active]);

    [Fact]
    async Task should_not_find_a_scope_retired_only_in_the_log() =>
        (await _store.FindByNameAsync(Retired, TestContext.Current.CancellationToken)).ShouldBeNull();

    [Fact]
    async Task should_find_only_the_configured_scope_when_names_collide()
    {
        var token = TestContext.Current.CancellationToken;
        (await Names(_store.FindByNamesAsync([Active, Configured], token))).ShouldEqual([Configured, Active]);
        var scope = await _store.FindByNameAsync(Configured, token);
        Assert.NotNull(scope);
        (await _store.GetResourcesAsync(scope, token)).ShouldEqual(["configured-api"]);
    }

    [Fact]
    void should_log_the_collision_as_an_error() =>
        _logger.ReceivedCalls().Count(call => call.GetArguments().FirstOrDefault() is LogLevel.Error).ShouldEqual(1);

    [Fact]
    void should_refuse_a_grant_for_a_scope_that_is_not_configured()
    {
        var refusal = Assert.IsType<NotGrantable>(new GrantPolicy(_resources).Evaluate(new GrantRequest([Active], [])));
        refusal.Error.ShouldEqual(Errors.InvalidTarget);
    }
}
