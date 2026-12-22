---
title: Manage linked accounts
description: List linked identities, unlink keys and reject proposals for the signed-in account with the optional React UI.
---

`LinkedAccounts` in `@cratis/identity.react` lets the signed-in user review the upstream identities linked to their account.

- It lists confirmed keys (issuer, display identifier and linked date) from `LinkedAccountKeys.ForCurrentAccount`, and pending link proposals separately.
- **Unlink** asks for inline confirmation before removing a key. The server refuses to remove the last confirmed key.
- **Reject** closes a pending proposal. **Confirm** is not available yet: the endpoint requires fresh proof from the upstream identity being linked, and the view cannot obtain that proof.
- The server takes the account from the Identity session cookie, not from props or requests. Link actions require an upstream sign-in within the last five minutes. If the session is stale, **Sign in again** starts a new upstream sign-in, then returns to the current page so the user can retry.

```tsx
import { LinkedAccounts } from '@cratis/identity.react';

export function LinkedAccountsPage() {
    return <LinkedAccounts className="account-linked-accounts" />;
}
```

`heading`, `className` and `renderKey` customize display. For a host-owned view, use `useLinkedAccounts()` or pass its model to `LinkedAccountsView`. The query uses the host's Arc transport; actions use same-origin requests with the Identity session cookie. The component bundles no CSS.

If Identity sets `Identity:Endpoints:RoutePrefix`, pass that path as `basePath` to `LinkedAccounts` or `useLinkedAccounts({ basePath })`. Leave it unset when Identity is mounted at the root. This option does not change the Arc query route.

## Browser endpoints

Paths are relative to the configured Identity route prefix.

| Method | Path | Purpose |
| --- | --- | --- |
| GET | `/connect/linked-accounts/antiforgery` | Get the signed-in session's request token. |
| GET | `/connect/linked-accounts/reauthenticate?returnUrl=…` | Start upstream sign-in and return to a local path. |
| POST | `/connect/linked-accounts/{linkId}/unlink` | Remove a confirmed key from the signed-in account. |
| POST | `/connect/linked-accounts/proposals/{proposalId}/reject` | Reject a pending proposal for the signed-in account. |
| POST | `/connect/linked-accounts/proposals/{proposalId}/confirm` | Refuses confirmation until fresh upstream proof can be obtained. |

Fetch a fresh token before each action and send it in the `RequestVerificationToken` header. The POSTs have no request body. Unlink and reject return `204 No Content` on success.

The generated proxies are still exported from `@cratis/identity/Accounts` and `@cratis/identity/Accounts/Linking/{Unlinking,Confirming,Rejecting}`. The three linking command proxies cannot execute directly over HTTP; use the browser endpoints for link actions.
