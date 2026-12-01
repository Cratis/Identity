// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using System.Net;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Cratis.Chronicle;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.ReadModels;
using Cratis.Identity.Configuration;
using Cratis.Identity.Contracts.Clients.Events;
using Cratis.Identity.Hosting;
using Cratis.Identity.Resources;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using OpenIddict.Abstractions;
using static OpenIddict.Abstractions.OpenIddictConstants;
using static OpenIddict.Server.OpenIddictServerEvents;

namespace Cratis.Identity.Clients.Serving.for_RegisteredClients;

[PerFactSpecificationLifecycle]
public class when_authenticating_with_a_runtime_registration : Clients.given.client_commands
{
    const string Verifier = "synthetic-pkce-verifier-for-specs-only-0123456789abcdef";
    static readonly string _challenge = Base64UrlEncoder.Encode(SHA256.HashData(Encoding.ASCII.GetBytes(Verifier)));
    readonly IEventStore _eventStore = Substitute.For<IEventStore>();
    WebApplication _app;
    HttpClient _client;

    async Task Establish()
    {
        _active = _active with { SecretHash = _digester.Digest(Plaintext), LastAppliedSequenceNumber = 8UL };
        var other = _active with { Id = Guid.NewGuid(), ClientId = new("other-client") };
        var readModels = Substitute.For<IReadModels>();
        readModels.GetInstances<ClientRegistration>().Returns([_active, other]);
        EventType[] types = [EventTypeFor<ClientRegistered>(), EventTypeFor<ClientRedirectUrisChanged>(), EventTypeFor<ClientSecretRotated>(), EventTypeFor<ClientRetired>()];
        _eventStore.EventLog.GetTailSequenceNumber(_active.Id, filterEventTypes: Arg.Is<IEnumerable<EventType>>(filter => filter.SequenceEqual(types)))
            .Returns((EventSequenceNumber)8UL);
        _eventStore.EventLog.GetTailSequenceNumber(other.Id, filterEventTypes: Arg.Any<IEnumerable<EventType>>()).Returns((EventSequenceNumber)8UL);
        _eventStore.EventLog.GetFromSequenceNumber(EventSequenceNumber.First, filterEventTypes: Arg.Any<IEnumerable<EventType>>())
            .Returns(ImmutableList<AppendedEvent>.Empty);

        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddSingleton(_eventStore).AddSingleton(readModels).AddSingleton(_descriptors).AddSingleton(_digester)
            .AddSingleton<TimeProvider>(_clock).AddSingleton<IResourceCatalog>(new ResourceCatalog(Options.Create(new IdentityOptions())));
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddOpenIddict()
            .AddCore(core => core.UseConfigurationStores())
            .AddServer(server => server
                .SetAuthorizationEndpointUris("authorize").SetTokenEndpointUris("token").AllowAuthorizationCodeFlow()
                .DisableAuthorizationStorage().DisableTokenStorage().AddEphemeralEncryptionKey().AddEphemeralSigningKey()
                .AddEventHandler<HandleAuthorizationRequestContext>(handler => handler.UseInlineHandler(context =>
                {
                    context.SignIn(new ClaimsPrincipal(new ClaimsIdentity("spec")).SetClaim(Claims.Subject, "spec-account"));
                    return ValueTask.CompletedTask;
                }))
                .AddEventHandler<HandleTokenRequestContext>(handler => handler.UseInlineHandler(context =>
                {
                    context.SignIn(context.Principal!);
                    return ValueTask.CompletedTask;
                }))
                .UseAspNetCore());
        builder.Services.RemoveAll<IHostedService>();
        _app = builder.Build();
        _app.UseAuthentication();
        var token = TestContext.Current.CancellationToken;
        await _app.Services.GetRequiredService<IRegisteredClients>().Refresh(token);
        await _app.StartAsync(token);
        _client = _app.GetTestClient();
        _client.BaseAddress = new Uri("https://localhost/");
    }

