// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.Events;

namespace Cratis.Identity.AccessControl.Contracts.Generation1;

/// <summary>
/// The released generation 1 declaration. The CLR name is retained for the schema title.
/// </summary>
/// <param name="Environment">The environment the product runs in.</param>
/// <param name="Roles">The roles the product declares.</param>
/// <param name="Operations">The operations of the product and what they require.</param>
[EventTypeGenerationFor<Contracts.AccessControlDeclared>(1), Public]
internal record AccessControlDeclared(string Environment, IReadOnlyList<DeclaredRole> Roles, IReadOnlyList<DeclaredOperation> Operations);
