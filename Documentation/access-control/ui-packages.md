---
description: "The access control UI packages: generated proxies, React pages on Cratis Components, and the standalone shell."
---

# UI packages

There are no runtime UI modules. The UI is two npm packages over the generated proxies of the operator side, and a host renders
them wherever it wants.

| Package | Contents |
|---|---|
| `@cratis/identity.access-control` | TypeScript proxies for the commands and queries of `Cratis.Identity.AccessControl.Authoring`, generated during its .NET build and versioned with it. |
| `@cratis/identity.access-control.react` | Pages on `@cratis/components`: Members, Groups, Roles (read-only), Systems, History, Undeclared, and `AccessControlPages`, which shows them as tabs. |

## Use the pages

```tsx
import '@cratis/identity.access-control.react/styles';
import { AccessControlPages } from '@cratis/identity.access-control.react';

export const Access = ({ product, tenant }: { product: string; tenant: string }) =>
    <AccessControlPages product={product} tenant={tenant} />;
```

Render them inside a `CratisComponentsProvider` and an Arc provider pointing at the host that serves the access control commands
and queries. Until the product has declared its roles, `AccessControlPages` shows *Not connected*. Choose the pages with `pages`,
for example `pages={['members', 'groups', 'roles', 'history']}` for a tenant administrator who is not the operator.

Each page is also exported on its own (`MembersPage`, `GroupsPage`, `RolesPage`, `SystemsPage`, `HistoryPage`, `UndeclaredPage`),
and each view behind it (`MembersView`, ...) takes plain data, for hosts that bring their own.

The styles use only the `--cratis-*` tokens of Cratis Components, so its theme, including dark mode, applies. The package needs no
Tailwind.

## The standalone shell

The Cratis Identity host serves a Cratis-branded shell at `/access/` for products no other operator runs: the products of
`Identity:AccessControl:Products` in the left navigation, a tenant chooser from `KnownTenants`, the pages, and light and dark.
Signed-in callers reach it; what they see and change is authorized by the commands and queries. The subjects in
`Identity:AccessControl:Operators` are the operator.

The shell is the build of the `Identity.AccessControl.Shell` workspace into the host's `wwwroot/access`:

```shell
cd Source/JavaScript
yarn install
yarn workspace @cratis/identity.access-control.shell compile
```
