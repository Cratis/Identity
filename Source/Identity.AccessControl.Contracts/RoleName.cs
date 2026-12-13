// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Concepts;

namespace Cratis.Identity.AccessControl.Contracts;

/// <summary>
/// Represents the name of a role. Names are case-sensitive. A product's roles are plain, such as <c language="text">Maintainer</c>;
/// the roles of Cratis Identity itself are prefixed with <c language="text">cratis-identity:</c> (see <see cref="AccessControlRoles"/>).
/// </summary>
/// <param name="Value">The name.</param>
public record RoleName(string Value) : ConceptAs<string>(Value)
{
    /// <summary>
    /// Represents no role.
    /// </summary>
    public static readonly RoleName NotSet = new(string.Empty);

    /// <summary>
    /// Converts a <see cref="string"/> to a <see cref="RoleName"/>.
    /// </summary>
    /// <param name="value">The name.</param>
    public static implicit operator RoleName(string value) => new(value);
}
