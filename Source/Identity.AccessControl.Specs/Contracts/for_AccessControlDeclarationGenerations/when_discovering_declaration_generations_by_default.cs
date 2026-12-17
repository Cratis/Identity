// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.Contracts;
using Cratis.Chronicle.Contracts.Queries;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.EventSequences;
using Cratis.Chronicle.Testing.Events;
using DeclarationV1 = Cratis.Identity.AccessControl.Contracts.Generation1.AccessControlDeclared;
using ReceiptV1 = Cratis.Identity.AccessControl.Authoring.Decisions.Generation1.AccessControlDeclaredReceived;

namespace Cratis.Identity.AccessControl.Contracts.for_AccessControlDeclarationGenerations;

public class when_discovering_declaration_generations_by_default : Specification
{
    int[][] _storedGenerations;

    async Task Because()
    {
        using var store = new EventStoreForTesting();
        var declaration = new DeclarationV1("Production", [new("administrator", "", [], true)], []);
        _storedGenerations =
        [
            await Append(store, EventSequenceId.Outbox, declaration),
            await Append(store, EventSequenceId.Log, new ReceiptV1(declaration))
        ];
    }

    [Fact]
    void should_store_both_generations_of_the_declaration_and_its_receipt() =>
        Assert.All(_storedGenerations, generations => Assert.Equal([1, 2], generations));

    static async Task<int[]> Append(EventStoreForTesting store, EventSequenceId sequence, object original)
    {
        var source = EventSourceId.New();
        var result = await store.GetEventSequence(sequence).Append(source, original);
        Assert.True(result.IsSuccess, string.Join("; ", result.Errors));

        var services = ((IChronicleServicesAccessor)store.Connection).Services;
        var appended = await services.Sequences.FromSequenceNumber(new()
        {
            EventStore = store.Name.Value,
            Namespace = store.Namespace.Value,
            EventSequenceId = sequence.Value,
            FromEventSequenceNumber = EventSequenceNumber.First.Value,
            EventSourceId = source.Value
        }).EnsureSuccess();
        return Assert.Single(appended).GenerationalContent.Select(entry => entry.Key).Order().ToArray();
    }
}
