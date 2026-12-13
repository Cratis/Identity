// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Cratis.Identity.AccessControl.BoxOffice;

/// <summary>
/// Connects <see cref="CreatorBootstrapReactor"/> once the host has started, and again every minute until it is connected.
/// </summary>
/// <param name="bootstrap">The creator bootstrap.</param>
/// <param name="time">The clock.</param>
/// <param name="logger">The logger.</param>
public partial class AccessControlBoxOfficeWorker(CreatorBootstrapReactor bootstrap, TimeProvider time, ILogger<AccessControlBoxOfficeWorker> logger) : BackgroundService
{
    /// <inheritdoc/>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await bootstrap.Connect().WaitAsync(stoppingToken);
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

    [LoggerMessage(LogLevel.Warning, "Observing Box Office's tenant registrations failed; it is tried again in a minute")]
    static partial void ConnectFailed(ILogger logger, Exception exception);
}
