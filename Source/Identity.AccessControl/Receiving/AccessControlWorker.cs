// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.Configuration;
using Microsoft.Extensions.Hosting;

namespace Cratis.Identity.AccessControl.Receiving;

/// <summary>
/// The background work of the receiving side, every <see cref="AccessControlOptions.PollingInterval"/>: makes sure each
/// configured product's store receives the decisions of its operators.
/// </summary>
/// <remarks>
/// The subscriptions and the inbox positions live in Chronicle, so a restart loses nothing. A product that fails is logged and
/// the next round tries again; the other products are not held up.
/// </remarks>
/// <param name="inbox">Records the operator's decisions.</param>
/// <param name="initialAccess">Records the places in tenants a product is given at deployment.</param>
/// <param name="options">The access control options.</param>
/// <param name="time">The clock.</param>
/// <param name="logger">The logger.</param>
public partial class AccessControlWorker(
    AccessControlInbox inbox,
    InitialAccess initialAccess,
    IOptionsMonitor<AccessControlOptions> options,
    TimeProvider time,
    ILogger<AccessControlWorker> logger) : BackgroundService
{
    /// <summary>
    /// Runs one round of the background work.
    /// </summary>
    /// <param name="cancellationToken">Stops the round when the host shuts down.</param>
    /// <returns>An awaitable task.</returns>
    public async Task RunOnce(CancellationToken cancellationToken = default)
    {
        foreach (var (name, product) in options.CurrentValue.Products)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (product.Product == Guid.Empty || string.IsNullOrWhiteSpace(product.EventStore))
            {
                NotConfigured(logger, name);
                continue;
            }

            try
            {
                await inbox.Connect(product).WaitAsync(cancellationToken);
                await initialAccess.Record(product).WaitAsync(cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                ProductFailed(logger, name, exception);
            }
        }
    }

    /// <inheritdoc/>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RunOnce(stoppingToken);
                await Task.Delay(options.CurrentValue.PollingInterval, time, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
        }
    }

    [LoggerMessage(LogLevel.Warning, "Access control product '{Name}' names no product id or event store; it is skipped")]
    static partial void NotConfigured(ILogger logger, string name);

    [LoggerMessage(LogLevel.Warning, "Connecting access control product '{Name}' failed; the next round tries again")]
    static partial void ProductFailed(ILogger logger, string name, Exception exception);
}
