// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
namespace Cratis.Identity.Clients.Serving;

/// <summary>
/// Refreshes registered clients on startup and on a schedule. A failed refresh cannot extend a snapshot's lifetime.
/// </summary>
/// <remarks>
/// It reads on a schedule instead of observing the registration events, because observers are limited to building read
/// models and publishing (see the observer architecture specification); serving clients is a read of what they built.
/// </remarks>
/// <param name="clients">The served clients.</param>
/// <param name="logger">The logger.</param>
internal sealed partial class RegisteredClientsRefresher(IRegisteredClients clients, ILogger<RegisteredClientsRefresher> logger) : BackgroundService
{
    /// <summary>How long registrations may be served from the start of a refresh.</summary>
    internal static readonly TimeSpan SnapshotLifetime = TimeSpan.FromSeconds(15);

    /// <summary>Refreshes before expiry so healthy reads can finish without interrupting service.</summary>
    static readonly TimeSpan _interval = TimeSpan.FromSeconds(10);

    /// <inheritdoc/>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(_interval);
        do
        {
            try
            {
                await clients.Refresh(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                RefreshFailed(logger, exception);
            }
        }
        while (await WaitForNext(timer, stoppingToken));
    }

    static async Task<bool> WaitForNext(PeriodicTimer timer, CancellationToken stoppingToken)
    {
        try
        {
            return await timer.WaitForNextTickAsync(stoppingToken);
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }

    [LoggerMessage(LogLevel.Warning, "The registered clients could not be refreshed; the previous snapshot expires on schedule")]
    static partial void RefreshFailed(ILogger logger, Exception exception);
}
