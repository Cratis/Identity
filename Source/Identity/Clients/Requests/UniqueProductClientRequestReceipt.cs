// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.Events.Constraints;
using Cratis.Identity.Clients.Requests.Events;

namespace Cratis.Identity.Clients.Requests;

/// <summary>Allows only one processed outcome on a request's receipt stream.</summary>
internal sealed class UniqueProductClientRequestReceipt : IConstraint
{
    /// <inheritdoc/>
    public void Define(IConstraintBuilder builder) => builder.Unique<ProductClientRequestProcessed>(
        "A product client request was already processed.",
        "unique-product-client-request-receipt");
}
