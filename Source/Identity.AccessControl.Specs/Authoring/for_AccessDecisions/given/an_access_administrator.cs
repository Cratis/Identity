// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Arc.Validation;
using Cratis.Identity.AccessControl.Authoring.Access;
using Cratis.Identity.AccessControl.Authoring.Decisions;
using Cratis.Identity.AccessControl.given;

namespace Cratis.Identity.AccessControl.Authoring.for_AccessDecisions.given;

/// <summary>
/// Ada decides in tenant Acme of a product that declares <see cref="Examples.Declared"/>; she is its only access administrator.
/// </summary>
public class an_access_administrator : Specification
{
    protected ProductAccess _access;
    protected Caller _caller;
    protected Cratis.Monads.Result<IEnumerable<object>, ValidationResult> _result;

    /// <summary>
    /// Gets the public decisions the decision records, or nothing when it is refused.
    /// </summary>
    protected IReadOnlyList<object> Recorded => _result.TryGetResult(out var facts) ? [.. facts.Select(fact => DecisionEvents.PublicOf(fact)!)] : [];

    /// <summary>
    /// Gets the reason the decision is refused, or an empty string when it is not.
    /// </summary>
    protected string Refusal => _result.TryGetError(out var error) ? error.Message : string.Empty;

    /// <summary>
    /// Gets whether the decision is refused.
    /// </summary>
    protected bool IsRefused => _result.TryGetError(out _);

    void Establish()
    {
        _access = ProductAccess.Empty(Examples.Product).Declaring(new AccessControlDeclared("Production", Examples.Declared, []));
        _caller = new Caller(Examples.Ada, new Decider(Examples.Ada.Subject, "Ada", null), false, Examples.Acme, Examples.Monday);
        Seed(new RoleAssignedToMember(Examples.Acme, Examples.Ada, Examples.Administrator, Examples.Monday.AddDays(-1), Examples.Operator));
    }

    /// <summary>
    /// Applies decisions taken before the one under specification.
    /// </summary>
    /// <param name="decisions">The decisions, in the order they were taken.</param>
    protected void Seed(params object[] decisions) => _access = decisions.Aggregate(_access, (access, decision) => access.Apply(decision));

    /// <summary>
    /// Makes the caller the operator.
    /// </summary>
    protected void AsOperator() => _caller = _caller with { IsOperator = true, Member = null, RequestTenant = TenantId.NotSet };
}
