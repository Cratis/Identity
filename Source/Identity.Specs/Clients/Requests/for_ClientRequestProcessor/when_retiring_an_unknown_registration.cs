// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Clients.Requests.Events;
using Cratis.Identity.Contracts.Clients.Events;
using static Cratis.Identity.Clients.Requests.for_ClientRequestProcessor.given.RequestJournal;

namespace Cratis.Identity.Clients.Requests.for_ClientRequestProcessor;

public class when_retiring_an_unknown_registration : Specification
{
    [Fact]
    async Task should_commit_a_single_refusal_even_when_redelivered()
    {
        var journal = new given.RequestJournal();
        var request = new ClientRetirementRequested(new(Guid.NewGuid()), "owner");
        await journal.Processor.Retire(Delivery, request, () => ["owner"]);
        await journal.Processor.Retire(Delivery, request, () => throw new InvalidOperationException());

        var receipt = (ProductClientRequestProcessed)journal.Committed.Single().Content;
        receipt.Outcome.ShouldEqual("client_not_active");
    }
}
