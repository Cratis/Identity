// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Contracts;

/// <summary>
/// Represents an operation of a product and what it requires.
/// </summary>
/// <param name="Kind">The kind of operation: <c language="text">Command</c> or <c language="text">Query</c>.</param>
/// <param name="Name">The full type name of a command, or the name of a query.</param>
/// <param name="Roles">The roles of which a caller must hold one.</param>
/// <param name="Policies">The authorization policies the operation requires.</param>
/// <param name="Scopes">The scopes the operation requires.</param>
/// <param name="AllowsAnonymous">Whether the operation allows anonymous callers.</param>
public record DeclaredOperation(string Kind, string Name, IReadOnlyList<RoleName> Roles, IReadOnlyList<string> Policies, IReadOnlyList<string> Scopes, bool AllowsAnonymous);
