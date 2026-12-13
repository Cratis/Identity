// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.Events;

namespace Cratis.Identity.AccessControl.Contracts;

/// <summary>
/// Published by the operator when a role is withdrawn from a member of a tenant.
/// </summary>
/// <param name="Tenant">The tenant.</param>
/// <param name="Member">The member.</param>
/// <param name="Role">The role.</param>
/// <param name="DecidedAt">When the operator decided; the newest decision about the member and role wins.</param>
/// <param name="DecidedBy">Who decided.</param>
[EventType("AccessControlRoleWithdrawnFromMember"), Public]
public record RoleWithdrawnFromMember(TenantId Tenant, Member Member, RoleName Role, DateTimeOffset DecidedAt, Decider DecidedBy);
