// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Cryptography;
using System.Text.Json;
using Cratis.Chronicle.Events;
using Cratis.Identity.Contracts.Clients;

namespace Cratis.Identity.Clients.Requests;

/// <summary>The durable inbox locator and timestamp, taken from the subscription and Chronicle, not the request.</summary>
/// <param name="SourceStore">The product store configured for this subscription.</param>
/// <param name="SourceNamespace">The namespace subscribed to in the source store.</param>
/// <param name="Inbox">The dedicated inbox sequence.</param>
/// <param name="Position">The persisted position in the inbox.</param>
/// <param name="Occurred">The persisted inbox time.</param>
internal sealed record ClientRequestDelivery(string SourceStore, string SourceNamespace, string Inbox, ulong Position, DateTimeOffset Occurred)
{
    /// <summary>Gets the Identity-private stream that can hold this delivery's one outcome.</summary>
    public EventSourceId ReceiptStream => $"product-client-request:{Convert.ToHexString(Digest("identity/client-request/receipt/v1"))}";

    /// <summary>Gets the opaque registration ID reserved by this registration delivery.</summary>
    public ClientRegistrationId RegistrationId => new(new Guid(Digest("identity/client-request/registration/v1").AsSpan(0, 16)));

    byte[] Digest(string domain) => SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new { domain, SourceStore, SourceNamespace, Inbox, Position }));
}
