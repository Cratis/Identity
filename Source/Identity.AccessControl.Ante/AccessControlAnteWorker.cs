// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Cratis.Identity.AccessControl.Ante;

/// <summary>
/// Connects <see cref="AcceptedInvitationsReactor"/> once the host has started, and again every minute.
/// </summary>
/// <param name="reactor">The reactor.</param>
/// <param name="time">The clock.</param>
/// <param name="logger">The logger.</param>
public partial class AccessControlAnteWorker(AcceptedInvitationsReactor reactor, TimeProvider time, ILogger<AccessControlAnteWorker> logger) : BackgroundService
{
    /// <inheritdoc/>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await reactor.Connect().WaitAsync(stoppingToken);
                await Task.Delay(TimeSpan.FromMinutes(1), time, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                ConnectFailed(logger, exception);
                await Task.Delay(TimeSpan.FromMinutes(1), time, stoppingToken).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            }
        }
    }

    [LoggerMessage(LogLevel.Warning, "Observing Ante's accepted invitations failed; it is tried again in a minute")]
    static partial void ConnectFailed(ILogger logger, Exception exception);
}
