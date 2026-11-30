// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Accounts;
using Cratis.Identity.Accounts.Lookup;
using Cratis.Identity.Authorization;
using Cratis.Identity.Authorization.TokenExchange;
using Cratis.Identity.Contracts;
using Cratis.Identity.Contracts.Accounts;
using Cratis.Identity.given;
using Cratis.Identity.Resources;
using Cratis.Identity.Revocation;
using Cratis.Identity.Tenants;
using Cratis.Identity.Upstream;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using OpenIddict.Abstractions;
using OpenIddict.Server;
using OpenIddict.Server.AspNetCore;
using static OpenIddict.Abstractions.OpenIddictConstants;
using static OpenIddict.Server.OpenIddictServerEvents;

namespace Cratis.Identity.RevocationSpecs.given;

public class a_contended_refresh : for_RedeemRefreshTokenOnce.given.a_refresh_token_request
{
    protected static readonly Guid AuthenticatingLinkId = Guid.Parse("44444444-4444-4444-8444-444444444444");

    private protected SharedFenceStore _authority;
    private protected GrantRevocation _grants;
    private protected ReadRefreshGrant _read;
    private protected RefreshIssuance _loserIssuance;
    protected ProcessSignInContext _loser;
    protected ValidateTokenContext _validation;
    private protected GrantState _final;
    protected readonly TaskCompletionSource _consumed = new(TaskCreationOptions.RunContinuationsAsynchronously);
    protected readonly TaskCompletionSource _release = new(TaskCreationOptions.RunContinuationsAsynchronously);

    async Task Establish()
    {
        _authority = new SharedFenceStore();
        await _authority.RecordFamilyStart(new FamilyStart(AuthorizationId, TokenId, FenceDoubles.Subject, _time.GetUtcNow(), _time.GetUtcNow().AddDays(30), AuthenticatingLinkId), CancellationToken.None);
        _grants = new(_tokens, _authorizations, _authority, FenceDoubles.Confirmation(_authority));
        _read = new(_authority, _tokens, _authorizations, _time);
        _handler = new(_tokens, _grants, _time, _authority, _read, _issuance);
        _tokens.HasStatusAsync(_token, Statuses.Valid, Arg.Any<CancellationToken>()).Returns(true);
        _tokens.TryRedeemAsync(_token, Arg.Any<CancellationToken>()).Returns(_ => new ValueTask<bool>(CompleteRedemption()));
        _loserIssuance = new();
        var transaction = new OpenIddictServerTransaction
        {
            Request = _context.Request,
            EndpointType = OpenIddictServerEndpointType.Token,
            Options = _context.Options,
            Logger = _context.Logger
        };
        _loser = new ProcessSignInContext(transaction);
        var principal = _context.Transaction.GetProperty<ProcessAuthenticationContext>(typeof(ProcessAuthenticationContext).FullName).RefreshTokenPrincipal;
        transaction.SetProperty(typeof(ProcessAuthenticationContext).FullName, new ProcessAuthenticationContext(transaction) { RefreshTokenPrincipal = principal.Clone() });
        _validation = new ValidateTokenContext(transaction)
        {
            TokenId = TokenId,
            AuthorizationId = AuthorizationId,
            Principal = principal.Clone().SetTokenType(TokenTypeIdentifiers.RefreshToken)
        };
    }

    protected Task<IResult> ReachTokenEndpoint() => ReachTokenEndpoint("1700000000", new Dictionary<string, bool> { ["audience"] = false });

    /// <summary>
    /// Reaches the token endpoint with a refresh grant carrying the given authentication time, bound to the given audiences (audience to whether the resource receives upstream identity).
    /// </summary>
    /// <param name="authTime">The grant's <c language="text">auth_time</c> claim, or <see langword="null"/> for none.</param>
    /// <param name="audiences">The granted audiences and their upstream-identity flag.</param>
    /// <returns>The endpoint's <see cref="IResult"/>.</returns>
    protected async Task<IResult> ReachTokenEndpoint(string? authTime, IReadOnlyDictionary<string, bool> audiences)
    {
        var account = new Account(new(FenceDoubles.Subject), "Member", null, AccountStatus.Active, [new LinkedUpstreamKey(AuthenticatingLinkId, GitHubConnection.FixedConnectionId, GitHubConnection.Issuer, "42", "member", DateTimeOffset.UnixEpoch)]);
        var principal = _validation.Principal.Clone()
            .SetClaim(Claims.Subject, FenceDoubles.Subject)
            .SetClaim(IdentityClaims.TenantId, "tenant")
            .SetClaim(Claims.AuthenticationTime, authTime)
            .SetClaim(Claims.Name, "Member")
            .SetClaim(Claims.PreferredUsername, "member")
            .SetClaim(IdentityClaims.GitHubId, "42")
            .SetClaim(AuthenticatingLink.ClaimType, AuthenticatingLinkId.ToString("D"))
            .SetResources([.. audiences.Keys]);
        var accounts = Substitute.For<IAccountReader>();
        accounts.FindActive(Arg.Any<AccountSubject>(), Arg.Any<CancellationToken>()).Returns(account);
        var resources = Substitute.For<IResourceCatalog>();
        var tenants = Substitute.For<ITenantDirectory>();
        foreach (var (audience, receivesUpstreamIdentity) in audiences)
        {
            var resource = new ResourceServer(audience, "Resource", [], [], receivesUpstreamIdentity);
            resources.FindByAudience(audience).Returns(resource);
            tenants.SelectableTenants(account, resource, Arg.Any<CancellationToken>()).Returns(new TenantsListed([new("tenant", "Tenant")]));
        }

        var authentication = Substitute.For<IAuthenticationService>();
        authentication.AuthenticateAsync(Arg.Any<HttpContext>(), Arg.Any<string>()).Returns(AuthenticateResult.Success(new(principal, "test")));
        await using var services = new ServiceCollection().AddSingleton(authentication).BuildServiceProvider();
        var http = new DefaultHttpContext { RequestServices = services };
        http.Features.Set(new OpenIddictServerAspNetCoreFeature { Transaction = _context.Transaction });
        var endpoint = new TokenEndpoint(accounts, Substitute.For<IGrantPolicy>(), resources, tenants, NullLogger<TokenEndpoint>.Instance, _authority, new Device.DeviceGrantAdmission(new RecoveryGate(), Substitute.For<IIndependentFenceLog>(), _tokens, _authorizations, _authority, accounts), ExchangeGrant());
        return await endpoint.Handle(http);
    }

    static TokenExchangeGrant ExchangeGrant() => new(
        Substitute.For<ISubjectTokenValidator>(),
        new SubjectTokenReplayGuard(TimeProvider.System),
        Substitute.For<IUpstreamKeyResolver>(),
        Substitute.For<IAccountReader>(),
        Substitute.For<IResourceCatalog>(),
        Substitute.For<ITenantDirectory>(),
        Configurations.WithTokenExchange().AsOptions(),
        TimeProvider.System,
        NullLogger<TokenExchangeGrant>.Instance);

    async Task<bool> CompleteRedemption()
    {
        _consumed.TrySetResult();
        await _release.Task.WaitAsync(TimeSpan.FromSeconds(10), TimeProvider.System);
        return true;
    }

    private protected RedeemRefreshTokenOnce LosingHandler() => new(_tokens, _grants, _time, _authority, _read, _loserIssuance);

    private protected RejectFencedGrants LosingGuard() => new(_authority, _grants, _loserIssuance);
}
