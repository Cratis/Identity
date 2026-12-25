// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Monads;

namespace Cratis.Identity.AccessControl.Authoring.Invitations;

/// <summary>
/// Revokes a pending invitation to a tenant. Revoking one that is not pending changes nothing.
/// </summary>
/// <param name="Product">The product.</param>
/// <param name="Tenant">The tenant.</param>
/// <param name="Invitation">The invitation.</param>
[Command]
[Authorize(Policy = AccessControlPolicies.Manage)]
public record RevokeInvitation(AccessControlProductId Product, TenantId Tenant, InvitationId Invitation)
{
    /// <summary>
    /// Handles the command.
    /// </summary>
    /// <param name="caller">Who revokes.</param>
    /// <param name="invitations">The host's invitations; the command is refused when the host has none.</param>
    /// <returns>Nothing, or why it was refused.</returns>
    public async Task<Result<ValidationResult>> Handle(IAccessControlCaller caller, IMemberInvitations? invitations = null)
    {
        if (invitations is null)
        {
            return ValidationResult.Error("Invitations are not available here.");
        }

        var who = await caller.Current();
        if (!who.IsOperator && who.RequestTenant != Tenant)
        {
            return ValidationResult.Error("Invitations can only be changed in the tenant you are signed in to.");
        }

        await invitations.Revoke(Product, Tenant, Invitation);
        return Result<ValidationResult>.Success();
    }
}
