---
description: "Reference of the Cratis Identity role authority endpoint GET /.cratis/access/{product}/me that AuthProxy calls."
---

# Role authority endpoint

`GET /.cratis/access/{product}/me` answers which roles are effective for the caller in a product. AuthProxy calls it as a role
authority and unions the answer with the identity provider's roles.

## Request

| Input | Meaning |
|---|---|
| `{product}` | The product id (Guid) as configured in `Identity:AccessControl:Products`. |
| `x-ms-client-principal`, `-id`, `-idp`, `-name` | The forwarded principal AuthProxy sends to `/.cratis/me`. |
| `Tenant-ID` (or the legacy `x-cratis-tenant-id`) | The tenant of the request. Without it, a person holds no tenant roles. |
| On-behalf headers | When someone acts on behalf of a person, the roles are the **represented** person's. |
| `x-cratis-client-id` | The client id of a bearer caller, which AuthProxy sends on bearer routes. The caller is a machine client when the token's subject is that client (or absent). |

The forwarded identity is verified the way Arc verifies it for `/.cratis/me`: signed forwarded identity when Arc's
`ForwardedIdentity` is enabled, otherwise the forwarded headers only when Arc trusts them (`TrustForwardedIdentityHeaders`).
[Configure AuthProxy](authproxy.md#signed-calls) describes how AuthProxy signs its calls to the endpoint.

## Response

```json
{ "isAuthenticated": true, "isAuthorized": true, "roles": [ "Maintainer", "Viewer" ], "details": {} }
```

| Field | Meaning |
|---|---|
| `isAuthenticated` | Whether the forwarded identity verified. When it did not, `roles` is empty. |
| `isAuthorized` | Always `true`: the endpoint contributes roles, it never denies a person. |
| `roles` | The effective roles, ordered by name. |
| `details` | Always empty. |

An unknown product answers `404`.

## Effective roles

1. The roles the person holds in the tenant directly, and through the groups that exist and that they are in.
2. For a person: united with the system owner roles they hold in the product's [owner tenant](product-configuration.md#the-owner-tenant), when it is configured.
3. For a machine client: the roles every machine caller holds, and the roles its client id holds.
4. Expanded with what each role carries, transitively; a cycle is followed once.
5. Restricted to the roles the product declares and Cratis Identity's own roles.

The decisions are read on every request, so a recorded decision takes effect on the next one. The declaration is kept for 30
seconds (`Identity:AccessControl:DeclarationCacheDuration`).
