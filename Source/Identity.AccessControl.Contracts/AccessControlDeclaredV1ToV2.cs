// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.Events.Migrations;

namespace Cratis.Identity.AccessControl.Contracts;

/// <summary>
/// Carries declarations made before system owner roles into the current generation.
/// </summary>
internal class AccessControlDeclaredV1ToV2 : EventTypeMigration<AccessControlDeclared, Generation1.AccessControlDeclared>
{
    /// <inheritdoc/>
    public override void Upcast(IEventMigrationBuilder<AccessControlDeclared, Generation1.AccessControlDeclared> builder) =>
        builder.Properties(properties => properties.DefaultValue(declaration => declaration.Roles.Select(role => role.SystemOwner), false));

    /// <inheritdoc/>
    public override void Downcast(IEventMigrationBuilder<Generation1.AccessControlDeclared, AccessControlDeclared> builder)
    {
        // Chronicle projects each role onto the generation 1 schema, which has no systemOwner field.
    }
}
