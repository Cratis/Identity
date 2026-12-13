// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Holding;

/// <summary>
/// The newest decision about a role of machine callers.
/// </summary>
/// <param name="Client">The client; empty for every machine caller.</param>
/// <param name="Role">The role.</param>
/// <param name="Decision">The newest decision.</param>
public record MachineRoleDecision(ClientId Client, RoleName Role, Decision Decision);
