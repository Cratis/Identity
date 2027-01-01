// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Receiving;

/// <summary>
/// The artifacts the client of the stores of the products registers: the decisions of access control and how a product records
/// them, and nothing else the host discovers.
/// </summary>
/// <remarks>
/// A host discovers every event type of every assembly it references, and Chronicle refuses an event type whose schema differs from
/// the registered one at the same generation. A host such as an application shares the event store with its product, so the events
/// that belong to the application (and to other components in it) must never be registered from here: a difference in any of them
/// would keep access control from connecting, and it owns none of them.
/// </remarks>
/// <param name="inner">The artifacts of the host.</param>
public sealed class AccessControlArtifacts(IClientArtifactsProvider inner) : IClientArtifactsProvider
{
    static readonly HashSet<Type> _eventTypes =
    [
        .. AccessControlInbox.Decisions,
        .. ReceivedDecisions.AboutTenants,
        .. ReceivedDecisions.AboutMachines,
        .. ReceivedDecisions.AboutProduct
    ];

    /// <inheritdoc/>
    public IEnumerable<Type> EventTypes => inner.EventTypes.Where(_eventTypes.Contains).ToArray();

    /// <inheritdoc/>
    public IEnumerable<Type> Projections => [];

    /// <inheritdoc/>
    public IEnumerable<Type> ModelBoundProjections => [];

    /// <inheritdoc/>
    public IEnumerable<Type> Reactors => [];

    /// <inheritdoc/>
    public IEnumerable<Type> ReadModelReactors => [];

    /// <inheritdoc/>
    public IEnumerable<Type> Reducers => [];

    /// <inheritdoc/>
    public IEnumerable<Type> ReactorMiddlewares => [];

    /// <inheritdoc/>
    public IEnumerable<Type> ComplianceForTypesProviders => inner.ComplianceForTypesProviders;

    /// <inheritdoc/>
    public IEnumerable<Type> ComplianceForPropertiesProviders => inner.ComplianceForPropertiesProviders;

    /// <inheritdoc/>
    public IEnumerable<Type> AdditionalEventInformationProviders => inner.AdditionalEventInformationProviders;

    /// <inheritdoc/>
    public IEnumerable<Type> ConstraintTypes => [];

    /// <inheritdoc/>
    public IEnumerable<Type> UniqueConstraints => [];

    /// <inheritdoc/>
    public IEnumerable<Type> UniqueEventTypeConstraints => [];

    /// <inheritdoc/>
    public IEnumerable<Type> RemoveConstraintEventTypes => [];

    /// <inheritdoc/>
    public IEnumerable<Type> EventTypeMigrators => [];

    /// <inheritdoc/>
    public IEnumerable<Type> EventSeeders => [];
}
