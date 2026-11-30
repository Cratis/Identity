// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.Events;

namespace Cratis.Identity.Clients.Requests.Events;

/// <summary>The outcome of processing one inbox delivery. Never published to a product.</summary>
/// <param name="ContentIdentity">A versioned digest of the request type and content, not the request itself.</param>
/// <param name="Outcome">The accepted marker or a closed refusal reason.</param>
[EventType]
internal sealed record ProductClientRequestProcessed(string ContentIdentity, string Outcome);
