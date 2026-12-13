// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Concepts;

namespace Cratis.Identity.AccessControl.Contracts;

/// <summary>
/// Represents the product access is controlled for: the same identifier the operator (for example Cratis Direct) uses for
/// the product. It is the event source id of every access control event, and never a field of one.
/// </summary>
/// <param name="Value">The underlying identifier.</param>
public record AccessControlProductId(Guid Value) : ConceptAs<Guid>(Value)
{
    /// <summary>
    /// Represents an unset product.
    /// </summary>
    public static readonly AccessControlProductId NotSet = new(Guid.Empty);

    /// <summary>
    /// Converts a <see cref="Guid"/> to an <see cref="AccessControlProductId"/>.
    /// </summary>
    /// <param name="value">The identifier.</param>
    public static implicit operator AccessControlProductId(Guid value) => new(value);
}
