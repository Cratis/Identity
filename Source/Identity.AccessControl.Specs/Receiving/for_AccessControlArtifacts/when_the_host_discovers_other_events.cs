// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle;

namespace Cratis.Identity.AccessControl.Receiving.for_AccessControlArtifacts;

public class when_the_host_discovers_other_events : Specification
{
    AccessControlArtifacts _artifacts;

    void Establish()
    {
        var host = Substitute.For<IClientArtifactsProvider>();
        host.EventTypes.Returns([typeof(RoleAssignedToMember), typeof(ProductOwnerSetReceived), typeof(string)]);
        host.Reactors.Returns([typeof(object)]);
        _artifacts = new AccessControlArtifacts(host);
    }

    [Fact] void should_register_the_decisions_and_how_they_are_recorded() => _artifacts.EventTypes.ShouldContainOnly(typeof(RoleAssignedToMember), typeof(ProductOwnerSetReceived));
    [Fact] void should_register_no_reactor_of_the_host() => _artifacts.Reactors.ShouldBeEmpty();
}
