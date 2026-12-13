// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Concepts;

namespace Cratis.Identity.AccessControl.Contracts;

/// <summary>
/// Represents the client id of a machine caller: a system that calls the product with a token of its own.
/// </summary>
/// <param name="Value">The client id.</param>
public record ClientId(string Value) : ConceptAs<string>(Value)
{
    /// <summary>
    /// Represents no client: every machine caller.
    /// </summary>
    public static readonly ClientId NotSet = new(string.Empty);

    /// <summary>
    /// Converts a <see cref="string"/> to a <see cref="ClientId"/>.
    /// </summary>
    /// <param name="value">The client id.</param>
    public static implicit operator ClientId(string value) => new(value);
}
