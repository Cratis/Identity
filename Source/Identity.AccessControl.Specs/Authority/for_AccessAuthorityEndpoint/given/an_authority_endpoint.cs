// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Claims;
using System.Text.Json;
using Cratis.Identity.AccessControl.Configuration;
using Cratis.Identity.AccessControl.given;
using Cratis.Identity.AccessControl.Holding;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Cratis.Identity.AccessControl.Authority.for_AccessAuthorityEndpoint.given;

/// <summary>
/// A host that controls access for <see cref="Examples.Product"/>, where Ada holds Maintainer in Acme and Grace holds Viewer.
/// </summary>
public class an_authority_endpoint : Specification
{
    protected IAccessControlRecords _records;
    protected IAuthenticationService _authentication;
    protected DefaultHttpContext _context;
    protected AccessControlProductOptions _product;

    void Establish()
    {
        _product = new() { Product = Examples.Product.Value, EventStore = "Product" };
        _records = Substitute.For<IAccessControlRecords>();
        _records.Ownership(Arg.Any<AccessControlProductOptions>(), Arg.Any<CancellationToken>()).Returns(call => new ProductOwnership(call.Arg<AccessControlProductOptions>().Owner() ?? TenantId.NotSet, call.Arg<AccessControlProductOptions>().OwnerMembersMayEnterAnyTenant));
        _records.Tenant(_product, Examples.Acme, Arg.Any<CancellationToken>()).Returns(TenantAccess.Of(
            Examples.Product.Value.ToString("D"),
            [
                new RoleAssignedToMember(Examples.Acme, Examples.Ada, Examples.Maintainer, Examples.Monday, Examples.Operator),
                new RoleAssignedToMember(Examples.Acme, Examples.Grace, Examples.Viewer, Examples.Monday, Examples.Operator)
            ]));
        _records.Machines(_product, Arg.Any<CancellationToken>()).Returns(MachineAccess.Empty(Examples.Product.Value.ToString("D")));
        _records.DeclaredRoles(_product, Arg.Any<CancellationToken>()).Returns(Examples.Declared);
        _authentication = Substitute.For<IAuthenticationService>();

        var services = new ServiceCollection()
            .AddSingleton(_records)
            .AddSingleton<RoleAuthority>()
            .AddSingleton(_authentication)
            .AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance);
        services.AddOptions<AccessControlOptions>().Configure(options => options.Products["product"] = _product);
        _context = new DefaultHttpContext { RequestServices = services.BuildServiceProvider() };
        _context.Response.Body = new MemoryStream();
        _context.Request.Headers[AccessCallers.TenantHeader] = Examples.Acme.Value;
    }

    /// <summary>
    /// Makes the forwarded identity verify as a principal.
    /// </summary>
    /// <param name="principal">The verified principal.</param>
    protected void VerifiedAs(ClaimsPrincipal principal) =>
        _authentication.AuthenticateAsync(_context, AccessAuthorityEndpoint.Scheme)
            .Returns(AuthenticateResult.Success(new AuthenticationTicket(principal, AccessAuthorityEndpoint.Scheme)));

    /// <summary>
    /// Builds a principal for a member, optionally acted for by another.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <param name="actor">The member acting on their behalf, if any.</param>
    /// <returns>The principal.</returns>
    protected static ClaimsPrincipal PrincipalOf(Member member, Member? actor = null)
    {
        var identity = new ClaimsIdentity([new Claim("sub", member.Subject), new Claim(Arc.Identity.MicrosoftIdentityPlatformClaims.IdentityProvider, member.IdentityProvider)], "forwarded");
        if (actor is not null)
        {
            identity.Actor = new ClaimsIdentity([new Claim("sub", actor.Subject)], "forwarded");
        }

        return new(identity);
    }

    /// <summary>
    /// Runs the result and reads the answer.
    /// </summary>
    /// <param name="result">The result of the endpoint.</param>
    /// <returns>The status and the answer, if there is one.</returns>
    protected async Task<(int Status, JsonElement? Body)> Run(IResult result)
    {
        await result.ExecuteAsync(_context);
        _context.Response.Body.Position = 0;
        var body = _context.Response.Body.Length == 0 ? (JsonElement?)null : (await JsonDocument.ParseAsync(_context.Response.Body)).RootElement;
        return (_context.Response.StatusCode, body);
    }
}
