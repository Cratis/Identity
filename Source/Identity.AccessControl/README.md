# Cratis.Identity.AccessControl

The receiving side of Cratis Identity access control, for a Cratis Identity host:

- Records the operator's decisions (from the operator stores' outboxes) in each configured product's event store: a tenant's
  decisions in the tenant's namespace, the machine callers' in the default namespace.
- The role authority endpoint `GET /.cratis/access/{product}/me` that AuthProxy calls: the roles effective for the caller.

```csharp
builder.Services.AddCratisIdentityAccessControl(builder.Configuration);
// ...
app.MapCratisIdentityAccessControl();
```

```json
{
  "Identity": {
    "AccessControl": {
      "Products": {
        "studio": { "Product": "8d6f4b0e-0000-0000-0000-000000000001", "EventStore": "Studio", "OperatorStores": [ "Direct" ], "Environment": "Production" }
      }
    }
  }
}
```

See the [access control documentation](https://github.com/Cratis/Identity/blob/main/Documentation/access-control/README.md).
