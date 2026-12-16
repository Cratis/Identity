// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Authoring.Members;

/// <summary>
/// Validates <see cref="RecordMemberJoined"/>.
/// </summary>
public class RecordMemberJoinedValidator : CommandValidator<RecordMemberJoined>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="RecordMemberJoinedValidator"/> class.
    /// </summary>
    /// <param name="tenants">The tenants the product has.</param>
    public RecordMemberJoinedValidator(IKnownTenants tenants)
    {
        this.AddTenantRules(tenants);
        this.AddMemberRules(command => command.Member);
    }
}
