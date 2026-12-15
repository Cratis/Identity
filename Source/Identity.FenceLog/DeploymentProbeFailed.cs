// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.Revocation;

/// <summary>The deployment-identity probe of a store was refused; carries only the probe and the server error code.</summary>
/// <param name="probe">Which deployment was probed, operational or fence-log.</param>
/// <param name="code">The server error code, or zero when none.</param>
/// <param name="codeName">The server error code name such as Unauthorized.</param>
public sealed class DeploymentProbeFailed(string probe, int code, string codeName)
    : Exception($"The {probe} deployment identity probe (replSetGetConfig on admin) was refused with code {code} ({codeName}). The connection's user needs the clusterMonitor role on admin or an equivalent role granting replSetGetConfig.");
