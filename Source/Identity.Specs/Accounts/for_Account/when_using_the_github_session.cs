// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.ReadModels;
using Cratis.Identity.Accounts.given;
using Cratis.Identity.Accounts.Linking;
using Cratis.Identity.for_GitHubSignInEvents.given;
using Microsoft.AspNetCore.Http;

namespace Cratis.Identity.Accounts.for_Account;

public class when_using_the_github_session : a_github_callback
{
    IHttpContextAccessor _http;
    IReadModels _readModels;
    Account? _current;
    LinkedAccountKeys[] _keys;
    AccountSession _session;
    Exception _staleError;

    async Task Establish()
    {
        await CreateTicket("""{"id":42,"login":"synthetic-login","name":"Synthetic User"}""");
        _http = new BrowserSessionRequest { HttpContext = BrowserSessionRequest.Create(_context.Principal!) };
        _readModels = Substitute.For<IReadModels>();
        _readModels.GetInstanceById<Account>(_account.Id.Value).Returns(_account);
    }

    async Task Because()
    {
        var accounts = new AccountReader(_readModels);
        _current = await Account.Mine(_http, accounts);
        _keys = (await LinkedAccountKeys.ForCurrentAccount(_http, _readModels, accounts)).ToArray();
        var clock = new AccountClock { Now = SessionPrincipal.AuthTime(_context.Principal!)!.Value };
        _session = AccountSession.Require(_context.Principal!, clock);
        clock.Now = clock.Now.AddSeconds(301);
        _staleError = Catch.Exception(() => AccountSession.Require(_context.Principal!, clock));
    }

    [Fact] void should_read_the_identity_account() => _current.ShouldEqual(_account);
    [Fact] void should_read_the_linked_key() => _keys.Single().LinkId.ShouldEqual(_account.LinkedUpstreamKeys.Single().LinkId);
    [Fact] void should_bind_linking_to_the_identity_account() => _session.Account.ShouldEqual(_account.Id);
    [Fact] void should_refuse_a_stale_linking_session() => _staleError.ShouldBeOfExactType<AccountOperationRefused>();
}
