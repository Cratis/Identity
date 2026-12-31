// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace Specs.TenantHost.Work;

/// <summary>Reads the caller from the request being served.</summary>
/// <param name="http">The accessor of the request being served.</param>
public sealed class TenantCaller(IHttpContextAccessor http) : ITenantCaller
{
    /// <inheritdoc/>
    public string Subject => http.HttpContext!.User.FindFirstValue("sub")!;
}
