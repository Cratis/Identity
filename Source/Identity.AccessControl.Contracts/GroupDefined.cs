// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.Events;

namespace Cratis.Identity.AccessControl.Contracts;

/// <summary>
/// Published by the operator when a group is defined in a tenant.
/// </summary>
/// <param name="Tenant">The tenant.</param>
/// <param name="Group">The group.</param>
/// <param name="Name">The name of the group.</param>
/// <param name="DecidedAt">When the operator decided; the newest decision about the group wins.</param>
/// <param name="DecidedBy">Who decided.</param>
[EventType("AccessControlGroupDefined"), Public]
public record GroupDefined(TenantId Tenant, GroupId Group, GroupName Name, DateTimeOffset DecidedAt, Decider DecidedBy);
