# Identity access control

Doc id: identity-access-control
Version: 1
Status: Accepted (owner decision 2026-12-13)
Supersedes: the role clause of D5 = A ([Identity #23](https://github.com/Cratis/Identity/issues/23)), as recorded in
[tenant model §3 and §8](../specs/identity-tenant-model-v1.md#3-ownership-d5--a) and in
[identity design, "Who writes which fact"](identity-design.md#who-writes-which-fact).

## Context

D5 = A made each product the only writer of tenant membership, roles and business authorization. Every product then had to
build the same pages and storage for assigning roles, and an operator (Cratis Direct) that runs several products could not
manage access across them. AuthProxy already forwards a person's roles from the identity provider (GitHub organisation teams,
Entra groups) but had no place to take product roles from.

## Decision

1. **Cratis Identity manages roles, groups and role assignments for products.** A new module, **AccessControl**, records
   them. The product still owns *which* roles exist: it declares them, and only declared roles become effective. There are no
   custom roles.
2. **Access stays organisation-only.** Access (organisation identity, verified domains, connections, policies, tenant
   bindings) does not hold product membership or roles. The statement of [Identity #43](https://github.com/Cratis/Identity/issues/43),
   "Access holds no product membership or roles", stays true: it is about Access, not AccessControl.
3. **Assignments are per tenant.** A member (identity provider and subject, as AuthProxy forwards them) holds roles in a tenant
   directly or through groups. Machine callers hold roles at the system level (every machine caller) or the named-system level
   (one client id). People who work across tenants use AuthProxy on-behalf sessions; there are no global person roles.
4. **Groups are Identity's own.** They are not identity-provider groups.
5. **One shared Identity host serves several products.** Each product's event store is configured.
6. **AuthProxy unions roles.** AuthProxy takes roles from configured role authorities (the Identity endpoint
   `GET /.cratis/access/{product}/me`), unions them with the identity provider's roles (never replacing them) and forwards the
   union in `x-ms-client-principal*`, on bearer routes too.
7. **Identity defines two roles of its own:** `cratis-identity:access-administrator` and `cratis-identity:access-reader`. A
   person gets them through a product role that carries them, as the tenant's creator, by delegation from an access
   administrator, or from the operator.
8. **Decoupling by public events.** The operator records decisions and publishes them as public events; each product's Identity
   receives them into the product's own event store. A product publishes what it declares the same way.

## Writers

| Fact | Authoritative writer | Notes |
|---|---|---|
| Which roles a product has, and what its operations require | The product | `AccessControlDeclared`, published to its outbox |
| Role assignments, groups, group membership, machine-caller roles | The operator, through AccessControl authoring | Public events under the product id |
| What a product received of those decisions | The product's Identity (AccessControl receiving) | In the product's event store: tenant namespace, system level in Default |
| Tenant membership beyond roles, business authorization | The product | Unchanged |

## Consequences

- The product still checks live roles on every request; the roles now arrive from AuthProxy's union.
- A decision about a tenant the product does not have is refused where the operator types it (known tenants) and skipped where
  the product receives it.
- A role that is assigned but not declared is kept and never effective; it is listed so it can be withdrawn or declared.
- Declarations are per environment. The operator and the product's Identity each count the latest declaration of one configured
  environment (`Production` by default); other environments' declarations are kept and can be queried.
- The system level is the empty client id (`ClientId.NotSet`): `RoleAssignedToSystem` and `RoleWithdrawnFromSystem` carry a
  non-nullable `Client`.
- The public events are outside the Identity event catalogue ([events §1.1](../specs/identity-events-v1.md)); their own schema
  snapshot guards them.
- See [access control](../access-control/README.md) for the packages, configuration and endpoint.
