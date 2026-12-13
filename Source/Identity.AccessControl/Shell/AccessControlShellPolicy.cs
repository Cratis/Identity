// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Shell;

/// <summary>
/// The authorization policy of the access control shell: an authenticated caller. What each page shows and changes is
/// authorized by the commands and queries behind it.
/// </summary>
public static class AccessControlShellPolicy
{
    /// <summary>
    /// The name of the policy.
    /// </summary>
    public const string Name = "AccessControl.Shell";
}
