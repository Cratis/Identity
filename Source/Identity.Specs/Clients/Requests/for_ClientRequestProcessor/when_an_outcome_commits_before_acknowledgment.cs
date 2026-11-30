// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Clients.Requests.Events;
using Cratis.Identity.Contracts.Clients.Events;
using static Cratis.Identity.Clients.Requests.for_ClientRequestProcessor.given.RequestJournal;

namespace Cratis.Identity.Clients.Requests.for_ClientRequestProcessor;

public class when_an_outcome_commits_before_acknowledgment : Specification
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task should_not_change_the_client_again_or_reevaluate_policy(bool retirement)
    {
        var journal = new given.RequestJournal();
        if (retirement)
        {
            var request = new ClientRetirementRequested(journal.SeedRegistration(Registration.ClientId), "owner");
            await journal.Processor.Retire(Delivery, request, () => ["owner"]);
            await journal.Processor.Retire(Delivery, request, () => throw new InvalidOperationException());
            journal.Committed.Count(item => item.Content is ClientRetired).ShouldEqual(1);
        }
        else
        {
            await journal.Processor.Register(Delivery, Registration, Register);
            await journal.Processor.Register(Delivery, Registration, (_, _) => throw new InvalidOperationException());
            journal.Committed.Count(item => item.Content is ClientRegistered).ShouldEqual(1);
        }

        journal.Committed.Count(item => item.Content is ProductClientRequestProcessed).ShouldEqual(1);
        journal.Attempts.Count.ShouldEqual(1);
    }

    [Fact]
    async Task should_not_acknowledge_different_content_at_a_processed_inbox_position()
    {
        var journal = new given.RequestJournal();
        await journal.Processor.Register(Delivery, Registration, Register);
        var other = Registration with { ClientId = "another-client" };
        var error = await Catch.Exception(() => journal.Processor.Register(Delivery, other, Register));

        error.ShouldBeOfExactType<InvalidOperationException>();
        journal.Attempts.Count.ShouldEqual(1);
    }
}
