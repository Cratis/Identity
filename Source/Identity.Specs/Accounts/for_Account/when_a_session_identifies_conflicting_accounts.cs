// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Claims;
using Cratis.Identity.Accounts.given;
using Cratis.Identity.Contracts.Accounts;
using Microsoft.AspNetCore.Http;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Cratis.Identity.Accounts.for_Account;

public class when_a_session_identifies_conflicting_accounts : Specification
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task should_not_read_either_account(bool sameIdentity)
    {
        var identity = new ClaimsIdentity([new(Claims.Subject, AccountSubject.New().Value)], "browser");
        var conflicting = new Claim(ClaimTypes.NameIdentifier, AccountSubject.New().Value);
        var principal = new ClaimsPrincipal(identity);
        if (sameIdentity)
        {
            identity.AddClaim(conflicting);
        }
        else
        {
            principal.AddIdentity(new ClaimsIdentity([conflicting], "other"));
        }

        var context = new HttpContextAccessor { HttpContext = BrowserSessionRequest.Create(principal) };
        var accounts = Substitute.For<IAccountReader>();
        var account = await Account.Mine(new RequestSession(context), accounts);

        account.ShouldBeNull();
        await accounts.DidNotReceive().FindActive(Arg.Any<AccountSubject>(), Arg.Any<CancellationToken>());
    }
}
