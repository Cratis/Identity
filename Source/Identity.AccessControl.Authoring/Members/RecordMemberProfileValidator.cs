// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Authoring.Members;

/// <summary>
/// Validates <see cref="RecordMemberProfile"/>.
/// </summary>
public class RecordMemberProfileValidator : CommandValidator<RecordMemberProfile>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="RecordMemberProfileValidator"/> class.
    /// </summary>
    /// <param name="tenants">The tenants the product has.</param>
    public RecordMemberProfileValidator(IKnownTenants tenants)
    {
        this.AddTenantRules(tenants);
        this.AddMemberRules(command => command.Member);
    }
}
