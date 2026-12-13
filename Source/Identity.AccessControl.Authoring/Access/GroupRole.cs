// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Authoring.Access;

/// <summary>
/// Represents a role a group of a tenant holds.
/// </summary>
/// <param name="Tenant">The tenant.</param>
/// <param name="Group">The group.</param>
/// <param name="Role">The role.</param>
public record GroupRole(TenantId Tenant, GroupId Group, RoleName Role);
