// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle;
using Cratis.Identity.AccessControl.Ante;
using Cratis.Identity.AccessControl.Authoring;
using Cratis.Identity.AccessControl.Configuration;

// The per-application Cratis Identity: access control for the products of one application. It answers AuthProxy for the roles
// and the tenants of the person who signed in, receives what the operator decides, and lists the people who accept an invitation
// through the application's Ante. It issues no tokens and holds no realm keys; that is the hosted-shared server.
var builder = WebApplication.CreateBuilder(args);
builder.Host.UseDefaultServiceProvider(options => options.ValidateScopes = true);

var failures = PerApplicationConfiguration.Validate(builder.Configuration, builder.Environment.IsDevelopment());
if (failures.Count > 0)
{
    await Console.Error.WriteLineAsync("Cratis Identity per-application configuration is incomplete:");
    foreach (var failure in failures)
    {
        await Console.Error.WriteLineAsync($"- {failure}");
    }

    return 1;
}

var eventStore = PerApplicationConfiguration.EventStoreOf(builder.Configuration);
builder.AddCratisArc(options => options.GeneratedApis.SegmentsToSkipForRoute = 2);
builder.Services.Configure<ChronicleClientOptions>(options => options.EventStore = eventStore);
builder.AddCratisChronicle(options =>
{
    options.EventStore = eventStore;
    options.ConnectionString = builder.Configuration[PerApplicationConfiguration.ChronicleConnectionString] ?? "chronicle://localhost:35000";
});

// The authoring commands protect their decisions, which needs the command-aware Chronicle decision reader.
builder.Services.AddCommandAwareDecisionReads();
builder.Services.AddCratisIdentityAccessControl(builder.Configuration);
var products = builder.Configuration.GetSection("Identity:AccessControl:Products").GetChildren()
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

var app = builder.Build();
app.UseRouting();
app.UseAuthentication();
app.MapCratisIdentityAccessControl();
app.MapCratisIdentityAccessControlShell();
app.MapGet("/healthz", () => Results.Text("ok"));

// Nothing is recovered here, so the host is ready when it is up, and one probe path serves every deployment of the image.
app.MapGet("/readyz", () => Results.Text("Healthy"));
app.UseCratisArc();
app.UseCratisChronicle();
await app.RunAsync();
return 0;
