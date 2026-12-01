// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Accounts;

namespace Cratis.Identity.given;

internal sealed class BrowserSessions : IBrowserSessionStore
{
    readonly Dictionary<string, BrowserSession> _records = new(StringComparer.Ordinal);

    internal bool Unavailable { get; set; }

    public Task Record(BrowserSession session, CancellationToken cancellationToken)
    {
        _records.Add(session.SessionId, session);
        return Task.CompletedTask;
    }

    public Task<BrowserSession?> Find(string sessionId, CancellationToken cancellationToken) =>
        Task.FromResult(_records.GetValueOrDefault(sessionId));

    public Task Revoke(string sessionId, string subject, CancellationToken cancellationToken)
    {
        if (Unavailable)
        {
            return Task.FromException(new InvalidOperationException());
        }

        if (_records.GetValueOrDefault(sessionId) is { RevokedAt: null } session && session.Subject == subject)
        {
            _records[sessionId] = session with { RevokedAt = DateTimeOffset.UnixEpoch };
        }

        return Task.CompletedTask;
    }
}
