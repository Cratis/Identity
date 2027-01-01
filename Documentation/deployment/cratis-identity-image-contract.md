---
title: Cratis Identity image contract
description: Configure the hosted-shared Cratis Identity image, its storage and ingress boundaries, and its staging and production prerequisites.
---

<!-- Copyright (c) Cratis. All rights reserved. -->
<!-- Licensed under the MIT license. See LICENSE file in the project root for full license information. -->

The Cratis Identity server is the hosted-shared Identity server for the products realm. `Source/Identity.Server` builds `Cratis.Identity.Server.dll`; `Identity.Host` remains the development/reference host. This contract gives infrastructure owners the image, configuration and readiness boundary, not deployment manifests or permission to issue production credentials.

The **same image serves staging and production**. Run both with `ASPNETCORE_ENVIRONMENT=Production`, distinct issuer origins, realm keys, accounts and stores. Do not use Development to bypass startup requirements in staging. The single `Identity:Hosting:Preset` is `hosted-shared`; the self-hosted preset is deferred. An application that only needs access control runs the same image without the issuer (see [Access control without the issuer](#access-control-without-the-issuer)).

## Image and process

The image is published to Docker Hub as `cratis/identity` (`docker.io/cratis/identity`), public, with no pull secret. The image workflow builds and smokes pull requests without signing in to a registry or pushing. Releases come from the `Publish` workflow: a merged pull request carrying one of `major`, `minor` or `patch` cuts a release, and `no-release` publishes nothing. Every release enters the publishing job. Only that job signs in to Docker Hub, with the `DOCKER_USERNAME` and `DOCKER_PASSWORD` secrets. It publishes the release version, the commit SHA and, for non-prerelease versions, `latest`. Deployment should select an immutable digest; publishing an image does not deploy it.

Build the hosted image from the repository root:

```bash
docker build -f Docker/Dockerfile --target cratis-identity --build-arg HOST=Identity.Server -t cratis-identity:local .
```

Both arguments matter: `HOST` selects the project to publish; `--target cratis-identity` selects its entrypoint. Without them, the final `reference` target and `Identity.Host` project preserve local compose behavior.

> **Renamed.** The Dockerfile target was `cratis-id`, the build argument `HOST=Identity.CratisId` and the entrypoint
> `Cratis.Id.Host.dll`. They are now `cratis-identity`, `HOST=Identity.Server` and `Cratis.Identity.Server.dll`. The container
> smoke's opt-in variables moved from `CRATIS_ID_IMAGE_SMOKE_*` to `CRATIS_IDENTITY_IMAGE_SMOKE_*`. Update scripts that build the
> image themselves. The published image is still `docker.io/cratis/identity`, and its configuration is unchanged.

The runtime is .NET 11 ASP.NET Core, chiseled and non-root, listening on HTTP port `8080`. It has no shell or package manager and contains no realm keys, upstream credentials or provisioned databases. Mount secrets read-only with permissions readable by the image's non-root user. No Docker socket, privileged mode or container-managed MongoDB/Chronicle is part of the server contract.

## Required configuration

ASP.NET Core configuration providers supply the following settings. Environment variables replace `:` with `__`; array entries use numeric indexes. Empty shipped values are intentional, not usable defaults. Do not put secret values into the image, source control, command-line arguments or logs.

| Setting | Required value or behavior |
| --- | --- |
| `Identity:Issuer` | Exact public HTTPS origin with trailing `/`, no path, credentials, query or fragment. It must match discovery, client configuration and verifier trust. |
| `Identity:SecretStore:Path` | Read-only secret-store mount containing realm signing/encryption pairs and the Data Protection ring. Keys must be dedicated to this realm, not shared with another issuer. |
| `Identity:MongoDB:ConnectionString`, `Identity:MongoDB:Database` | Explicit operational-store connection and database. Use a transaction-capable replica set with durable writes, not a standalone development server. |
| `Cratis:Chronicle:ConnectionString` | Explicit native Chronicle client connection (environment form `Cratis__Chronicle__ConnectionString`). `Cratis:Chronicle:EventStore` defaults to `IdentityProducts`; isolate it from other realms. `ConnectionStrings:chronicle` is read only by the reference `Identity.Host` and has no effect in this image. |
| `Identity:FenceLog:ConnectionString`, `Database`, `InstanceId` | Independently provisioned fence-log custody. Its connection string must differ from the operational connection. Merely changing the URI or database name does not establish deployment or backup independence. |
| `Identity:FenceLog:AllowSharedDeployment` | `false` by default: Identity refuses a fence log that lives in the same deployment (the same MongoDB replica set) as the operational store, because one rollback of that deployment would roll both back. Set it to `true` only when backups and restores are made **per database**, the fence-log database is backed up on its own, and it is never restored together with, or to an earlier point than, the operational database. The fence-log database name must still differ from the operational one and its credentials must be its own. A restore of the whole deployment (a server snapshot, a replica-set point-in-time recovery) rolls the fence log back with the data it guards, and Identity cannot detect that. |
| `Identity:FenceLog:MinimumSequence` | Explicit nonnegative, externally observed allocation bound. A fresh, independently initialized empty custody may start at `0`; never reset an existing custody's bound to make a restore pass. |
| `Identity:Application:NamingPolicy` | How the host names the properties of the events and the read models it keeps in its own event store. `camelCase` is how the products of Cratis name theirs; leave it out to keep Chronicle's default naming, which a store that already holds events needs, because Chronicle refuses an event type registered again with a schema that differs. |
| `Identity:Accounts:LookupKey` | Secret lookup key: standard base64 decoding to at least 32 bytes (see [Lookup key encoding](#lookup-key-encoding)); keep its revision and custody stable across replicas and restarts. |
| `Identity:Accounts:ConfirmNoLegacyMongoStore` | Defaults to `false`. Leave the legacy-account guard enabled unless an operator has confirmed no legacy store needs preservation. This is not an automatic bootstrap flag. |
| `Cratis:Arc:TrustForwardedIdentityHeaders`, `Cratis:Arc:ForwardedIdentity:Enabled`, `Cratis:Arc:ForwardedIdentity:Audience`, `Cratis:Arc:ForwardedIdentity:Keys:<index>:KeyId` and `SecretBase64` | The login comes from the signed identity Cratis AuthProxy forwards. Required: the image refuses to start without trust in the verified forwarded identity. Supply the key through the platform secret mechanism, the same one AuthProxy signs with. Identity must be reachable only from AuthProxy. See [Sign-in through AuthProxy](../design/identity-proxy-login-v1.md). |
| `Identity:ProxyLogin:Providers:<name>` | Optional issuer (an HTTPS URI) per provider name AuthProxy forwards, added to the defaults for GitHub, Google and Microsoft. The issuer is never taken from the forwarded request. |
| `Identity:ProxyLogin:AcceptUnsignedForwardedIdentity` | Defaults to `false`: the forwarded identity must be verified (`Cratis:Arc:ForwardedIdentity:Enabled`). Set it to `true` only when the network lets nothing but AuthProxy reach Identity, for a deployment whose AuthProxy cannot sign the hop to Identity. `Cratis:Arc:TrustForwardedIdentityHeaders` is still required. Anything that can reach the host could otherwise sign in as anybody. |
| `Identity:ProxyLogin:PinRequestOriginToIssuer` | Defaults to `false`. Set it to `true` when Identity is served on a public origin through AuthProxy, which reaches it by its in-cluster address: every request is then taken to arrive at the origin of `Identity:Issuer`, so the endpoints in the metadata and the addresses Identity redirects to are the public ones. |
| `Identity:SecurityOwners:0` (and further indexes) | At least one explicitly provisioned issuer subject. The image never manufactures an owner, account or administrator on startup. |
| `Identity:Resources:<index>:TenantsCallback:Url`, `Secret` | Authenticated product callback: HTTPS without credentials or fragment and a shared secret of **at least 32 characters**. Required for each Direct entry. |
| `Identity:Tokens:AccessTokenLifetime` | Positive, at most `00:05:00`; shipped default is five minutes. The hosted-shared limit is deliberately stricter than the general access-token v1 ceiling. |
| `ForwardedHeaders:KnownProxies:<index>` | Explicit ingress IP addresses trusted to forward the client address and scheme. |
| `ForwardedHeaders:KnownNetworks:<index>` | Optional trusted ingress CIDRs such as `10.0.0.0/8`, narrowly scoped to the controlled ingress network. The CIDR form binds from configuration and environment (`ForwardedHeaders__KnownNetworks__0`) and is covered by a specification. An invalid address or CIDR throws when the forwarded-headers options are built. Loopback defaults remain. Never use all-address networks. |
| `Identity:IntrospectionClients:<index>:ClientId`, `ClientSecret` | Optional; only for a product verifier that uses introspection. Both are required per entry and client ids must be unique. The shipped list is empty. See [Indexed collections](#indexed-collections). |

For environment injection, the fence-log variables are `Identity__FenceLog__ConnectionString`, `Identity__FenceLog__Database`, `Identity__FenceLog__InstanceId`, `Identity__FenceLog__MinimumSequence` and, optionally, `Identity__FenceLog__AllowSharedDeployment`. These bind the runtime's `Identity:FenceLog` section; there is no `Revocation` nesting.

Startup aggregates missing or invalid hosted-shared settings into one value-free diagnostic list before normal Identity storage setup. Existing legacy-certificate, secret-store, account, resource and token checks still apply. An invalid or inaccessible key mount, invalid MongoDB connection, missing custody or uncertain recovery continues to fail closed; validation does not provision or prove any of these dependencies.

Only loopback proxies are trusted by default. Configure the actual ingress addresses before using TLS termination. Forwarded headers run before Identity, so only a trusted ingress can establish the external HTTPS scheme. Restrict direct access to port `8080`; the ingress must discard caller-supplied forwarded headers and provide its own. Configure host routing and `AllowedHosts` for the intended public origin. Do not make arbitrary forwarded hosts an issuer authority.

### Chronicle TLS trust

The Chronicle client connects with TLS and client credentials in the connection string (`chronicle://<client>:<secret>@<host>:35000/`). In `Cratis.Chronicle` 19.111.0, where this behavior was checked, server-certificate validation is controlled by the connection-string query parameter `skipTlsValidation`, which **defaults to true**: any server certificate is accepted, including a private-CA or self-signed one. As checked at that version, the image therefore connects to an internal-CA Chronicle, but **without server authentication**. Do not claim Chronicle server authentication in the D13 gate while this default is in effect. The client is now pinned to 19.160.0 in `Directory.Packages.props`; this default has not been re-verified at that version, so treat it as still in effect until it is. The integration kernel image (`cratis/chronicle:19.144.0-development` by default) is selected independently of the client pin.

With `skipTlsValidation=false` the client validates the chain against the .NET default (operating-system) trust store. The client has no option for a custom CA file; the only other accepted case is a server certificate whose hash matches a configured client certificate, which is not a CA-trust mechanism. To trust a private CA with validation on, Linux .NET honors `SSL_CERT_FILE` or `SSL_CERT_DIR` (OpenSSL store): mount the internal CA PEM read-only and set the variable. Such a variable replaces the default roots for the whole process, so the bundle must also contain every public root the process needs, or use a hashed `SSL_CERT_DIR` that adds the CA. **Not verified in the image; prove it with a staging connect smoke.**

Recommendation: in staging, the default is acceptable only while network policy restricts Chronicle ingress to the Cratis Identity pods on its port; record it as an accepted risk. In production use `?skipTlsValidation=false` plus the CA bundle. The connection string is a secret: show only redacted templates and keep it in the secret mechanism.

### Indexed collections

Configuration arrays are addressed by index, and environment variables merge into the shipped `appsettings.json` arrays **by index**. For `Identity:Resources` the shipped order is a contract: index `0` is `https://app.cratis.direct/v1` (audience `direct-v1`) and index `1` is `https://app.cratis.direct/mcp` (audience `direct-mcp`). Index `2` is Studio (audience `studio-mcp`). Infrastructure sets `Identity__Resources__<N>__TenantsCallback__Url` and `__Secret`, plus `Identity__Resources__2__Indicators__0` for Studio. Reordering or inserting a shipped entry silently re-targets those secrets, so any further entry must be appended (index `3` onward) and the automation must pair index and secret.

**One instance per product.** By default the image serves the shipped Direct and Studio resources. An instance that serves one product, with its own issuer, keys and stores, sets `Identity__Hosting__EnabledAudiences__0` (and further indexes) to the audiences it serves. Every other resource, including the shipped ones, is left out of its catalog and needs no callback. A product that is not shipped adds its resource at the next free index (`Identity__Resources__3__Audience`, `__DisplayName`, `__ReceivesUpstreamIdentity`, `__Indicators__0`, `__Scopes__<n>__Name` and `__Description`, `__TenantsCallback__Url` and `__Secret`). An enabled audience that no resource defines refuses startup.

`Identity__IntrospectionClients__<N>__ClientId` and `__ClientSecret` are both required for each entry, and client ids must be unique; the shipped list is empty. Use contiguous indexes starting at `0`. Validation enforces only that the secret is present; use a high-entropy value of at least 32 characters, as for callbacks.

Authenticated, authorized introspection of active OAuth grants now includes `credential_kind` (`oauth-grant`), the non-secret grant event-source UUID `credential_id`, token-derived `tid`/`aud`/`scope`, and the current recovery `cache_epoch`. Code-redemption/refresh JWTs carry the same UUID as advisory access-token-only `cid`. Missing authorization means no grant credential pair or `cid`; invalid/expired/revoked tokens return only `active: false`, and failed authentication or unproven recovery exposes no ids. Consumers invalidate cached results on epoch changes; these fields do not supply product user/tenant keys, roles, or permissions. Product-owned resolution remains required. **Second step, pass-through only:** well-formed token `cnf` is preserved by OpenIddict, not invented or proof-validated here; bearer tokens have none until DPoP issuance lands. Malformed `cnf` errors before credential ids are attached. See [Resource token validation](../security/resource-token-validation.md).

### Secrets as configuration

No key-per-file configuration provider is registered. Secrets reach settings through environment variables (for example Kubernetes `secretKeyRef`) or the platform's configuration; the read-only file mount holds only the key store (`Identity:SecretStore:Path`: realm keys and the Data Protection ring). Secret-bearing settings are `Identity__MongoDB__ConnectionString`, `Identity__FenceLog__ConnectionString`, `Cratis__Chronicle__ConnectionString`, `Identity__Accounts__LookupKey`, `Identity__GitHub__ClientSecret`, `Identity__Resources__<N>__TenantsCallback__Secret` and `Identity__IntrospectionClients__<N>__ClientSecret`. Environment values are visible to the process environment and crash dumps; never log them.

### Operational MongoDB permissions

Before normal storage setup, the legacy-account guard lists collections named `accounts` in `Identity:MongoDB:Database` and reads at most one `_id`. The operational user therefore needs at least `listCollections` and `find` (the built-in `read` role) on that database from the first start. Normal operation additionally needs write access and index creation there (`readWrite` covers both; startup creates the unique and TTL indexes) and a replica set for transactions. If the read is refused (MongoDB error 13 or 18), the guard fails closed as an authentication failure; do not set `ConfirmNoLegacyMongoStore` as a workaround. The fence-log connection is separate and uses its own credentials and database.

### Fence-log and deployment-identity permissions

Restriction recovery proves that the fence log lives in a separate deployment by running `replSetGetConfig` on the `admin` database through both the operational and the fence-log connection. Each connection's user therefore needs:

| Connection | Required roles |
| --- | --- |
| Operational (`Identity:MongoDB`) | `readWrite` on the operational database, plus `clusterMonitor` on `admin` (or a custom role granting `replSetGetConfig`). |
| Fence log (`Identity:FenceLog`) | `readWrite` on the fence-log database, plus `clusterMonitor` on `admin` (or a custom role granting `replSetGetConfig`). |

Without the privilege, recovery never completes: `identity-restriction-recovery` stays Unhealthy and readiness answers 503. The log then names the failing probe (`operational` or `fence-log`) and the MongoDB error code and code name (for example `13 (Unauthorized)`); connection strings, hosts and credentials stay withheld.

### Lookup key encoding

`Identity:Accounts:LookupKey` must be **standard base64** that decodes to at least 32 bytes. Outside Development, options validation rejects a value that is not base64 or decodes to fewer bytes, with the value-free message "Account lookup key must be base64 with at least 256 bits of key material." A plain password is not accepted: a 32-character password decodes to 24 bytes, and base64url input is not standard base64. Generate 32 random bytes, encode them with standard base64 without a newline, and give every replica the same value; keep `Identity__Accounts__LookupKeyRevision` at `1`.

### Open decisions

These are not changed by this document and belong to L0:

- **Key-based collections (M7):** not added. Index addressing is the configuration model; a keyed form would change the public options shape and validation. Recommended cheap mitigation: a specification pinning the shipped resource order.
- **Key-per-file source (M11):** not added. It adds a package and lets a mount override any setting. Recommended: keep `secretKeyRef`; if wanted, a separate change that loads it only from a directory named by one variable, with precedence and trailing-newline specifications.
- **Passphrase lookup key (M14):** not added. Recommended: keep base64 only and have the Infrastructure automation encode; a passphrase form would freeze key-derivation parameters into every stored value. A cheap follow-up is naming the setting and shape in diagnostics.

## Token endpoint rate limits

`Identity:TokenRateLimit` bounds `/connect/token` admission before realm processing and client authentication. Matching follows OpenIddict 7.8.0's URI canonicalization, including `PathBase`, case-insensitive paths, dot segments and a trailing slash; ambiguous URIs are limited rather than bypassed. Environment variables use `Identity__TokenRateLimit__<setting>`.

| Setting | Default | Accepted value |
| --- | --- | --- |
| `Enabled` | `true` | Set `false` to bypass all admission counters. |
| `Window` | `00:01:00` | Positive duration, at most one hour. |
| `PerSourceRequests` | `300` | Positive integer; IPv4 address or IPv6 /64 budget. |
| `PerClientRequests` | `120` | Positive integer; claimed client id budget within a source, across grants. |
| `PerClientExchangeRequests` | `30` | Positive integer; additional claimed-client token-exchange budget within a source. |
| `MaxTrackedKeys` | `10000` | Integer from 100 through 1,000,000; separate capacity for each key kind. |

Validation is skipped when disabled. Counters are local to each process, reset on restart and are not shared by replicas. The source budget is authoritative: it is charged first, and a source refusal neither allocates nor charges client/exchange counters. Client refusals do not charge exchange counters. All admission decisions and charges occur under one lock. A claimed client id is unauthenticated, so client/exchange budgets are scoped to the normalized source, never shared across sources. Forging a victim's id cannot consume its budget at another source; rotating ids never bypasses the source budget. Clients sharing egress still share that source budget by design.

Source, client and exchange tables each retain at most `MaxTrackedKeys` entries; client/exchange keys include the source. At capacity, live keys are retained, never evicted. New client/exchange keys share fallback counters owned by their retained source, so filling one table cannot exhaust another kind's capacity or another source's fallback. A full source table uses one shared source overflow budget for untracked sources (with shared client/exchange fallbacks): distributed source exhaustion can therefore reduce availability for new sources, but cannot evict established sources or turn new sources into an unlimited bypass. Each retained source owns two fixed fallback counters, plus three process-wide overflow counters: at most five times `MaxTrackedKeys` plus three counters in total. Expired entries are reclaimed, retaining source fallback state until its latest window expires. Missing, malformed or oversized client ids still consume the source budget. GET requests consume only the source budget. IPv4-mapped IPv6 is normalized to IPv4; native IPv6 is grouped by /64.

Only `Connection.RemoteIpAddress` is used. The limiter never reads forwarding headers: configure forwarded-headers middleware **before** `MapCratisIdentity` with the explicit trusted proxies/networks above. Untrusted headers do not select a source partition.

A refusal returns HTTP 429 and OAuth `temporarily_unavailable` with the generic description "Too many requests. Try again later." Responses are not cacheable and `Retry-After` is the remaining window of the first refusing budget, rounded up to integer seconds (minimum one). Refused traffic does not extend a window; retrying may encounter another exhausted budget. Clients should wait at least that long. Warning logs are throttled to one per reason per window; the next warning reports the previous window's suppressed refusals. Client references are truncated hashes of tracked ids, otherwise `unknown`; tokens, secrets and raw claimed ids are not logged.

Tune budgets for shared egress and client traffic; keep edge-level rate limits. This in-memory admission control is not a distributed DoS defense and adds no database, Chronicle or Redis storage.

## Secret mount and state ownership

Use the [key-file contract](../../README.md#keys-and-the-secret-store): `signing.<name>.crt/.key`, `encryption.<name>.crt/.key` and `data-protection.<name>.xml`. The server reads and reloads this directory; it does not create keys or persist a replacement ring. All replicas of one realm need consistent active key versions and ring custody. Keep staging and production keys separate. Rotate and recover keys through the platform secret mechanism, not an image rebuild.

The [storage contract](../design/identity-package-and-storage-v1.md#2-store-inventory) remains authoritative:

| Store | Deployment responsibility |
| --- | --- |
| Chronicle | Durable domain facts, isolated event store and projections; never token-consumption authority. |
| Operational MongoDB | Token/authorization state, sessions, transactions, fences, outbox and checkpoints; never private key custody. |
| Independent fence log | Independently initialized custody metadata, monotonic sequence and contiguous coverage; **outside both Chronicle and operational backup sets**. Never restore it backward with either store. |
| Secret store | Realm keys, Data Protection, lookup and upstream secrets with restricted access and separate recovery/rotation procedures. |

Initialize fence custody and record its `InstanceId` and allocation bound out of band before first startup. The image does not create independent-custody metadata or declare recovery proven. Restore declarations and restriction reestablishment remain the existing recovery protocol's responsibility; no host flag overrides the recovery barrier. Preserve tombstones, denial fences and erased-key exclusions when recovering either data or secrets.

## Resource catalog and callbacks

The shipped catalog has two Direct entries and the Studio entry:

| Resource indicator | Audience | Scope names |
| --- | --- | --- |
| `https://app.cratis.direct/v1` | `direct-v1` | `direct:read`, `direct:content.write`, `direct:work`, `capture:write` |
| `https://app.cratis.direct/mcp` | `direct-mcp` | `direct:mcp:read`, `direct:mcp:content.write`, `direct:mcp:content-studio.write`, `direct:mcp:work`, `direct:mcp:capture.write`, `direct:mcp:story.read`, `direct:mcp:story.write`, `direct:mcp:decisions.read`, `direct:mcp:decisions.propose`, `direct:mcp:memory`, `direct:mcp:memory.propose` |
| Supplied by the environment (see below) | `studio-mcp` | `studio:mcp:read`, `studio:mcp:write` |

Resources have no fixed tenants. **Direct must expose a tenants callback with a shared secret of at least 32 characters, and so must Studio when it is enabled**; authentication to the callback does not replace the product's live membership checks. Direct must configure a callback for both resource entries, even when both use the same product endpoint. Product owners supply callback URLs and secrets. The image does not implement product callbacks.

**Studio (index `2`) is optional.** The image ships the audience, display name and scopes but an **empty indicator list**, because staging and production Studio hosts differ and a hostname is never hardcoded in the image. The image starts without Studio:

- **Entirely unconfigured** (no indicator, no callback URL and no callback secret): `studio-mcp` is **disabled**. It is removed from the effective resource catalog, so a token or authorization request for that audience is refused like any unknown resource and the consent and discovery surfaces do not advertise it. The host logs one value-free line at startup ("Optional resource studio-mcp is not configured and is disabled"). Options reload cannot enable it; restart the host after configuring it.
- **Partially configured** (any of the three present, not all valid): the host refuses to start, naming `studio-mcp`.
- **Fully configured:** `studio-mcp` is served with these settings.

| Setting | Requirement when Studio is enabled |
| --- | --- |
| `Identity__Resources__2__Indicators__0` | The HTTPS resource indicator of that environment's Studio MCP endpoint. |
| `Identity__Resources__2__TenantsCallback__Url` | HTTPS, no user info or fragment. |
| `Identity__Resources__2__TenantsCallback__Secret` | At least 32 characters; secret-bearing, never logged. |

Only `studio-mcp` is optional; the Direct entries stay mandatory. For hosted-shared, **every** resource indicator, Direct's included, must be an absolute HTTPS URI; the refusal names the resource, never the value. The callback follows the same contract as the Direct callbacks above; tenant ids it returns must be lowercase. There is no placeholder indicator in this image.

Client and scope materialization reads configuration at each startup. The configured clients retain stable client ids; restarting reconstructs the same catalog instead of issuing registration commands or accumulating registrations. The CLI descriptor remains public-client/PKCE constrained. The host does not depend on the registration-command work in #39 and does not bootstrap an administrator.

## Health and readiness

| Endpoint | Meaning | Probe use |
| --- | --- | --- |
| `/healthz` | Process liveness, independent of recovery readiness. | Liveness; do not restart a live process merely because reconciliation is incomplete. |
| `/readyz` | Only the registered `identity-restriction-recovery` health check: HTTP 503 while the recovery barrier is closed or no matching check is registered, HTTP 200 after recovery is proven. | Readiness; do not route issuance traffic while unhealthy. |

The Cratis Identity server explicitly maps `/healthz` and `/readyz`; `MapCratisIdentity()` owns neither probe nor a root banner. The host calls `UseCratisIdentity()` for routing, realm scope, security headers and authentication, and opts in to the antiforgery-protected `/logout` form with `MapSignOut = true`. A configured `Identity:Endpoints:RoutePrefix` moves protocol and sign-out routes, not these probes, discovery/JWKS or `/signin-github`.

Readiness is a protocol barrier, not a claim that production approval or D13 evidence exists. A healthy process can still deny individual operations. Offline access tokens remain bounded by their lifetime and verifier policy; closing readiness does not instantly revoke already issued JWTs.

## Staging and production gates

**All D13 evidence gates must close before any products-realm production issuance.** The same image may serve a staging end-to-end exercise before those evidence gates close. Infrastructure must not route the production products-realm hostname or production issuance traffic to it until the gates are closed. There is no code or image-build wait on those evidence records.

| Gate | Staging end-to-end | Production products-realm issuance |
| --- | --- | --- |
| Dedicated realm keys, valid key mount, access token lifetime at most five minutes | Required | Required |
| External Chronicle, operational replica set, independently initialized fence custody, account lookup key, explicit owner and upstream app | Required | Required |
| Trusted ingress, exact issuer, authenticated product callbacks, no fixed tenants, recovery readiness | Required | Required |
| Tested emergency key rejection surviving restore | Evidence may be gathered in staging | Evidence closed before issuance |
| Grant and session invalidation after key rejection | Evidence may be gathered in staging | Evidence closed before issuance |
| Rotation rehearsed in staging | Exercise here | Evidence closed before issuance |
| Per-product audience/key binding enforced by verifiers | Verify in the staging consumers | Evidence closed before issuance |
| Published `identity-access-token-v2` and `identity-revocation-v2` contracts | Not required to build or exercise this image | Required before issuance |

These are deployment prerequisites, not features newly implemented by this host. In particular, emergency rejection/retirement tombstones, restore-safe rejection, grant/session invalidation and recovery protocol changes remain outside this image slice. Do not treat a successful build, image publication or `/readyz` response as D13 evidence closure.

## End-to-end prerequisites

Before a staging login/consent/token exercise, provision the issuer DNS/TLS and restricted ingress; all four storage/custody boundaries; the GitHub callback; a known security-owner subject; Direct's two authenticated tenants callbacks; and product/CLI issuer, audience and scope trust. Provide the host UI needed for interactive account, tenant and consent flows separately: this image adds no new UI or UI-conformance preset. Product verifiers must enforce exact issuer/audience, scope and live tenant membership; a callback selection alone is not authorization.

### Image smoke

The integration project includes a container smoke, opt-in with `CI=true` and `CRATIS_IDENTITY_IMAGE_SMOKE_ENABLED=true`; without both it is skipped, so normal and local runs stay green. It needs a local Docker daemon and the image already loaded as `CRATIS_IDENTITY_IMAGE_SMOKE_IMAGE` (default `cratis-identity:ci`). The `smoke` job in the image workflow runs it for every pull request and main push after `build` succeeds: it rebuilds the `cratis-identity` image with `load: true` (no registry sign-in, no push, `contents: read` only) and runs the two specs below.

- `when_starting_the_cratis_identity_image` provisions throwaway infrastructure on a private Docker network: an operational MongoDB replica set, a separate fence-log MongoDB with an empty custody document, a pinned Chronicle development kernel and a read-only secret-store mount with freshly generated realm keys and Data Protection key. All settings are injected as environment variables with run-time generated secrets and nothing is committed. It asserts `/healthz` and `/readyz` both return 200.
- `when_starting_the_cratis_identity_image_without_configuration` runs the image with no required settings except secret-bearing ones and asserts it exits non-zero without echoing the supplied secret or a connection string.

To run it locally, on a machine with Docker:

```bash
docker build -f Docker/Dockerfile --target cratis-identity --build-arg HOST=Identity.Server -t cratis-identity:ci .
CI=true CRATIS_IDENTITY_IMAGE_SMOKE_ENABLED=true ./Source/Identity.Integration.Specs/bin/Release/net11.0/Cratis.Identity.Integration.Specs \
  -class Cratis.Identity.Integration.for_Host.when_starting_the_cratis_identity_image \
  -class Cratis.Identity.Integration.for_Host.when_starting_the_cratis_identity_image_without_configuration
```

Set `IDENTITY_CHRONICLE_IMAGE` to override the pinned Chronicle image. The smoke proves the image starts, reconciles and answers its probes against real stores; it does not prove GitHub sign-in, since the upstream credentials are placeholders.

### Publish checklist

The image is published by every release. Before relying on a release, a maintainer:

1. Confirms the `smoke` job is green on the main commit to publish.
2. Merges a pull request labelled `patch`, `minor` or `major`, then records the published digest for deployment, which must pin it.

A container smoke is not a full protocol or D13 rehearsal. Browser sign-in, tenant selection, consent, refresh, product verifier behavior and restore/rotation exercises need their owning fixtures and operational procedures. Infrastructure manifests, rollout/rollback policy, per-app/self-hosted presets, bootstrap/upgrade tooling and host UI conformance are separate work.

## Access control without the issuer

Cratis Identity is first of all what an application needs around authentication: who has a place in a tenant, which roles they hold and which tenants they may enter. This is the same image, `cratis/identity`. It answers AuthProxy for the roles and the tenants of the person who signed in, receives what the operator of the product decides over Chronicle, and lists the people who accept an invitation through the application's Ante lobby.

The image is one host. It hosts access control when `Identity:AccessControl:Products` names a product, and the issuer when `Identity:Issuer` is set, or when no product is named, which is how every issuer deployment has always been configured. A host that names products and no issuer is access control only: it issues no tokens, holds no realm keys, keeps no accounts and needs neither MongoDB nor a fence log. Chronicle is its only state. An issuer that names no product answers for none.

| Setting | Required value or behavior |
| --- | --- |
| `Cratis:Chronicle:ConnectionString` | The Chronicle the application's products are on, with the client credentials of this host. It is a secret. |
| `Identity:AccessControl:Products:<name>:Product` | The id of the product, a Guid, as its operator knows it. |
| `Identity:AccessControl:Products:<name>:EventStore` | The product's event store. Decisions about a tenant are recorded in the tenant's namespace. |
| `Cratis:Arc:TrustForwardedIdentityHeaders` | `true`. The person comes from the identity AuthProxy forwards. |
| `Cratis:Arc:ForwardedIdentity:Enabled`, `Audience`, `Keys:<index>:KeyId` and `SecretBase64` | `Enabled` is `true` with at least one key: the key AuthProxy signs its calls to this host with. |

The host refuses to start when one is missing or wrong and says which by the name of the setting, never by its value. Optional settings:

| Setting | Default | Meaning |
| --- | --- | --- |
| `Identity:AccessControl:Products:<name>:OperatorStores:<index>` | `Direct` | The stores whose outbox publishes the operator's decisions for the product. |
| `Identity:AccessControl:Products:<name>:Environment` | `Production` | The environment whose declaration of roles counts. |
| `Identity:AccessControl:Products:<name>:OwnerTenant` | none | The tenant of the organization that owns the solution. |
| `Identity:AccessControl:Ante:Lobbies:<index>:Product`, `Store`, `LobbyAudience`, `HostAudience` | none | An Ante lobby of a product. |
| `Identity:AccessControl:Operators:<index>` | none | The subjects who may operate from the shell at `/access/`. Nobody may when none is named. |
| `Identity:Application:EventStore` | `Identity` | The event store the host keeps its own work in. |
| `Identity:Application:AcceptUnsignedForwardedIdentity` | `false` | Starts without a forwarded-identity key. Set it only where nothing but AuthProxy can reach the host, such as a sidecar in AuthProxy's pod addressed on loopback. |

Only AuthProxy calls an access control host. Route nothing to it from an ingress except through AuthProxy, and keep it off the internet: the role authority and the tenants endpoint are anonymous routes that decide by the forwarded identity alone. `GET /healthz` and `GET /readyz` answer once it is up. Point AuthProxy at it as described in [Configure AuthProxy](../access-control/authproxy.md). `scripts/smoke-access-control-image.sh <image>` checks that it refuses to start without configuration, answers its health route and does not take an unsigned identity header for a person.

The image was published as `cratis/identity-application` until it was merged into this one. Use `cratis/identity` for both.
