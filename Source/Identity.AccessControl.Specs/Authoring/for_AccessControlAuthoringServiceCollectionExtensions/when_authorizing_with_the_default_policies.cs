// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Cratis.Identity.AccessControl.Authoring.for_AccessControlAuthoringServiceCollectionExtensions;

public class when_authorizing_with_the_default_policies : Specification
{
    static readonly ClaimsPrincipal _administrator = PrincipalWith(AccessControlRoles.AccessAdministrator);
    static readonly ClaimsPrincipal _reader = PrincipalWith(AccessControlRoles.AccessReader);
    static readonly ClaimsPrincipal _maintainer = PrincipalWith("Maintainer");

    IAuthorizationService _authorization;
    bool _administratorManages;
    bool _readerManages;
    bool _readerReads;
    bool _maintainerReads;
    bool _administratorOperates;

    void Establish()
    {
        var services = new ServiceCollection().AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance).AddLogging();
        services.AddAccessControlAuthoring();
        _authorization = services.BuildServiceProvider().GetRequiredService<IAuthorizationService>();
    }

    async Task Because()
    {
        _administratorManages = (await _authorization.AuthorizeAsync(_administrator, AccessControlPolicies.Manage)).Succeeded;
        _readerManages = (await _authorization.AuthorizeAsync(_reader, AccessControlPolicies.Manage)).Succeeded;
        _readerReads = (await _authorization.AuthorizeAsync(_reader, AccessControlPolicies.Read)).Succeeded;
        _maintainerReads = (await _authorization.AuthorizeAsync(_maintainer, AccessControlPolicies.Read)).Succeeded;
        _administratorOperates = (await _authorization.AuthorizeAsync(_administrator, AccessControlPolicies.Operate)).Succeeded;
    }

    [Fact] void should_let_an_access_administrator_manage() => _administratorManages.ShouldBeTrue();

    [Fact] void should_not_let_an_access_reader_manage() => _readerManages.ShouldBeFalse();

    [Fact] void should_let_an_access_reader_read() => _readerReads.ShouldBeTrue();

    [Fact] void should_not_let_a_product_role_read() => _maintainerReads.ShouldBeFalse();

    [Fact] void should_grant_operating_to_nobody() => _administratorOperates.ShouldBeFalse();

    static ClaimsPrincipal PrincipalWith(string role) => new(new ClaimsIdentity([new Claim("sub", "someone"), new Claim(ClaimTypes.Role, role)], "forwarded"));
}
