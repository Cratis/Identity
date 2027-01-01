// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.EventSequences;
using Cratis.Identity.AccessControl.Configuration;

namespace Cratis.Identity.AccessControl.Receiving;

/// <summary>
/// Records the places in tenants a product is given at deployment (<see cref="AccessControlProductOptions.InitialAccess"/>).
/// </summary>
/// <param name="client">The Chronicle client for the event stores of the products.</param>
public class InitialAccess(ProductChronicle client)
{
    /// <summary>
    /// When an initial access is decided. It is the oldest moment there is, and the same every time, for two reasons: the newest
    /// decision about a member and role wins, so whatever an operator decides afterwards overrides the initial access, and the
    /// event is the same every time it is recorded, so recording it again under its key is a repeat and not a conflict.
    /// </summary>
    public static readonly DateTimeOffset DecidedAt = DateTimeOffset.UnixEpoch;

    /// <summary>
    /// The one who decided an initial access.
    /// </summary>
    public static readonly Decider Decider = new("cratis-identity", "Cratis Identity initial access", null);

    /// <summary>
    /// Makes the decisions, and the key that keeps each recorded once, of the initial access of a product.
    /// </summary>
    /// <param name="product">The product.</param>
    /// <returns>The complete entries, each with the decision and the key it is recorded under, once per tenant, member and role.</returns>
    public static IReadOnlyList<(TenantId Tenant, RoleAssignedToMemberReceived Decision, IdempotencyKey Key)> Decisions(AccessControlProductOptions product) =>
        [.. product.InitialAccess
            .Where(entry => entry?.IsComplete() == true)
            .Select(entry => (
                Tenant: new TenantId(entry.Tenant.Trim()),
                Member: new Member(entry.IdentityProvider.Trim(), entry.Subject.Trim()),
                Role: new RoleName(entry.Role.Trim())))
            .DistinctBy(entry => (entry.Tenant.Value, entry.Member.IdentityProvider, entry.Member.Subject, entry.Role.Value))
            .Select(entry => (
                entry.Tenant,
                new RoleAssignedToMemberReceived(new RoleAssignedToMember(entry.Tenant, entry.Member, entry.Role, DecidedAt, Decider)),
                new IdempotencyKey($"identity-initial-access:{product.Product:D}:{entry.Tenant.Value}:{entry.Member.IdentityProvider}:{entry.Member.Subject}:{entry.Role.Value}")))];

    /// <summary>
    /// Gets whether the initial access is recorded after an attempt to append it once. It is when it was appended, when the same
    /// decision was appended before, and when its key holds a decision that was recorded earlier with other content, which is how
    /// an earlier release recorded it (it decided it at the time it was recorded). The initial access is a baseline: what is
    /// recorded stays, and what an operator decides afterwards overrides it.
    /// </summary>
    /// <param name="result">The <see cref="AppendResult"/> of appending it once.</param>
    /// <returns>True when it is recorded.</returns>
    public static bool IsRecorded(AppendResult result) => result.IsSuccess || result.WasAlreadyAppended || result.IdempotencyConflicts.Any();

    /// <summary>
    /// Records the initial access of a product, unless it is already recorded.
    /// </summary>
    /// <param name="product">The product.</param>
    /// <returns>An awaitable task.</returns>
    /// <exception cref="InvalidOperationException">Thrown when an initial access could not be recorded.</exception>
    public async Task Record(AccessControlProductOptions product)
    {
        foreach (var (tenant, decision, key) in Decisions(product))
        {
            var store = await client.Client.GetEventStore(product.EventStore, new EventStoreNamespaceName(tenant.Value), RegistrationMode.EventTypesOnly);
            var result = await store.EventLog.AppendOnce(product.Product.ToString("D"), decision, key);
            if (!IsRecorded(result))
            {
                throw new InvalidOperationException($"The initial access of '{decision.Decision.Member.Subject}' in tenant '{tenant.Value}' was not recorded: outcome {result.Outcome}, {result.Errors.Count()} errors, {result.ConstraintViolations.Count()} constraint violations, concurrency violations {result.HasConcurrencyViolations}.");
            }
        }
    }
}
