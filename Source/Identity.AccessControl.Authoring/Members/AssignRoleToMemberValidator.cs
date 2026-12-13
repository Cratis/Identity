// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Authoring.Members;

/// <summary>
/// Validates <see cref="AssignRoleToMember"/>.
/// </summary>
public class AssignRoleToMemberValidator : CommandValidator<AssignRoleToMember>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AssignRoleToMemberValidator"/> class.
    /// </summary>
    /// <param name="tenants">What the operator side knows of the tenants of a product.</param>
    public AssignRoleToMemberValidator(IKnownTenants tenants)
    {
        this.AddTenantRules(tenants);
        this.AddMemberRules(command => command.Member);
        this.AddRoleRules(command => command.Role);
    }
}
