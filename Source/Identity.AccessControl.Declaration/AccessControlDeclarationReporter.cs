// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Globalization;
using Cratis.Arc.Authorization;
using Cratis.Chronicle;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.EventSequences;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Cratis.Identity.AccessControl.Declaration;

/// <summary>
/// Reports what the product's Arc application declares about access to its outbox as <see cref="AccessControlDeclared"/>, once
/// per change. What was last reported for the environment is read back from the outbox, so a restart, a second instance or a
/// new build that declares the same reports nothing again.
/// </summary>
/// <param name="manifest">The <see cref="IAuthorizationManifest"/> of the application.</param>
/// <param name="options">The <see cref="AccessControlDeclarationOptions"/>.</param>
/// <param name="logger">The <see cref="ILogger{AccessControlDeclarationReporter}"/>.</param>
public class AccessControlDeclarationReporter(
    IAuthorizationManifest manifest,
    IOptions<AccessControlDeclarationOptions> options,
    ILogger<AccessControlDeclarationReporter> logger)
{
    /// <summary>
    /// Describes the manifest as the product reports it now.
    /// </summary>
    /// <returns>The declaration.</returns>
    public AccessControlDeclared Declaration() => AccessControlDeclarations.From(manifest.Current, options.Value.Environment);

    /// <summary>
    /// Reports the declaration to the outbox of the product's event store, unless the outbox already has it for the environment.
    /// </summary>
    /// <param name="eventStore">The product's event store.</param>
    /// <returns>What reporting came to.</returns>
    /// <exception cref="AccessControlDeclarationNotReported">The declaration could not be appended.</exception>
    public async Task<AccessControlDeclarationReport> Report(IEventStore eventStore)
    {
        var product = options.Value.Product;
        var declaration = Declaration();
        var outbox = eventStore.GetEventSequence(EventSequenceId.Outbox);
        var declared = eventStore.EventTypes.GetEventTypeFor(typeof(AccessControlDeclared));
        var reported = await outbox.GetForEventSourceIdAndEventTypes(new EventSourceId(product.ToString("D")), [declared]);
        var last = reported
            .Where(appended => appended.Content is AccessControlDeclared previous && string.Equals(previous.Environment, declaration.Environment, StringComparison.Ordinal))
            .MaxBy(appended => appended.Context.SequenceNumber.Value);

        if (last is null && AccessControlDeclarations.IsEmpty(declaration))
        {
            logger.NothingDeclared(product, declaration.Environment);
            return AccessControlDeclarationReport.NothingDeclared;
        }

        if (last?.Content is AccessControlDeclared lastDeclared && AccessControlDeclarations.AreSame(lastDeclared, declaration))
        {
            logger.DeclarationUnchanged(product, declaration.Environment);
            return AccessControlDeclarationReport.Unchanged;
        }

        var after = last?.Context.SequenceNumber.Value.ToString(CultureInfo.InvariantCulture) ?? "first";
        var key = new IdempotencyKey($"identity-access-control-declaration-{AccessControlDeclarations.Fingerprint(declaration)}-{after}");
        var result = await outbox.AppendOnce(new EventSourceId(product.ToString("D")), declaration, key);
        if (result.WasAlreadyAppended || result.HasIdempotencyConflicts)
        {
            // Another instance reported the same declaration over the same last one.
            logger.DeclarationUnchanged(product, declaration.Environment);
            return AccessControlDeclarationReport.Unchanged;
        }

        if (!result.IsSuccess)
        {
            throw new AccessControlDeclarationNotReported(product, result);
        }

        logger.DeclarationReported(product, declaration.Environment, declaration.Roles.Count, declaration.Operations.Count);
        return AccessControlDeclarationReport.Reported;
    }
}
