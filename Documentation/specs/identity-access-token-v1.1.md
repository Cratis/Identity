<!-- Copyright (c) Cratis. All rights reserved. -->
<!-- Licensed under the MIT license. See LICENSE file in the project root for full license information. -->

# JWT access-token profile v1.1: Sender-bound exchange

```text
Spec id: identity-access-token
Version: 1.1
Status: Draft
Issue: https://github.com/Cratis/Identity/issues/270
Sign-off issue: https://github.com/Cratis/Identity/issues/14
Supersedes: identity-access-token v1 §8, Token-exchange issuance profile only
```

## Scope and status

This draft changes only the [token-exchange issuance profile](identity-access-token-v1.md#token-exchange-issuance-profile). The rest of v1 is unchanged. The proposed change is to carry a confirmation claim when the exchange is DPoP-bound. The signed-off v1 and its vectors remain available. Consumer review of the proposed profile and maintainer sign-off are pending.

## Token-exchange issuance profile

An access token issued by RFC 8693 [token exchange](../token-exchange.md) follows v1 with these rules:

- `aud` is the single catalog audience of the requested resource, never the subject token's audience.
- `tid` is the tenant the client requested, and only when the product lists it for the person on that resource at issue time.
- `sub` is the Identity account subject; `azp` and `client_id` are the exchange client.
- `idp` is the configured external issuer that signed the subject token.
- `auth_time` is copied only when the subject token carried one; it is never invented.
- There is no `act` claim and no refresh token.
- For an exchange bound under [identity-dpop-v1 §2](identity-dpop-v1.md#2-client-selection-and-issuance), the access token MUST carry object-valued `cnf` with `jkt` set to the proven key's thumbprint. An unbound exchange MUST omit `cnf`. Binding does not change the audience, tenant, scope or lifetime.

## Migration

No persisted data needs migration. A caller that receives a bound token must present it with proof of possession as specified in [identity-dpop-v1](identity-dpop-v1.md). An unbound exchange still returns a Bearer token when the DPoP policy permits it.

## Implementers and pinned vector version

Identity issues the token. AuthProxy and native resource verifiers that accept bound tokens must enforce the existing DPoP profile. No new vector version is pinned for this draft.
