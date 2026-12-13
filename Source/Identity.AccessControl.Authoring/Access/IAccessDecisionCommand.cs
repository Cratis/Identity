// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Authoring.Access;

/// <summary>
/// Defines a command that decides about access to a product. Its decision is recorded in the stream of the product.
/// </summary>
public interface IAccessDecisionCommand : ICanProvideEventSourceId
{
    /// <summary>
    /// Gets the product the decision is about.
    /// </summary>
    AccessControlProductId Product { get; }
}
