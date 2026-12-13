// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.Receiving;

namespace Cratis.Identity.AccessControl.Holding;

/// <summary>
/// What the operator decided about the roles of machine callers of a product, as the product received it: kept in the
/// product's event store, in the default namespace, under the product, and folded from them. The newest decision per client and role wins; when
/// two carry the same time, the one recorded last wins.
/// </summary>
/// <param name="Product">The product.</param>
/// <param name="Roles">The newest decision per client and role.</param>
public record MachineAccess(string Product, IEnumerable<MachineRoleDecision> Roles)
{
    /// <summary>
    /// Gets the roles a machine caller holds: what every machine caller holds and what its client holds.
    /// </summary>
    /// <param name="client">The client id of the caller.</param>
    /// <returns>The roles held, before expansion.</returns>
    public IEnumerable<RoleName> HeldBy(ClientId client) =>
        Roles.Where(held => held.Decision.Holds && (string.IsNullOrEmpty(held.Client.Value) || held.Client == client))
            .Select(held => held.Role)
            .Distinct();

    /// <summary>
    /// Gets what machine callers of a product hold before any decision.
    /// </summary>
    /// <param name="product">The product.</param>
    /// <returns>The empty <see cref="MachineAccess"/>.</returns>
    public static MachineAccess Empty(string product) => new(product, []);

    /// <summary>
    /// Folds the decisions about machine callers, in the order they were recorded.
    /// </summary>
    /// <param name="product">The product.</param>
    /// <param name="decisions">The decisions, in the order they were recorded.</param>
    /// <returns>What is held.</returns>
    public static MachineAccess Of(string product, IEnumerable<object> decisions) =>
        decisions.Aggregate(Empty(product), (state, decision) => state.Apply(decision));

    /// <summary>
    /// Applies one decision, unless a newer decision about the same client and role is recorded. Anything that is not a
    /// decision about machine callers changes nothing.
    /// </summary>
    /// <param name="decision">The decision, public or as recorded.</param>
    /// <returns>The next state.</returns>
    public MachineAccess Apply(object decision) => (ReceivedDecisions.PublicOf(decision) ?? decision) switch
    {
        RoleAssignedToSystem e => Decide(e.Client, e.Role, new(true, e.DecidedAt)),
        RoleWithdrawnFromSystem e => Decide(e.Client, e.Role, new(false, e.DecidedAt)),
        _ => this
    };

    MachineAccess Decide(ClientId? client, RoleName role, Decision decision)
    {
        var target = string.IsNullOrWhiteSpace(client?.Value) ? ClientId.NotSet : client;
        var existing = Roles.FirstOrDefault(held => held.Client == target && held.Role == role);
        if (existing?.Decision.IsReplacedBy(decision.DecidedAt) == false) return this;
        return this with { Roles = [.. Roles.Where(held => held != existing), new MachineRoleDecision(target, role, decision)] };
    }
}
