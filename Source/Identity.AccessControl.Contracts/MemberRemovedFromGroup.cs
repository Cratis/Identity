// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.Events;

namespace Cratis.Identity.AccessControl.Contracts;

/// <summary>
/// Published by the operator when a member is removed from a group of a tenant.
/// </summary>
/// <param name="Tenant">The tenant.</param>
/// <param name="Group">The group.</param>
/// <param name="Member">The member.</param>
/// <param name="DecidedAt">When the operator decided; the newest decision about the group and member wins.</param>
/// <param name="DecidedBy">Who decided.</param>
[EventType("AccessControlMemberRemovedFromGroup"), Public]
public record MemberRemovedFromGroup(TenantId Tenant, GroupId Group, Member Member, DateTimeOffset DecidedAt, Decider DecidedBy);
