---
description: "Configure a Cratis Identity host to receive access control decisions for a product and answer for its roles."
---

# Configure a product

A Cratis Identity host receives the operator's decisions for each product it is configured for, records them in the product's
event store, and answers AuthProxy with the product's [effective roles](README.md#concepts). One host serves several products.

## Configuration

```json
{
  "Identity": {
    "AccessControl": {
      "Products": {
        "studio": {
          "Product": "6b1c1a43-4a0e-4c8a-9d55-3a1d2b8e7f10",
          "EventStore": "Studio",
          "OperatorStores": [ "Direct" ],
          "Environment": "Production",
          "Audience": "https://studio.example"
        }
      }
    }
  }
}
```

| Setting | Meaning |
|---|---|
| `Product` | The product id: the same Guid the operator uses. |
| `EventStore` | The product's event store. Decisions about a tenant are recorded in the tenant's namespace; decisions about machine callers in the default namespace. What the product declares is read from its outbox. |
| `OperatorStores` | The operator stores whose outbox publishes decisions for the product. Default `["Direct"]`. |
| `Environment` | The environment whose declaration counts. Default `Production`. See [Environments](#environments). |
| `Audience` | Optional: the Identity resource the product's tokens are for. |
| `OwnerTenant` | Optional: the tenant of the organization that owns the solution. Fixed at startup, and replaced by what the operator decides with `SetProductOwner` (see [The owner tenant](#the-owner-tenant)). The system owner roles a person holds in it go with them into every tenant they enter, together with the roles they hold there; every other role stays in the owner tenant. See [The owner tenant](#the-owner-tenant). |
| `OwnerMembersMayEnterAnyTenant` | Whether people who hold a system owner role in the owner tenant may enter every other tenant without an invitation. Default `false`. Replaced the same way. |
| `InitialAccess` | Places in tenants the product is given when it is deployed, each with `Tenant`, `IdentityProvider`, `Subject` and `Role`, for example `InitialAccess:0:Tenant=cratis`. Each is recorded once in the product's event store as if the operator had decided it, so the product has its first administrators without any code of its own that deals with access. An incomplete entry is ignored. Default none. |
| `Identity:AccessControl:Operators` | Subjects that operate from the [standalone shell](ui-packages.md#the-standalone-shell). Empty by default. |

The background work subscribes the product's store to each operator store's outbox, for the decisions addressed to the product,
and observes the inbox. It runs every `PollingInterval` (one minute) until the subscriptions are in place; they and the inbox
positions live in Chronicle, so a restart loses nothing.

## The owner tenant

A solution that serves its customers from one deployment has one tenant that belongs to the organization running it. Name it in
`OwnerTenant` and Cratis Identity treats the people of that tenant as the solution's own. The operator can decide it instead, with no start-up setting: `SetProductOwner` records which tenant owns the product and whether its people may enter every tenant, publishes it to the product like any other decision, and the product's host answers by it from the next request. What the operator decided replaces the configured values; until it has decided, the configuration stands. Cratis Direct sets it on the product's Access tab.

- **System owner roles carry.** A role the product [declares as a system owner role](declare-roles.md) is for the owner's own
  people. It is surfaced and assigned only in the owner tenant, and a person who holds it there, directly or through a group,
  holds it in every tenant they enter, united with the roles they hold in that tenant. A request that names no tenant gets those
  roles too, so they are known before a person chooses a tenant. Every other role a person holds in the owner tenant stays in
  the owner tenant: a role such as `Administrator` of the company's own organization is not an administrator of its customers.
  A system owner role held anywhere else, or by machine callers, is never effective, and a product without an owner tenant
  has no effective system owner roles.
- **Entering tenants.** With `OwnerMembersMayEnterAnyTenant` on, a person who holds a system owner role in the owner tenant
  (directly, or through a group) may choose any tenant of the product. A role that only carries a system owner role does not count. Any other role there, or a membership of a group
  that carries no system owner role, gives a place in the owner tenant only. Off, everyone chooses only the tenants they
  were given a place in.
- **Choosing a tenant.** A proxy that offers the choice asks `GET /.cratis/access/{product}/tenants`, verified like the
  [role authority](authority-endpoint.md), and reads an array of `{ "id", "name" }`. `401` for a caller that is not a verified
  person; an empty array when they have no place anywhere.

The tenants are the namespaces of the product's event store, and the name a person reads is the id with its words
capitalized (`fjordkraft-as` reads `Fjordkraft As`). A person has a place in a tenant when the operator gave them a
role there or put them in a group that exists.

## Environments

A product [reports what it declares](declare-roles.md) per environment, and several environments can report to one store. The
authority uses the latest declaration of the product's configured `Environment` to restrict the effective roles; declarations
from other environments are ignored. A product that has not reported from its environment yet declares nothing there, so only
Cratis Identity's own roles are effective.

The Cratis Identity host also counts the same environment for the product in its [standalone shell](ui-packages.md#the-standalone-shell).

## Hosting

```csharp
builder.Services.AddCratisIdentityAccessControl(builder.Configuration);

var app = builder.Build();
app.MapCratisIdentityAccessControl();
```

The Cratis Identity host does this already. Access control work is not pinned to the Identity realm's namespace: it chooses the
product's store and namespace itself.

## What the product receives

- A decision is recorded once however often it is delivered: its idempotency key is derived from the decision.
- A decision about a tenant the product does not have (no namespace of that name) is logged and skipped; a decision never creates
  a tenant.
- A decision addressed to another product is logged and skipped.
- The product's store is opened registering its event types only: the Identity host's own observers are never registered there.
