// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Net.Mail;

namespace Cratis.Identity.AccessControl.Authoring.Invitations;

/// <summary>
/// The rules of inviting a person into a tenant.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item><description>Only the operator invites into a tenant other than the one of the request.</description></item>
/// <item><description>The address must be an email address, and at least one role is required.</description></item>
/// <item><description>A role must be one the product declares, or one of Cratis Identity's own, once the product has declared.</description></item>
/// <item><description>A role only the operator assigns is invited with by the operator only.</description></item>
/// <item><description>A role for the system owner is invited with only into the system owner tenant.</description></item>
/// </list>
/// </remarks>
public static class InvitationRules
{
    /// <summary>
    /// Gets the roles a caller may invite people with.
    /// </summary>
    /// <param name="access">What is held for the product.</param>
    /// <param name="caller">Who invites.</param>
    /// <returns>The roles, in the order the product declares them, then Cratis Identity's own.</returns>
    public static IReadOnlyList<RoleName> InvitableRoles(ProductAccess access, Caller caller) =>
    [
        .. access.DeclaredRoles
            .Where(role => (caller.IsOperator || !role.OperatorOnly) && !role.SystemOwner)
            .Select(role => role.Name)
    ];

    /// <summary>
    /// Checks an invitation.
    /// </summary>
    /// <param name="access">What is held for the product.</param>
    /// <param name="caller">Who invites.</param>
    /// <param name="tenant">The tenant.</param>
    /// <param name="invitation">The invitation.</param>
    /// <returns>A refusal with the reason, or <see langword="null"/> when the invitation may be made.</returns>
    public static ValidationResult? Check(ProductAccess access, Caller caller, TenantId tenant, MemberInvitation invitation)
    {
        if (!caller.IsOperator && caller.RequestTenant != tenant)
        {
            return ValidationResult.Error("People can only be invited to the tenant you are signed in to.");
        }

        if (!MailAddress.TryCreate(invitation.Email, out var address) || address.Address != invitation.Email.Trim())
        {
            return ValidationResult.Error("The address is not an email address.");
        }

        if (invitation.Roles.Count == 0)
        {
            return ValidationResult.Error("Choose at least one role.");
        }

        foreach (var role in invitation.Roles)
        {
            if (access.HasDeclared && !EffectiveRoles.IsKnown(role, access.DeclaredRoles))
            {
                return ValidationResult.Error($"The product does not declare the role '{role.Value}'.");
            }

            var declared = access.DeclarationOf(role);
            if (declared?.SystemOwner == true && (access.OwnerTenant is not { } owner || owner != tenant))
            {
                return ValidationResult.Error($"The role '{role.Value}' is for the system owner and is invited with only in the system owner tenant.");
            }

            if (!caller.IsOperator && declared?.OperatorOnly == true)
            {
                return ValidationResult.Error($"Only the operator invites with the role '{role.Value}'.");
            }
        }

        return null;
    }
}
