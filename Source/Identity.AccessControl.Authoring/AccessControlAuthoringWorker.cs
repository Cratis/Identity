// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle;
using Cratis.Identity.AccessControl.Authoring.Declarations;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Cratis.Identity.AccessControl.Authoring;

/// <summary>
/// The background work of authoring, every <see cref="AccessControlAuthoringOptions.PollingInterval"/>: makes sure the
/// operator's store receives what the products declare.
/// </summary>
/// <remarks>
/// The subscriptions and the inbox positions live in Chronicle, so a restart loses nothing. A round that fails is logged and
/// the next round tries again.
/// </remarks>
/// <param name="client">The Chronicle client.</param>
/// <param name="chronicle">The Chronicle client options, which name the operator's store.</param>
/// <param name="declarations">Receives what the products declare.</param>
/// <param name="options">The authoring options.</param>
/// <param name="time">The clock.</param>
/// <param name="logger">The logger.</param>
public partial class AccessControlAuthoringWorker(
    IChronicleClient client,
    IOptions<ChronicleClientOptions> chronicle,
    DeclarationInbox declarations,
    IOptions<AccessControlAuthoringOptions> options,
    TimeProvider time,
    ILogger<AccessControlAuthoringWorker> logger) : BackgroundService
{
    /// <summary>
    /// Runs one round of the background work.
    /// </summary>
    /// <param name="cancellationToken">Stops the round when the host shuts down.</param>
    /// <returns>An awaitable task.</returns>
    public async Task RunOnce(CancellationToken cancellationToken = default)
    {
        if (options.Value.DeclarationStores.Count == 0)
        {
            return;
        }

        var eventStore = await client.GetEventStore(chronicle.Value.EventStore, EventStoreNamespaceName.Default).WaitAsync(cancellationToken);
        await declarations.Connect(eventStore);
    }

    /// <inheritdoc/>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RunOnce(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                RoundFailed(logger, exception);
            }

            try
            {
                await Task.Delay(options.Value.PollingInterval, time, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    [LoggerMessage(LogLevel.Warning, "A round of access control authoring's background work failed; the next round tries again")]
    static partial void RoundFailed(ILogger logger, Exception exception);
}
