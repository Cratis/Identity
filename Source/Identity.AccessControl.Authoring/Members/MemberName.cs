// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.Compliance;
using Cratis.Chronicle.Compliance.GDPR;
using Cratis.Concepts;

namespace Cratis.Identity.AccessControl.Authoring.Members;

/// <summary>
/// The name a member is shown by, as the invitation they accepted gave it.
/// </summary>
/// <param name="Value">The name.</param>
[PII, ComplianceDetails("The display name of a member of a tenant, erased with the member's profile stream.")]
public record MemberName(string Value) : ConceptAs<string>(Value)
{
    /// <summary>
    /// Gets a name that is not set.
    /// </summary>
    public static readonly MemberName NotSet = new(string.Empty);

    /// <summary>
    /// Converts a string to a <see cref="MemberName"/>.
    /// </summary>
    /// <param name="value">The name.</param>
    public static implicit operator MemberName(string value) => new(value);
}
