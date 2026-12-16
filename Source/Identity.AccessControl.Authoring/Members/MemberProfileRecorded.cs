// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Authoring.Members;

/// <summary>
/// The operator recorded how a member is shown: their name and email address. Recorded in a stream of its own per member and
/// product, so the personal data is protected and erased per person, and never published.
/// </summary>
/// <param name="Member">The member.</param>
/// <param name="Name">The name.</param>
/// <param name="Email">The email address.</param>
[EventType("AccessControlMemberProfileRecorded")]
public record MemberProfileRecorded(Member Member, MemberName Name, MemberEmail Email);
