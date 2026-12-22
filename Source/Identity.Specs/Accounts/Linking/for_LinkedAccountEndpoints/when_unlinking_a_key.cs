// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Accounts.Linking.Unlinking;

namespace Cratis.Identity.Accounts.Linking.for_LinkedAccountEndpoints;

public class when_unlinking_a_key : given.a_linked_account_request
{
    Task Because() => Send("unlink");

    [Fact] void should_report_success_without_a_body() => _context.Response.StatusCode.ShouldEqual(204);
    [Fact] void should_target_the_route_id() => ((UnlinkUpstreamKey)_command).LinkId.Value.ShouldEqual(_id);
    [Fact] void should_use_the_cookie_principal() => _ceremony.Session.ShouldEqual(_session);
    [Fact] void should_pass_request_cancellation() => _cancellation.ShouldEqual(_context.RequestAborted);
}
