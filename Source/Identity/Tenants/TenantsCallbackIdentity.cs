// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json.Serialization;

namespace Cratis.Identity.Tenants;

/// <summary>
/// Represents one upstream identity linked to the account.
/// </summary>
/// <param name="Issuer">The issuer of the upstream identity.</param>
/// <param name="Subject">The subject the issuer knows the person by.</param>
internal record TenantsCallbackIdentity(
    [property: JsonPropertyName("issuer")] string Issuer,
    [property: JsonPropertyName("subject")] string Subject);
