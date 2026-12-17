// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;
using Cratis.Chronicle.Contracts;
using Cratis.Chronicle.Contracts.Queries;
using Cratis.Chronicle.Contracts.Sequences;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.EventSequences;
using Cratis.Chronicle.Testing;
using Cratis.Chronicle.Testing.Events;
using Cratis.Identity.AccessControl.Authoring.Decisions;
using DeclarationV1 = Cratis.Identity.AccessControl.Contracts.Generation1.AccessControlDeclared;
using ReceiptV1 = Cratis.Identity.AccessControl.Authoring.Decisions.Generation1.AccessControlDeclaredReceived;

namespace Cratis.Identity.AccessControl.Contracts.for_AccessControlDeclarationGenerations;

public class when_reading_other_generations : Specification
{
    EventStoreForTesting _store;
    JsonElement[] _upcastRoles;
    JsonElement[] _downcastRoles;

    void Establish() => _store = new EventStoreForTesting(null, new InMemoryClientArtifactsProvider
    {
        EventTypes = [typeof(DeclarationV1), typeof(AccessControlDeclared), typeof(ReceiptV1), typeof(AccessControlDeclaredReceived)],
        EventTypeMigrators = [typeof(AccessControlDeclaredV1ToV2), typeof(AccessControlDeclaredReceivedV1ToV2)]
    });

    async Task Because()
    {
        var original = new DeclarationV1("Production", [new("administrator", "", [], true), new("reader", "", [], false)], []);
        var current = new AccessControlDeclared("Production", [new("administrator", "", [], true, true), new("reader", "", [], false, true)], []);
        var source = EventSourceId.New();

        // Declarations are public and go to the outbox; receipts are private and go to the event log.
        var declarations = await Append(EventSequenceId.Outbox, source, [original, current]);
        var receipts = await Append(EventSequenceId.Log, source, [new ReceiptV1(original), new AccessControlDeclaredReceived(current)]);

        _upcastRoles = [Roles(declarations[0].GenerationalContent, 2, receipt: false), Roles(receipts[0].GenerationalContent, 2, receipt: true)];
        _downcastRoles = [Roles(declarations[1].GenerationalContent, 1, receipt: false), Roles(receipts[1].GenerationalContent, 1, receipt: true)];
    }

    void Destroy() => _store.Dispose();

    [Fact]
    void should_default_every_upcast_role_to_not_be_a_system_owner() =>
        Assert.All(_upcastRoles, roles =>
        {
            Assert.Equal(2, roles.GetArrayLength());
            Assert.All(roles.EnumerateArray(), role => Assert.False(role.GetProperty("systemOwner").GetBoolean()));
        });

    [Fact]
    void should_drop_system_ownership_from_every_downcast_role() =>
        Assert.All(_downcastRoles, roles =>
        {
            Assert.Equal(2, roles.GetArrayLength());
            Assert.All(roles.EnumerateArray(), role => Assert.False(role.TryGetProperty("systemOwner", out _)));
        });

    async Task<AppendedEventResponse[]> Append(EventSequenceId sequence, EventSourceId source, object[] events)
    {
        var append = await _store.GetEventSequence(sequence).AppendMany(source, events);
        Assert.True(append.IsSuccess, string.Join("; ", append.Errors.Select(_ => _.ToString())) + " | " + string.Join("; ", append.ConstraintViolations.Select(_ => _.ToString())));

        // Read the stored JSON: deserializing the records would mask both missing defaults and extra fields.
        var services = ((IChronicleServicesAccessor)_store.Connection).Services;
        return (await services.Sequences.FromSequenceNumber(new()
        {
            EventStore = _store.Name.Value,
            Namespace = _store.Namespace.Value,
            EventSequenceId = sequence.Value,
            FromEventSequenceNumber = EventSequenceNumber.First.Value,
            EventSourceId = source.Value
        }).EnsureSuccess()).ToArray();
    }

    static JsonElement Roles(IEnumerable<KeyValuePair<int, string>> generations, int generation, bool receipt)
    {
        var content = JsonSerializer.Deserialize<JsonElement>(generations.Single(entry => entry.Key == generation).Value);
        return (receipt ? content.GetProperty("declaration") : content).GetProperty("roles");
    }
}
