// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Authoring.Decisions;

/// <summary>
/// The operator decided <see cref="RoleWithdrawnFromMember"/>: recorded in the operator's event log, under the product, and published
/// to the product's outbox as the public event it carries.
/// </summary>
/// <param name="Decision">The public decision.</param>
[EventType("AccessControlRoleWithdrawnFromMemberDecided")]
public record RoleWithdrawnFromMemberDecided(RoleWithdrawnFromMember Decision);
