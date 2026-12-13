// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Arc.Authorization;

namespace Cratis.Identity.AccessControl.Declaration.for_AccessControlDeclarationReporter.when_reporting;

/// <summary>
/// An application without roles or authorized operations has nothing to say, so it says nothing.
/// </summary>
public class a_product_that_declares_nothing : given.a_product_reporting
{
    AccessControlDeclarationReport _report;

    async Task Because()
    {
        _report = await ReporterFor(AuthorizationManifest.Empty).Report(_eventStore);
        await ReadReported();
    }

    [Fact] void should_have_nothing_to_report() => _report.ShouldEqual(AccessControlDeclarationReport.NothingDeclared);
    [Fact] void should_report_nothing() => _reported.Count.ShouldEqual(0);
}
