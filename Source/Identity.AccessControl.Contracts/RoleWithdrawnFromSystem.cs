// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.Events;

namespace Cratis.Identity.AccessControl.Contracts;

/// <summary>
/// Published by the operator when a role is withdrawn from machine callers, at the system level (<see cref="ClientId.NotSet"/>) or from one named
/// client.
/// </summary>
/// <param name="Client">The client id of the machine caller; <see cref="ClientId.NotSet"/> (empty) for every machine caller.</param>
/// <param name="Role">The role.</param>
/// <param name="DecidedAt">When the operator decided; the newest decision about the client and role wins.</param>
/// <param name="DecidedBy">Who decided.</param>
[EventType("AccessControlRoleWithdrawnFromSystem"), Public]
public record RoleWithdrawnFromSystem(ClientId Client, RoleName Role, DateTimeOffset DecidedAt, Decider DecidedBy);
