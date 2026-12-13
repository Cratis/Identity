// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Contracts;

/// <summary>
/// Computes which roles are effective from the roles held: the roles a held role carries are added, transitively, and only
/// roles the product declares or Cratis Identity's own roles remain. Both the operator and the product side use it, so a
/// role means the same on both sides.
/// </summary>
public static class EffectiveRoles
{
    /// <summary>
    /// Expands the roles held with what they carry and keeps the declared ones and Cratis Identity's own.
    /// </summary>
    /// <param name="held">The roles held, directly, through groups or as a machine caller.</param>
    /// <param name="declared">The roles the product declares.</param>
    /// <returns>The effective roles, ordered by name.</returns>
    /// <remarks>
    /// A role that is held but not declared is never effective, and carries nothing. Cycles in what roles carry are
    /// followed once.
    /// </remarks>
    public static IReadOnlyList<RoleName> Of(IEnumerable<RoleName> held, IEnumerable<DeclaredRole> declared)
    {
        var declarations = new Dictionary<string, DeclaredRole>(StringComparer.Ordinal);
        foreach (var role in declared)
        {
            declarations[role.Name.Value] = role;
        }

        var reached = new HashSet<string>(StringComparer.Ordinal);
        var pending = new Queue<string>(held.Select(role => role.Value));
        while (pending.Count > 0)
        {
            var role = pending.Dequeue();
            if (!reached.Add(role) || !declarations.TryGetValue(role, out var declaration))
            {
                continue;
            }

            foreach (var carried in declaration.Carries ?? [])
            {
                pending.Enqueue(carried.Value);
            }
        }

        return [.. reached
            .Where(role => declarations.ContainsKey(role) || AccessControlRoles.IsOwn(role))
            .Order(StringComparer.Ordinal)
            .Select(role => new RoleName(role))];
    }

    /// <summary>
    /// Gets whether a role is known: declared by the product or one of Cratis Identity's own.
    /// </summary>
    /// <param name="role">The role.</param>
    /// <param name="declared">The roles the product declares.</param>
    /// <returns><see langword="true"/> when it is known; otherwise <see langword="false"/>.</returns>
    public static bool IsKnown(RoleName role, IEnumerable<DeclaredRole> declared) =>
        AccessControlRoles.IsOwn(role) || declared.Any(declaration => declaration.Name == role);
}
