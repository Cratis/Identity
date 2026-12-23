// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Contracts.Accounts;
using Cratis.Identity.Upstream;

namespace Cratis.Identity.Replay.for_EventLog.given;

internal static class UpstreamTicket
{
    internal static async Task SignIn(IAccountSignIn accounts, TimeProvider clock)
    {
        var authentication = new VerifiedAuthentication(GitHubConnection.FixedConnectionId, GitHubConnection.Issuer, "42", clock.GetUtcNow(), FactId.New());
        await accounts.SignIn(authentication, new(new Email("profile@example.test"), "Person", "synthetic-login"), CancellationToken.None);
    }
}
