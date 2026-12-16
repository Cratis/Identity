// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.Compliance;
using Cratis.Chronicle.Schemas;
using Cratis.Identity.AccessControl.Authoring.Access;
using Cratis.Serialization;

namespace Cratis.Identity.AccessControl.Authoring.for_ProductAccess;

/// <summary>
/// What is derived from the declarations is not stored. Storing it put JSON pointer references into the read model's schema,
/// which the Chronicle kernel could not resolve when it wrote the state, so the product's access was never stored.
/// </summary>
public class when_generating_its_read_model_schema : Specification
{
    string _schema;

    void Because()
    {
        var generator = new JsonSchemaGenerator(
            Substitute.For<IComplianceMetadataResolver>(),
            new CamelCaseNamingPolicy(),
            Substitute.For<IDerivedTypes>());
        _schema = generator.GenerateForReadModel(typeof(ProductAccess)).ToJson();
    }

    [Fact] void should_store_the_declarations() => _schema.ShouldContain("\"declarations\"");
    [Fact] void should_not_store_the_declaration_that_counts() => _schema.ShouldNotContain("\"declaration\"");
    [Fact] void should_not_store_whether_it_has_declared() => _schema.ShouldNotContain("\"hasDeclared\"");
    [Fact] void should_not_store_the_declared_roles() => _schema.ShouldNotContain("\"declaredRoles\"");
    [Fact] void should_not_store_the_declared_operations() => _schema.ShouldNotContain("\"declaredOperations\"");
    [Fact] void should_hold_no_reference_the_kernel_resolves() => _schema.ShouldNotContain("$ref");
}
