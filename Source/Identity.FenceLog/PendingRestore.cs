// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.Revocation;

/// <summary>A restore barrier bound to the instance and epoch of its containing custody record.</summary>
/// <param name="Id">The unique restore declaration.</param>
/// <param name="Kind">The consumers requiring replay.</param>
/// <param name="Detected">Whether operational rollback was discovered by a recovery owner rather than declared in advance.</param>
public sealed record PendingRestore(string Id, RestoreKind Kind, bool Detected = false);
