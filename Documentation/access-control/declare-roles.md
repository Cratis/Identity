---
description: "Declare a product's roles in its Arc application and report them to the operator with Cratis.Identity.AccessControl.Declaration."
---

# Declare roles from a product

A product says which roles exist; Cratis Identity and the operator never invent one. The product declares its roles in its Arc
application, and `Cratis.Identity.AccessControl.Declaration` reports them, with what each command and query requires, as
`AccessControlDeclared` to the product's outbox. The operator receives it from there (see [host the operator side](operator-hosting.md)),
and the product's Cratis Identity reads it to know which roles can be effective (see [configure a product](product-configuration.md)).

## Declare the roles

Declare each role as a type, the way Arc declares an audience, and use it in `[Roles<T>]`:

```csharp
using Cratis.Arc.Authorization;

/// <summary>Runs the workspace.</summary>
[Carries("cratis-identity:access-administrator")]
public class Maintainer : Role;

[Command]
[Roles<Maintainer>]
public record RenameWorkspace(string Name);
```

The name of the role is the name of the type; `[Role(Name = "...")]` pins the claim value. Roles declared as types need `Cratis.Arc` 25.62.0 or later. The earlier forms keep working: declare the roles in an assembly that holds commands or queries, or in the entry assembly:

```csharp
using Cratis.Arc.Authorization;

[assembly: DeclareRole("Maintainer", Description = "Runs the workspace", Carries = ["cratis-identity:access-administrator"])]
[assembly: DeclareRole("Reader", Description = "Reads the workspace")]
[assembly: DeclareRole("Support", Description = "Helps customers on the operator's behalf", OperatorOnly = true)]
```

| Value | Meaning in access control |
|---|---|
| Name | The role, as `[Roles]` names it. Case-sensitive. |
| `Description` | What the role is for, shown to whoever assigns it. |
| `Carries` | Roles a holder of this role also holds. Carry `cratis-identity:access-administrator` or `cratis-identity:access-reader` to let the role's holders manage or read access in their tenant. |
| `OperatorOnly` | Only the operator can assign the role. |

A role for the organization that owns the solution, such as its support staff, is a system owner role: use `[SystemOwnerRole]`
on a role type or `[assembly: DeclareSystemOwnerRole("Support", ...)]`. It needs an Arc release that has `SystemOwner` on the role
declaration. See [The owner tenant](product-configuration.md#the-owner-tenant) for what that does.

A role that a command or query names in `[Roles]` without a declaration is reported too, with an empty description. Arc's
[declaring roles](https://github.com/Cratis/Arc/blob/main/Documentation/backend/csharp/declaring-roles.md) page describes the
attribute, the builder form and the authorization manifest. The attribute and builder forms require `Cratis.Arc` 25.61.0 or later.

## Report them to Cratis Direct

When Cratis Direct operates the product, report the roles the way every other fact about the product reaches Direct: add
`AddGuestListRoles()` from Cratis Showrunner's GuestList. It reads the same Arc authorization manifest and reports each role and
what each command and query requires, one fact per change, from the event store the product's lobby already reports from. Direct
turns the facts into the declaration this page describes. Direct no longer listens for `AccessControlDeclared`, so a product that
Direct operates and reports only that way has to add `AddGuestListRoles()`; the declarations Direct received before are kept.

## Report them to an operator you host yourself

Add the package and register it beside Arc and Chronicle:

```shell
dotnet add package Cratis.Identity.AccessControl.Declaration
```

```csharp
builder.AddCratisArc();
builder.AddCratisChronicle();
builder.Services.AddAccessControlDeclaration();
```

```json
{
  "Cratis": {
    "Identity": {
      "AccessControl": {
        "Declaration": {
          "Product": "6b1c1a43-4a0e-4c8a-9d55-3a1d2b8e7f10"
        }
      }
    }
  }
}
```

| Setting | Meaning |
|---|---|
| `Product` | Required. The product id: the same Guid the operator uses for the product. The host refuses to start without it. |
| `Environment` | The environment the product reports from. Defaults to the host's environment name, such as `Production`. |
| `EventStore` | The event store whose outbox receives the declaration. Defaults to the event store the Chronicle client is configured for. |
| `RetryInterval` | How long to wait before trying again when Chronicle cannot be reached. Default 30 seconds. |

`AddAccessControlDeclaration(options => ...)` configures the same options in code, after the configuration is bound.

## What is reported

When the host starts, a background service reads Arc's authorization manifest and appends `AccessControlDeclared` to the outbox,
under the product id as event source:

- `Environment`, then `Roles`: each role's name, description, the roles it carries and whether it is operator only and whether it is for the system owner.
- `Operations`: each command and query with its kind (`Command` or `Query`), its name, and the roles, policies and scopes it requires,
  and whether it allows anonymous callers.

Everything is in a fixed order, so declaring the same roles in another order is the same declaration.

The declaration is reported once per change. The service reads the last declaration it reported for the environment back from the
outbox and appends only when the new one differs. A restart, a second instance or a new build that declares the same reports
nothing; two instances starting together report once. A product that declares no roles and has no authorized operations reports
nothing until it does.

The operator and the product's Cratis Identity each count the declaration of one environment, `Production` by default (see
[Host the operator side](operator-hosting.md#environments) and [Configure a product](product-configuration.md#environments)).
Declarations from other environments are kept but do not decide which roles exist.

Starting the host never waits for the report. When Chronicle cannot be reached, the service logs a warning and tries again every
`RetryInterval` until the declaration is reported or found reported already.
