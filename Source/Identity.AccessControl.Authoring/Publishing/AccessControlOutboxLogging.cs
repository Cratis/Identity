// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Microsoft.Extensions.Logging;

namespace Cratis.Identity.AccessControl.Authoring.Publishing;

/// <summary>
/// The log messages of <see cref="AccessControlOutbox"/>.
/// </summary>
internal static partial class AccessControlOutboxLogging
{
    [LoggerMessage(LogLevel.Warning, "The decision '{Decision}' for product '{Product}' was already published with other content; it is not published again")]
    internal static partial void AlreadyPublishedDifferently(this ILogger<AccessControlOutbox> logger, string decision, string product);
}
