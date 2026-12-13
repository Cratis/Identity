# @cratis/identity.access-control.react

React pages for [Cratis Identity access control](https://github.com/Cratis/Identity/blob/main/Documentation/access-control/README.md),
built on `@cratis/components` over the generated proxies in `@cratis/identity.access-control`.

```tsx
import '@cratis/identity.access-control.react/styles';
import { AccessControlPages } from '@cratis/identity.access-control.react';

<AccessControlPages product={productId} tenant='acme' />
```

`AccessControlPages` shows the pages as tabs: Members, Groups, Roles (what the product declares, read-only), Systems (machine
callers, for the operator), History and Undeclared. Until the product has declared its roles it shows `NotConnected`. Every page
is exported on its own as well (`MembersPage`, `GroupsPage`, `RolesPage`, `SystemsPage`, `HistoryPage`, `UndeclaredPage`) and
takes the same `product` and `tenant` props. The views behind them (`MembersView`, ...) take plain data, for hosts that bring
their own data.

The styles use only the `--cratis-*` tokens of Cratis Components, so its theme and dark mode apply. Import them once, after the
Cratis Components stylesheets. Render the pages inside a `CratisComponentsProvider` and an Arc provider pointing at the host that
serves the access control commands and queries.
