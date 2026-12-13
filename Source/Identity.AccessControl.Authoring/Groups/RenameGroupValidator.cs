// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Authoring.Groups;

/// <summary>
/// Validates <see cref="RenameGroup"/>.
/// </summary>
public class RenameGroupValidator : CommandValidator<RenameGroup>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="RenameGroupValidator"/> class.
    /// </summary>
    /// <param name="tenants">What the operator side knows of the tenants of a product.</param>
    public RenameGroupValidator(IKnownTenants tenants)
    {
        this.AddTenantRules(tenants);
        this.AddGroupRules(command => command.Group);
        this.AddGroupNameRules(command => command.Name);
    }
}
