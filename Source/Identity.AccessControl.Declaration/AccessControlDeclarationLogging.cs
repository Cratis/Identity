// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Microsoft.Extensions.Logging;

namespace Cratis.Identity.AccessControl.Declaration;

/// <summary>
/// Log messages for reporting what a product declares about access.
/// </summary>
internal static partial class AccessControlDeclarationLogging
{
    [LoggerMessage(LogLevel.Information, "Reported the access control of product '{Product}' in '{Environment}': {Roles} role(s) and {Operations} operation(s)")]
    internal static partial void DeclarationReported(this ILogger<AccessControlDeclarationReporter> logger, Guid product, string environment, int roles, int operations);

    [LoggerMessage(LogLevel.Debug, "The access control of product '{Product}' in '{Environment}' is already reported")]
    internal static partial void DeclarationUnchanged(this ILogger<AccessControlDeclarationReporter> logger, Guid product, string environment);

    [LoggerMessage(LogLevel.Debug, "Product '{Product}' declares no roles and no operations in '{Environment}'; nothing is reported")]
    internal static partial void NothingDeclared(this ILogger<AccessControlDeclarationReporter> logger, Guid product, string environment);

    [LoggerMessage(LogLevel.Warning, "Reporting the access control of the product failed; it is tried again")]
    internal static partial void ReportingFailed(this ILogger<AccessControlDeclarationService> logger, Exception exception);
}
