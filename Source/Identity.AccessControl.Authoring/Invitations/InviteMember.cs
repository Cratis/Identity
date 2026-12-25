// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Monads;

namespace Cratis.Identity.AccessControl.Authoring.Invitations;

/// <summary>
/// Invites a person into a tenant with the roles they hold when they accept. The invitation is made through the host's
/// <see cref="IMemberInvitations"/>, within the roles the caller may assign.
/// </summary>
/// <param name="Product">The product.</param>
/// <param name="Tenant">The tenant.</param>
/// <param name="Email">The email address of the person.</param>
/// <param name="Name">The name of the person; empty when not known.</param>
/// <param name="RolesToHold">The roles they hold when they accept.</param>
[Command]
[Authorize(Policy = AccessControlPolicies.Manage)]
public record InviteMember(AccessControlProductId Product, TenantId Tenant, string Email, string Name, IEnumerable<RoleName> RolesToHold)
{
    /// <summary>
    /// Handles the command.
    /// </summary>
    /// <param name="access">What is held for the product.</param>
    /// <param name="caller">Who invites.</param>
    /// <param name="options">The authoring options.</param>
    /// <param name="invitations">The host's invitations; the command is refused when the host has none.</param>
    /// <returns>The id of the invitation, or why it was refused.</returns>
    public async Task<Result<InvitationId, ValidationResult>> Handle(ProductAccess? access, IAccessControlCaller caller, IOptions<AccessControlAuthoringOptions> options, IMemberInvitations? invitations = null)
    {
        if (invitations is null)
        {
            return ValidationResult.Error("Invitations are not available here.");
        }

        var who = await caller.Current();
        var invitation = new MemberInvitation(Email.Trim(), Name.Trim(), [.. RolesToHold.Distinct()]);
        if (InvitationRules.Check(ProductAccessReader.Of(access, Product, options.Value), who, Tenant, invitation) is { } refused)
        {
            return refused;
        }

        return await invitations.Invite(Product, Tenant, invitation, new(who.Member, string.Empty, who.Decider));
    }
}
