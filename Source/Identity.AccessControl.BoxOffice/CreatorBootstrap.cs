// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.Authoring.Access;
using Cratis.Identity.AccessControl.Contracts;
using Cratis.Showrunner.BoxOffice.Contracts.Tenants;

namespace Cratis.Identity.AccessControl.BoxOffice;

/// <summary>
/// Decides what the creator of a newly registered tenant is given: the role Box Office says the creator holds, and
/// <see cref="AccessControlRoles.AccessAdministrator"/> unless that role carries it, so the tenant has an access administrator
/// from the start.
/// </summary>
public static class CreatorBootstrap
{
    /// <summary>
    /// Who the decisions are recorded as taken by.
    /// </summary>
    public static readonly Decider Decider = new("cratis-identity:box-office", "Box Office", null);

    /// <summary>
    /// Decides the creator's roles for a registered tenant.
    /// </summary>
    /// <param name="access">What is held for the product.</param>
    /// <param name="registered">The registration.</param>
    /// <param name="decidedAt">When the tenant was registered.</param>
    /// <returns>The decisions to record; nothing for what the creator holds already.</returns>
    public static IEnumerable<object> Decide(ProductAccess access, TenantRegistered registered, DateTimeOffset decidedAt)
    {
        var tenant = new TenantId(registered.TenantId.Value);
        var member = new Member(registered.Creator.IdentityProvider.Value, registered.Creator.IdentityProviderSubject.Value);
        if (string.IsNullOrWhiteSpace(tenant.Value) || string.IsNullOrWhiteSpace(member.IdentityProvider) || string.IsNullOrWhiteSpace(member.Subject))
        {
            return [];
        }

        var caller = new Caller(null, Decider, true, TenantId.NotSet, decidedAt);
        var decisions = new List<object>();
        var role = registered.CreatorRole?.Value;
        if (!string.IsNullOrWhiteSpace(role))
        {
            Collect(AccessDecisions.AssignRoleToMember(access, caller, tenant, member, role), decisions, ref access);
        }

        if (!access.EffectiveFor(tenant, member).Contains(new RoleName(AccessControlRoles.AccessAdministrator)) &&
            !EffectiveRoles.Of(string.IsNullOrWhiteSpace(role) ? [] : [new RoleName(role)], access.DeclaredRoles).Contains(new RoleName(AccessControlRoles.AccessAdministrator)))
        {
            Collect(AccessDecisions.AssignRoleToMember(access, caller, tenant, member, AccessControlRoles.AccessAdministrator), decisions, ref access);
        }

        return decisions;
    }

    static void Collect(Cratis.Monads.Result<IEnumerable<object>, Cratis.Arc.Validation.ValidationResult> decision, List<object> decisions, ref ProductAccess access)
    {
        if (!decision.TryGetResult(out var recorded))
        {
            return;
        }

        foreach (var fact in recorded)
        {
            decisions.Add(fact);
            access = access.Apply(fact);
        }
    }
}
