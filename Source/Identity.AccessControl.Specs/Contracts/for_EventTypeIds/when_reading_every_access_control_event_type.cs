// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.Events;
using Cratis.Identity.AccessControl.Authoring;
using Microsoft.Extensions.DependencyInjection;

namespace Cratis.Identity.AccessControl.Contracts.for_EventTypeIds;

public class when_reading_every_access_control_event_type : Specification
{
    static readonly Type[] _assemblyMarkers = [typeof(RoleAssignedToMember), typeof(AccessControlAuthoringOptions), typeof(AccessControlServiceCollectionExtensions)];

    [Fact]
    void should_prefix_every_event_type_id_with_access_control()
    {
        // The events are appended to a product's own event store, next to the product's event types; an id that is just the
        // type name (such as GroupRemoved) can already be taken there, and Chronicle then refuses to start.
        var unprefixed = _assemblyMarkers
            .Select(marker => marker.Assembly)
            .Distinct()
            .SelectMany(assembly => assembly.GetTypes())
            .Where(type => Attribute.IsDefined(type, typeof(EventTypeAttribute)))
            .Select(type => type.GetEventType().Id.Value)
            .Where(id => !id.StartsWith("AccessControl", StringComparison.Ordinal))
            .ToArray();

        unprefixed.ShouldBeEmpty();
    }
}
