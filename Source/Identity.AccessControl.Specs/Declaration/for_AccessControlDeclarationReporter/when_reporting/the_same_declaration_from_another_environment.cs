// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Declaration.for_AccessControlDeclarationReporter.when_reporting;

/// <summary>
/// Two environments report to the same store: what was reported is compared per environment, so each is reported once.
/// </summary>
public class the_same_declaration_from_another_environment : given.a_product_reporting
{
    AccessControlDeclarationReport _staging;
    AccessControlDeclarationReport _productionAgain;

    async Task Because()
    {
        await ReporterFor(MaintainerAndSupport, "Production").Report(_eventStore);
        _staging = await ReporterFor(MaintainerAndSupport, "Staging").Report(_eventStore);
        _productionAgain = await ReporterFor(MaintainerAndSupport, "Production").Report(_eventStore);
        await ReadReported();
    }

    [Fact] void should_report_the_other_environment() => _staging.ShouldEqual(AccessControlDeclarationReport.Reported);
    [Fact] void should_not_report_the_first_environment_again() => _productionAgain.ShouldEqual(AccessControlDeclarationReport.Unchanged);
    [Fact] void should_report_each_environment_once() => _reported.Select(_ => ((AccessControlDeclared)_.Content).Environment).ShouldEqual(["Production", "Staging"]);
}
