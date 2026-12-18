// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle;
using Cratis.Identity.Clients;
using Cratis.Identity.Clients.Serving;
using Cratis.Identity.Contracts.Clients;
using Cratis.Identity.Contracts.Clients.Events;
using Cratis.Identity.Protocol.Stores;
using Cratis.Identity.Realm;
using Cratis.Identity.Resources.Serving;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Cratis.Identity.Integration.for_RegisteredClients;

[Collection(IdentityCollection.Name)]
public class when_a_runtime_client_is_retired(IdentityHost host)
{
    [Fact]
    public async Task should_stop_serving_the_runtime_client_after_refresh_without_losing_configured_clients()
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        deadline.CancelAfter(TimeSpan.FromSeconds(30));
        var token = deadline.Token;
        using var realm = IdentityRealmScope.Begin();
        await using var scope = host.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var events = services.GetRequiredService<IEventStore>().EventLog;
        var time = services.GetRequiredService<TimeProvider>();
        var descriptors = services.GetRequiredService<ClientDescriptors>();
        var clients = new RegisteredClients(host.Services, descriptors, NullLogger<RegisteredClients>.Instance, time);
        var store = new ConfigurationApplicationStore(new ServedProtocolCatalog(services.GetRequiredService<ConfigurationProtocolCatalog>(), clients, new EmptyRegisteredScopes()));
        var id = Guid.NewGuid();
        var clientId = $"registered-{id:N}";
        var configuration = new ClientConfiguration
        {
            DisplayName = new("Runtime spec client"),
            Endpoints = [ClientEndpoint.Authorization, ClientEndpoint.Token],
            GrantTypes = [ClientGrantType.AuthorizationCode],
            ResponseTypes = [ClientResponseType.Code],
            RedirectUris = ["https://client.example/callback"],
            Scopes = ["openid"]
        };
        (await events.Append(id, configuration.Registered(new(clientId), time.GetUtcNow()))).IsSuccess.ShouldBeTrue();
        (await events.Append(id, new ClientRedirectUrisChanged(configuration.RedirectUris))).IsSuccess.ShouldBeTrue();
        using var poll = new PeriodicTimer(TimeSpan.FromMilliseconds(250));
        while (await poll.WaitForNextTickAsync(token))
        {
            await clients.Refresh(token);
            if (await store.FindByClientIdAsync(clientId, token) is not null)
            {
                break;
            }
        }

        (await events.Append(id, new ClientRetired("spec", time.GetUtcNow()))).IsSuccess.ShouldBeTrue();
        await clients.Refresh(token);
        (await store.FindByClientIdAsync(clientId, token)).ShouldBeNull();
        (await store.FindByClientIdAsync(ClientDescriptors.CratisCli, token)).ShouldNotBeNull();
    }

    sealed class EmptyRegisteredScopes : IRegisteredScopes
    {
        public IReadOnlyList<ResourceScope> Scopes => [];

        public Task Refresh(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
