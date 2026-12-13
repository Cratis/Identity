---
description: "Configure AuthProxy to take a service's roles from the Cratis Identity role authority."
---

# Configure AuthProxy

AuthProxy takes roles from the role authorities configured for a service, unions them with the identity provider's roles
(GitHub organisation teams, Entra groups) and forwards the union in `x-ms-client-principal*` for that service's requests. It calls
the authorities on bearer routes too. Role authorities need AuthProxy 2.78.0 or later.

```json
{
  "Cratis": {
    "AuthProxy": {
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
  }
}
```

| Setting | Meaning |
|---|---|
| `Name` | A name for the authority, unique within the service, for logs and telemetry. |
| `Url` | The [role authority endpoint](authority-endpoint.md) of the product. HTTPS, except for a loopback address or local development. |
| `IdentityVerification` | `BestEffort` (default): the authority contributes roles only. `Required`: a `403` or `isAuthorized: false` denies, and an unreachable authority answers `503`. The Cratis Identity authority never denies, so `BestEffort` is the usual choice. |
| `Timeout` | How long AuthProxy waits for the authority. Default `00:00:10`; zero or negative waits without a bound. |
| `ForwardedIdentity` | Signs the call to the authority with the authority's own [forwarded identity signing](#signed-calls) settings. Leave unset to send the call unsigned. |

Without `RoleAuthorities`, AuthProxy behaves as before. AuthProxy keeps the resolved roles per account, tenant and service for its
`Session:IdentityRevalidationInterval`, so a withdrawn role stops reaching the product within that interval. AuthProxy's
documentation for services describes role authorities in full.

## Machine callers

On a bearer route AuthProxy asks the authority about the token's subject and sends `x-cratis-client-id` with the client the token
was issued to (its `azp`, or else its `client_id`). The authority treats the caller as a machine client when the token's subject
is that client or absent, and adds the roles of every machine caller and of that client id. A person who calls through a client
gets their own roles; the client adds nothing. AuthProxy reserves `x-cratis-client-id`, so a caller cannot send it through
AuthProxy itself.

## Signed calls

When the Cratis Identity host verifies signed forwarded identity (Arc's `ForwardedIdentity`), set the authority's
`ForwardedIdentity` in AuthProxy to the key and audience the Identity host verifies. The authority never borrows the service's
signing settings, and AuthProxy refuses to start when they reuse a service's secret. The signature covers the forwarded principal,
the on-behalf headers and the tenant; it does not cover `x-cratis-client-id`, so expose the authority endpoint to AuthProxy only.
