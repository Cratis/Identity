// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Specs.TenantHost.Work;

/// <summary>The caller of the host-owned command, which is the one place the host reaches the HTTP request.</summary>
public interface ITenantCaller
{
    /// <summary>Gets the subject the request was authenticated as.</summary>
    string Subject { get; }
}
