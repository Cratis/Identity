// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Authoring.Members;

/// <summary>
/// The operator recorded that a member no longer belongs to a tenant of a product: they are no longer listed. Every role and
/// group membership they held was withdrawn by decisions recorded in the same step, so the product sees roles withdrawn and no
/// separate fact. Recorded in the stream of the product and never published. The access history keeps what was decided.
/// </summary>
/// <param name="Tenant">The tenant.</param>
/// <param name="Member">The member.</param>
[EventType("AccessControlMemberRemovedFromTenantRecorded")]
public record MemberRemovedFromTenantRecorded(TenantId Tenant, Member Member);
