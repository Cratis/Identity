// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Ante;

/// <summary>
/// Describes an Ante lobby the host works with.
/// </summary>
public class AnteLobby
{
    /// <summary>
    /// Gets or sets the access control product the lobby serves.
    /// </summary>
    public Guid Product { get; set; }

    /// <summary>
    /// Gets or sets the event store of the lobby, whose outbox carries its replies.
    /// </summary>
    public string Store { get; set; } = "Ante";

    /// <summary>
    /// Gets or sets the audience the lobby reads its requests for; every request to it is addressed to it.
    /// </summary>
    public string LobbyAudience { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the audience of this host. Requests carry it as the one they come from, and when it is set only the
    /// replies addressed to it are accepted.
    /// </summary>
    public string HostAudience { get; set; } = string.Empty;
}
