---
title: Cratis Identity per-application image contract
description: Configure the per-application Cratis Identity image, which answers for the roles and tenants of one application's products and receives what its operator decides.
---

<!-- Copyright (c) Cratis. All rights reserved. -->
<!-- Licensed under the MIT license. See LICENSE file in the project root for full license information. -->

The per-application Cratis Identity is access control for the products of one application. It runs beside the application, behind the application's Cratis AuthProxy, and does three things:

- It answers AuthProxy for the roles and the tenants of the person who signed in: the [role authority](../access-control/authority-endpoint.md) and the tenants endpoint.
- It receives what the operator of the product decides, over Chronicle, and records it in the product's event store.
- It lists the people who accept an invitation through the application's Ante lobby, and makes invitations through it.

It issues no tokens, holds no realm keys and keeps no accounts. That is the [hosted-shared server](./cratis-identity-image-contract.md), which is a different image.

## Image and process

The image is published to Docker Hub as `cratis/identity-application` with every release, tagged with the release version, the commit SHA and, for a version that is not a prerelease, `latest`. Deploy an immutable version or digest.

Build it from the repository root:

```bash
docker build -f Docker/Dockerfile --target cratis-identity-application --build-arg HOST=Identity.Application -t cratis-identity-application:local .
```

The runtime is .NET 11 ASP.NET Core, chiseled and non-root, listening on HTTP port `8080`. It has no shell and holds no secret. `GET /healthz` answers `ok` once the process is up.

## Required configuration

ASP.NET Core configuration providers supply the settings. Environment variables replace `:` with `__`. The image refuses to start when one is missing or wrong, and says which by the name of the setting, never by its value.

| Setting | Required value or behavior |
| --- | --- |
| `Cratis:Chronicle:ConnectionString` | The Chronicle the application's products are on, with the client credentials of this host. It is a secret. |
| `Identity:AccessControl:Products:<name>:Product` | The id of the product, a Guid, as its operator knows it. At least one product is required. |
| `Identity:AccessControl:Products:<name>:EventStore` | The product's event store. Decisions about a tenant are recorded in the tenant's namespace. |
| `Cratis:Arc:TrustForwardedIdentityHeaders` | `true`. The person comes from the identity AuthProxy forwards. |
| `Cratis:Arc:ForwardedIdentity:Enabled`, `Audience`, `Keys:<index>:KeyId` and `SecretBase64` | `Enabled` is `true` with at least one key: the key AuthProxy signs its calls to this host with. Supply it through the platform's secret mechanism. |

Everything else has a default.

| Setting | Default | Meaning |
| --- | --- | --- |
| `Identity:AccessControl:Products:<name>:OperatorStores:<index>` | `Direct` | The stores whose outbox publishes the operator's decisions for the product. |
| `Identity:AccessControl:Products:<name>:Environment` | `Production` | The environment whose declaration of roles counts. |
| `Identity:AccessControl:Products:<name>:OwnerTenant` | none | The tenant of the organization that owns the solution. See [Configure a product](../access-control/product-configuration.md). |
| `Identity:AccessControl:Ante:Lobbies:<index>:Product`, `Store`, `LobbyAudience`, `HostAudience` | none | An Ante lobby of a product: its event store, the audience it reads requests for, and the audience of this host. `Product` must be one of the configured products. See [Invitations through Ante](../access-control/ante-invitations.md). |
| `Identity:AccessControl:Operators:<index>` | none | The subjects who may operate from the shell at `/access/`. Nobody may when none is named. |
| `Identity:Application:EventStore` | `Identity` | The event store the host keeps its own work in. |
| `Identity:Application:AcceptUnsignedForwardedIdentity` | `false` | Starts without a forwarded-identity key. Set it only where the network lets nothing but AuthProxy reach the host: anything that reaches it could otherwise ask as anybody. |

## Reachability

Only AuthProxy calls the host. Route nothing to it from an ingress except through AuthProxy, and keep it off the internet: the role authority and the tenants endpoint are anonymous routes that decide by the forwarded identity alone.

Point AuthProxy at it as described in [Configure AuthProxy](../access-control/authproxy.md): a role authority at `/.cratis/access/<product id>/me`, the tenants endpoint at `/.cratis/access/<product id>/tenants`, both signed with the key above.

## What the smoke proves

`scripts/smoke-application-image.sh <image>` starts the image and checks that it refuses to start without configuration and says what is missing, that the health route answers once it is configured, that a caller who only sends an identity header is not taken for that person, and that an authoring command from nobody is refused. It needs no Chronicle. It does not prove that decisions arrive or that roles are answered for a signed caller; the access control specifications and the integration specifications do.
