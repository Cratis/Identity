// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Contracts.Accounts;

namespace Cratis.Identity.Upstream;

/// <summary>A GitHub person as the specifications describe one.</summary>
/// <param name="Id">The numeric GitHub id.</param>
/// <param name="Login">The login.</param>
/// <param name="Name">The display name.</param>
internal record GitHubUser(long Id, string Login, string Name)
{
    /// <summary>Gets the optional public email.</summary>
    public Email? Email { get; init; }
}
