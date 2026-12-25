// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Authoring.Invitations;

/// <summary>
/// An invitation to a tenant that has been neither accepted nor revoked.
/// </summary>
/// <param name="Id">The invitation.</param>
/// <param name="Email">The address the invitation was sent to.</param>
/// <param name="Name">The name of the invited person; empty when not given.</param>
/// <param name="Roles">The roles they hold when they accept.</param>
/// <param name="InvitedAt">When the invitation was made.</param>
[ReadModel]
public record PendingInvitation(InvitationId Id, string Email, string Name, IEnumerable<RoleName> Roles, DateTimeOffset InvitedAt)
{
    /// <summary>
    /// Gets the invitations to a tenant that are pending.
    /// </summary>
    /// <param name="product">The product.</param>
    /// <param name="tenant">The tenant.</param>
    /// <param name="caller">Who reads; only the operator reads another tenant than the one of the request.</param>
    /// <param name="invitations">The <see cref="IMemberInvitations"/> the host supplies; <see langword="null"/> when it has none.</param>
    /// <returns>The pending invitations; none when the host has no invitations.</returns>
    [Authorize(Policy = AccessControlPolicies.Read)]
    public static async Task<IEnumerable<PendingInvitation>> PendingFor(AccessControlProductId product, TenantId tenant, IAccessControlCaller caller, IMemberInvitations? invitations = null)
    {
        if (invitations is null || !AccessDecisions.MayRead(await caller.Current(), tenant))
        {
            return [];
        }

        return await invitations.Pending(product, tenant);
    }
}
