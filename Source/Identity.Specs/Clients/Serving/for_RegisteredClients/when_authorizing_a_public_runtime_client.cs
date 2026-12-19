// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Contracts.Clients;
using Cratis.Identity.Protocol.Stores;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using OpenIddict.Abstractions;
using OpenIddict.Server;
using static OpenIddict.Abstractions.OpenIddictConstants;
using static OpenIddict.Server.OpenIddictServerEvents;

namespace Cratis.Identity.Clients.Serving.for_RegisteredClients;

public class when_authorizing_a_public_runtime_client : for_TokenRateLimitMiddleware.given.an_identity_host
{
    const string ClientId = "runtime-client";
    const string Callback = "http://127.0.0.1/callback";
    const string CallbackWithPort = "http://127.0.0.1:49152/callback";
    const string Challenge = "0123456789abcdefghijklmnopqrstuvwxyzABCDEFA";
    bool _validRequestRejected;

    void Establish()
    {
        RegisterIdentity();
        var registration = new ClientRegistration(Guid.NewGuid())
        {
            ClientId = new(ClientId),
            Configuration = new()
            {
                ApplicationType = ClientApplicationType.Native,
                Endpoints = [ClientEndpoint.Authorization, ClientEndpoint.Token],
                GrantTypes = [ClientGrantType.AuthorizationCode],
                ResponseTypes = [ClientResponseType.Code],
                RedirectUris = [Callback]
            }
        };
        var application = new ClientApplication(RegisteredClientDescriptors.For(registration), registration);
        var registered = Substitute.For<IRegisteredClients>();
        registered.Applications.Returns([application]);
        registered.Verify(application, Arg.Any<CancellationToken>()).Returns(true);
        Builder.Services.AddSingleton(registered);
        App = Builder.Build();
    }

    async Task Because() => _validRequestRejected = (await Validate(CallbackWithPort, CodeChallengeMethods.Sha256)).IsRejected;

    [Fact]
    void should_accept_s256_at_the_exact_path_on_a_client_selected_loopback_port() => _validRequestRejected.ShouldBeFalse();

    [Theory]
    [InlineData(CallbackWithPort, CodeChallengeMethods.Plain)]
    [InlineData("http://127.0.0.1:49152/wrong-path", CodeChallengeMethods.Sha256)]
    async Task should_refuse_authorization_outside_the_clients_pkce_or_redirect_policy(string redirect, string method)
    {
        var result = await Validate(redirect, method);
        result.IsRejected.ShouldBeTrue();
        result.Error.ShouldEqual(Errors.InvalidRequest);
    }

    async Task<ValidateAuthorizationRequestContext> Validate(string redirect, string method)
    {
        await using var scope = App.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var context = new ValidateAuthorizationRequestContext(new OpenIddictServerTransaction
        {
            Logger = NullLogger.Instance,
            Options = services.GetRequiredService<IOptionsMonitor<OpenIddictServerOptions>>().CurrentValue,
            Request = new OpenIddictRequest
            {
                ClientId = ClientId,
                RedirectUri = redirect,
                ResponseType = ResponseTypes.Code,
                CodeChallenge = Challenge,
                CodeChallengeMethod = method
            },
            Response = new OpenIddictResponse(),
            EndpointType = OpenIddictServerEndpointType.Authorization,
            BaseUri = new Uri("https://localhost/"),
            RequestUri = new Uri("https://localhost/connect/authorize")
        });
        await services.GetRequiredService<IOpenIddictServerDispatcher>().DispatchAsync(context);
        return context;
    }
}
