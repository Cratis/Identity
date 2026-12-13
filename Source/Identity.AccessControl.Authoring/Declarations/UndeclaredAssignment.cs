// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.ReadModels;

namespace Cratis.Identity.AccessControl.Authoring.Declarations;

/// <summary>
/// A role that is assigned but that the product does not declare. It is kept, never effective, and listed here so the
/// operator can withdraw it or the product can declare it.
/// </summary>
/// <param name="Tenant">The tenant; empty for machine callers.</param>
/// <param name="Holder">Who holds it: <c language="text">member</c>, <c language="text">group</c> or <c language="text">system</c>.</param>
/// <param name="Member">The member, when a member holds it.</param>
/// <param name="Group">The group, when a group holds it.</param>
/// <param name="Client">The client, when machine callers hold it; empty for every machine caller.</param>
/// <param name="Role">The role.</param>
[ReadModel]
public record UndeclaredAssignment(TenantId Tenant, string Holder, Member? Member, GroupId? Group, ClientId? Client, RoleName Role)
{
    /// <summary>
    /// Gets the roles assigned for a product that it does not declare. Nothing is listed before the product declared in the environment configured for it.
    /// </summary>
    /// <param name="product">The product.</param>
    /// <param name="readModels">The <see cref="IReadModels"/> of the operator's namespace.</param>
    /// <param name="caller">Who reads; the operator sees every tenant and the machine callers, anyone else the tenant of the request.</param>
    /// <param name="options">The authoring options: which environment's declaration counts.</param>
    /// <returns>The undeclared assignments.</returns>
    [Authorize(Policy = AccessControlPolicies.Read)]
    public static async Task<IEnumerable<UndeclaredAssignment>> UndeclaredAssignments(AccessControlProductId product, IReadModels readModels, IAccessControlCaller caller, IOptions<AccessControlAuthoringOptions> options)
    {
        var current = await caller.Current();
        var all = global::Cratis.Identity.AccessControl.Authoring.Declarations.UndeclaredAssignments.Of(await ProductAccessReader.Read(readModels, product, options.Value.EnvironmentOf(product)));
        return current.IsOperator ? all : [.. all.Where(assignment => assignment.Holder != "system" && AccessDecisions.MayRead(current, assignment.Tenant))];
    }
}
