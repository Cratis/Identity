// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Authoring.Members;

/// <summary>
/// The operator recorded that a member belongs to a tenant of a product, whether or not they hold a role there. Recorded in the
/// stream of the product and never published: the product needs roles, not who is listed.
/// </summary>
/// <param name="Tenant">The tenant.</param>
/// <param name="Member">The member.</param>
[EventType("AccessControlMemberJoinedTenantRecorded")]
public record MemberJoinedTenantRecorded(TenantId Tenant, Member Member);
