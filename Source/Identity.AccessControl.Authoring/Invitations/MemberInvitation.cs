// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Authoring.Invitations;

/// <summary>
/// Describes who to invite into a tenant.
/// </summary>
/// <param name="Email">The email address of the person.</param>
/// <param name="Name">The name of the person; empty when not known.</param>
/// <param name="Roles">The roles they hold when they accept.</param>
public record MemberInvitation(string Email, string Name, IReadOnlyList<RoleName> Roles);
