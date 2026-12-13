// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Holding;

/// <summary>
/// The newest decision about a member of a group.
/// </summary>
/// <param name="Group">The group.</param>
/// <param name="Member">The member.</param>
/// <param name="Decision">The newest decision.</param>
public record GroupMemberDecision(GroupId Group, Member Member, Decision Decision);
