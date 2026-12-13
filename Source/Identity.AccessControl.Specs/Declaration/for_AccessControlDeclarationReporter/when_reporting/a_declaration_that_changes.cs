// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Arc.Authorization;

namespace Cratis.Identity.AccessControl.Declaration.for_AccessControlDeclarationReporter.when_reporting;

/// <summary>
/// The application gains a role: the change is reported once, and a later start with that declaration reports nothing.
/// </summary>
public class a_declaration_that_changes : given.a_product_reporting
{
    AccessControlDeclarationReport _changed;
    AccessControlDeclarationReport _again;

    async Task Because()
    {
        await ReporterFor(MaintainerAndSupport).Report(_eventStore);
        var withViewer = Declares([.. MaintainerAndSupport.Roles, new RoleDeclaration("Viewer")], MaintainerAndSupport.Operations);
        _changed = await ReporterFor(withViewer).Report(_eventStore);
        _again = await ReporterFor(withViewer).Report(_eventStore);
        await ReadReported();
    }

    [Fact] void should_report_the_change() => _changed.ShouldEqual(AccessControlDeclarationReport.Reported);
    [Fact] void should_not_report_it_again() => _again.ShouldEqual(AccessControlDeclarationReport.Unchanged);
    [Fact] void should_have_reported_twice() => _reported.Count.ShouldEqual(2);
    [Fact] void should_report_the_new_role() => Declared(1).Roles.Select(_ => _.Name.Value).ShouldEqual(["Maintainer", "Support", "Viewer"]);
}
