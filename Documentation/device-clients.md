---
title: Pair devices that have no browser
description: Pair a phone shortcut, script or appliance with a person through the device flow, using a first-party device client with its own revocable credential.
---

A shortcut on a phone, a script in a terminal or a small appliance cannot run an authorization-code sign-in. It can pair
instead: it asks Identity for a short code, shows it to the person, and the person approves it in a browser where they are
already signed in. This is the RFC 8628 device flow, and a **device client** is a client Identity registers for it.

## What a pairing gives the device

- **One credential per device.** Every approval is its own grant with its own credential identifier (`credential_id` when
  a resource introspects a token), so two phones paired by the same client are two devices.
- **A key that lasts until it expires or is revoked.** The device receives a refresh token with the first access token,
  and exchanges it for a short-lived access token when it needs one. Identity stores refresh tokens only as digests.
- **A single-use code with a short life.** A user code is accepted once and expires after `Identity:Device:CodeLifetime`
  (five minutes by default, at most fifteen). Verification attempts are limited per code, account, address and realm.
- **Revocation by the person.** The pairing appears in the person's [connected apps](connected-apps.md); revoking it fences
  the grant and revokes its refresh tokens, so the device cannot get another access token.
- **Only what you list.** The client can reach the device endpoint, the token endpoint and revocation. It cannot use the
  authorization endpoint, and it can request only the scopes you configure, on the resources that own them.

## Configure a device client

The device flow is off until you enable it, and a device client needs it:

```json
{
  "Identity": {
    "Device": {
      "Enabled": true,
      "CodeLifetime": "00:10:00",
      "Clients": [
        {
          "ClientId": "send-to-direct",
          "DisplayName": "Send to Direct",
          "Scopes": [ "capture:write" ],
          "RefreshTokenLifetime": "14.00:00:00"
        }
      ]
    }
  }
}
```

| Setting | Meaning |
| --- | --- |
| `ClientId` | Required and unique across every client. It cannot be `cratis-cli` or the id of an introspection, token-exchange or OpenID Connect client. |
| `DisplayName` | What the person sees when they approve the pairing. Defaults to the client id. |
| `Scopes` | Required. Each scope must belong to a resource server in `Identity:Resources`. |
| `RefreshTokenLifetime` | Optional. The maximum lifetime of the refresh-token family, measured from pairing. Omit it to use `Identity:Tokens:RefreshTokenLifetime`. |

Startup fails when a device client is listed while `Identity:Device:Enabled` is off, when an id is repeated, when a scope
belongs to no resource server, or when a configured refresh lifetime is not positive or exceeds `Identity:Tokens:RefreshTokenLifetime`.
Rotating the refresh token does not extend the pairing's original deadline. After expiry, the device must pair again.

## The pairing, from the device

1. `POST /connect/device` with `client_id`, the `scope` (add `offline_access` to receive the refresh token) and the
   `resource` the device will call. The response carries a `user_code`, a `device_code`, the `verification_uri` and an
   `interval`.
2. Show the person the verification address and the user code. They open the address, sign in, enter the code, check the
   client name, scopes and resource on the review page, choose the tenant and approve.
3. Poll `POST /connect/token` with `grant_type=urn:ietf:params:oauth:grant-type:device_code` and the `device_code` every
   `interval` seconds until the response carries tokens.
4. Keep the refresh token as the device's key. Later, `POST /connect/token` with `grant_type=refresh_token` returns a new
   access token and a new refresh token; store the new refresh token, because each one is accepted once. Presenting an old
   one revokes the whole grant, and the device has to pair again.

## What a resource sees

The access token names the person (`sub`), the tenant (`tid`) and the client (`client_id`), and carries the `cid`
claim, the credential identifier of this pairing. A resource that wants to tell devices apart uses that identifier, never
the client id, which every device of the same client shares.
