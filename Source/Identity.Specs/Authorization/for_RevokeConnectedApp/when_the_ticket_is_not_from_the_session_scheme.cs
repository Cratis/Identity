// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Accounts;
using Cratis.Identity.Accounts.given;

namespace Cratis.Identity.Authorization.for_RevokeConnectedApp;

public class when_the_ticket_is_not_from_the_session_scheme : given.a_connected_app
{
    void Establish() => _context.HttpContext = BrowserSessionRequest.Create(_context.HttpContext!.User, "other");
    async Task Because() => await Revoke();

    [Fact] void should_refuse_revocation() => _error.ShouldBeOfExactType<AccountOperationRefused>();
    [Fact] void should_not_read_the_grant() => _authorizations.DidNotReceive().FindByIdAsync("grant", Arg.Any<CancellationToken>());
}
