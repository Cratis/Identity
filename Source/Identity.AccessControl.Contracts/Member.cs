// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Contracts;

/// <summary>
/// Represents a person as AuthProxy forwards them: the identity provider (<c language="text">x-ms-client-principal-idp</c>) and the subject
/// within it (<c language="text">x-ms-client-principal-id</c>). A subject is unique only within its identity provider.
/// </summary>
/// <param name="IdentityProvider">The identity provider, such as <c language="text">github</c> or <c language="text">cratis-identity</c>.</param>
/// <param name="Subject">The subject within the identity provider.</param>
public record Member(string IdentityProvider, string Subject);
