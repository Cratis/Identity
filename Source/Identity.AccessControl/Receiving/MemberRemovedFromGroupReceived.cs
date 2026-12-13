// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Receiving;

/// <summary>
/// The product received the operator's <see cref="MemberRemovedFromGroup"/>: recorded in the product's event log, under the product.
/// </summary>
/// <param name="Decision">The public decision.</param>
[EventType("AccessControlMemberRemovedFromGroupReceived")]
public record MemberRemovedFromGroupReceived(MemberRemovedFromGroup Decision);
