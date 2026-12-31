// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Claims;

namespace Cratis.Identity.Accounts;

/// <summary>
/// The Identity site session of the request being served: who is signed in to the browser, and when the request was abandoned.
/// It is the one place the account slices reach the HTTP request, which a slice must not hold itself.
/// </summary>
/// <param name="accessor">The accessor of the request being served.</param>
internal sealed class RequestSession(IHttpContextAccessor accessor)
{
    /// <summary>
    /// Gets the token that is cancelled when the request is abandoned.
    /// </summary>
    public CancellationToken Aborted => accessor.HttpContext?.RequestAborted ?? CancellationToken.None;

    /// <summary>
    /// Authenticates the session cookie of the request.
    /// </summary>
    /// <returns>The session principal, or <see langword="null"/> when nobody is signed in.</returns>
    public Task<ClaimsPrincipal?> Authenticate() => SessionPrincipal.Authenticate(accessor.HttpContext);
}
