// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Authority;

/// <summary>
/// Represents a tenant a person may choose to work in.
/// </summary>
/// <param name="Id">The tenant, as the proxy carries it.</param>
/// <param name="Name">What to show in the chooser.</param>
public record SelectableTenant(string Id, string Name);
