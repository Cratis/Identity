// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Arc.Commands;
using Cratis.Arc.Validation;

namespace Cratis.Identity.Accounts.Linking.for_LinkedAccountEndpoints;

[PerFactSpecificationLifecycle]
public class when_the_operation_is_refused : given.a_linked_account_request
{
    [Theory]
    [InlineData("existing_account_proof_required", 401, "authentication_required")]
    [InlineData("fresh_existing_account_proof_required", 403, "reauthentication_required")]
    [InlineData("fresh_session_bound_upstream_proof_required", 403, "fresh_proof_required")]
    [InlineData("fresh_post_hold_proof_required", 403, "fresh_proof_required")]
    [InlineData("account_concurrency_conflict", 409, "conflict")]
    [InlineData("temporarily_unavailable", 503, "temporarily_unavailable")]
    [InlineData("last_or_unknown_upstream_key", 404, "link_not_available")]
    [InlineData("proposal_not_found", 404, "link_not_available")]
    [InlineData("terminal_proposal", 404, "link_not_available")]
    [InlineData("account_not_active", 404, "link_not_available")]
    public async Task should_return_only_the_public_error(string reason, int status, string error)
    {
        _commands.Execute(Arg.Any<object>(), Arg.Any<Action<IServiceProvider>>(), Arg.Any<CancellationToken>())
            .Returns(new CommandResult { ValidationResults = [ValidationResult.Error(reason)] });

        await Send("unlink");

        _context.Response.StatusCode.ShouldEqual(status);
        ResponseBody.ShouldEqual($$"""{"error":"{{error}}"}""");
        _context.Response.Headers.CacheControl.ToString().ShouldEqual("no-store");
    }

    [Fact]
    public async Task should_propagate_unexpected_errors()
    {
        var failure = new InvalidOperationException();
        _commands.Execute(Arg.Any<object>(), Arg.Any<Action<IServiceProvider>>(), Arg.Any<CancellationToken>()).Returns(Task.FromException<CommandResult>(failure));

        (await Record.ExceptionAsync(() => Send("unlink"))).ShouldEqual(failure);
    }
}
