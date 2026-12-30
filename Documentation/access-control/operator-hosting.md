---
description: "Host Cratis Identity access control authoring in an Arc and Chronicle application: registration, policies, known tenants and declarations."
---

# Host the operator side

The operator side, `Cratis.Identity.AccessControl.Authoring`, holds the commands and queries that decide about access, and the
outbox reactor that publishes each decision to the products. Host it in any Cratis Arc and Chronicle application: Cratis Direct
does, and the Cratis Identity host does for products no other operator runs.

## Register it

```csharp
builder.Services.AddAccessControlAuthoring(options =>
{
    // The stores whose outbox publishes AccessControlDeclared.
    options.DeclarationStores.Add("Studio");

    // The environment whose declaration counts; Production by default.
    options.Environment = "Production";
});
```

The commands decide against `ProductAccess`, a read model of the product's stream in the operator's event log, read fresh and
guarded on append. Host authoring in the default namespace of the operator's store: the decisions and the products'
declarations are recorded there.

The outbox reactor publishes every decision to the outbox of the operator's store, in the default namespace, under the product
id, addressed to the product (the `audience` tag). It is one reactor for every decision, so decisions are published in the
order they were taken, and every publication carries an idempotency key, so a redelivery publishes nothing twice.

## Environments

A product reports what it declares per environment, and the latest declaration of every environment is kept. The one of the
configured environment counts: `AccessControlAuthoringOptions.Environment` (default `Production`), or the product's entry in
`AccessControlAuthoringOptions.Environments` when it runs in another environment. The guards (undeclared and operator-only roles,
carried roles), the effective roles, `DeclaredRoles`, `DeclaredOperations` and `UndeclaredAssignments` use that declaration.
`DeclaredRoles` and `DeclaredOperations` take an optional `environment` to read another environment's declaration.

## The owner tenant

A product can have a tenant that belongs to the organization that owns the solution. The operator decides it with the `SetProductOwner` command (the owner tenant, and whether its people may enter every tenant), which the product receives like any other decision and which replaces what is configured. Without that decision, name it in
`AccessControlAuthoringOptions.OwnerTenants` (product id to tenant), the same tenant the product's Identity host has as its
`OwnerTenant`. A role the product declares as a system owner role is assigned only in that tenant, to people only: a decision
that assigns it in any other tenant, to a group of another tenant, or to machine callers is refused, whoever decides. For a product
without an owner tenant it is assigned nowhere. `DeclaredRoles` takes an optional `tenant` and leaves a system owner role out
for any tenant but the owner tenant.

## Policies

| Policy | Required by | Default |
|---|---|---|
| `AccessControl.Manage` | Every command about a tenant | A caller holding `cratis-identity:access-administrator` |
| `AccessControl.Read` | Every query | A caller holding `cratis-identity:access-administrator` or `cratis-identity:access-reader` |
| `AccessControl.Operate` | The commands and query about machine callers, assigning an operator-only role, deciding about any tenant | Nobody |

`AddAccessControlAuthoring` registers a default only when the host has not registered a policy of that name, and a policy the
host registers afterwards replaces it. An operator such as Cratis Direct grants `AccessControl.Operate` to its own operators
and widens `Manage` and `Read` to them:

```csharp
builder.Services.AddAuthorizationBuilder()
    .AddPolicy(AccessControlPolicies.Operate, policy => policy.RequireRole("operator"));
```

