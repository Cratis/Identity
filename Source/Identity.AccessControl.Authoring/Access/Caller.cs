// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Authoring.Access;

/// <summary>
/// Represents who is deciding, as the decisions need to know them.
/// </summary>
/// <param name="Member">The person deciding as a member, or <see langword="null"/> when the caller is not a person the product knows.</param>
/// <param name="Decider">Who decides, as recorded on the decision.</param>
/// <param name="IsOperator">Whether the caller is the operator (<see cref="AccessControlPolicies.Operate"/>).</param>
/// <param name="RequestTenant">The tenant the request is for; <see cref="TenantId.NotSet"/> when the request names none.</param>
/// <param name="Now">The time of the decision.</param>
public record Caller(Member? Member, Decider Decider, bool IsOperator, TenantId RequestTenant, DateTimeOffset Now);
