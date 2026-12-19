---
title: Manage linked accounts
description: List, unlink, confirm and reject the upstream identities linked to the signed-in account with the optional React UI.
---

`LinkedAccounts` in `@cratis/identity.react` lets the signed-in user review the upstream identities linked to their account.

- It lists confirmed keys (issuer, display identifier and linked date) from `LinkedAccountKeys.ForCurrentAccount`, and pending link proposals separately.
- **Unlink** asks for inline confirmation before `UnlinkUpstreamKey` runs. The server refuses to remove the last confirmed key.
- Pending proposals offer **Confirm** (`ConfirmLink`) and **Reject** (`RejectLink`).
- The component never accepts a subject or account from props or requests. The server scopes the query and every command to the authenticated account.

```tsx
import { LinkedAccounts } from '@cratis/identity.react';

export function LinkedAccountsPage() {
    return <LinkedAccounts className="account-linked-accounts" />;
}
```

`heading`, `className` and `renderKey` customize display. For a host-owned view, use `useLinkedAccounts()` or pass its model to `LinkedAccountsView`. Like [connected apps](connected-apps.md), it uses the host's Arc transport and session, stores no credentials and bundles no CSS.

The generated proxies are exported from `@cratis/identity/Accounts` and `@cratis/identity/Accounts/Linking/{Unlinking,Confirming,Rejecting}`.
