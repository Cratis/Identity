// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.Events;

namespace Cratis.Identity.AccessControl.Contracts;

/// <summary>
/// Published by the operator when a role is withdrawn from a group of a tenant.
/// </summary>
/// <param name="Tenant">The tenant.</param>
/// <param name="Group">The group.</param>
/// <param name="Role">The role.</param>
/// <param name="DecidedAt">When the operator decided; the newest decision about the group and role wins.</param>
/// <param name="DecidedBy">Who decided.</param>
[EventType("AccessControlRoleWithdrawnFromGroup"), Public]
public record RoleWithdrawnFromGroup(TenantId Tenant, GroupId Group, RoleName Role, DateTimeOffset DecidedAt, Decider DecidedBy);
