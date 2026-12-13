// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Authoring.Access;

/// <summary>
/// Represents a role machine callers hold: every machine caller when the client is not set, otherwise the named client.
/// </summary>
/// <param name="Client">The client id; <see cref="ClientId.NotSet"/> for every machine caller.</param>
/// <param name="Role">The role.</param>
public record SystemRole(ClientId Client, RoleName Role);
