// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.Authoring.Access;
using Cratis.Identity.AccessControl.Authoring.Decisions;
using Cratis.Identity.AccessControl.given;
using Cratis.Showrunner.BoxOffice.Contracts.People;
using Cratis.Showrunner.BoxOffice.Contracts.Tenants;
using BoxOfficeTenantId = Cratis.Showrunner.BoxOffice.Contracts.TenantId;

namespace Cratis.Identity.AccessControl.BoxOffice.for_CreatorBootstrap.given;

/// <summary>
/// Box Office registers tenant Acme of a product that declares <see cref="Examples.Declared"/>, created by Ada.
/// </summary>
public class a_registered_tenant : Specification
{
    protected ProductAccess _access;
    protected IReadOnlyList<object> _recorded;

    /// <summary>
    /// Gets the public decisions recorded.
    /// </summary>
    protected IEnumerable<object> Decisions => _recorded.Select(recorded => DecisionEvents.PublicOf(recorded)!);

    void Establish() => _access = ProductAccess.Empty(Examples.Product).Declaring(new AccessControlDeclared("Production", Examples.Declared, []));

    /// <summary>
    /// Registers the tenant with the role its creator holds.
    /// </summary>
    /// <param name="role">The creator's role.</param>
    /// <returns>The registration.</returns>
    protected static TenantRegistered Registered(string role) =>
        new(new BoxOfficeTenantId(Examples.Acme.Value), new TenantName("Acme"), new Person(new(Examples.Ada.IdentityProvider), new(Examples.Ada.Subject), new("Ada"), new("ada@example.com")), new TenantRole(role));
}
