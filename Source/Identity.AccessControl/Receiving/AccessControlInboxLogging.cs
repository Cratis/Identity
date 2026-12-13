// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Receiving;

/// <summary>
/// The log messages of <see cref="AccessControlInbox"/>.
/// </summary>
internal static partial class AccessControlInboxLogging
{
    [LoggerMessage(LogLevel.Warning, "The decision '{Decision}' from operator store '{OperatorStore}' is for product '{Product}', not this one; it is skipped")]
    internal static partial void ForAnotherProduct(this ILogger<AccessControlInbox> logger, string decision, string operatorStore, string product);

    [LoggerMessage(LogLevel.Warning, "The decision '{Decision}' from operator store '{OperatorStore}' is about tenant '{Tenant}', which the product does not have; it is skipped")]
    internal static partial void UnknownTenant(this ILogger<AccessControlInbox> logger, string decision, string operatorStore, string tenant);

    [LoggerMessage(LogLevel.Debug, "The decision '{Decision}' from operator store '{OperatorStore}' is already recorded in namespace '{Namespace}'")]
    internal static partial void AlreadyRecorded(this ILogger<AccessControlInbox> logger, string decision, string @namespace, string operatorStore);
}
