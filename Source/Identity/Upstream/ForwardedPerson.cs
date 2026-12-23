// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Accounts;
using Cratis.Identity.Configuration;
using Microsoft.Extensions.Options;

namespace Cratis.Identity.Upstream;

/// <summary>
/// Matches a session to the verified identity AuthProxy forwarded, by provider issuer and subject.
/// </summary>
/// <param name="identity">The <see cref="IdentityOptions"/>.</param>
internal sealed class ForwardedPerson(IOptions<IdentityOptions> identity) : IForwardedPerson
{
    /// <inheritdoc/>
    public async Task<bool> IsTheForwardedPerson(HttpContext context, Account account)
    {
        if (await ProxyLoginHandler.Forwarded(context) is not { } forwarded)
        {
            return false;
        }

        try
        {
            var (issuer, subject) = ProxyIdentity.Identify(forwarded, identity.Value.ProxyLogin);
            return account.LinkedUpstreamKeys.Any(key => key.IdpIssuer == issuer && key.IdpSub == subject);
        }
        catch (AccountOperationRefused)
        {
            return false;
        }
    }
}
