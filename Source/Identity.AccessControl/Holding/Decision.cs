// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Holding;

/// <summary>
/// The newest decision about one holding: whether it holds, and when the operator decided.
/// </summary>
/// <param name="Holds">Whether it holds; <see langword="false"/> after a withdrawal or removal.</param>
/// <param name="DecidedAt">When the operator decided.</param>
public record Decision(bool Holds, DateTimeOffset DecidedAt)
{
    /// <summary>
    /// Gets whether a decision replaces this one: it is newer, or as new and recorded later.
    /// </summary>
    /// <param name="decidedAt">When the other decision was taken.</param>
    /// <returns><see langword="true"/> when it replaces this one; otherwise <see langword="false"/>.</returns>
    public bool IsReplacedBy(DateTimeOffset decidedAt) => decidedAt >= DecidedAt;
}
