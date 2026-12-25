// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
using Cratis.Identity.AccessControl.Authoring.Access;
using Cratis.Identity.AccessControl.Authoring.Decisions;
using Cratis.Identity.AccessControl.given;

namespace Cratis.Identity.AccessControl.Ante.for_AcceptedInvitation.given;

/// <summary>
/// A product that declares <see cref="Examples.Declared"/>, and Grace accepting an invitation to Acme.
/// </summary>
public class an_accepted_invitation : Specification
{
    protected ProductAccess _access;
    protected IReadOnlyList<object> _recorded;

    /// <summary>
    /// Gets the member the acceptance names.
    /// </summary>
    protected static Member Grace => AcceptedInvitation.MemberOf("github", string.Empty, "grace");

    /// <summary>
    /// Gets the public decisions recorded.
    /// </summary>
    protected IEnumerable<object> Decisions => _recorded.Select(recorded => DecisionEvents.PublicOf(recorded) ?? recorded);

    void Establish() => _access = ProductAccess.Empty(Examples.Product).Declaring(new AccessControlDeclared("Production", Examples.Declared, []));
}
