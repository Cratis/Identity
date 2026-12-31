// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle;
using Cratis.Serialization;

namespace Cratis.Identity.AccessControl.Receiving.for_ProductChronicle;

public class when_choosing_the_client_of_the_products : Specification
{
    IChronicleClient _own;
    IServiceProvider _camelCaseHost;
    IServiceProvider _defaultHost;
    ProductChronicle _defaultChronicle;

    void Establish()
    {
        _own = Substitute.For<IChronicleClient>();
        _own.Options.Returns(new ChronicleOptions());
        _camelCaseHost = Substitute.For<IServiceProvider>();
        _camelCaseHost.GetService(typeof(INamingPolicy)).Returns(new CamelCaseNamingPolicy());
        _defaultHost = Substitute.For<IServiceProvider>();
        _defaultHost.GetService(typeof(INamingPolicy)).Returns(new DefaultNamingPolicy());
        _defaultChronicle = new ProductChronicle(_own, _defaultHost);
    }

    [Fact] void should_use_the_client_of_the_host_when_it_names_the_properties_in_camel_case() => new ProductChronicle(_own, _camelCaseHost).Client.ShouldEqual(_own);
    [Fact] void should_use_a_client_of_its_own_when_the_host_names_them_another_way() => _defaultChronicle.Client.ShouldNotEqual(_own);
    [Fact] void should_keep_that_client_for_every_use() => ReferenceEquals(_defaultChronicle.Client, _defaultChronicle.Client).ShouldBeTrue();
}
