// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Authoring.Systems;

/// <summary>
/// Withdraws a role from machine callers: every machine caller when no client is named, otherwise the named client. Only the
/// operator decides about machine callers. Withdrawing a role that is not held records nothing.
/// </summary>
/// <param name="Product">The product.</param>
/// <param name="Client">The client id; empty for every machine caller.</param>
/// <param name="Role">The role.</param>
[Command]
[Authorize(Policy = AccessControlPolicies.Operate)]
public record WithdrawRoleFromSystem(AccessControlProductId Product, ClientId Client, RoleName Role) : IAccessDecisionCommand
{
    /// <inheritdoc/>
    public EventSourceId GetEventSourceId() => new(Product.Value.ToString());

    /// <summary>
    /// Handles the command.
    /// </summary>
    /// <param name="access">What is held for the product, read fresh from the event log.</param>
    /// <param name="caller">Who decides.</param>
    /// <param name="options">The authoring options: which environment's declaration counts.</param>
    /// <returns>The decision.</returns>
    public async Task<AccessDecision> Handle(ProductAccess? access, IAccessControlCaller caller, IOptions<AccessControlAuthoringOptions> options) =>
        AccessDecisions.WithdrawRoleFromSystem(ProductAccessReader.Of(access, Product, options.Value), await caller.Current(), Client, Role);
}