A caller who is not the operator manages and reads only the tenant of the request (Arc's tenant), and the queries return
nothing for another tenant.

## Known tenants

A decision about a tenant the product does not have is refused. `IKnownTenants` says which tenants a product has:

- The default, `ConfiguredKnownTenants`, uses `AccessControlAuthoringOptions.Tenants`. A product with a list knows only those
  tenants; a product without one accepts any named tenant, and the product's Cratis Identity skips a tenant it does not have.
- `Cratis.Identity.AccessControl.BoxOffice` knows the tenants Box Office registers, and makes each tenant's creator its first
  access administrator:

  ```csharp
  builder.Services
      .AddAccessControlAuthoring()
      .AddAccessControlBoxOffice(options => options.Stores.Add("Direct"));
  ```

  On `TenantRegistered` it assigns the creator the role Box Office names (`CreatorRole`), and also
  `cratis-identity:access-administrator` unless that role carries it. It references only `Cratis.Showrunner.BoxOffice.Contracts`.

- A host with its own register of tenants registers its own `IKnownTenants`.

## Commands and queries

| Command | Input |
|---|---|
| `AssignRoleToMember`, `WithdrawRoleFromMember` | `Product`, `Tenant`, `Member`, `Role` |
| `RemoveMemberFromTenant` | `Product`, `Tenant`, `Member`: withdraws every role and group membership and delists the member. It is an access decision only; the history is kept, nothing is recorded for a person who is not a member, removing the last access administrator is refused, and the person can be invited again later. A product that releases seats does so from the roles being withdrawn. |
| `InviteMember`, `RevokeInvitation`, `ResendInvitation` | `Product`, `Tenant`, then `Email`, `Name` and `RolesToHold`, or the `Invitation`. They work through the host's `IMemberInvitations`; without one they are refused. An administrator invites only with declared roles the operator does not hold back (`OperatorOnly`, `SystemOwner`), and only into the tenant they are signed in to. |
| `DefineGroup`, `RenameGroup` | `Product`, `Tenant`, `Group`, `Name` |
| `RemoveGroup` | `Product`, `Tenant`, `Group` |
| `AddMemberToGroup`, `RemoveMemberFromGroup` | `Product`, `Tenant`, `Group`, `Member` |
| `AssignRoleToGroup`, `WithdrawRoleFromGroup` | `Product`, `Tenant`, `Group`, `Role` |
| `AssignRoleToSystem`, `WithdrawRoleFromSystem` | `Product`, `Client` (empty, `ClientId.NotSet`: every machine caller), `Role` |
| `RecordMemberJoined` | `Product`, `Tenant`, `Member`: lists the member in the tenant without giving them a role |
| `RecordMemberProfile` | `Product`, `Tenant`, `Member`, `Name`, `Email`: how the member is shown |

| Query | Returns |
|---|---|
| `MembersOf(product, tenant)` | Members with their assigned and effective roles and groups, and their name and email where recorded; includes members recorded with `RecordMemberJoined` who hold no role |
| `GroupsOf(product, tenant)` | Groups with their members and roles |
| `SystemsOf(product)` | Roles of machine callers, by client |
| `DeclaredRoles(product, environment?)` | The declared roles, then Cratis Identity's own |
| `DeclaredOperations(product, environment?)` | What the product's operations require |
| `UndeclaredAssignments(product)` | Assigned roles the product does not declare |
| `AccessHistory(product, tenant)` | The decisions about the tenant, newest first |
| `KnownTenants(product)` | The tenants `IKnownTenants` lists |

### Listing people who hold no role

A member is listed when they hold a role or sit in a group, or when the operator recorded them with `RecordMemberJoined`. An
operator such as Cratis Direct records every person who accepted an invitation, so they can be found and given roles. These two
commands are the operator's own bookkeeping: they are recorded in the operator's store and never published to the product,
which needs roles, not a list of people.

Name and email are personal data. `RecordMemberProfile` records them as protected (`[PII]`) fields in a stream of their own per
member and product, so erasing a person erases their profile and nobody else's. A member whose profile was erased is still
listed, with an empty name and email.

A refused command answers with a validation result that says why. The routes are under `/api/access-control/authoring/` when the
host skips the first two namespace segments for generated routes (`Cratis.Identity`), as the Cratis Identity host and Cratis
Direct do; the [UI packages](ui-packages.md) are generated for those routes.

## Invite people from the Members page

Access control does not know how an invitation is made or sent. A host with an invitation system registers an `IMemberInvitations` (invite, revoke, resend, list pending) and gets the `InviteMember`, `RevokeInvitation` and `ResendInvitation` commands and the `PendingInvitation` and `InvitationCapability` queries. `InvitationCapability` says whether invitations are available and which roles the caller may invite with, so a screen shows its invite action only when it is. A host that registers nothing has no invitations and nothing changes in the API.

The `AccessControl.Manage` policy governs the commands, so by default the people who may manage the tenant may invite.

## Remove a member

`RemoveMemberFromTenant` removes a person from a tenant completely as far as access control is concerned: each role and group membership is withdrawn as its own recorded decision and the person stops being listed. The decisions appear in the access history. The product learns of it through the withdrawn roles, as for any other withdrawal.
