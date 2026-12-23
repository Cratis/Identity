// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle;
using Cratis.DependencyInjection;
using Cratis.Identity.DPoP;
using Cratis.Identity.given;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using OpenIddict.Server;
using static OpenIddict.Server.OpenIddictServerEvents;

namespace Cratis.Identity.for_DPoP;

public class when_resolving_server_handlers_with_convention_bindings : Specification
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void should_resolve_every_handler_without_implicitly_enabling_dpop(bool enabled)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = Environments.Development });
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Identity:Issuer"] = "https://identity.example/",
            ["Cratis:Arc:TrustForwardedIdentityHeaders"] = "true",
            ["Cratis:Arc:ForwardedIdentity:Enabled"] = "true",
            ["Cratis:Arc:ForwardedIdentity:Audience"] = "identity",
            ["Cratis:Arc:ForwardedIdentity:Keys:0:KeyId"] = "spec",
            ["Cratis:Arc:ForwardedIdentity:Keys:0:SecretBase64"] = "c3BlYy1vbmx5LWZvcndhcmRlZC1pZGVudGl0eS1rZXktMDAwMDAwMA==",
            ["Identity:DPoP:Enabled"] = enabled.ToString(),
            ["Identity:DPoP:PublicTokenEndpoint"] = "https://identity.example/connect/token"
        });
        builder.Services.AddBindingsByConvention().AddSelfBindings();
        builder.Services.AddSingleton(Substitute.For<IChronicleClient>());
        builder.Services.TrustForwardedIdentity();
        builder.AddCratisIdentity();
        using var provider = builder.Services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
        using var scope = provider.CreateScope();
        var services = scope.ServiceProvider;
        var handlers = services.GetRequiredService<IOptions<OpenIddictServerOptions>>().Value.Handlers;

        handlers.Count.ShouldBeGreaterThan(0);
        handlers.Count(handler => handler.ServiceDescriptor.ServiceType.Namespace == typeof(DPoPAdmission).Namespace).ShouldEqual(enabled ? 6 : 0);
        (services.GetService<DPoPAdmission>() is not null).ShouldEqual(enabled);
        handlers.Contains(ValidateDPoPProof.ExchangeDescriptor).ShouldEqual(enabled);
        handlers.Contains(AttachExchangeDPoPConfirmation.Descriptor).ShouldEqual(enabled);
        foreach (var handler in handlers)
        {
            services.GetRequiredService(handler.ServiceDescriptor.ServiceType).ShouldNotBeNull();
        }
    }

    [Fact]
    void should_admit_exchange_proofs_during_token_request_validation_after_granted_scopes()
    {
        var descriptor = ValidateDPoPProof.ExchangeDescriptor;
        descriptor.ContextType.ShouldEqual(typeof(ValidateTokenRequestContext));
        descriptor.Order.ShouldBeGreaterThan(OpenIddictServerHandlers.Exchange.ValidateGrantedScopes.Descriptor.Order);
    }

    [Fact]
    void should_attach_exchange_confirmation_between_principal_preparation_and_token_generation()
    {
        var descriptor = AttachExchangeDPoPConfirmation.Descriptor;
        descriptor.ContextType.ShouldEqual(typeof(ProcessSignInContext));
        descriptor.Order.ShouldBeGreaterThan(OpenIddictServerHandlers.PrepareIssuedTokenPrincipal.Descriptor.Order);
        descriptor.Order.ShouldBeLessThan(OpenIddictServerHandlers.GenerateIssuedToken.Descriptor.Order);
    }
}
