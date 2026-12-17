// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.given;

/// <summary>
/// The values the access control specifications share.
/// </summary>
public static class Examples
{
    public static readonly AccessControlProductId Product = new(Guid.Parse("6b1c1a43-4a0e-4c8a-9d55-3a1d2b8e7f10"));
    public static readonly TenantId Acme = "acme";
    public static readonly TenantId Globex = "globex";
    public static readonly Member Ada = new("github", "ada");
    public static readonly Member Grace = new("github", "grace");
    public static readonly Member Linus = new("cratis-identity", "linus");
    public static readonly RoleName Maintainer = "Maintainer";
    public static readonly RoleName Viewer = "Viewer";
    public static readonly RoleName Owner = "Owner";
    public static readonly RoleName Billing = "Billing";
    public static readonly RoleName Support = "Support";
    public static readonly RoleName Administrator = AccessControlRoles.AccessAdministrator;
    public static readonly RoleName Reader = AccessControlRoles.AccessReader;
    public static readonly GroupId Engineers = new(Guid.Parse("0f0b7c56-1d0c-4f9a-8a61-6f2b4d9c1e01"));
    public static readonly GroupId Finance = new(Guid.Parse("0f0b7c56-1d0c-4f9a-8a61-6f2b4d9c1e02"));
    public static readonly ClientId Ci = "ci-pipeline";
    public static readonly Decider Operator = new("operator", "The Operator", null);
    public static readonly DateTimeOffset Monday = new(2026, 12, 14, 9, 0, 0, TimeSpan.Zero);

    /// <summary>
    /// Gets the roles the product declares: Owner carries Maintainer and the access administrator role, Maintainer carries
    /// Viewer, Billing is operator only.
    /// </summary>
    public static IReadOnlyList<DeclaredRole> Declared { get; } =
    [
        new(Owner, "Owns the tenant", [Maintainer, Administrator], false),
        new(Maintainer, "Maintains", [Viewer], false),
        new(Viewer, "Views", [], false),
        new(Billing, "Pays", [], true)
    ];

    /// <summary>
    /// Gets the roles the product declares, and Support, which is for the system owner.
    /// </summary>
    public static IReadOnlyList<DeclaredRole> DeclaredWithSupport { get; } = [.. Declared, new(Support, "Helps customers", [], false, true)];
}
