// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Authoring.Access;

/// <summary>
/// Represents a member the operator recorded as belonging to a tenant, whether or not they hold a role there.
/// </summary>
/// <param name="Tenant">The tenant.</param>
/// <param name="Member">The member.</param>
public record KnownMember(TenantId Tenant, Member Member);
