// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.Events;
using Cratis.Identity.Clients;
using Cratis.Identity.Clients.Serving;
using Cratis.Identity.Configuration;
using Cratis.Identity.Contracts.Clients;
using Cratis.Identity.Contracts.Clients.Events;
using Cratis.Identity.Resources;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using OpenIddict.Abstractions;

namespace Cratis.Identity.Protocol.Stores.for_EventBackedApplications.given;

public class client_facts : Specification
{
    private protected const string CliId = "cratis-cli";
    private protected const string CliScope = "api:read";
    private protected const string ResourceIndicator = "https://api.example/";
    private protected const string Ipv4Callback = "http://127.0.0.1/callback";
    private protected const string Ipv6Callback = "http://[::1]/callback";
    private protected static readonly DateTimeOffset RegisteredAt = DateTimeOffset.UnixEpoch;

    private protected ClientRegistrationReducer Reducer;
    private protected EventContext Context;
    private protected ClientRegistration Active;

    void Establish()
    {
        Reducer = new();
        Context = EventContext.EmptyWithEventSourceId(Guid.Parse("e35389dd-435c-4e8b-91bb-84709dc1d842"));
        var configuration = new ClientConfiguration
        {
            ClientType = ClientType.Public,
            ApplicationType = ClientApplicationType.Native,
            DisplayName = new("Cratis CLI"),
            RequirePkce = true,
            ConsentType = ClientConsentType.Explicit,
            Endpoints = [ClientEndpoint.Authorization, ClientEndpoint.Token, ClientEndpoint.Revocation],
            GrantTypes = [ClientGrantType.AuthorizationCode, ClientGrantType.RefreshToken],
            ResponseTypes = [ClientResponseType.Code],
            Scopes = [CliScope],
            ResourceIndicators = [ResourceIndicator]
        };
        var registered = Reducer.On(configuration.Registered(new(CliId), RegisteredAt), null, Context);
        Active = ReplaceRedirects(registered, Ipv4Callback, Ipv6Callback);
    }

    private protected ClientRegistration ReplaceRedirects(ClientRegistration current, params string[] redirects) =>
        Reducer.On(new ClientRedirectUrisChanged(redirects), current, Context);

    private protected static IOpenIddictApplicationStore<ClientApplication> ConfiguredStore()
    {
        var options = Options.Create(new IdentityOptions
        {
            DeviceGrant = new() { Enabled = false },
            Resources = [new()
            {
                Audience = "api",
                Indicators = [ResourceIndicator],
                Scopes = [new() { Name = CliScope, Description = "Read API" }]
            }]
        });
        var resources = new ResourceCatalog(options);
        return new ConfigurationApplicationStore(new ConfigurationProtocolCatalog(new ClientDescriptors(resources, options), resources));
    }

    private protected static IOpenIddictApplicationStore<ClientApplication> StoreFor(ClientRegistration registration)
    {
        var catalog = Substitute.For<IProtocolCatalog>();
        var reserved = new HashSet<string?>(StringComparer.Ordinal);
        catalog.Applications.Returns(RegisteredClients.Serve([registration], reserved, NullLogger.Instance));
        return new ConfigurationApplicationStore(catalog);
    }

    private protected static Task<string?[]> ClientIdsAt(IOpenIddictApplicationStore<ClientApplication> store, string redirect) =>
        ClientIds(store, store.FindByRedirectUriAsync(redirect, TestContext.Current.CancellationToken));

    private protected static async Task<string?[]> ClientIds(IOpenIddictApplicationStore<ClientApplication> store, IAsyncEnumerable<ClientApplication> applications)
    {
        var token = TestContext.Current.CancellationToken;
        List<string?> clientIds = [];
        await foreach (var application in applications.WithCancellation(token))
        {
            clientIds.Add(await store.GetClientIdAsync(application, token));
        }

        return clientIds.ToArray();
    }
}
