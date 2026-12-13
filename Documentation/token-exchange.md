# Token exchange

A product behind an identity provider Identity trusts, such as AuthProxy fronting a partner login, often holds a signed token from that provider and needs a Cratis access token for a person in one tenant. Token exchange (RFC 8693) is the grant for that: the trusted client presents the provider's token and receives a short-lived Identity access token for exactly one resource and one tenant. It issues nothing unless every check passes, and the grant is disabled until you configure it.

## Request

The client authenticates with its client secret and posts to the token endpoint:

```http
POST /connect/token
Authorization: Basic <base64(client_id:client_secret)>
Content-Type: application/x-www-form-urlencoded

grant_type=urn:ietf:params:oauth:grant-type:token-exchange
&subject_token=<external-jwt>
&subject_token_type=urn:ietf:params:oauth:token-type:jwt
&resource=https://app.cratis.direct/mcp
&scope=direct:mcp:read
&tenant=<tenant-id>
```

| Parameter | Rule |
| --- | --- |
| `subject_token` | Required, once. A signed JWT from a configured issuer. |
| `subject_token_type` | Required. `urn:ietf:params:oauth:token-type:jwt` or `urn:ietf:params:oauth:token-type:access_token`. |
| `resource` | Required, once. A resource indicator the client is allowed to use. |
| `scope` | Required. Every scope must belong to the resource and be allowed for the client. `offline_access` and scopes marked `RequiresInteractiveConsent` are refused. |
| `tenant` | Required, once. Must be a tenant the product lists for this person on this resource. |
| `requested_token_type` | Optional. Only `urn:ietf:params:oauth:token-type:access_token`. |
| `actor_token`, `audience` | Refused. There is no delegation. |

The response is a standard token response with `token_type` `Bearer` (or `DPoP` when the request proved a key with DPoP enabled), `issued_token_type` `urn:ietf:params:oauth:token-type:access_token`, `expires_in` and `access_token`. No refresh token is ever issued; exchange again when it expires.

```json
{
  "access_token": "<jwt>",
  "token_type": "Bearer",
  "issued_token_type": "urn:ietf:params:oauth:token-type:access_token",
  "expires_in": 300
}
```

## Configuration

Nothing is enabled by default. The section is `Identity:TokenExchange`; a client without an entry cannot use the grant.

| Setting | Default | Meaning |
| --- | --- | --- |
| `Issuers[].Issuer` | — | Exact `iss` value, an absolute HTTPS URI without a fragment. |
| `Issuers[].JwksUri` | — | Where signing keys are fetched. Keys are never taken from the token. HTTPS required outside Development. |
| `Issuers[].Audiences[]` | — | Accepted `aud` values. At least one. |
| `Issuers[].SigningAlgorithms[]` | `RS256`, `ES256` | Asymmetric algorithms only; `none` and HMAC are refused. |
| `Issuers[].ClockSkew` | `00:01:00` | Tolerance on `exp` and `iat`. |
| `Issuers[].MaxTokenAge` | `00:10:00` | A token older than this (from `iat`) is refused. At most one hour. |
| `Issuers[].JwksTimeout` | `00:00:03` | Per-fetch timeout. At most ten seconds. |
| `Clients[].ClientId`, `ClientSecret` | — | The confidential client. The secret needs at least 32 characters. |
| `Clients[].Issuers[]` | — | Issuers this client may present tokens from. |
| `Clients[].Resources[]` | — | Resource audiences this client may request. |
| `Clients[].Scopes[]` | — | Scope ceiling; empty means any exchange-eligible scope the resource owns. An explicit ceiling cannot include scopes marked `RequiresInteractiveConsent`. |

The access token lifetime is `Tokens:AccessTokenLifetime`; use five minutes or less for exchange clients.

## Sender-bound tokens (DPoP)

