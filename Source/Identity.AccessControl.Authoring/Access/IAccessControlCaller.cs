// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Authoring.Access;

/// <summary>
/// Defines how a command learns who is deciding.
/// </summary>
public interface IAccessControlCaller
{
    /// <summary>
    /// Gets who is deciding, as the decisions need to know them.
    /// </summary>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>The <see cref="Caller"/>.</returns>
    Task<Caller> Current(CancellationToken cancellationToken = default);
}
