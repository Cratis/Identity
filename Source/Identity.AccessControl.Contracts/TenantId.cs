// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Concepts;

namespace Cratis.Identity.AccessControl.Contracts;

/// <summary>
/// Represents a tenant of a product. Tenant identifiers are compared in lower case, so the value is kept in lower case.
/// </summary>
/// <param name="Value">The tenant identifier.</param>
public record TenantId(string Value) : ConceptAs<string>((Value ?? string.Empty).ToLowerInvariant())
{
    /// <summary>
    /// Represents no tenant.
    /// </summary>
    public static readonly TenantId NotSet = new(string.Empty);

    /// <summary>
    /// Converts a <see cref="string"/> to a <see cref="TenantId"/>.
    /// </summary>
    /// <param name="value">The tenant identifier.</param>
    public static implicit operator TenantId(string value) => new(value);
}
