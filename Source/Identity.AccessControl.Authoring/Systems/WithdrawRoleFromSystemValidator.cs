// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Authoring.Systems;

/// <summary>
/// Validates <see cref="WithdrawRoleFromSystem"/>.
/// </summary>
public class WithdrawRoleFromSystemValidator : CommandValidator<WithdrawRoleFromSystem>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="WithdrawRoleFromSystemValidator"/> class.
    /// </summary>
    public WithdrawRoleFromSystemValidator()
    {
        this.AddProductRules();
        this.AddRoleRules(command => command.Role);
    }
}
