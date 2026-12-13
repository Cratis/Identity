// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Authoring.Access;

/// <summary>
/// Defines a command that decides about access in one tenant of a product.
/// </summary>
public interface ITenantDecisionCommand : IAccessDecisionCommand
{
    /// <summary>
    /// Gets the tenant the decision is about.
    /// </summary>
    TenantId Tenant { get; }
}
