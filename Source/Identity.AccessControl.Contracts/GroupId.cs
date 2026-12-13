// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Concepts;

namespace Cratis.Identity.AccessControl.Contracts;

/// <summary>
/// Represents a group of members in a tenant. Groups belong to Cratis Identity, not to the product.
/// </summary>
/// <param name="Value">The underlying identifier.</param>
public record GroupId(Guid Value) : ConceptAs<Guid>(Value)
{
    /// <summary>
    /// Represents no group.
    /// </summary>
    public static readonly GroupId NotSet = new(Guid.Empty);

    /// <summary>
    /// Converts a <see cref="Guid"/> to a <see cref="GroupId"/>.
    /// </summary>
    /// <param name="value">The identifier.</param>
    public static implicit operator GroupId(Guid value) => new(value);
}
