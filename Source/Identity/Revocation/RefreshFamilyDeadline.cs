// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.Revocation;

/// <summary>Computes the sliding refresh deadline without restarting the original family lifetime.</summary>
internal static class RefreshFamilyDeadline
{
    /// <summary>Gets the stored deadline, or the conservative first deadline for a pre-upgrade family.</summary>
    /// <param name="state">The known family state.</param>
    /// <returns>The deadline, or null if the original family lifetime is unprovable.</returns>
    internal static DateTimeOffset? Effective(GrantState state) => state.IdleExpiresAt ??
        (Family(state) is { ExpiresAt: { } absolute } start ? From(start.OccurredAt, absolute) : null);

    /// <summary>Gets the deadline to persist as part of a successful rotation.</summary>
    /// <param name="state">The known family state.</param>
    /// <param name="now">The rotation clock sample.</param>
    /// <returns>The new deadline, still bounded by the original absolute expiry.</returns>
    /// <exception cref="RevocationPending">The family deadline cannot be established.</exception>
    internal static DateTimeOffset Advance(GrantState state, DateTimeOffset now)
    {
        if (Family(state)?.ExpiresAt is not { } absolute || Effective(state) is not { } current) throw new RevocationPending();
        var next = From(now, absolute);
        return current >= next ? current : next;
    }

    /// <summary>Bounds an idle window by the original family's absolute deadline.</summary>
    /// <param name="start">The trusted issuance or rotation timestamp.</param>
    /// <param name="absolute">The original absolute expiry.</param>
    /// <returns>The earlier deadline.</returns>
    internal static DateTimeOffset From(DateTimeOffset start, DateTimeOffset absolute) => absolute - start <= TimeSpan.FromDays(7) ? absolute : start.AddDays(7);

    static OutboxEntry? Family(GrantState state) => state.Outbox.SingleOrDefault(entry => entry.Kind == FactKind.FamilyStarted);
}
