// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Authoring.Decisions;

/// <summary>
/// The operator received what a product declares about access: recorded in the operator's event log, under the product.
/// </summary>
/// <param name="Declaration">The declaration the product published.</param>
[EventType(generation: 2)]
public record AccessControlDeclaredReceived(AccessControlDeclared Declaration);
