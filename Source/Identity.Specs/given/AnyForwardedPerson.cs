// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Accounts;
using Cratis.Identity.Upstream;
using Microsoft.AspNetCore.Http;

namespace Cratis.Identity.given;

/// <summary>
/// Stands in for the check that a session belongs to the forwarded person, for specifications about something else.
/// </summary>
internal static class AnyForwardedPerson
{
    /// <summary>Creates a check that accepts every session.</summary>
    /// <returns>The check.</returns>
    public static IForwardedPerson Create()
    {
        var forwarded = Substitute.For<IForwardedPerson>();
        forwarded.IsTheForwardedPerson(Arg.Any<HttpContext>(), Arg.Any<Account>()).Returns(true);
        return forwarded;
    }
}
