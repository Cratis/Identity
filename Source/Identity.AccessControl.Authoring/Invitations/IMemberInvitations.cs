// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Authoring.Invitations;

/// <summary>
/// The port a host supplies to invite people into a tenant. Access control knows nothing of how an invitation is made or sent:
/// a host with an invitation system registers an implementation, and a host without one has no invitations and no invite button.
/// </summary>
public interface IMemberInvitations
{
    /// <summary>
    /// Invites a person into a tenant with the roles they will hold when they accept.
    /// </summary>
    /// <param name="product">The product.</param>
    /// <param name="tenant">The tenant.</param>
    /// <param name="invitation">Who to invite and with which roles.</param>
    /// <param name="invitedBy">Who invites, as a person the host knows.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>The id of the invitation.</returns>
    Task<InvitationId> Invite(AccessControlProductId product, TenantId tenant, MemberInvitation invitation, InvitedBy invitedBy, CancellationToken cancellationToken = default);

    /// <summary>
    /// Revokes a pending invitation. Revoking one that is not pending changes nothing.
    /// </summary>
    /// <param name="product">The product.</param>
    /// <param name="tenant">The tenant.</param>
    /// <param name="invitation">The invitation.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>An awaitable task.</returns>
    Task Revoke(AccessControlProductId product, TenantId tenant, InvitationId invitation, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sends a pending invitation again.
    /// </summary>
    /// <param name="product">The product.</param>
    /// <param name="tenant">The tenant.</param>
    /// <param name="invitation">The invitation.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>An awaitable task.</returns>
    Task Resend(AccessControlProductId product, TenantId tenant, InvitationId invitation, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists the invitations to a tenant that are not accepted or revoked.
    /// </summary>
    /// <param name="product">The product.</param>
    /// <param name="tenant">The tenant.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>The pending invitations.</returns>
    Task<IReadOnlyList<PendingInvitation>> Pending(AccessControlProductId product, TenantId tenant, CancellationToken cancellationToken = default);
}
