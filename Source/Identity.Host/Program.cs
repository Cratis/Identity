// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle;
using Cratis.Identity.AccessControl.Ante;
using Cratis.Identity.AccessControl.Authoring;
using Cratis.Identity.AccessControl.Configuration;

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseDefaultServiceProvider(options =>
{
    options.ValidateScopes = true;
    options.ValidateOnBuild = true;
});

builder.AddCratisArc(options => options.GeneratedApis.SegmentsToSkipForRoute = 2);

// Arc startup decision-read admission uses the client options, while requests use the ASP.NET Core options below.
builder.Services.Configure<ChronicleClientOptions>(options => options.EventStore = "Identity");
builder.AddCratisChronicle(options =>
{
    options.EventStore = "Identity";
    options.ConnectionString = builder.Configuration.GetConnectionString("chronicle") ?? builder.Configuration["Chronicle:ConnectionString"] ?? "chronicle://localhost:35000";
});

builder.AddCratisIdentity();

// Access control (Documentation/access-control): the role authority AuthProxy calls for the configured products, and the
// standalone operator shell at /access/ for products that no other operator (such as Cratis Direct) operates.
builder.Services.AddCratisIdentityAccessControl(builder.Configuration);
var accessControlProducts = builder.Configuration.GetSection("Identity:AccessControl:Products").GetChildren()
    .Select(product => product.Get<AccessControlProductOptions>() ?? new())
    .ToArray();
builder.Services.AddAccessControlAuthoring(authoring =>
{
    authoring.DeclarationStores = [.. accessControlProducts.Select(product => product.EventStore).Where(store => !string.IsNullOrWhiteSpace(store))];
    foreach (var product in accessControlProducts.Where(product => product.Product != Guid.Empty))
    {
        authoring.Environments[product.Product] = product.EnvironmentOrDefault();
    }
});

// Ante lobbies (Identity:AccessControl:Ante:Lobbies): when one is configured, people who accept an invitation become members with
// its roles, and the shell invites, revokes, sends again and lists invitations through it.
var anteLobbies = builder.Configuration.GetSection("Identity:AccessControl:Ante:Lobbies").Get<AnteLobby[]>() ?? [];
if (anteLobbies.Length > 0)
{
    builder.Services.AddAccessControlAnte(ante =>
    {
        foreach (var lobby in anteLobbies)
        {
            ante.Lobbies.Add(lobby);
        }
    });
}

// The operators configured in Identity:AccessControl:Operators decide about every tenant and the machine callers.
var accessControl = builder.Configuration.GetSection(AccessControlOptions.Section).Get<AccessControlOptions>() ?? new();
builder.Services.AddAuthorizationBuilder().AddPolicy(
    AccessControlPolicies.Operate,
    policy => policy.RequireAuthenticatedUser().RequireAssertion(context => AccessControlServiceCollectionExtensions.IsOperator(context.User, accessControl)));

var app = builder.Build();
app.UseCratisIdentity();
app.MapCratisIdentity(options => options.MapSignOut = true);
app.MapCratisIdentityAccessControl();
app.MapCratisIdentityAccessControlShell();
app.MapGet("/healthz", () => Results.Text("ok"));
app.UseCratisArc();
app.UseCratisChronicle();
await app.RunAsync();
