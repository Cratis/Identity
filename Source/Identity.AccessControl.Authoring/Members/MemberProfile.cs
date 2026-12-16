// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.ReadModels;

namespace Cratis.Identity.AccessControl.Authoring.Members;

/// <summary>
/// How a member is shown: the latest name and email recorded for them, held per member and product.
/// </summary>
/// <param name="Name">The name.</param>
/// <param name="Email">The email address.</param>
public record MemberProfile(MemberName Name, MemberEmail Email)
{
    /// <summary>
    /// Gets the event source id of a member's profile stream in a product.
    /// </summary>
    /// <param name="product">The product.</param>
    /// <param name="member">The member.</param>
    /// <returns>The event source id.</returns>
    public static EventSourceId StreamOf(AccessControlProductId product, Member member) =>
        new($"{product.Value}:{member.IdentityProvider}:{member.Subject}");

    /// <summary>
    /// Holds the latest profile recorded.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <returns>The next state.</returns>
    public static MemberProfile Reduce(MemberProfileRecorded @event, MemberProfile? current) =>
        current is null ? new(@event.Name, @event.Email) : current with { Name = @event.Name, Email = @event.Email };

    /// <summary>
    /// Reads the profiles recorded for members of a product.
    /// </summary>
    /// <param name="readModels">The <see cref="IReadModels"/> of the operator's namespace.</param>
    /// <param name="product">The product.</param>
    /// <param name="members">The members.</param>
    /// <returns>The profiles of those that have one.</returns>
    public static async Task<IReadOnlyDictionary<Member, MemberProfile>> Read(IReadModels readModels, AccessControlProductId product, IEnumerable<Member> members)
    {
        Dictionary<Member, MemberProfile> profiles = [];
        foreach (var member in members)
        {
            if (await readModels.GetInstanceById<MemberProfile?>(new ReadModelKey(StreamOf(product, member).Value)) is { } profile)
            {
                profiles[member] = profile;
            }
        }

        return profiles;
    }
}
