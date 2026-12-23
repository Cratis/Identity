// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Globalization;
using Cratis.Identity.Contracts.Accounts;

namespace Cratis.Identity.Upstream;

/// <summary>
/// Vouches for a GitHub person the way a verified forwarded identity does, without the HTTP request around it.
/// </summary>
/// <param name="time">The clock.</param>
internal class GitHubVerifier(TimeProvider time)
{
    /// <summary>Creates the verified authentication of a GitHub person.</summary>
    /// <param name="user">The person.</param>
    /// <param name="operationId">The operation reference.</param>
    /// <returns>The verified authentication.</returns>
    public VerifiedAuthentication From(GitHubUser user, FactId operationId) =>
        new(GitHubConnection.FixedConnectionId, GitHubConnection.Issuer, user.Id.ToString(CultureInfo.InvariantCulture), time.GetUtcNow(), operationId);
}
