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
| `Identity:AccessControl:Operators` | Subjects that operate from the [standalone shell](ui-packages.md#the-standalone-shell). Empty by default. |

The background work subscribes the product's store to each operator store's outbox, for the decisions addressed to the product,
and observes the inbox. It runs every `PollingInterval` (one minute) until the subscriptions are in place; they and the inbox
positions live in Chronicle, so a restart loses nothing.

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
