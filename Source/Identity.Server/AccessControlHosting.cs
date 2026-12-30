// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.Ante;
using Cratis.Identity.AccessControl.Authoring;
using Cratis.Identity.AccessControl.Configuration;

namespace Cratis.Identity.Server;

/// <summary>
/// Hosts access control beside, or without, the issuer: who has a place in a tenant, which roles they hold and which tenants they may
/// enter, answered to AuthProxy, with what the operator decides received over Chronicle.
/// </summary>
internal static class AccessControlHosting
{
    const string Products = "Identity:AccessControl:Products";
    const string IssuerSetting = "Identity:Issuer";

    /// <summary>Gets whether the host answers for any product.</summary>
    /// <param name="configuration">The configuration.</param>
    /// <returns><see langword="true"/> when at least one product is configured.</returns>
    internal static bool IsConfigured(IConfiguration configuration) => configuration.GetSection(Products).GetChildren().Any();

    /// <summary>Gets whether the host issues tokens: when it has an issuer, or when it has no products to answer for instead.</summary>
    /// <param name="configuration">The configuration.</param>
    /// <returns><see langword="true"/> when the issuer is hosted.</returns>
    internal static bool HostsIssuer(IConfiguration configuration) =>
        !string.IsNullOrWhiteSpace(configuration[IssuerSetting]) || !IsConfigured(configuration);

    /// <summary>Registers access control.</summary>
    /// <param name="builder">The host builder.</param>
    internal static void Add(WebApplicationBuilder builder)
    {
        // The authoring commands protect their decisions, which needs the command-aware Chronicle decision reader.
        builder.Services.AddCommandAwareDecisionReads();
        builder.Services.AddCratisIdentityAccessControl(builder.Configuration);
        var products = builder.Configuration.GetSection(Products).GetChildren()
            .Select(product => product.Get<AccessControlProductOptions>() ?? new())
            .ToArray();
        builder.Services.AddAccessControlAuthoring(authoring =>
        {
            authoring.DeclarationStores = [.. products.Select(product => product.EventStore).Where(store => !string.IsNullOrWhiteSpace(store))];
            foreach (var product in products.Where(product => product.Product != Guid.Empty))
            {
                authoring.Environments[product.Product] = product.EnvironmentOrDefault();
            }
        });

        var lobbies = builder.Configuration.GetSection("Identity:AccessControl:Ante:Lobbies").Get<AnteLobby[]>() ?? [];
        if (lobbies.Length > 0)
        {
            builder.Services.AddAccessControlAnte(ante =>
            {
                foreach (var lobby in lobbies)
                {
                    ante.Lobbies.Add(lobby);
                }
            });
        }

        // Operating from the shell is for the subjects the deployment names, and for nobody when it names none.
        var accessControl = builder.Configuration.GetSection(AccessControlOptions.Section).Get<AccessControlOptions>() ?? new();
        builder.Services.AddAuthorizationBuilder().AddPolicy(
            AccessControlPolicies.Operate,
            policy => policy.RequireAuthenticatedUser().RequireAssertion(context => AccessControlServiceCollectionExtensions.IsOperator(context.User, accessControl)));
    }

    /// <summary>Maps what access control answers.</summary>
    /// <param name="app">The host application.</param>
    internal static void Map(WebApplication app)
    {
        app.MapCratisIdentityAccessControl();
        app.MapCratisIdentityAccessControlShell();
    }
}
