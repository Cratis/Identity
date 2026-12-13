// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Authoring.Access;

/// <summary>
/// The latest declaration a product reported from one environment.
/// </summary>
/// <param name="Environment">The environment the product runs in, such as <c language="text">Production</c>.</param>
/// <param name="Roles">The roles the product declares there.</param>
/// <param name="Operations">The operations the product declares there.</param>
public record ProductDeclaration(string Environment, IEnumerable<DeclaredRole> Roles, IEnumerable<DeclaredOperation> Operations);
