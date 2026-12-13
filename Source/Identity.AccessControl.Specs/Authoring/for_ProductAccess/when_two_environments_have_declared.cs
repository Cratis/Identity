// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.Authoring.Access;
using Cratis.Identity.AccessControl.given;

namespace Cratis.Identity.AccessControl.Authoring.for_ProductAccess;

public class when_two_environments_have_declared : Specification
{
    static readonly RoleName _preview = "Preview";
    ProductAccess _access;
    ProductAccess _staging;
    ProductAccess _configured;

    void Because()
    {
        _access = ProductAccess.Empty(Examples.Product)
            .Declaring(new AccessControlDeclared("Production", [new(Examples.Maintainer, "Maintains", [], false)], []))
            .Declaring(new AccessControlDeclared("Staging", [new(Examples.Maintainer, "Maintains", [], false), new(_preview, "Previews", [], false)], []))
            .Declaring(new AccessControlDeclared("Production", Examples.Declared, []));
        _staging = _access.In("Staging");
        _configured = ProductAccessReader.Of(_access, Examples.Product, new AccessControlAuthoringOptions { Environments = { [Examples.Product.Value] = "Staging" } });
    }

    [Fact] void should_count_the_latest_declaration_of_production_by_default() => _access.DeclaredRoles.Select(role => role.Name).ShouldContainOnly(Examples.Owner, Examples.Maintainer, Examples.Viewer, Examples.Billing);
    [Fact] void should_keep_the_declaration_of_the_other_environment() => _staging.DeclaredRoles.Select(role => role.Name).ShouldContainOnly(Examples.Maintainer, _preview);
    [Fact] void should_count_the_environment_configured_for_the_product() => _configured.Environment.ShouldEqual("Staging");
    [Fact] void should_not_know_a_role_only_another_environment_declares() => _access.DeclarationOf(_preview).ShouldBeNull();
    [Fact] void should_not_have_declared_in_an_environment_that_never_reported() => _access.In("Development").HasDeclared.ShouldBeFalse();
}
