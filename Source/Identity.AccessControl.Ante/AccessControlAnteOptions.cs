// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Ante;

/// <summary>
/// Represents the options for access control's Ante invitations.
/// </summary>
public class AccessControlAnteOptions
{
    /// <summary>
    /// Gets the lobbies the host works with.
    /// </summary>
    public IList<AnteLobby> Lobbies { get; } = [];

    /// <summary>
    /// Gets or sets whether a person who accepts an invitation is listed and given the invitation's roles.
    /// </summary>
    public bool ListAcceptedMembers { get; set; } = true;
}
