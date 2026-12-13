// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Cratis.Identity.AccessControl.Declaration;

/// <summary>
/// Reports the product's declaration when the host starts, in the background. It never holds the host back: when Chronicle
/// cannot be reached it tries again every <see cref="AccessControlDeclarationOptions.RetryInterval"/> until the declaration is
/// reported or known to be reported already.
/// </summary>
/// <param name="client">The <see cref="IChronicleClient"/>.</param>
/// <param name="reporter">The <see cref="AccessControlDeclarationReporter"/>.</param>
/// <param name="options">The <see cref="AccessControlDeclarationOptions"/>, which name the product's event store.</param>
/// <param name="time">The <see cref="TimeProvider"/>.</param>
/// <param name="logger">The <see cref="ILogger{AccessControlDeclarationService}"/>.</param>
public class AccessControlDeclarationService(
    IChronicleClient client,
    AccessControlDeclarationReporter reporter,
    IOptions<AccessControlDeclarationOptions> options,
    TimeProvider time,
    ILogger<AccessControlDeclarationService> logger) : BackgroundService
{
    /// <summary>
    /// Reports once.
    /// </summary>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>What reporting came to.</returns>
    public async Task<AccessControlDeclarationReport> RunOnce(CancellationToken cancellationToken = default)
    {
        var eventStore = await client.GetEventStore(options.Value.EventStore, EventStoreNamespaceName.Default).WaitAsync(cancellationToken);
        return await reporter.Report(eventStore).WaitAsync(cancellationToken);
    }

    /// <inheritdoc/>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Yield();
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RunOnce(stoppingToken);
                return;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                logger.ReportingFailed(exception);
            }

            try
            {
                await Task.Delay(options.Value.RetryInterval, time, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }
}
