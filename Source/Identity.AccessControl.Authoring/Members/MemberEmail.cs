// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.Compliance;
using Cratis.Chronicle.Compliance.GDPR;
using Cratis.Concepts;

namespace Cratis.Identity.AccessControl.Authoring.Members;

/// <summary>
/// The email address of a member, as the invitation they accepted gave it.
/// </summary>
/// <param name="Value">The email address.</param>
[PII, ComplianceDetails("The email address of a member of a tenant, erased with the member's profile stream.")]
public record MemberEmail(string Value) : ConceptAs<string>(Value)
{
    /// <summary>
    /// Gets an email address that is not set.
    /// </summary>
    public static readonly MemberEmail NotSet = new(string.Empty);

    /// <summary>
    /// Converts a string to a <see cref="MemberEmail"/>.
    /// </summary>
    /// <param name="value">The email address.</param>
    public static implicit operator MemberEmail(string value) => new(value);
}
