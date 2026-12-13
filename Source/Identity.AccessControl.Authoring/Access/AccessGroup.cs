// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Authoring.Access;

/// <summary>
/// Represents a group defined in a tenant.
/// </summary>
/// <param name="Tenant">The tenant.</param>
/// <param name="Group">The group.</param>
/// <param name="Name">The name of the group.</param>
public record AccessGroup(TenantId Tenant, GroupId Group, GroupName Name);
