// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.Events.Migrations;

namespace Cratis.Identity.AccessControl.Authoring.Decisions;

/// <summary>
/// Carries receipts of declarations made before system owner roles into the current generation.
/// </summary>
internal class AccessControlDeclaredReceivedV1ToV2 : EventTypeMigration<AccessControlDeclaredReceived, Generation1.AccessControlDeclaredReceived>
{
    /// <inheritdoc/>
    public override void Upcast(IEventMigrationBuilder<AccessControlDeclaredReceived, Generation1.AccessControlDeclaredReceived> builder) =>
        builder.Properties(properties => properties.DefaultValue(receipt => receipt.Declaration.Roles.Select(role => role.SystemOwner), false));

    /// <inheritdoc/>
    public override void Downcast(IEventMigrationBuilder<Generation1.AccessControlDeclaredReceived, AccessControlDeclaredReceived> builder)
    {
        // Chronicle projects each role onto the generation 1 schema, which has no systemOwner field.
    }
}
