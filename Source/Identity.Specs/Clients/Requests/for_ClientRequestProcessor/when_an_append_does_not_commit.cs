// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.Events.Constraints;
using Cratis.Identity.Clients.Requests.Events;
using Cratis.Identity.Contracts.Clients.Events;
using static Cratis.Identity.Clients.Requests.for_ClientRequestProcessor.given.RequestJournal;

namespace Cratis.Identity.Clients.Requests.for_ClientRequestProcessor;

public class when_an_append_does_not_commit : Specification
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task should_fault_then_retry_with_the_same_registration_facts(bool unrelatedConstraint)
    {
        var journal = new given.RequestJournal();
        journal.Failures.Enqueue(unrelatedConstraint
            ? new() { ConstraintViolations = [new(TypeOf(typeof(ClientRegistered)).Id, 0, ConstraintType.Unique, "unrelated", "refused", [])] }
            : new() { Errors = ["not committed"] });

        var error = await Catch.Exception(() => journal.Processor.Register(Delivery, Registration, Register));
        error.ShouldBeOfExactType<InvalidOperationException>();
        journal.Committed.ShouldBeEmpty();

        await journal.Processor.Register(Delivery, Registration, Register);
        var initial = journal.Attempts[0][0];
        var retried = journal.Committed.Single(item => item.Content is ClientRegistered);
        retried.Context.EventSourceId.ShouldEqual(initial.EventSourceId);
        ((ClientRegistered)retried.Content).RegisteredAt.ShouldEqual(((ClientRegistered)initial.Event).RegisteredAt);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task should_acknowledge_a_client_id_collision_only_with_the_committed_matching_client(bool matches)
    {
        var journal = new given.RequestJournal();
        journal.SeedRegistration(matches ? Registration.ClientId : "other-client");
        journal.Failures.Enqueue(new()
        {
            ConstraintViolations = [new(TypeOf(typeof(ClientRegistered)).Id, 0, ConstraintType.Unique, "unique-client-id", "refused", [])]
        });

        var error = await Catch.Exception(() => journal.Processor.Register(Delivery, Registration, Register));

        journal.Committed.Count(item => item.Content is ClientRegistered).ShouldEqual(1);
        journal.Committed.Count(item => item.Content is ProductClientRequestProcessed).ShouldEqual(matches ? 1 : 0);
        if (matches)
        {
            error.ShouldBeNull();
        }
        else
        {
            error.ShouldBeOfExactType<InvalidOperationException>();
        }
    }

    [Fact]
    async Task should_not_acknowledge_retirement_when_the_refusal_does_not_commit()
    {
        var journal = new given.RequestJournal();
        journal.Failures.Enqueue(new() { Errors = ["not committed"] });
        var request = new ClientRetirementRequested(new(Guid.NewGuid()), "owner");
        var error = await Catch.Exception(() => journal.Processor.Retire(Delivery, request, () => ["owner"]));

        error.ShouldBeOfExactType<InvalidOperationException>();
        journal.Committed.ShouldBeEmpty();
    }
}
