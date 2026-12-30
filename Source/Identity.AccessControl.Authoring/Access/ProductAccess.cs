// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Authoring.Access;

/// <summary>
/// Everything the operator has decided about access to one product, and what the product declares: the read model the
/// commands decide against and the queries read.
/// </summary>
/// <remarks>
/// <para>
/// It is a self-reducing read model over the stream of the product. The operator's decisions arrive in the order they were
/// taken, so each one simply holds or stops holding. Assigning a role that is held and withdrawing one that is not change
/// nothing, so the commands do not decide twice.
/// </para>
/// <para>
/// A product reports what it declares per environment. The latest <see cref="AccessControlDeclared"/> of each environment
/// is kept, and the one of <see cref="Environment"/> counts: the declared roles, the declared operations and the guards
/// use it. Until the product reports from that environment, it declares nothing there. Select the environment with
/// <see cref="In"/>.
/// </para>
/// </remarks>
/// <param name="Product">The product.</param>
/// <param name="Environment">The environment whose declaration counts.</param>
/// <param name="Declarations">The latest declaration of each environment the product reported from.</param>
/// <param name="MemberRoles">The roles members hold directly.</param>
/// <param name="Groups">The groups that exist.</param>
/// <param name="GroupMembers">The members of the groups.</param>
/// <param name="GroupRoles">The roles the groups hold.</param>
/// <param name="SystemRoles">The roles machine callers hold.</param>
/// <param name="Members">The members the operator recorded as belonging to a tenant, whether or not they hold a role.</param>
/// <param name="Ownership">What the operator decided about which tenant owns the product; <see langword="null"/> while it has not decided and the product is configured.</param>
public record ProductAccess(
    AccessControlProductId Product,
    string Environment,
    IEnumerable<ProductDeclaration> Declarations,
    IEnumerable<MemberRole> MemberRoles,
    IEnumerable<AccessGroup> Groups,
    IEnumerable<GroupMember> GroupMembers,
    IEnumerable<GroupRole> GroupRoles,
    IEnumerable<SystemRole> SystemRoles,
    IEnumerable<KnownMember>? Members = null,
    ProductOwnership? Ownership = null)
{
    /// <summary>
    /// The environment whose declaration counts when none is configured.
    /// </summary>
    public const string DefaultEnvironment = "Production";

    /// <summary>
    /// Gets the tenant of the organization that owns the solution, as configured for the product. It is not stored: the reader
    /// sets it from the configuration, and a role declared for the system owner is assigned only in this tenant.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public TenantId? OwnerTenant { get; init; }

    /// <summary>
    /// Gets the latest declaration of <see cref="Environment"/>, if the product reported from it.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public ProductDeclaration? Declaration => Declarations.FirstOrDefault(declaration => string.Equals(declaration.Environment, Environment, StringComparison.Ordinal));

    /// <summary>
    /// Gets whether the product has declared what roles it has in <see cref="Environment"/>.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool HasDeclared => Declaration is not null;

    /// <summary>
    /// Gets the roles the product declares in <see cref="Environment"/>.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public IEnumerable<DeclaredRole> DeclaredRoles => Declaration?.Roles ?? [];

    /// <summary>
    /// Gets the operations the product declares in <see cref="Environment"/>.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public IEnumerable<DeclaredOperation> DeclaredOperations => Declaration?.Operations ?? [];

    /// <summary>
    /// Gets an empty <see cref="ProductAccess"/> for a product: nothing declared, nothing decided, with the declaration of
    /// <see cref="DefaultEnvironment"/> counting.
    /// </summary>
    /// <param name="product">The product.</param>
    /// <returns>The empty access.</returns>
    public static ProductAccess Empty(AccessControlProductId product) => new(product, DefaultEnvironment, [], [], [], [], [], [], []);

    /// <summary>
    /// Gets the access with the tenant that owns the product: what the operator decided, or the configured one when it has not decided.
    /// </summary>
    /// <param name="configured">The owner tenant the product is configured with.</param>
    /// <returns>The access.</returns>
    public ProductAccess WithOwner(TenantId? configured) => this with { OwnerTenant = Ownership is { } decided ? decided.Owner : configured };

    /// <summary>
    /// Gets the access of a product with the declaration of an environment counting.
    /// </summary>
    /// <param name="environment">The environment; <see cref="DefaultEnvironment"/> when empty.</param>
    /// <returns>The access, with <see cref="Environment"/> selected.</returns>
    public ProductAccess In(string? environment) => this with { Environment = string.IsNullOrWhiteSpace(environment) ? DefaultEnvironment : environment };

    /// <summary>
    /// Gets the declared role with a name, if the product declares it.
    /// </summary>
    /// <param name="role">The role.</param>
    /// <returns>The declaration, or <see langword="null"/>.</returns>
    public DeclaredRole? DeclarationOf(RoleName role) => DeclaredRoles.FirstOrDefault(declared => declared.Name == role);

    /// <summary>
    /// Gets whether a group exists in a tenant.
    /// </summary>
    /// <param name="tenant">The tenant.</param>
    /// <param name="group">The group.</param>
    /// <returns><see langword="true"/> when it exists; otherwise <see langword="false"/>.</returns>
    public bool HasGroup(TenantId tenant, GroupId group) => GroupOf(tenant, group) is not null;

    /// <summary>
    /// Gets a group of a tenant, if it exists.
    /// </summary>
    /// <param name="tenant">The tenant.</param>
    /// <param name="group">The group.</param>
    /// <returns>The group, or <see langword="null"/>.</returns>
    public AccessGroup? GroupOf(TenantId tenant, GroupId group) => Groups.FirstOrDefault(held => held.Tenant == tenant && held.Group == group);

    /// <summary>
    /// Gets the groups of a tenant a member is in.
    /// </summary>
    /// <param name="tenant">The tenant.</param>
    /// <param name="member">The member.</param>
    /// <returns>The groups.</returns>
    public IEnumerable<GroupId> GroupsOf(TenantId tenant, Member member) =>
        GroupMembers.Where(held => held.Tenant == tenant && held.Member == member && HasGroup(tenant, held.Group)).Select(held => held.Group);

    /// <summary>
    /// Gets the roles a group of a tenant holds.
    /// </summary>
    /// <param name="tenant">The tenant.</param>
    /// <param name="group">The group.</param>
    /// <returns>The roles.</returns>
    public IEnumerable<RoleName> RolesOf(TenantId tenant, GroupId group) =>
        GroupRoles.Where(held => held.Tenant == tenant && held.Group == group).Select(held => held.Role);

    /// <summary>
    /// Gets the roles a member of a tenant holds, directly and through the groups they are in, before expansion.
    /// </summary>
    /// <param name="tenant">The tenant.</param>
    /// <param name="member">The member.</param>
    /// <returns>The roles held.</returns>
    public IEnumerable<RoleName> HeldBy(TenantId tenant, Member member) =>
        MemberRoles.Where(held => held.Tenant == tenant && held.Member == member).Select(held => held.Role)
            .Concat(GroupsOf(tenant, member).SelectMany(group => RolesOf(tenant, group)))
            .Distinct();

    /// <summary>
    /// Gets the roles that are effective for a member of a tenant.
    /// </summary>
    /// <param name="tenant">The tenant.</param>
    /// <param name="member">The member.</param>
    /// <returns>The effective roles.</returns>
    public IReadOnlyList<RoleName> EffectiveFor(TenantId tenant, Member member) => EffectiveRoles.Of(HeldBy(tenant, member), DeclaredRoles);

    /// <summary>
    /// Gets whether a member is listed in a tenant: recorded as belonging to it, or holding a role directly or in a group.
    /// </summary>
    /// <param name="tenant">The tenant.</param>
    /// <param name="member">The member.</param>
    /// <returns><see langword="true"/> when they are listed; otherwise <see langword="false"/>.</returns>
    public bool IsListed(TenantId tenant, Member member) => MembersOf(tenant).Contains(member);

    /// <summary>
    /// Gets every member of a tenant: everyone recorded as belonging to it and everyone holding a role directly or in a group.
    /// </summary>
    /// <param name="tenant">The tenant.</param>
    /// <returns>The members.</returns>
    public IEnumerable<Member> MembersOf(TenantId tenant) =>
        (Members ?? []).Where(held => held.Tenant == tenant).Select(held => held.Member)
            .Concat(MemberRoles.Where(held => held.Tenant == tenant).Select(held => held.Member))
            .Concat(GroupMembers.Where(held => held.Tenant == tenant && HasGroup(tenant, held.Group)).Select(held => held.Member))
            .Distinct();

    /// <summary>
    /// Gets how many members of a tenant effectively hold <see cref="AccessControlRoles.AccessAdministrator"/>.
    /// </summary>
    /// <param name="tenant">The tenant.</param>
    /// <returns>The number of access administrators.</returns>
    public int AdministratorsIn(TenantId tenant) =>
        MembersOf(tenant).Count(member => EffectiveFor(tenant, member).Contains(new RoleName(AccessControlRoles.AccessAdministrator)));

    /// <summary>
    /// Records the latest declaration of the product in the environment it reported from, keeping the other environments'.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductAccess Reduce(AccessControlDeclaredReceived @event, ProductAccess? current, EventContext context) =>
        StateOf(current, context).Declaring(@event.Declaration);

    /// <summary>
    /// Records a declaration as the latest of its environment.
    /// </summary>
    /// <param name="declaration">The declaration the product reported.</param>
    /// <returns>The next state.</returns>
    public ProductAccess Declaring(AccessControlDeclared declaration) => this with
    {
        Declarations =
        [
            .. Declarations.Where(held => !string.Equals(held.Environment, declaration.Environment, StringComparison.Ordinal)),
            new ProductDeclaration(declaration.Environment, [.. declaration.Roles], [.. declaration.Operations])
        ]
    };

    /// <summary>
    /// Lists a member in a tenant.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductAccess Reduce(MemberJoinedTenantRecorded @event, ProductAccess? current, EventContext context)
    {
        var state = StateOf(current, context);
        var known = new KnownMember(@event.Tenant, @event.Member);
        return state with { Members = Held(state.Members ?? [], known) };
    }

    /// <summary>
    /// Delists a member from a tenant.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductAccess Reduce(MemberRemovedFromTenantRecorded @event, ProductAccess? current, EventContext context)
    {
        var state = StateOf(current, context);
        return state with { Members = [.. (state.Members ?? []).Where(held => held.Tenant != @event.Tenant || held.Member != @event.Member)] };
    }

    /// <summary>
    /// Holds a role for a member.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductAccess Reduce(RoleAssignedToMemberDecided @event, ProductAccess? current, EventContext context) =>
        StateOf(current, context).Apply(@event.Decision);

    /// <summary>
    /// Stops holding a role for a member.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductAccess Reduce(RoleWithdrawnFromMemberDecided @event, ProductAccess? current, EventContext context) =>
        StateOf(current, context).Apply(@event.Decision);

    /// <summary>
    /// Defines a group.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductAccess Reduce(GroupDefinedDecided @event, ProductAccess? current, EventContext context) =>
        StateOf(current, context).Apply(@event.Decision);

    /// <summary>
    /// Renames a group.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductAccess Reduce(GroupRenamedDecided @event, ProductAccess? current, EventContext context) =>
        StateOf(current, context).Apply(@event.Decision);

    /// <summary>
    /// Removes a group, with its members and roles.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductAccess Reduce(GroupRemovedDecided @event, ProductAccess? current, EventContext context) =>
        StateOf(current, context).Apply(@event.Decision);

    /// <summary>
    /// Adds a member to a group.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductAccess Reduce(MemberAddedToGroupDecided @event, ProductAccess? current, EventContext context) =>
        StateOf(current, context).Apply(@event.Decision);

    /// <summary>
    /// Removes a member from a group.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductAccess Reduce(MemberRemovedFromGroupDecided @event, ProductAccess? current, EventContext context) =>
        StateOf(current, context).Apply(@event.Decision);

    /// <summary>
    /// Holds a role for a group.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductAccess Reduce(RoleAssignedToGroupDecided @event, ProductAccess? current, EventContext context) =>
        StateOf(current, context).Apply(@event.Decision);

    /// <summary>
    /// Stops holding a role for a group.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductAccess Reduce(RoleWithdrawnFromGroupDecided @event, ProductAccess? current, EventContext context) =>
        StateOf(current, context).Apply(@event.Decision);

    /// <summary>
    /// Holds the decision of which tenant owns the product.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductAccess Reduce(ProductOwnerSetDecided @event, ProductAccess? current, EventContext context) =>
        StateOf(current, context).Apply(@event.Decision);

    /// <summary>
    /// Holds a role for machine callers.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductAccess Reduce(RoleAssignedToSystemDecided @event, ProductAccess? current, EventContext context) =>
        StateOf(current, context).Apply(@event.Decision);

    /// <summary>
    /// Stops holding a role for machine callers.
    /// </summary>
    /// <param name="event">The event.</param>
    /// <param name="current">The current state.</param>
    /// <param name="context">The event context.</param>
    /// <returns>The next state.</returns>
    public static ProductAccess Reduce(RoleWithdrawnFromSystemDecided @event, ProductAccess? current, EventContext context) =>
        StateOf(current, context).Apply(@event.Decision);

    /// <summary>
    /// Applies a decision to the state: what it is after the decision.
    /// </summary>
    /// <param name="decision">One of the operator's decisions, public or as recorded.</param>
    /// <returns>The next state.</returns>
    /// <exception cref="ArgumentException">The decision is not one of the operator's decisions.</exception>
    public ProductAccess Apply(object decision) => DecisionEvents.PublicOf(decision) switch
    {
        RoleAssignedToMember e => this with { MemberRoles = Held(MemberRoles, new MemberRole(e.Tenant, e.Member, e.Role)) },
        RoleWithdrawnFromMember e => this with { MemberRoles = [.. MemberRoles.Where(held => held != new MemberRole(e.Tenant, e.Member, e.Role))] },
        GroupDefined e => this with { Groups = [.. Groups.Where(held => held.Tenant != e.Tenant || held.Group != e.Group), new AccessGroup(e.Tenant, e.Group, e.Name)] },
        GroupRenamed e => this with { Groups = [.. Groups.Select(held => held.Tenant == e.Tenant && held.Group == e.Group ? held with { Name = e.Name } : held)] },
        GroupRemoved e => this with
        {
            Groups = [.. Groups.Where(held => held.Tenant != e.Tenant || held.Group != e.Group)],
            GroupMembers = [.. GroupMembers.Where(held => held.Tenant != e.Tenant || held.Group != e.Group)],
            GroupRoles = [.. GroupRoles.Where(held => held.Tenant != e.Tenant || held.Group != e.Group)]
        },
        MemberAddedToGroup e => this with { GroupMembers = Held(GroupMembers, new GroupMember(e.Tenant, e.Group, e.Member)) },
        MemberRemovedFromGroup e => this with { GroupMembers = [.. GroupMembers.Where(held => held != new GroupMember(e.Tenant, e.Group, e.Member))] },
        RoleAssignedToGroup e => this with { GroupRoles = Held(GroupRoles, new GroupRole(e.Tenant, e.Group, e.Role)) },
        RoleWithdrawnFromGroup e => this with { GroupRoles = [.. GroupRoles.Where(held => held != new GroupRole(e.Tenant, e.Group, e.Role))] },
        ProductOwnerSet e => this with { Ownership = ProductOwnership.Of(e), OwnerTenant = ProductOwnership.Of(e).Owner },
        RoleAssignedToSystem e => this with { SystemRoles = Held(SystemRoles, new SystemRole(ClientOf(e.Client), e.Role)) },
        RoleWithdrawnFromSystem e => this with { SystemRoles = [.. SystemRoles.Where(held => held != new SystemRole(ClientOf(e.Client), e.Role))] },
        _ => throw new ArgumentException($"'{decision.GetType().Name}' is not an access control decision.", nameof(decision))
    };

    /// <summary>
    /// Gets the client a system decision is about, with an empty or blank client meaning every machine caller.
    /// </summary>
    /// <param name="client">The client of the decision.</param>
    /// <returns>The client.</returns>
    internal static ClientId ClientOf(ClientId client) => string.IsNullOrWhiteSpace(client.Value) ? ClientId.NotSet : client;

    static ProductAccess StateOf(ProductAccess? current, EventContext context) =>
        current ?? Empty(new AccessControlProductId(Guid.Parse(context.EventSourceId.Value)));

    static IEnumerable<T> Held<T>(IEnumerable<T> held, T holding) => held.Contains(holding) ? held : [.. held, holding];
}
