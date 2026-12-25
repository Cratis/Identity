// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Ante;

/// <summary>
/// Raised when the host's outbox refuses a request to the lobby, so nothing was sent.
/// </summary>
/// <param name="invitation">The invitation.</param>
/// <param name="request">What was requested.</param>
public class InvitationNotSent(Guid invitation, string request)
    : Exception($"The request '{request}' for invitation '{invitation}' was not accepted by the host's outbox.");
