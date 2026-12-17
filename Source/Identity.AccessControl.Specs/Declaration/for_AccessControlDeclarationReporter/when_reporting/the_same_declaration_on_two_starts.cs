// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Arc.Authorization;

namespace Cratis.Identity.AccessControl.Declaration.for_AccessControlDeclarationReporter.when_reporting;

/// <summary>
/// The product starts twice, the second time declaring the same in another order, as a restart or a new build does: the outbox
/// is told once, under the product, and what it is told says what the manifest declares.
/// </summary>
public class the_same_declaration_on_two_starts : given.a_product_reporting
{
    AccessControlDeclarationReport _first;
    AccessControlDeclarationReport _second;

    async Task Because()
    {
        _first = await ReporterFor(MaintainerAndSupport).Report(_eventStore);
        var reordered = Declares([.. MaintainerAndSupport.Roles.Reverse()], MaintainerAndSupport.Operations);
        _second = await ReporterFor(reordered).Report(_eventStore);
        await ReadReported();
    }

    [Fact] void should_report_the_first_start() => _first.ShouldEqual(AccessControlDeclarationReport.Reported);
    [Fact] void should_not_report_the_second_start() => _second.ShouldEqual(AccessControlDeclarationReport.Unchanged);
    [Fact] void should_have_reported_once() => _reported.Count.ShouldEqual(1);
    [Fact] void should_report_under_the_product() => _reported[0].Context.EventSourceId.Value.ShouldEqual(Product.ToString("D"));
    [Fact] void should_report_the_environment() => Declared().Environment.ShouldEqual("Production");
    [Fact] void should_report_the_roles_in_order() => Declared().Roles.Select(_ => _.Name.Value).ShouldEqual(["Maintainer", "Support"]);
    [Fact] void should_report_what_a_role_is_for() => Declared().Roles[0].Description.ShouldEqual("Runs the workspace");
    [Fact] void should_report_what_a_role_carries() => Declared().Roles[0].Carries.Select(_ => _.Value).ShouldEqual([AccessControlRoles.AccessAdministrator]);
    [Fact] void should_report_an_operator_only_role() => Declared().Roles[1].OperatorOnly.ShouldBeTrue();
    [Fact] void should_report_a_system_owner_role() => Declared().Roles[1].SystemOwner.ShouldBeTrue();
    [Fact] void should_not_report_another_role_as_a_system_owner_role() => Declared().Roles[0].SystemOwner.ShouldBeFalse();
    [Fact] void should_report_the_kind_of_the_operation() => Declared().Operations.Single().Kind.ShouldEqual(OperationAuthorization.CommandKind);
    [Fact] void should_report_the_name_of_the_operation() => Declared().Operations.Single().Name.ShouldEqual("Ledger.Accounts.OpenAccount");
    [Fact] void should_report_the_roles_of_the_operation() => Declared().Operations.Single().Roles.Select(_ => _.Value).ShouldEqual(["Maintainer"]);
    [Fact] void should_report_the_policies_of_the_operation() => Declared().Operations.Single().Policies.Single().ShouldEqual("Ledger.Write");
    [Fact] void should_report_the_scopes_of_the_operation() => Declared().Operations.Single().Scopes.Single().ShouldEqual("ledger");
}
