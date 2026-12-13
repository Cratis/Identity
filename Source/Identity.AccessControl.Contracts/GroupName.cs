// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Concepts;

namespace Cratis.Identity.AccessControl.Contracts;

/// <summary>
/// Represents the display name of a group.
/// </summary>
/// <param name="Value">The name.</param>
public record GroupName(string Value) : ConceptAs<string>(Value)
{
    /// <summary>
    /// Represents no name.
    /// </summary>
    public static readonly GroupName NotSet = new(string.Empty);

    /// <summary>
    /// Converts a <see cref="string"/> to a <see cref="GroupName"/>.
    /// </summary>
    /// <param name="value">The name.</param>
    public static implicit operator GroupName(string value) => new(value);
}
