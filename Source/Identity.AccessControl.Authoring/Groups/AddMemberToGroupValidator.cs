// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Authoring.Groups;

/// <summary>
/// Validates <see cref="AddMemberToGroup"/>.
/// </summary>
public class AddMemberToGroupValidator : CommandValidator<AddMemberToGroup>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AddMemberToGroupValidator"/> class.
    /// </summary>
    /// <param name="tenants">What the operator side knows of the tenants of a product.</param>
    public AddMemberToGroupValidator(IKnownTenants tenants)
    {
        this.AddTenantRules(tenants);
        this.AddGroupRules(command => command.Group);
        this.AddMemberRules(command => command.Member);
    }
}
