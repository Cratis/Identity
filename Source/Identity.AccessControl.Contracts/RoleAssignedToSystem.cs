// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.Events;

namespace Cratis.Identity.AccessControl.Contracts;

/// <summary>
/// Published by the operator when machine callers are given a role. With no client (<see cref="ClientId.NotSet"/>) it is the system level: every machine
/// caller holds the role. With a client it is the named-system level: that client holds the role, in addition to what the
/// system level gives.
/// </summary>
/// <param name="Client">The client id of the machine caller; <see cref="ClientId.NotSet"/> (empty) for every machine caller.</param>
/// <param name="Role">The role.</param>
/// <param name="DecidedAt">When the operator decided; the newest decision about the client and role wins.</param>
/// <param name="DecidedBy">Who decided.</param>
[EventType("AccessControlRoleAssignedToSystem"), Public]
public record RoleAssignedToSystem(ClientId Client, RoleName Role, DateTimeOffset DecidedAt, Decider DecidedBy);
