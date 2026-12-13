// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.Realm;

/// <summary>
/// Decides which operations belong to the Identity realm and are pinned to its namespace.
/// </summary>
/// <remarks>
/// Every operation under <c language="text">Cratis.Identity.</c> belongs to the realm, except access control: its operations
/// decide about products, not about the realm, and choose their own event store and namespace.
/// </remarks>
internal static class IdentityRealmNamespaces
{
    const string Realm = "Cratis.Identity.";
    const string AccessControl = "Cratis.Identity.AccessControl";

    /// <summary>
    /// Gets whether a type namespace or operation name belongs to the realm.
    /// </summary>
    /// <param name="name">The namespace or full name.</param>
    /// <returns><see langword="true"/> when it belongs to the realm; otherwise <see langword="false"/>.</returns>
    internal static bool IsRealm(string? name) =>
        name?.StartsWith(Realm, StringComparison.Ordinal) == true &&
        !(name.Equals(AccessControl, StringComparison.Ordinal) || name.StartsWith(AccessControl + ".", StringComparison.Ordinal));
}
