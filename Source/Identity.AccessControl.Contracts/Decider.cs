// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Contracts;

/// <summary>
/// Represents who took an access control decision.
/// </summary>
/// <param name="Subject">The subject of the person who decided.</param>
/// <param name="Name">The name of the person who decided, as it was when they decided.</param>
/// <param name="OnBehalfOf">The subject of the person they acted for, when they acted on behalf of someone; otherwise <see langword="null"/>.</param>
public record Decider(string Subject, string Name, string? OnBehalfOf);
