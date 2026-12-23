// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Accounts;

namespace Cratis.Identity.Upstream;

/// <summary>
/// Tells whether an Identity session belongs to the person AuthProxy forwarded with the request.
/// </summary>
internal interface IForwardedPerson
{
    /// <summary>
    /// Gets whether the session of an account may be reused. A session belongs to the person AuthProxy forwarded; when the
    /// forwarded identity is another person's, or is not verified, it is not reused and the challenge signs the forwarded person in.
    /// </summary>
    /// <param name="context">The <see cref="HttpContext"/>.</param>
    /// <param name="account">The account the session belongs to.</param>
    /// <returns>True when the session may be reused.</returns>
    Task<bool> IsTheForwardedPerson(HttpContext context, Account account);
}
