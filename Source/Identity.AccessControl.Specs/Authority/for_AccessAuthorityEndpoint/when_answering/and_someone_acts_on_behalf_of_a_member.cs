// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;
using Cratis.Identity.AccessControl.given;

namespace Cratis.Identity.AccessControl.Authority.for_AccessAuthorityEndpoint.when_answering;

public class and_someone_acts_on_behalf_of_a_member : given.an_authority_endpoint
{
    int _status;
    JsonElement? _body;

    async Task Because()
    {
        VerifiedAs(PrincipalOf(Examples.Ada, actor: Examples.Grace));
        (_status, _body) = await Run(await AccessAuthorityEndpoint.Handle(_context, Examples.Product.Value.ToString("D")));
    }

    [Fact] void should_answer() => _status.ShouldEqual(200);

    [Fact]
    void should_give_the_roles_of_the_represented_member() =>
        _body!.Value.GetProperty("roles").EnumerateArray().Select(role => role.GetString()).ShouldContainOnly(Examples.Maintainer.Value, Examples.Viewer.Value);

    [Fact] void should_never_deny() => _body!.Value.GetProperty("isAuthorized").GetBoolean().ShouldBeTrue();

    [Fact] void should_say_the_caller_is_authenticated() => _body!.Value.GetProperty("isAuthenticated").GetBoolean().ShouldBeTrue();
}
