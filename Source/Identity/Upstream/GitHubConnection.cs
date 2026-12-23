// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Contracts.Accounts;

namespace Cratis.Identity.Upstream;

/// <summary>The issuer and stored connection of GitHub identities, which reach Identity through AuthProxy like any other provider's.</summary>
internal static class GitHubConnection
{
    /// <summary>The exact upstream issuer of GitHub identities.</summary>
    public const string Issuer = "https://github.com";

    /// <summary>The stable connection identity recorded for GitHub identities.</summary>
    public static readonly ConnectionId FixedConnectionId = new(new Guid(0xc36fad37, 0x7df9, 0x4bad, 0x9b, 0x3c, 0x46, 0xc1, 0x66, 0x57, 0x20, 0x21));
}
