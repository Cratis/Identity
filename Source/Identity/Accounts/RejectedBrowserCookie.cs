// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Claims;

namespace Cratis.Identity.Accounts;

/// <summary>Retains the decoded local ticket for sign-out only; it is not an authenticated principal.</summary>
/// <param name="Principal">The rejected local cookie principal, if decoded.</param>
/// <param name="Unavailable">Whether server-side validation could not reach a decision.</param>
internal sealed record RejectedBrowserCookie(ClaimsPrincipal? Principal, bool Unavailable);
