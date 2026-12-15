// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.Revocation;

/// <summary>The deployment-identity probe of a store was refused; carries only the probe and a known server error code.</summary>
/// <param name="probe">Which deployment was probed, operational or fence-log.</param>
/// <param name="code">The server error code, or zero when none.</param>
public sealed class DeploymentProbeFailed(string probe, int code)
    : Exception($"The {(probe == Operational ? Operational : FenceLog)} deployment identity probe (replSetGetConfig on admin) was refused with code {code} ({NameOf(code)}). The connection's user needs the clusterMonitor role on admin or an equivalent role granting replSetGetConfig.")
{
    /// <summary>The operational deployment probe.</summary>
    public const string Operational = "operational";

    /// <summary>The fence-log deployment probe.</summary>
    public const string FenceLog = "fence-log";

    static string NameOf(int code) => code switch
    {
        11 => "UserNotFound",
        13 => "Unauthorized",
        18 => "AuthenticationFailed",
        20 => "IllegalOperation",
        59 => "CommandNotFound",
        76 => "NoReplicationEnabled",
        _ => "Other" // The server-supplied code name is never logged; only names from this list are.
    };
}
