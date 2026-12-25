// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Authoring.Invitations;

/// <summary>
/// Describes who invites: the person the invitation says it is from.
/// </summary>
/// <param name="Member">The person who invites, or <see langword="null"/> when the operator invites.</param>
/// <param name="Name">The name to show, which the host knows; empty when it does not.</param>
/// <param name="Decider">Who decides, as recorded.</param>
public record InvitedBy(Member? Member, string Name, Decider Decider);
