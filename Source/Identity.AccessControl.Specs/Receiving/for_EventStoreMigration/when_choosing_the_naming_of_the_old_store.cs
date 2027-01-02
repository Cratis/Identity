// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Serialization;

namespace Cratis.Identity.AccessControl.Receiving.for_EventStoreMigration;

public class when_choosing_the_naming_of_the_old_store : Specification
{
    [Fact] void should_read_a_store_named_in_camel_case_that_way() => EventStoreMigration.SourceNaming("camelCase").ShouldBeOfExactType<CamelCaseNamingPolicy>();
    [Fact] void should_read_a_store_without_a_naming_with_the_default_naming() => EventStoreMigration.SourceNaming(null).ShouldBeOfExactType<DefaultNamingPolicy>();
}
