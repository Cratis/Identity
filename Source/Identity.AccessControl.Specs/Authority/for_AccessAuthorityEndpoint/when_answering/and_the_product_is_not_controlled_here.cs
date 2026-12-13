// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.given;

namespace Cratis.Identity.AccessControl.Authority.for_AccessAuthorityEndpoint.when_answering;

public class and_the_product_is_not_controlled_here : given.an_authority_endpoint
{
    int _status;

    async Task Because()
    {
        VerifiedAs(PrincipalOf(Examples.Ada));
        (_status, _) = await Run(await AccessAuthorityEndpoint.Handle(_context, Guid.NewGuid().ToString("D")));
    }

    [Fact] void should_answer_not_found() => _status.ShouldEqual(404);
}
