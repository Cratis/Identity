// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Declaration;

/// <summary>
/// What reporting the declaration of a product came to.
/// </summary>
public enum AccessControlDeclarationReport
{
    /// <summary>
    /// The declaration was reported to the outbox.
    /// </summary>
    Reported = 0,

    /// <summary>
    /// The outbox already has this declaration for the environment, so nothing was reported.
    /// </summary>
    Unchanged = 1,

    /// <summary>
    /// The product declares nothing and never reported anything for the environment, so there is nothing to report.
    /// </summary>
    NothingDeclared = 2
}
