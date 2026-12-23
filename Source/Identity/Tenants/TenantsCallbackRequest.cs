// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json.Serialization;

namespace Cratis.Identity.Tenants;

/// <summary>
/// Represents the internal, interim product callback request; personal identifiers stay out of the URL.
/// </summary>
/// <param name="Audience">The registered resource audience.</param>
/// <param name="Subject">The canonical account identifier.</param>
/// <param name="Identities">Every upstream identity linked to the account, by issuer and subject. A product matches its member on these.</param>
/// <param name="GitHubId">The legacy GitHub membership key, sent only when the account has a GitHub link.</param>
internal record TenantsCallbackRequest(
    [property: JsonPropertyName("audience")] string Audience,
    [property: JsonPropertyName("subject")] string Subject,
    [property: JsonPropertyName("identities")] IReadOnlyList<TenantsCallbackIdentity> Identities,
    [property: JsonPropertyName("github_id"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? GitHubId = null);
