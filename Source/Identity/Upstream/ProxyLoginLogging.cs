// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.Upstream;

/// <summary>
/// Log messages of the proxy login.
/// </summary>
internal static partial class ProxyLoginLogging
{
    [LoggerMessage(LogLevel.Warning, "Sign-in refused: the request carries no verified forwarded identity")]
    internal static partial void NoVerifiedIdentity(this ILogger logger);

    [LoggerMessage(LogLevel.Warning, "Sign-in refused: {Reason}")]
    internal static partial void Refused(this ILogger logger, string reason);
}
