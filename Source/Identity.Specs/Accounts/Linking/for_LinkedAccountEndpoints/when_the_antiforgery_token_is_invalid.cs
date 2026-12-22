// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.Accounts.Linking.for_LinkedAccountEndpoints;

[PerFactSpecificationLifecycle]
public class when_the_antiforgery_token_is_invalid : given.a_linked_account_request
{
    void Establish() => _antiforgery.IsRequestValidAsync(_context).Returns(false);

    [Theory]
    [InlineData("unlink")]
    [InlineData("reject")]
    [InlineData("confirm")]
    public async Task should_refuse_without_executing_a_command(string action)
    {
        await Send(action);

        _context.Response.StatusCode.ShouldEqual(400);
        ResponseBody.ShouldEqual(/*lang=json*/ """{"error":"invalid_request"}""");
        _commands.ReceivedCalls().ShouldBeEmpty();
    }
}
