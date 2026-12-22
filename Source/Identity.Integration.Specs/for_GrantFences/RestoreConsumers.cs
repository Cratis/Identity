// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Globalization;
using System.Text;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using DotNet.Testcontainers.Networks;
using MongoDB.Driver;
using Testcontainers.MongoDb;

namespace Cratis.Identity.Integration.for_GrantFences;

/// <summary>Dedicated consumer databases that can be restored while the real Chronicle kernel is stopped.</summary>
internal sealed class RestoreConsumers : IAsyncDisposable
{
    const string MongoImage = "mongo:8.0.14";
    const string ChronicleStorageAlias = "chronicle-storage";
    const int ChroniclePort = 35000;
    const int MongoPort = 27017;
    const string Archive = "/tmp/consumer-before-revoke.archive";
    const string ToolConfig = "/tmp/consumer-mongo-tools.yml";

    readonly INetwork _network = new NetworkBuilder().Build();
    IContainer? _kernel;

    internal RestoreConsumers() => ChronicleStorage = new MongoDbBuilder(MongoImage).WithReplicaSet()
        .WithNetwork(_network).WithNetworkAliases(ChronicleStorageAlias).Build();

    internal MongoDbContainer ChronicleStorage { get; }

    internal MongoDbContainer Operational { get; } = new MongoDbBuilder(MongoImage).WithReplicaSet().Build();

    internal MongoDbContainer FenceLog { get; } = new MongoDbBuilder(MongoImage).WithReplicaSet().Build();

    internal string ChronicleConnectionString => $"chronicle://{_kernel.Hostname}:{_kernel.GetMappedPublicPort(ChroniclePort)}?skipTlsValidation=true";

    internal async Task Start(CancellationToken cancellationToken)
    {
        await _network.CreateAsync(cancellationToken);
        await Task.WhenAll(Operational.StartAsync(cancellationToken), FenceLog.StartAsync(cancellationToken), ChronicleStorage.StartAsync(cancellationToken));
        _kernel = new ContainerBuilder(Environment.GetEnvironmentVariable("IDENTITY_CHRONICLE_IMAGE") ?? "cratis/chronicle:19.214.1-development")
            .WithNetwork(_network)
            .WithEnvironment("Cratis__Chronicle__Storage__ConnectionDetails", MongoUri(ChronicleStorage, ChronicleStorageAlias))
            .WithPortBinding(ChroniclePort, true)
            .WithCreateParameterModifier(parameters =>
            {
                parameters.HostConfig.Sysctls ??= new Dictionary<string, string>(StringComparer.Ordinal);
                parameters.HostConfig.Sysctls["net.ipv4.ip_local_reserved_ports"] = ChroniclePort.ToString(CultureInfo.InvariantCulture);
                foreach (var binding in parameters.HostConfig.PortBindings[$"{ChroniclePort}/tcp"])
                {
                    binding.HostIP = "127.0.0.1";
                }
            })
            .WithWaitStrategy(Wait.ForUnixContainer().UntilInternalTcpPortIsAvailable(ChroniclePort, wait => wait.WithTimeout(TimeSpan.FromMinutes(2))))
            .Build();
        await StartChronicle(cancellationToken);
    }

    internal Task StopChronicle(CancellationToken cancellationToken) => _kernel.StopAsync(cancellationToken);

    internal async Task StartChronicle(CancellationToken cancellationToken)
    {
        await _kernel.StartAsync(cancellationToken);
#pragma warning disable MA0039 // The loopback development kernel has a self-signed certificate.
        using var handler = new HttpClientHandler
        {
            CheckCertificateRevocationList = true,
            ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
        };
#pragma warning restore MA0039
        using var http = new HttpClient(handler);
        var endpoint = new Uri($"https://{_kernel.Hostname}:{_kernel.GetMappedPublicPort(ChroniclePort)}/connect/token");
        while (true)
        {
            using var form = new FormUrlEncodedContent([]);
            using var response = await http.PostAsync(endpoint, form, cancellationToken);
            if (response.StatusCode != HttpStatusCode.ServiceUnavailable)
            {
                return;
            }

            await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken);
        }
    }

    internal Task Snapshot(CancellationToken cancellationToken) =>
        Task.WhenAll(Snapshot(Operational, cancellationToken), Snapshot(ChronicleStorage, cancellationToken));

    internal Task Restore(CancellationToken cancellationToken) =>
        Task.WhenAll(Restore(Operational, cancellationToken), Restore(ChronicleStorage, cancellationToken));

    public async ValueTask DisposeAsync()
    {
        var failures = new List<Exception>();
        try
        {
            if (_kernel is not null)
            {
                await _kernel.DisposeAsync();
            }
        }
        catch (Exception exception)
        {
            failures.Add(exception);
        }

        foreach (var container in new[] { Operational, FenceLog, ChronicleStorage })
        {
            try
            {
                await container.DisposeAsync();
            }
            catch (Exception exception)
            {
                failures.Add(exception);
            }
        }

        try
        {
            await _network.DisposeAsync();
        }
        catch (Exception exception)
        {
            failures.Add(exception);
        }

        if (failures.Count > 0)
        {
            throw new AggregateException("Disposing the restore consumers failed.", failures);
        }
    }

    static string MongoUri(MongoDbContainer mongo, string host) => new MongoUrlBuilder(mongo.GetConnectionString())
    {
        Server = new MongoServerAddress(host, MongoPort),
        DirectConnection = true
    }.ToMongoUrl().Url;

    static async Task Snapshot(MongoDbContainer mongo, CancellationToken cancellationToken)
    {
        var config = Encoding.UTF8.GetBytes($"uri: {JsonSerializer.Serialize(MongoUri(mongo, "127.0.0.1"))}\n");
        await mongo.CopyAsync(config, ToolConfig, fileMode: DotNet.Testcontainers.Configurations.UnixFileModes.UserRead, ct: cancellationToken);
        await RunMongoTool(mongo, ["mongodump", $"--config={ToolConfig}", $"--archive={Archive}"], cancellationToken);
    }

    static async Task Restore(MongoDbContainer mongo, CancellationToken cancellationToken)
    {
        // --drop alone leaves collections that were created after the backup. The two deployments are owned by this spec.
        using var client = new MongoClient(mongo.GetConnectionString());
        using var databases = await client.ListDatabaseNamesAsync(cancellationToken);
        foreach (var database in await databases.ToListAsync(cancellationToken))
        {
            if (database is not ("admin" or "config" or "local"))
            {
                await client.DropDatabaseAsync(database, cancellationToken);
            }
        }

        await RunMongoTool(mongo, ["mongorestore", $"--config={ToolConfig}", $"--archive={Archive}", "--nsExclude=admin.*", "--nsExclude=config.*", "--nsExclude=local.*", "--stopOnError"], cancellationToken);
    }

    static async Task RunMongoTool(MongoDbContainer mongo, string[] command, CancellationToken cancellationToken)
    {
        var result = await mongo.ExecAsync(command, cancellationToken);
        if (result.ExitCode != 0)
        {
            throw new InvalidOperationException($"{command[0]} failed in a consumer container (exit code {result.ExitCode}).");
        }
    }
}
