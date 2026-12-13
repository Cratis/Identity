// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Authoring.Access;

/// <summary>
/// Represents a role a member of a tenant holds directly.
/// </summary>
/// <param name="Tenant">The tenant.</param>
/// <param name="Member">The member.</param>
/// <param name="Role">The role.</param>
public record MemberRole(TenantId Tenant, Member Member, RoleName Role);
