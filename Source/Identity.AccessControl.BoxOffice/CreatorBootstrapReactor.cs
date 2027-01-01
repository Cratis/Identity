// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Globalization;
using Cratis.Chronicle;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.EventSequences;
using Cratis.Chronicle.Reactors;
using Cratis.Chronicle.ReadModels;
using Cratis.Identity.AccessControl.Authoring;
using Cratis.Identity.AccessControl.Authoring.Access;
using Cratis.Showrunner.BoxOffice.Contracts.Tenants;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Cratis.Identity.AccessControl.BoxOffice;

/// <summary>
/// Makes the creator of every tenant Box Office registers its first access administrator: observes
/// <see cref="TenantRegistered"/> in the outbox of each configured store and records <see cref="CreatorBootstrap"/>'s
/// decisions in the operator's store, under the product.
/// </summary>
/// <remarks>
/// Each decision is recorded once: its idempotency key is derived from the registration, so a redelivery records nothing.
/// The reactor is not replayable. A registration that is not addressed to a product is skipped.
/// </remarks>
/// <param name="client">The Chronicle client.</param>
/// <param name="services">The service provider, which the client of the stores is made from.</param>
/// <param name="chronicle">The Chronicle client options, which name the operator's store.</param>
/// <param name="options">The Box Office tenant source options.</param>
/// <param name="authoring">The authoring options: which environment's declaration says what the creator's role carries.</param>
/// <param name="logger">The logger.</param>
public partial class CreatorBootstrapReactor(
    IChronicleClient client,
    IServiceProvider services,
    IOptions<ChronicleClientOptions> chronicle,
    IOptions<AccessControlBoxOfficeOptions> options,
    IOptions<AccessControlAuthoringOptions> authoring,
    ILogger<CreatorBootstrapReactor> logger)
{
    readonly HashSet<string> _observed = [];
    readonly Lock _lock = new();
    readonly Lazy<IChronicleClient> _storeClient = new(() => new ForeignStoreChronicle(client, services, [typeof(TenantRegistered)]).Client);

    /// <summary>
    /// Gets the identity of the reactor on a store.
    /// </summary>
    /// <param name="store">The store whose outbox it observes.</param>
    /// <returns>The reactor id.</returns>
    public static ReactorId ReactorFor(string store) => new($"Cratis.Identity.AccessControl.BoxOffice.CreatorBootstrap.{store}");

    /// <summary>
    /// Observes the outbox of every configured store, unless it already does.
    /// </summary>
    /// <returns>An awaitable task.</returns>
    public async Task Connect()
    {
        if (!options.Value.BootstrapCreator)
        {
            return;
        }

        foreach (var store in options.Value.StoresOrDefault())
        {
            if (!Begin(store))
            {
                continue;
            }

            var eventStore = await _storeClient.Value.GetEventStore(store, EventStoreNamespaceName.Default, RegistrationMode.EventTypesOnly);
            await eventStore.Reactors.Register(ReactorFor(store), reactor => reactor
                .OnEventSequence(EventSequenceId.Outbox)
                .NotReplayable()
                .On<TenantRegistered>((registered, context) => Registered(registered, context)));
        }
    }

    /// <summary>
    /// Records the creator's roles for a registered tenant.
    /// </summary>
    /// <param name="registered">The registration.</param>
    /// <param name="context">The context of the registration.</param>
    /// <returns>An awaitable task.</returns>
    /// <exception cref="CreatorNotBootstrapped">The operator's store refused a decision; the registration is delivered again.</exception>
    public async Task Registered(TenantRegistered registered, EventContext context)
    {
        if (BoxOfficeTenants.ProductOf(context) is not { } product)
        {
            NotAddressed(logger, registered.TenantId.Value);
            return;
        }

        var eventStore = await client.GetEventStore(chronicle.Value.EventStore, EventStoreNamespaceName.Default);
        var key = new EventSourceId(product.ToString("D"));
        var access = ProductAccessReader.Of(await eventStore.ReadModels.GetInstanceById<ProductAccess?>(new ReadModelKey(key.Value)), product, authoring.Value);
        var index = 0;
        foreach (var decision in CreatorBootstrap.Decide(access, registered, context.Occurred))
        {
            var idempotencyKey = new IdempotencyKey($"access-control-creator-{context.EventStore.Value}-{context.SequenceNumber.Value.ToString(CultureInfo.InvariantCulture)}-{index++}");
            var result = await eventStore.EventLog.AppendOnce(key, decision, idempotencyKey, correlationId: context.CorrelationId);
            if (!result.IsSuccess && !result.WasAlreadyAppended)
            {
                throw new CreatorNotBootstrapped(registered.TenantId.Value, product);
            }
        }
    }

    [LoggerMessage(LogLevel.Warning, "Tenant '{Tenant}' was registered without naming its product; its creator is not made an access administrator")]
    static partial void NotAddressed(ILogger logger, string tenant);

    bool Begin(string store)
    {
        lock (_lock)
        {
            return _observed.Add(store);
        }
    }
}
