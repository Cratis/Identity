// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using Cratis.Arc.Authorization;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.EventSequences;
using Cratis.Chronicle.Testing.Events;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Cratis.Identity.AccessControl.Declaration.for_AccessControlDeclarationReporter.given;

/// <summary>
/// A product that starts against an in-process event store, which keeps what earlier starts reported.
/// </summary>
public class a_product_reporting : Specification
{
    protected static readonly Guid Product = Guid.Parse("6b1c1a43-4a0e-4c8a-9d55-3a1d2b8e7f10");
    protected EventStoreForTesting _eventStore;
    protected IImmutableList<AppendedEvent> _reported;

    /// <summary>
    /// Gets a manifest that declares Maintainer (carrying access administration) and operator-only Support, and a command that
    /// requires Maintainer.
    /// </summary>
    protected static AuthorizationManifest MaintainerAndSupport => Declares(
        [new RoleDeclaration("Maintainer", "Runs the workspace", [AccessControlRoles.AccessAdministrator]), new RoleDeclaration("Support", "Helps customers", OperatorOnly: true, SystemOwner: true)],
        [new OperationAuthorization(OperationAuthorization.CommandKind, "Ledger.Accounts.OpenAccount", ["Maintainer"], ["Ledger.Write"], ["ledger"], false)]);

    void Establish() => _eventStore = new();

    void Destroy() => _eventStore.Dispose();

    /// <summary>
    /// Describes what an application declares.
    /// </summary>
    /// <param name="roles">The roles, in this order.</param>
    /// <param name="operations">The operations, in this order.</param>
    /// <returns>The manifest.</returns>
    protected static AuthorizationManifest Declares(IReadOnlyList<RoleDeclaration> roles, IReadOnlyList<OperationAuthorization> operations) => new(roles, operations);

    /// <summary>
    /// Creates the reporter of a manifest, as one start of the product would.
    /// </summary>
    /// <param name="manifest">What the application declares.</param>
    /// <param name="environment">The environment reported from.</param>
    /// <returns>The reporter.</returns>
    protected static AccessControlDeclarationReporter ReporterFor(AuthorizationManifest manifest, string environment = "Production")
    {
        var authorization = Substitute.For<IAuthorizationManifest>();
        authorization.Current.Returns(manifest);
        return new(
            authorization,
            Options.Create(new AccessControlDeclarationOptions { Product = Product, Environment = environment }),
            NullLogger<AccessControlDeclarationReporter>.Instance);
    }

    /// <summary>
    /// Reads everything the product reported.
    /// </summary>
    /// <returns>An awaitable task.</returns>
    protected async Task ReadReported() =>
        _reported = await _eventStore.GetEventSequence(EventSequenceId.Outbox).GetFromSequenceNumber(EventSequenceNumber.First);

    /// <summary>
    /// Gets a declaration the product reported.
    /// </summary>
    /// <param name="index">Which one, in the order they were reported.</param>
    /// <returns>The declaration.</returns>
    protected AccessControlDeclared Declared(int index = 0) => (AccessControlDeclared)_reported[index].Content;
}
