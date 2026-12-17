// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Contracts.Generation1;

/// <summary>
/// The released generation 1 role shape, before declarations carried system ownership.
/// </summary>
/// <param name="Name">The stable name of the role.</param>
/// <param name="Description">What the role is for.</param>
/// <param name="Carries">The roles that holding this role also gives.</param>
/// <param name="OperatorOnly">Whether only the operator may assign the role.</param>
internal record DeclaredRole(RoleName Name, string Description, IReadOnlyList<RoleName> Carries, bool OperatorOnly);
