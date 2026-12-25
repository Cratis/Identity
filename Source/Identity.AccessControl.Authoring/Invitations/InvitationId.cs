// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Concepts;

namespace Cratis.Identity.AccessControl.Authoring.Invitations;

/// <summary>
/// Identifies an invitation to a tenant.
/// </summary>
/// <param name="Value">The underlying value.</param>
public record InvitationId(Guid Value) : ConceptAs<Guid>(Value)
{
    /// <summary>
    /// Implicitly converts a <see cref="Guid"/> to an <see cref="InvitationId"/>.
    /// </summary>
    /// <param name="value">The value to convert from.</param>
    public static implicit operator InvitationId(Guid value) => new(value);
}
