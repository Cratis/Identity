// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
using System.Collections.Concurrent;
using Cratis.Identity.Clients;
using Cratis.Identity.Clients.Serving;
using Microsoft.Extensions.Options;
using OpenIddict.Abstractions;
using OpenIddict.Core;

namespace Cratis.Identity.Protocol.Stores;

/// <summary>
/// The application manager, which verifies the secret of a client registered while Cratis Identity runs against the digests
/// its registration holds, after verifying that the served registration matches its committed tail.
/// A client the configuration declares is verified the way OpenIddict does.
/// </summary>
/// <typeparam name="TApplication">The application type.</typeparam>
/// <param name="cache">The application cache.</param>
/// <param name="logger">The logger.</param>
/// <param name="options">The core options.</param>
/// <param name="store">The application store.</param>
/// <param name="services">Resolves the runtime client verifier and, for confidential runtime clients, the secret digester.</param>
internal sealed class ClientApplicationManager<TApplication>(
    IOpenIddictApplicationCache<TApplication> cache,
    ILogger<OpenIddictApplicationManager<TApplication>> logger,
    IOptionsMonitor<OpenIddictCoreOptions> options,
    IOpenIddictApplicationStore<TApplication> store,
    IServiceProvider services) : OpenIddictApplicationManager<TApplication>(cache, logger, options, store)
    where TApplication : class
{
    /// <summary>Pins the exact verified row or refusal for repeated lookups within this HTTP request scope.</summary>
    readonly ConcurrentDictionary<string, Lazy<Task<TApplication?>>> _runtimeDecisions = new(StringComparer.Ordinal);

    /// <inheritdoc/>
    public override async ValueTask<TApplication?> FindByClientIdAsync(string identifier, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var request = services.GetService<IHttpContextAccessor>()?.HttpContext;
        if (request is not null && _runtimeDecisions.TryGetValue(identifier, out var decision))
        {
            return await decision.Value;
        }

        var application = await base.FindByClientIdAsync(identifier, cancellationToken);
        if (application is not ClientApplication { Registration: not null } runtime)
        {
            return application;
        }

        if (request is null)
        {
            return await VerifiedApplication(runtime, application, cancellationToken);
        }

        return await _runtimeDecisions.GetOrAdd(
            identifier,
            static (_, state) => new(() => state.Manager.VerifiedApplication(state.Runtime, state.Application, state.Cancellation)),
            (Manager: this, Runtime: runtime, Application: application, Cancellation: request.RequestAborted)).Value;
    }

    /// <inheritdoc/>
    public override ValueTask<bool> ValidateClientSecretAsync(TApplication application, string secret, CancellationToken cancellationToken = default)
    {
        if (application is not ClientApplication { Registration: { } registration })
        {
            return base.ValidateClientSecretAsync(application, secret, cancellationToken);
        }

        var digester = services.GetService(typeof(ClientSecretDigester)) as ClientSecretDigester;
        return ValueTask.FromResult(digester is not null && RegisteredClientSecrets.IsValid(registration, secret, digester, ((services.GetService(typeof(TimeProvider)) as TimeProvider) ?? TimeProvider.System).GetUtcNow()));
    }

    async Task<TApplication?> VerifiedApplication(ClientApplication runtime, TApplication application, CancellationToken cancellationToken) =>
        await services.GetRequiredService<IRegisteredClients>().Verify(runtime, cancellationToken) ? application : null;
}
