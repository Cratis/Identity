// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Clients.Requests.Events;
using Cratis.Identity.Contracts.Clients.Events;
using static Cratis.Identity.Clients.Requests.for_ClientRequestProcessor.given.RequestJournal;

namespace Cratis.Identity.Clients.Requests.for_ClientRequestProcessor;

public class when_the_requester_is_denied : Specification
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task should_commit_only_the_refusal_and_not_turn_it_into_permission_on_replay(bool retirement)
    {
        var journal = new given.RequestJournal();
        if (retirement)
        {
            var request = new ClientRetirementRequested(new(Guid.NewGuid()), "owner");
            await journal.Processor.Retire(Delivery, request, () => []);
            await journal.Processor.Retire(Delivery, request, () => ["owner"]);
        }
        else
        {
            await journal.Processor.Register(Delivery, Registration, (id, at) => ClientRequestDecisions.ForRegistration(
                Registration,
                [],
                new HashSet<string>(),
                new HashSet<string>(),
                id,
                at));
            await journal.Processor.Register(Delivery, Registration, Register);
        }

        var receipt = (ProductClientRequestProcessed)journal.Committed.Single().Content;
        receipt.Outcome.ShouldEqual("requester_not_security_owner");
    }
}
