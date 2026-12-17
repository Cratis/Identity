// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Cratis.Arc.Authorization;

namespace Cratis.Identity.AccessControl.Declaration;

/// <summary>
/// Turns the authorization manifest of an Arc application into the declaration its product reports, and compares declarations
/// by what they say.
/// </summary>
public static class AccessControlDeclarations
{
    /// <summary>
    /// Describes the manifest as the product reports it. Everything is put in order, so declaring the same things in another
    /// order is the same declaration.
    /// </summary>
    /// <param name="manifest">The <see cref="AuthorizationManifest"/>.</param>
    /// <param name="environment">The environment the product reports from.</param>
    /// <returns>The declaration.</returns>
    public static AccessControlDeclared From(AuthorizationManifest manifest, string environment) =>
        new(
            environment,
            [.. manifest.Roles
                .Select(role => new DeclaredRole(role.Name, role.Description, Names(role.Carries), role.OperatorOnly, role.SystemOwner))
                .OrderBy(role => role.Name.Value, StringComparer.Ordinal)],
            [.. manifest.Operations
                .Select(operation => new DeclaredOperation(
                    operation.Kind,
                    operation.Name,
                    Names(operation.Roles),
                    Ordered(operation.Policies),
                    Ordered(operation.Scopes),
                    operation.AllowsAnonymous))
                .OrderBy(operation => operation.Kind, StringComparer.Ordinal)
                .ThenBy(operation => operation.Name, StringComparer.Ordinal)]);

    /// <summary>
    /// Gets whether a declaration declares nothing: no roles and no operations.
    /// </summary>
    /// <param name="declaration">The declaration.</param>
    /// <returns><see langword="true"/> when it declares nothing.</returns>
    public static bool IsEmpty(AccessControlDeclared declaration) => declaration.Roles.Count == 0 && declaration.Operations.Count == 0;

    /// <summary>
    /// Gets whether two declarations say the same.
    /// </summary>
    /// <param name="first">The first declaration.</param>
    /// <param name="second">The second declaration.</param>
    /// <returns><see langword="true"/> when they declare the same.</returns>
    public static bool AreSame(AccessControlDeclared first, AccessControlDeclared second) =>
        string.Equals(Canonical(first), Canonical(second), StringComparison.Ordinal);

    /// <summary>
    /// Gets a fingerprint of what a declaration says, to key the report of it.
    /// </summary>
    /// <param name="declaration">The declaration.</param>
    /// <returns>The fingerprint.</returns>
    public static string Fingerprint(AccessControlDeclared declaration) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(Canonical(declaration))));

    static string Canonical(AccessControlDeclared declaration) => JsonSerializer.Serialize(declaration);

    static RoleName[] Names(IEnumerable<string> names) => [.. Ordered(names).Select(name => new RoleName(name))];

    static string[] Ordered(IEnumerable<string> values) => [.. values.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)];
}
