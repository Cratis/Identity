// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Ante;

/// <summary>
/// Raised when the host's store refuses a decision for an accepted invitation, so the acceptance is delivered again.
/// </summary>
/// <param name="tenant">The tenant.</param>
/// <param name="product">The product.</param>
public class AcceptedInvitationNotRecorded(string tenant, Guid product)
    : Exception($"An accepted invitation to tenant '{tenant}' of product '{product}' could not be recorded.");