Set `Identity:DPoP:Enabled=true` and configure the exact public token endpoint to accept [DPoP proofs](specs/identity-dpop-v1.md#2-client-selection-and-issuance). A valid proof yields `token_type=DPoP` and binds the access token to the proven key in `cnf.jkt`. Without a proof, the exchange issues a Bearer token unless `Identity:DPoP:RequireForAllClients=true` or `Identity:DPoP:RequiredClients` names the exchange client. An invalid supplied proof never falls back to Bearer.

On `use_dpop_nonce`, copy the `DPoP-Nonce` response header into the next proof's `nonce` claim and retry with a fresh `jti` and the **same subject token**. A refused proof does not consume the subject token. The challenge and retry each count toward the exchange rate limit.

The key identifies the presenter, not a delegated actor: there is still no `act` claim and no refresh token. Binding does not change the audience, tenant, scope, or lifetime of the issued token.

## Errors

Every failure is an RFC error with a fixed description. Failures about the person or the subject token are deliberately indistinguishable.

| Error | When |
| --- | --- |
| `invalid_client` | Missing or wrong client secret. |
| `unauthorized_client` | The client is not enabled for this grant. |
| `invalid_request` | A parameter is missing, repeated or unsupported. |
| `invalid_target` | Unknown resource, or not allowed for this client. |
| `invalid_scope` | A scope the resource does not own, outside the client's ceiling, or not eligible for token exchange. |
| `invalid_dpop_proof` | With DPoP enabled, the proof was invalid or replayed, or policy required a proof and none was supplied. |
| `use_dpop_nonce` | The proof lacks a valid nonce. Retry with the `DPoP-Nonce` response header and a fresh proof. |
| `invalid_grant` | Anything else about the subject token or person: unknown issuer, bad signature, expired or too old, replayed, not linked to an account, account inactive, not a member of the tenant. One identical description for all. |
| `temporarily_unavailable` | The issuer keys, product tenants callback or replay store could not be reached, or the replay store is at capacity. Nothing is issued; retry. |

## What the token says

The exchange keeps the claim mappings of the [access-token profile](specs/identity-access-token-v1.md#token-exchange-issuance-profile): `aud` is the resource's audience, `tid` the requested tenant, `sub` the Identity account, `azp` and `client_id` the exchange client, and `idp` the external issuer.

## Security notes

- **Date claims.** When present, `iat`, `exp` and `nbf` must be whole Unix seconds from `0` through `253402300799` (9999-12-31T23:59:59Z). Any other value, including a string, a fraction or a negative number, is refused as `invalid_grant` before the signature is checked.
- **Linking.** A person is found only through the linked `(issuer, subject)` pair of an active account. Email addresses and usernames are never matched.
- **Replay.** A subject token is accepted once. The guard uses the shared operational MongoDB store with majority durability and primary reads, so replay protection survives restarts and spans replicas. Each verified replay key is stored atomically until `min(exp, iat + MaxTokenAge) + ClockSkew`; TTL cleanup is asynchronous, and expired leftovers are replaced atomically. A soft limit of 1,000,000 entries (including expired entries awaiting cleanup) and a five-second store deadline fail closed with `temporarily_unavailable`; no token is issued when recording fails. Keep subject tokens short-lived and `MaxTokenAge` small.
- **`temporarily_unavailable` is intentional.** During an issuer-key (JWKS), tenants-callback or replay-store outage the grant answers `temporarily_unavailable` rather than `invalid_grant`, so clients retry correctly instead of treating the person as refused. It leaks only that the issuer is configured, or that the token or account was valid, during an outage; the exchange is opt-in, so that exposure is limited to deployments that enabled it.
- **Short life, no revocation grant.** The issued token cannot be revoked individually and has no refresh token. Its short lifetime is the bound. Membership is checked live when the token is issued; products must check it again on each request.
- **Proof at the resource.** Present a bound token using the `DPoP` authorization scheme and a fresh resource proof. A resource must not accept a bound token as Bearer.
- **Token-endpoint rate limits.** Before authentication, `/connect/token` has per-process fixed-window limits: 300 requests per source (IPv4 address or IPv6 /64), 120 per claimed client within a source and an additional 30 per exchange client within that source, per minute by default. A refusal is HTTP 429 with OAuth `temporarily_unavailable`, the generic description "Too many requests. Try again later.", `Cache-Control: no-store`, `Pragma: no-cache` and an integer `Retry-After` equal to the first refusing budget's remaining window rounded up (at least one second). Respect `Retry-After` before retrying. Limits use claimed client ids, not authenticated identity; they cannot drain another source's client budget. The source budget is charged first, rotating ids cannot bypass it, and source-refused requests do not charge client or exchange counters. See the [deployment settings](deployment/cratis-identity-image-contract.md#token-endpoint-rate-limits) to tune or disable them. These counters reset on restart, are not shared across replicas and are not a distributed DoS defense: keep your edge limits. Issuer-key refresh remains limited to once a minute per issuer.
- **Tenants callback.** Membership still comes from the existing GitHub-backed product callback. The callback schema is unchanged and carries exactly the audience, the canonical account subject and the legacy membership key; it changes only after the consumer is upgraded first:

  ```json
  {
    "audience": "https://resource.example",
    "subject": "account-subject",
    "github_id": "501"
  }
  ```

  Accounts with no GitHub link, including non-GitHub-only accounts, still get no selectable tenants and no callback request. Exchange requires a pre-existing active exact issuer/subject link and an active account; configuring an exchange issuer does not enroll or link anyone. Trusted non-GitHub sign-in and linking proof/ceremony are not implemented; their upstream contracts remain future work. A bearer exchange token is not dual proof for creating a link.
- **Logs.** Refusals log the client, the configured issuer and a category. Replay-store outages use `ReplayGuardUnavailable` with detail `replay-guard-unavailable`; capacity refusals use `ReplayGuardFull` with detail `replay-guard-full`. Tokens and claim values are never logged.
