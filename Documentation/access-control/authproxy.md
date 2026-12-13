---
description: "Configure AuthProxy to take a service's roles from the Cratis Identity role authority."
---

# Configure AuthProxy

AuthProxy takes roles from the role authorities configured for a service, unions them with the identity provider's roles
(GitHub organisation teams, Entra groups) and forwards the union in `x-ms-client-principal*` for that service's requests. It calls
the authorities on bearer routes too.

```json
{
  "Services": {
    "studio": {
      "RoleAuthorities": [
        {
          "Name": "identity",
          "Url": "https://identity.example/.cratis/access/6b1c1a43-4a0e-4c8a-9d55-3a1d2b8e7f10/me",
          "IdentityVerification": "BestEffort",
          "Timeout": "00:00:05"
        }
      ]
    }
  }
}
```

| Setting | Meaning |
|---|---|
| `Name` | A name for the authority, for logs. |
| `Url` | The [role authority endpoint](authority-endpoint.md) of the product. |
| `IdentityVerification` | `BestEffort` (default): the authority contributes roles only. `Required`: a `403` or `isAuthorized: false` denies. The Cratis Identity authority never denies, so `BestEffort` is the usual choice. |
| `Timeout` | How long AuthProxy waits for the authority. |

Without `RoleAuthorities`, AuthProxy behaves as before. AuthProxy keeps the resolved roles per account, tenant and service for its
`IdentityRevalidationInterval`, so a withdrawn role stops reaching the product within that interval. See AuthProxy's
documentation for the release that adds `RoleAuthorities`.
