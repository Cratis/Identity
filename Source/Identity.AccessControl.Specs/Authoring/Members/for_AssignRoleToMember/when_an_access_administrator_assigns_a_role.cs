// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Claims;
using Cratis.Arc.Authorization;
using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Chronicle.Events;
using Cratis.Identity.AccessControl.Authoring.Access;
using Cratis.Identity.AccessControl.Authoring.Decisions;
using Cratis.Identity.AccessControl.Authoring.Tenancy;
using Cratis.Identity.AccessControl.given;
using Microsoft.Extensions.DependencyInjection;

namespace Cratis.Identity.AccessControl.Authoring.Members.for_AssignRoleToMember;

/// <summary>
/// Runs the command through the Arc pipeline: authorization by the default policy, the read model of the product injected
/// into the handler and the decision appended under the product.
/// </summary>
public class when_an_access_administrator_assigns_a_role : Specification
{
    CommandScenario<AssignRoleToMember> _scenario;
    CommandResult _result;

    void Establish()
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", Examples.Ada.Subject), new Claim(ClaimTypes.Role, AccessControlRoles.AccessAdministrator)], "forwarded"));
        var caller = Substitute.For<IAccessControlCaller>();
        caller.Current(Arg.Any<CancellationToken>()).Returns(new Caller(Examples.Ada, new(Examples.Ada.Subject, "Ada", null), false, Examples.Acme, Examples.Monday));
        var tenants = Substitute.For<IKnownTenants>();
        tenants.Exists(Examples.Product, Examples.Acme, Arg.Any<CancellationToken>()).Returns(true);

        _scenario = new();
        _scenario.Services.AddAccessControlAuthoring();
        _scenario.Services.AddSingleton<IAuthorizationAttributeEvaluator, AspNetAuthorizationAttributeEvaluator>();
        _scenario.Services.AddSingleton<IAnonymousEvaluator, AspNetAnonymousEvaluator>();
        _scenario.Services.AddSingleton<ArcAuthorizationPolicyRuntime>();
        _scenario.Services.AddSingleton<IAuthorizationPolicyRuntime, AspNetAuthorizationPolicyRuntime>();
        _scenario.Services.AddSingleton<ICurrentPrincipalAccessor>(new FixedPrincipal(principal));
        _scenario.Services.AddSingleton(caller);
        _scenario.Services.AddSingleton(tenants);
        _scenario.Given.ForEventSource(new EventSourceId(Examples.Product.Value.ToString())).Events(
            new RoleAssignedToMemberDecided(new(Examples.Acme, Examples.Ada, Examples.Administrator, Examples.Monday.AddDays(-1), Examples.Operator)));
    }

    async Task Because() => _result = await _scenario.Execute(new AssignRoleToMember(Examples.Product, Examples.Acme, Examples.Grace, Examples.Maintainer), TestContext.Current.CancellationToken);

    void Destroy() => _scenario.Dispose();

    [Fact] void should_succeed() => _result.IsSuccess.ShouldBeTrue();

    [Fact]
    async Task should_append_the_assignment_under_the_product() =>
        await _scenario.ShouldHaveAppendedEvent<AssignRoleToMember, RoleAssignedToMemberDecided>(
            new EventSourceId(Examples.Product.Value.ToString()),
            e => e.Decision.Tenant == Examples.Acme && e.Decision.Member == Examples.Grace && e.Decision.Role == Examples.Maintainer);

    sealed class FixedPrincipal(ClaimsPrincipal principal) : ICurrentPrincipalAccessor
    {
        public ClaimsPrincipal? Current => principal;
    }
}
