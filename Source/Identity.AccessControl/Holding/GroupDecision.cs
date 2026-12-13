// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Holding;

/// <summary>
/// The newest decisions about a group: whether it exists and its name.
/// </summary>
/// <param name="Group">The group.</param>
/// <param name="Name">The newest name.</param>
/// <param name="NamedAt">When the newest name was decided.</param>
/// <param name="Existence">The newest decision about whether the group exists.</param>
public record GroupDecision(GroupId Group, GroupName Name, DateTimeOffset NamedAt, Decision Existence);
