// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Authoring.Systems;

/// <summary>
/// Validates <see cref="AssignRoleToSystem"/>.
/// </summary>
public class AssignRoleToSystemValidator : CommandValidator<AssignRoleToSystem>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AssignRoleToSystemValidator"/> class.
    /// </summary>
    public AssignRoleToSystemValidator()
    {
        this.AddProductRules();
        this.AddRoleRules(command => command.Role);
    }
}
