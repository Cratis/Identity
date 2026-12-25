// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.Events;
using Cratis.Identity.AccessControl.Authoring.Access;
using Cratis.Identity.AccessControl.Authoring.Members;
using Cratis.Identity.AccessControl.Contracts;

namespace Cratis.Identity.AccessControl.Ante;

/// <summary>
/// Decides what an accepted invitation records: the person as a member of the tenant, their name and address, and the roles
/// the invitation carried.
/// </summary>
public static class AcceptedInvitation
{
    /// <summary>
    /// Who the decisions are recorded as taken by.
    /// </summary>
    public static readonly Decider Decider = new("cratis-identity:ante", "Ante", null);

    /// <summary>
    /// Gets the member an acceptance names: the identity provider the person signed in with, by its canonical key when the lobby
    /// reported one, and their subject there.
    /// </summary>
    /// <param name="identityProvider">The provider's name.</param>
    /// <param name="identityProviderKey">The provider's canonical key, empty when not reported.</param>
    /// <param name="subject">The person's subject at the provider.</param>
    /// <returns>The member.</returns>
    public static Member MemberOf(string identityProvider, string identityProviderKey, string subject) =>
        new(string.IsNullOrWhiteSpace(identityProviderKey) ? identityProvider : identityProviderKey, subject);

    /// <summary>
    /// Gets how a person is shown from the parts of the name an invitation gave: the parts that are given, in order.
    /// </summary>
    /// <param name="firstName">The first name.</param>
    /// <param name="middleName">The middle name.</param>
    /// <param name="lastName">The last name.</param>
    /// <returns>The name, empty when no part was given.</returns>
    public static string NameOf(string firstName, string middleName, string lastName) =>
        string.Join(' ', new[] { firstName, middleName, lastName }.Where(part => !string.IsNullOrWhiteSpace(part)).Select(part => part.Trim()));

    /// <summary>
    /// Decides what an acceptance records.
    /// </summary>
    /// <param name="access">What is held for the product.</param>
    /// <param name="profile">The profile held for the member, if any.</param>
    /// <param name="tenant">The tenant joined or created.</param>
    /// <param name="member">The member.</param>
    /// <param name="name">Their name.</param>
    /// <param name="email">Their address.</param>
    /// <param name="roles">The roles the invitation carried.</param>
    /// <param name="decidedAt">When the invitation was accepted.</param>
    /// <returns>The decisions to record; nothing for what is recorded already, and no role the decision refuses.</returns>
    public static IEnumerable<object> Decide(
        ProductAccess access,
        MemberProfile? profile,
        string tenant,
        Member member,
        string name,
        string email,
        IEnumerable<string> roles,
        DateTimeOffset decidedAt)
    {
        if (string.IsNullOrWhiteSpace(tenant) || string.IsNullOrWhiteSpace(member.Subject) || string.IsNullOrWhiteSpace(member.IdentityProvider))
        {
            return [];
        }

        var id = new TenantId(tenant);
        var caller = new Caller(null, Decider, true, TenantId.NotSet, decidedAt);
        var decisions = new List<object>();

        Collect(AccessDecisions.RecordMemberJoined(access, caller, id, member), decisions, ref access);
        if (!string.IsNullOrWhiteSpace(name) || !string.IsNullOrWhiteSpace(email))
        {
            var recorded = AccessDecisions.RecordMemberProfile(caller, id, profile, new MemberProfileRecorded(member, new MemberName(name), new MemberEmail(email)));
            if (recorded.TryGetResult(out var facts))
            {
                decisions.AddRange(facts);
            }
        }

        foreach (var role in roles.Where(role => !string.IsNullOrWhiteSpace(role)).Distinct(StringComparer.Ordinal))
        {
            Collect(AccessDecisions.AssignRoleToMember(access, caller, id, member, new RoleName(role)), decisions, ref access);
        }

        return decisions;
    }

    /// <summary>
    /// Applies a recorded fact to what is held for the product.
    /// </summary>
    /// <param name="access">What is held.</param>
    /// <param name="fact">The fact.</param>
    /// <returns>What is held after it.</returns>
    public static ProductAccess Apply(ProductAccess access, object fact) => fact switch
    {
        MemberJoinedTenantRecorded joined => ProductAccess.Reduce(joined, access, EventContext.Empty),
        MemberProfileRecorded => access,
        _ => access.Apply(fact)
    };

    static void Collect(Monads.Result<IEnumerable<object>, Arc.Validation.ValidationResult> decision, List<object> decisions, ref ProductAccess access)
    {
        if (!decision.TryGetResult(out var recorded))
        {
            return;
        }

        foreach (var fact in recorded)
        {
            decisions.Add(fact);
            access = Apply(access, fact);
        }
    }
}
