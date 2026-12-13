// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Claims;
using Cratis.Arc.Authorization;
using Cratis.Arc.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace Cratis.Identity.AccessControl.Authoring.Access;

/// <summary>
/// Represents an implementation of <see cref="IAccessControlCaller"/> that reads the caller from the principal of the request.
/// </summary>
/// <remarks>
/// The member is the identity provider and subject AuthProxy forwards. When a person acts on behalf of another, the
/// principal is the represented person and its actor the one acting: the decision is recorded as taken by the actor on
/// behalf of the represented person, and the rules see the represented person. The caller is the operator when the
/// ASP.NET Core authorization policy <see cref="AccessControlPolicies.Operate"/> admits them; a host that grants it through
/// an Arc-only policy replaces <see cref="IAccessControlCaller"/> as well.
/// </remarks>
/// <param name="principals">The <see cref="ICurrentPrincipalAccessor"/>.</param>
/// <param name="services">The services of the request, for the tenant and the authorization service when the host has them.</param>
/// <param name="time">The clock.</param>
public class AccessControlCaller(ICurrentPrincipalAccessor principals, IServiceProvider services, TimeProvider time) : IAccessControlCaller
{
    /// <summary>
    /// The claim of the identity provider, when the principal does not carry Arc's.
    /// </summary>
    public const string IdentityProviderClaim = "idp";

    /// <summary>
    /// Gets the member an identity is.
    /// </summary>
    /// <param name="identity">The identity.</param>
    /// <returns>The member, or <see langword="null"/> when the identity names no subject.</returns>
    public static Member? MemberOf(ClaimsIdentity? identity)
    {
        var subject = SubjectOf(identity);
        if (identity is null || string.IsNullOrWhiteSpace(subject))
        {
            return null;
        }

        var provider = identity.FindFirst(MicrosoftIdentityPlatformClaims.IdentityProvider)?.Value ?? identity.FindFirst(IdentityProviderClaim)?.Value ?? string.Empty;
        return new(provider, subject);
    }

    /// <summary>
    /// Gets who decides, from an identity: the actor when it acts on behalf of the identity, otherwise the identity.
    /// </summary>
    /// <param name="identity">The identity.</param>
    /// <returns>The <see cref="Decider"/>.</returns>
    public static Decider DeciderOf(ClaimsIdentity? identity)
    {
        if (identity?.Actor is { } actor)
        {
            return new(SubjectOf(actor) ?? string.Empty, actor.Name ?? string.Empty, SubjectOf(identity));
        }

        return new(SubjectOf(identity) ?? string.Empty, identity?.Name ?? string.Empty, null);
    }

    /// <inheritdoc/>
    public async Task<Caller> Current(CancellationToken cancellationToken = default)
    {
        var principal = principals.Current;
        var identity = principal?.Identities.FirstOrDefault(candidate => candidate.IsAuthenticated);
        var isOperator = principal is not null && identity is not null && await IsOperator(principal);
        return new(MemberOf(identity), DeciderOf(identity), isOperator, RequestTenant(), time.GetUtcNow());
    }

    static string? SubjectOf(ClaimsIdentity? identity) =>
        identity?.FindFirst("sub")?.Value ?? identity?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

    async Task<bool> IsOperator(ClaimsPrincipal principal)
    {
        var policies = services.GetService<IAuthorizationPolicyProvider>();
        var authorization = services.GetService<IAuthorizationService>();
        if (policies is null || authorization is null || await policies.GetPolicyAsync(AccessControlPolicies.Operate) is not { } policy)
        {
            return false;
        }

        return (await authorization.AuthorizeAsync(principal, policy)).Succeeded;
    }

    TenantId RequestTenant()
    {
        var tenant = services.GetService<Cratis.Arc.Tenancy.ITenantIdAccessor>()?.Current;
        return tenant is null || tenant == Cratis.Arc.Tenancy.TenantId.NotSet || tenant == Cratis.Arc.Tenancy.TenantId.Default || string.IsNullOrWhiteSpace(tenant.Value)
            ? TenantId.NotSet
            : new TenantId(tenant.Value);
    }
}
