// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.Events;

namespace Cratis.Identity.AccessControl.Contracts;

/// <summary>
/// Published by a product to its outbox when what it declares about access changes: the roles it has and what each of its
/// operations requires. Only declared roles can become effective; the operator shows the roles and operations.
/// </summary>
/// <param name="Environment">The environment the product runs in, such as <c language="text">Production</c>.</param>
/// <param name="Roles">The roles the product declares.</param>
/// <param name="Operations">The operations of the product and what they require.</param>
[EventType(generation: 2), Public]
public record AccessControlDeclared(string Environment, IReadOnlyList<DeclaredRole> Roles, IReadOnlyList<DeclaredOperation> Operations);
