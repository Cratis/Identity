// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Claims;
using Cratis.Identity.Accounts;
using Cratis.Identity.Contracts.Accounts;
using Cratis.Identity.Upstream;

namespace Cratis.Identity.given;

/// <summary>
/// Provides an account that signed in with a GitHub identity through AuthProxy, and the browser session that created.
/// </summary>
public class a_github_session : Specification
{
    private protected Account _account;
    private protected SignedInSession _context;

    /// <summary>Signs a GitHub account in and keeps its session principal.</summary>
    /// <param name="subject">The account subject, or a new one.</param>
    protected void SignIn(AccountSubject? subject = null)
    {
        _account = GitHubAccounts.Create(subject ?? AccountSubject.New(), "Synthetic User", null, "42", "synthetic-login");
        var link = _account.LinkedUpstreamKeys.Single();
        _context = new(SessionPrincipal.For(_account, ProxyLoginHandler.SchemeName, TimeProvider.System.GetUtcNow(), link.LinkId.Value));
    }

    /// <summary>The session a sign-in created.</summary>
    /// <param name="Principal">The session principal.</param>
    protected record SignedInSession(ClaimsPrincipal Principal);
}
