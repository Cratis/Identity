// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.given;

namespace Cratis.Identity.AccessControl.Authority.for_AccessControlRecords;

public class when_choosing_the_declaration_of_an_environment : Specification
{
    static readonly AccessControlDeclared _olderProduction = new("Production", [new(Examples.Viewer, "Views", [], false)], []);
    static readonly AccessControlDeclared _production = new("Production", Examples.Declared, []);
    static readonly AccessControlDeclared _staging = new("Staging", [new("Preview", "Previews", [], false)], []);
    AccessControlDeclared? _chosen;
    AccessControlDeclared? _missing;

    void Because()
    {
        object[] reported = [_olderProduction, _production, _staging];
        _chosen = AccessControlRecords.LatestIn(reported, "Production");
        _missing = AccessControlRecords.LatestIn(reported, "Development");
    }

    [Fact] void should_choose_the_latest_declaration_of_the_environment_even_when_another_reported_later() => _chosen.ShouldEqual(_production);
    [Fact] void should_choose_nothing_for_an_environment_that_never_reported() => _missing.ShouldBeNull();
}
