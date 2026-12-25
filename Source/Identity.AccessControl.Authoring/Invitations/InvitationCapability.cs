// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.ReadModels;

namespace Cratis.Identity.AccessControl.Authoring.Invitations;

/// <summary>
/// Tells a screen whether people can be invited from here, and which roles the caller may invite them with.
/// </summary>
/// <param name="Available">Whether the host supplies invitations. When it does not, nothing about invitations is shown.</param>
/// <param name="InvitableRoles">The roles the caller may invite with: the declared ones, without those only the operator assigns unless the caller is the operator.</param>
[ReadModel]
public record InvitationCapability(bool Available, IEnumerable<RoleName> InvitableRoles)
{
    /// <summary>
    /// Gets what the caller can do about invitations in a tenant.
    /// </summary>
    /// <param name="product">The product.</param>
    /// <param name="tenant">The tenant.</param>
    /// <param name="readModels">The <see cref="IReadModels"/> of the operator's namespace.</param>
    /// <param name="caller">Who asks.</param>
    /// <param name="options">The authoring options.</param>
    /// <param name="invitations">The <see cref="IMemberInvitations"/> the host supplies; <see langword="null"/> when it has none.</param>
    /// <returns>The capability.</returns>
    [Authorize(Policy = AccessControlPolicies.Read)]
    public static async Task<InvitationCapability> For(AccessControlProductId product, TenantId tenant, IReadModels readModels, IAccessControlCaller caller, IOptions<AccessControlAuthoringOptions> options, IMemberInvitations? invitations = null)
    {
        if (invitations is null || !AccessDecisions.MayRead(await caller.Current(), tenant))
        {
            return new(false, []);
        }

        var access = await ProductAccessReader.Read(readModels, product, options.Value.EnvironmentOf(product));
        return new(true, InvitationRules.InvitableRoles(access, await caller.Current()));
    }
}
