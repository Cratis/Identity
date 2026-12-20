---
description: "Cratis Identity access control: roles, groups and machine-caller roles for products, decided by an operator and enforced through AuthProxy."
---

# Access control

Cratis Identity access control lets an operator manage who holds which role in each tenant of a product, without the product
building pages or storage for it. The product says which roles exist; the operator assigns them; AuthProxy forwards them.

- [Concepts](#concepts): roles, members, groups, machine callers, and who decides what.
- [Declare roles from a product](declare-roles.md): declare roles with Arc and report them with
  `Cratis.Identity.AccessControl.Declaration`.
- [Host the operator side](operator-hosting.md): add the commands, queries and outbox to an Arc and Chronicle application.
- [Configure a product](product-configuration.md): make a product's Identity receive decisions and answer for its roles.
- [Role authority endpoint](authority-endpoint.md): the reference of `GET /.cratis/access/{product}/me`.
- [Configure AuthProxy](authproxy.md): take roles from the role authority.
- [UI packages](ui-packages.md): `@cratis/identity.access-control` and `@cratis/identity.access-control.react`, and the
  standalone shell at `/access/`.

The design decision behind it is [Identity access control](../design/identity-access-control-v1.md).

## Concepts

**The product declares its roles.** A product publishes `AccessControlDeclared` to its outbox: its roles (name, description,
the roles each one *carries*, and whether only the operator may assign it) and what each of its commands and queries requires.
Only declared roles become effective. A product cannot be given a role it does not declare.

**Cratis Identity has two roles of its own.** `cratis-identity:access-administrator` assigns and withdraws roles and manages
groups in a tenant; `cratis-identity:access-reader` reads them. A product role can carry them, so the tenant's owners
administer access without a separate assignment.

**Members are who AuthProxy forwards.** A member is an identity provider and a subject within it, such as `github` and a GitHub
user id, the values AuthProxy forwards in `x-ms-client-principal-idp` and `x-ms-client-principal-id`.

**Assignments are per tenant.** A member holds roles in a tenant directly or through *groups*. Groups belong to Cratis
Identity, not to the identity provider. People who work in several tenants use AuthProxy's on-behalf sessions; there are no
roles across tenants. A tenant is what people see as a workspace in the product; [Organization, workspace and
namespace](/concepts/organization-workspace-namespace/) explains how it relates to a customer's organization and to the
Chronicle namespace that stores its data.

**Machine callers hold roles at two levels.** A role assigned to the *system* is held by every machine caller (a client calling
with a token of its own). A role assigned to a *named system* is held by that client id, in addition. Only the operator decides
about machine callers.

**Effective roles.** The roles a caller holds directly, through groups and as a machine caller are expanded with what they carry,
transitively, and only the declared roles and Cratis Identity's own remain.

### Who writes what

| Fact | Writer | Where |
|---|---|---|
| Which roles exist, what operations require | The product | `AccessControlDeclared` in the product's outbox |
| Assignments, groups, machine-caller roles | The operator, through access control authoring | Recorded in the operator's store, published to its outbox under the product id |
| What the product received | The product's Cratis Identity | The product's event store: a tenant's decisions in the tenant's namespace, machine callers in the default namespace |

### Decisions

Every decision carries when (`DecidedAt`) and by whom (`DecidedBy`, including the person acted for) it was taken. For each holding
(a member and a role, a group, a group and a member, a group and a role, a client and a role) the newest decision wins, so a
decision that arrives late never undoes a newer one; when two carry the same instant, the one recorded last wins. A withdrawal is
a decision like an assignment.

The operator side refuses what would be wrong where it is typed:

- assigning a role the product does not declare (once it has declared);
- assigning a role the product marks operator only, unless the caller is the operator;
- giving yourself, or a group you are in, a role you do not already hold;
- managing a tenant other than the one you are signed in to, unless you are the operator;
- leaving a tenant that has an access administrator without one;
- deciding about a tenant the product does not have (see [known tenants](operator-hosting.md#known-tenants)).

Assigning a role that is held, or withdrawing one that is not, records nothing.

A role that is assigned but not declared is kept and never effective. The `UndeclaredAssignments` query lists it, so the operator
can withdraw it or the product can declare it; declaring it later makes it effective without a replay.

### Public events

The contracts are in `Cratis.Identity.AccessControl.Contracts`. The product id is the event source id of every event and is never
a payload field.

| Event | From | Fields |
|---|---|---|
| `AccessControlDeclared` | Product | `Environment`, `Roles` (`DeclaredRole`), `Operations` (`DeclaredOperation`) |
| `RoleAssignedToMember`, `RoleWithdrawnFromMember` | Operator | `Tenant`, `Member`, `Role` |
| `GroupDefined`, `GroupRenamed` | Operator | `Tenant`, `Group`, `Name` |
| `GroupRemoved` | Operator | `Tenant`, `Group` |
| `MemberAddedToGroup`, `MemberRemovedFromGroup` | Operator | `Tenant`, `Group`, `Member` |
| `RoleAssignedToGroup`, `RoleWithdrawnFromGroup` | Operator | `Tenant`, `Group`, `Role` |
| `RoleAssignedToSystem`, `RoleWithdrawnFromSystem` | Operator | `Client` (`ClientId.NotSet`, the empty client id: every machine caller), `Role` |

Every operator event also carries `DecidedAt` and `DecidedBy`.

Every access control event type has an explicit event type id prefixed `AccessControl`, for example `AccessControlGroupRemoved`
for `GroupRemoved`, so it can live in a product's event store beside the product's own event types without sharing an id with
one of them. `AccessControlDeclared` keeps its name as its id.
