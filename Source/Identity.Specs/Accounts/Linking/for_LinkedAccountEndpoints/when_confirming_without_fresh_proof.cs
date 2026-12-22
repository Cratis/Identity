// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Arc.Commands;
using Cratis.Identity.Accounts.Linking.Confirming;

namespace Cratis.Identity.Accounts.Linking.for_LinkedAccountEndpoints;

public class when_confirming_without_fresh_proof : given.a_linked_account_request
{
    void Establish() => _commands.Execute(Arg.Any<ConfirmLink>(), Arg.Any<Action<IServiceProvider>>(), Arg.Any<CancellationToken>()).Returns(async call =>
    {
        call.ArgAt<Action<IServiceProvider>>(1)(_context.RequestServices);
        var result = await call.ArgAt<ConfirmLink>(0).Provide(_ceremony, null!, null!, null!, null!, null!, _clock);
        return result.TryGetError(out var refusal) ? new CommandResult { ValidationResults = [refusal] } : new CommandResult();
    });

    Task Because() => Send("confirm");

    [Fact] void should_forbid_confirmation() => _context.Response.StatusCode.ShouldEqual(403);
    [Fact] void should_require_upstream_proof() => ResponseBody.ShouldEqual(/*lang=json*/ """{"error":"fresh_proof_required"}""");
}
