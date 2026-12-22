// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Claims;
using System.Text;
using Cratis.Arc.Commands;
using Cratis.Identity.Accounts.given;
using Cratis.Identity.Authorization;
using Cratis.Identity.Contracts.Accounts;
using Cratis.Identity.Protocol;
using Cratis.Identity.Upstream;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Cratis.Identity.Accounts.Linking.for_LinkedAccountEndpoints.given;

public class a_linked_account_request : Specification
{
    private protected readonly LinkCeremony _ceremony = new();
    private protected readonly AccountClock _clock = new();
    private protected readonly IProtocolCommands _commands = Substitute.For<IProtocolCommands>();
    private protected AccountLinking _links;
    protected readonly DefaultHttpContext _context = new();
    protected readonly Guid _id = Guid.NewGuid();
    protected readonly IAuthenticationService _authentication = Substitute.For<IAuthenticationService>();
    protected readonly IAntiforgery _antiforgery = Substitute.For<IAntiforgery>();
    protected ClaimsPrincipal _session;
    protected object _command;
    protected CancellationToken _cancellation;

    ServiceProvider _services;
    MemoryStream _body;

    void Establish()
    {
        _services = new ServiceCollection().AddLogging().AddSingleton(_ceremony).AddSingleton(_authentication).BuildServiceProvider();
        _body = new MemoryStream();
        _context.RequestServices = _services;
        _context.Response.Body = _body;
        _context.RequestAborted = TestContext.Current.CancellationToken;
        _context.User = EventSourcedAccountPrincipal.For(AccountSubject.New(), "ambient", _clock);
        _session = EventSourcedAccountPrincipal.For(AccountSubject.New(), "session", _clock);
        _authentication.AuthenticateAsync(_context, IdentitySchemes.Session)
            .Returns(AuthenticateResult.Success(new AuthenticationTicket(_session, IdentitySchemes.Session)));
        _antiforgery.IsRequestValidAsync(_context).Returns(true);
        _commands.Execute(Arg.Any<object>(), Arg.Any<Action<IServiceProvider>>(), Arg.Any<CancellationToken>()).Returns(call =>
        {
            _command = call.ArgAt<object>(0);
            _cancellation = call.ArgAt<CancellationToken>(2);
            call.ArgAt<Action<IServiceProvider>>(1)(_services);
            return new CommandResult();
        });
        _links = new(_commands);
    }

    async Task Destroy()
    {
        await _services.DisposeAsync();
        await _body.DisposeAsync();
    }

    protected async Task Send(string action)
    {
        var result = action switch
        {
            "unlink" => await LinkedAccountEndpoints.Unlink(_context, _id, _links, _antiforgery),
            "reject" => await LinkedAccountEndpoints.Reject(_context, _id, _links, _antiforgery),
            "confirm" => await LinkedAccountEndpoints.Confirm(_context, _id, _links, _antiforgery),
            _ => throw new ArgumentOutOfRangeException(nameof(action))
        };
        await result.ExecuteAsync(_context);
    }

    protected string ResponseBody => Encoding.UTF8.GetString(_body.ToArray());
}
