// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Holding;

/// <summary>
/// The newest decision about a role of a member.
/// </summary>
/// <param name="Member">The member.</param>
/// <param name="Role">The role.</param>
/// <param name="Decision">The newest decision.</param>
public record MemberRoleDecision(Member Member, RoleName Role, Decision Decision);