    [Fact]
    async Task should_issue_a_token_with_one_tail_lookup_per_request_when_the_registration_is_current()
    {
        _eventStore.EventLog.ClearReceivedCalls();
        var code = await Authorize();
        _eventStore.EventLog.ReceivedCalls().Count().ShouldEqual(1);

        _eventStore.EventLog.ClearReceivedCalls();
        using var response = await Redeem(code);
        response.StatusCode.ShouldEqual(HttpStatusCode.OK);
        _eventStore.EventLog.ReceivedCalls().Count().ShouldEqual(1);
    }

    [Theory]
    [InlineData(typeof(ClientSecretRotated))]
    [InlineData(typeof(ClientRetired))]
    async Task should_refuse_the_old_secret_after_a_committed_change_without_waiting_for_a_refresh(Type change)
    {
        var code = await Authorize();
        AdvanceCommittedTail(change);
        await AssertRefused(code);
    }

    [Fact]
    async Task should_not_redirect_to_the_old_uri_after_a_committed_redirect_change()
    {
        await Authorize();
        AdvanceCommittedTail(typeof(ClientRedirectUrisChanged));
        using var response = await RequestAuthorization();
        response.StatusCode.ShouldEqual(HttpStatusCode.BadRequest);
        response.Headers.Location.ShouldBeNull();
    }

    [Fact]
    async Task should_refuse_authentication_when_the_committed_tail_cannot_be_read()
    {
        var code = await Authorize();
        _eventStore.EventLog.GetTailSequenceNumber(_active.Id, filterEventTypes: Arg.Any<IEnumerable<EventType>>())
            .Returns(_ => Task.FromException<EventSequenceNumber>(new InvalidOperationException()));
        await AssertRefused(code);
    }

    void AdvanceCommittedTail(Type change)
    {
        var changed = _eventStore.EventTypes.GetEventTypeFor(change);
        _eventStore.EventLog.GetTailSequenceNumber(_active.Id, filterEventTypes: Arg.Is<IEnumerable<EventType>>(types => types.Contains(changed)))
            .Returns((EventSequenceNumber)9UL);
        _eventStore.EventLog.ClearReceivedCalls();
    }

    async Task AssertRefused(string code)
    {
        using var response = await Redeem(code);
        var token = TestContext.Current.CancellationToken;
        await using var stream = await response.Content.ReadAsStreamAsync(token);
        using var body = await JsonDocument.ParseAsync(stream, cancellationToken: token);
        body.RootElement.GetProperty(Parameters.Error).GetString().ShouldEqual(Errors.InvalidClient);
    }

    EventType EventTypeFor<T>()
    {
        var type = new EventType(typeof(T).Name, 1);
        _eventStore.EventTypes.GetEventTypeFor(typeof(T)).Returns(type);
        return type;
    }

    Task<HttpResponseMessage> RequestAuthorization()
    {
        var url = QueryHelpers.AddQueryString("/authorize", new Dictionary<string, string?>
        {
            [Parameters.ClientId] = _active.ClientId!.Value,
            [Parameters.RedirectUri] = _configuration.RedirectUris.Single(),
            [Parameters.ResponseType] = ResponseTypes.Code,
            [Parameters.CodeChallenge] = _challenge,
            [Parameters.CodeChallengeMethod] = CodeChallengeMethods.Sha256
        });
        return _client.GetAsync(url, TestContext.Current.CancellationToken);
    }

    async Task<string> Authorize()
    {
        using var response = await RequestAuthorization();
        response.StatusCode.ShouldEqual(HttpStatusCode.Redirect);
        return QueryHelpers.ParseQuery(response.Headers.Location!.Query)[Parameters.Code].ToString();
    }

    async Task<HttpResponseMessage> Redeem(string code)
    {
        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            [Parameters.ClientId] = _active.ClientId!.Value,
            [Parameters.ClientSecret] = Plaintext,
            [Parameters.RedirectUri] = _configuration.RedirectUris.Single(),
            [Parameters.GrantType] = GrantTypes.AuthorizationCode,
            [Parameters.Code] = code,
            [Parameters.CodeVerifier] = Verifier
        });
        return await _client.PostAsync("/token", form, TestContext.Current.CancellationToken);
    }

    async Task Destroy()
    {
        _client?.Dispose();
        if (_app is not null)
        {
            await _app.DisposeAsync();
        }
    }
}
