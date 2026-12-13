// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Authority;

/// <summary>
/// The answer of the role authority, in the shape of Arc's identity envelope.
/// </summary>
/// <param name="IsAuthenticated">Whether the caller was verified.</param>
/// <param name="IsAuthorized">Always <see langword="true"/>: the authority contributes roles, it never denies.</param>
/// <param name="Roles">The roles that are effective for the caller.</param>
/// <param name="Details">Always empty.</param>
public record AccessAuthorityResponse(bool IsAuthenticated, bool IsAuthorized, IEnumerable<string> Roles, IDictionary<string, object> Details);
