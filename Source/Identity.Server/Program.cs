// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Arc;
using Cratis.Chronicle;
using Cratis.Identity.AccessControl.Configuration;
using Cratis.Identity.AccessControl.Receiving;
using Cratis.Identity.Server;
using Microsoft.Extensions.Options;

// Cratis Identity: everything around authentication that an application needs, which is access control (who has a place in a tenant,
// which roles they hold, which tenants they may enter) answered to AuthProxy, and, when an issuer is configured, the OAuth issuer that
// lets assistants sign in. Access control is on when products are configured; the issuer is on when Identity:Issuer is set, and also
// when no product is, which is how the hosted-shared deployment has always been configured.
var builder = WebApplication.CreateBuilder(args);
var accessControl = AccessControlHosting.IsConfigured(builder.Configuration);
var issuer = AccessControlHosting.HostsIssuer(builder.Configuration);

if (accessControl)
{
    var failures = PerApplicationConfiguration.Validate(builder.Configuration, builder.Environment.IsDevelopment());
    if (failures.Count > 0)
    {
        await Console.Error.WriteLineAsync("Cratis Identity access control configuration is incomplete:");
        foreach (var failure in failures)
        {
            await Console.Error.WriteLineAsync($"- {failure}");
        }

        return 1;
    }
}

builder.AddCratisArc(options => options.GeneratedApis.SegmentsToSkipForRoute = 2);
if (issuer)
{
    builder.AddCratisChronicle(options => builder.Configuration.GetSection("Cratis:Chronicle").Bind(options), configure: NamedLikeTheProducts(builder.Configuration));

    // Arc's startup decision reads resolve the event store from the client options, not the ASP.NET Core options.
    builder.Services.Configure<ChronicleClientOptions>(builder.Configuration.GetSection("Cratis:Chronicle"));
    try
    {
        builder.AddCratisIdentity();
    }
    catch (OptionsValidationException exception)
    {
        await Console.Error.WriteLineAsync("Cratis Identity hosted-shared configuration is incomplete:");
        foreach (var failure in exception.Failures)
        {
            await Console.Error.WriteLineAsync($"- {failure}");
        }

        return 1;
    }

    HostedSharedHosting.AddProxyHeaders(builder);
}
else
{
    var eventStore = PerApplicationConfiguration.EventStoreOf(builder.Configuration);
    builder.Services.Configure<ChronicleClientOptions>(options => options.EventStore = eventStore);
    builder.AddCratisChronicle(
        options =>
        {
            options.EventStore = eventStore;
            options.ConnectionString = builder.Configuration[PerApplicationConfiguration.ChronicleConnectionString] ?? "chronicle://localhost:35000";
        },
        configure: NamedLikeTheProducts(builder.Configuration));
}

// When the host moves to another event store to change how its events are named, it copies the events of the old store once.
if (!string.IsNullOrWhiteSpace(builder.Configuration[EventStoreMigration.SourceKey]))
{
    builder.Services.AddHostedService<EventStoreMigration>();
}

// Always registered, as the reference host does: what access control serves answers for no product until one is configured, and
// its authorization policies exist in an issuer that has none.
AccessControlHosting.Add(builder);

var app = builder.Build();
if (issuer)
{
    app.UseForwardedHeaders();
    app.UseCratisIdentity();
    app.MapCratisIdentity(options => options.MapSignOut = true);
    AccessControlHosting.Map(app);
    app.MapGet("/healthz", () => Results.Text("ok"));
    HostedSharedHosting.MapReadiness(app);
}
else
{
    app.UseRouting();
    app.UseAuthentication();
    AccessControlHosting.Map(app);
    app.MapGet("/healthz", () => Results.Text("ok"));

    // Nothing is recovered here, so the host is ready when it is up.
    app.MapGet("/readyz", () => Results.Text("Healthy"));
}

app.UseCratisArc();
app.UseCratisChronicle();
await app.RunAsync();
return 0;

// The products of Cratis name the properties of their events and read models in camelCase, and so does Chronicle's guidance. A host
// whose event stores already hold events under Chronicle's default naming keeps it until the stores are migrated, because Chronicle
// refuses an event type registered again with a schema that differs.
static Action<IChronicleBuilder> NamedLikeTheProducts(IConfiguration configuration) => chronicle =>
{
    if (string.Equals(configuration["Identity:Application:NamingPolicy"], "camelCase", StringComparison.OrdinalIgnoreCase))
    {
        chronicle.WithCamelCaseNamingPolicy();
    }
};
