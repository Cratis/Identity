// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.Events;

namespace Cratis.Identity.AccessControl.Contracts;

/// <summary>
/// Published by the operator when it decides which tenant owns the product, and whether the people of that tenant may enter every tenant.
/// The people who hold a system owner role in the owner tenant hold it in every tenant, and with the second decision they may also enter every
/// tenant. It replaces what the product's host is configured with at start; with no event, the configuration stands.
/// </summary>
/// <param name="OwnerTenant">The tenant of the organization that owns the product; <see cref="TenantId.NotSet"/> (empty) for none.</param>
/// <param name="OwnerMembersMayEnterAnyTenant">Whether the people who hold a system owner role in the owner tenant may enter every tenant.</param>
/// <param name="DecidedAt">When the operator decided; the newest decision wins.</param>
/// <param name="DecidedBy">Who decided.</param>
[EventType("AccessControlProductOwnerSet"), Public]
public record ProductOwnerSet(TenantId OwnerTenant, bool OwnerMembersMayEnterAnyTenant, DateTimeOffset DecidedAt, Decider DecidedBy);
