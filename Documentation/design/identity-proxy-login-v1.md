# Sign-in through AuthProxy

```text
Doc id: identity-proxy-login
Version: 1
Status: Draft
```

## Decision

Cratis Identity has no sign-in of its own. A person signs in at Cratis AuthProxy, with any provider AuthProxy offers (GitHub, Google, Microsoft, others), and Identity takes the person from the signed forwarded identity AuthProxy adds to the request. Identity stays the authorization server that issues tokens and governs accounts, roles, groups and consent. Machine identities (client id and secret) are unchanged and never involve AuthProxy's sign-in.

This replaces the GitHub OAuth upstream login (`Identity:GitHub:*`, the `/signin-github` callback). It supersedes the "GitHub for now" statement in the README.

## Context

Members who sign in with Google or Microsoft could not connect an assistant, because the only login Identity offered was GitHub. The products already run AuthProxy for their own sign-in, with every provider configured once there. Offering the same providers again inside Identity would duplicate the provider setup and the sign-in surface.

## What changes

- A request to `/connect/authorize` (and the device verification page) must arrive through AuthProxy. Identity verifies the forwarded identity with Arc (`Cratis:Arc:TrustForwardedIdentityHeaders`, `Cratis:Arc:ForwardedIdentity:*`) and refuses to start when that is not configured.
- An account is keyed by the issuer and the immutable subject of the provider. The issuer is taken from Identity's own configuration (`Identity:ProxyLogin:Providers`, with defaults for GitHub, Google and Microsoft), never from a forwarded value. A provider that is not configured is refused. An e-mail address is never an account key.
- The time of authentication is required, so `max_age` and step-up requests cannot be satisfied by a stale session.
- An Identity session belongs to the person AuthProxy forwarded. When the forwarded person differs, or the identity is not verified, the session is not reused.
- Existing GitHub accounts keep the connection they were recorded under, so nothing is relinked. The `github_id` and `github_login` claims remain for accounts that have a GitHub link.
- The tenants callback sends every linked identity as `identities: [{ issuer, subject }]`. `github_id` is sent only for accounts that have a GitHub link, so existing resource servers keep working and a resource server can move to issuer and subject at its own pace.

## Deployment

Identity is no longer a public sign-in. It sits behind AuthProxy on the application's origin, with a service entry per protocol path (see AuthProxy's "An authorization server on the application origin"). Its port is reachable only from AuthProxy.

## Breaking change

The configuration `Identity:GitHub:*` and the `GitHub` authentication scheme are removed. A host that sets only those no longer starts: it must configure the forwarded identity. This is a major version of the image.

## Required specs and acceptance

- A forged, unverified, missing or replayed forwarded identity signs nobody in.
- A provider that is not configured is refused; the issuer cannot be chosen by the forwarded value.
- A session is not reused for another forwarded person.
- A Google and a Microsoft person get an account and a token the same way a GitHub person does.
- The host refuses to start without trust in the forwarded identity.

## Time of authentication

AuthProxy records the time of authentication in the forwarded identity only for a session that was challenged for fresh authentication, so an ordinary session carries none. Identity then takes the time of the sign-in as the time of authentication. A `max_age` request is therefore satisfied by any live AuthProxy session unless the deployment makes AuthProxy challenge for fresh authentication, which stamps the time. A time that is present but cannot be read is refused.
