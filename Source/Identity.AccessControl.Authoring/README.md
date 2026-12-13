# Cratis.Identity.AccessControl.Authoring

The operator side of Cratis Identity access control, hostable in any Cratis Arc and Chronicle application (Cratis Direct, the
Cratis Identity host, or your own):

- Commands: `AssignRoleToMember`, `WithdrawRoleFromMember`, `DefineGroup`, `RenameGroup`, `RemoveGroup`, `AddMemberToGroup`,
  `RemoveMemberFromGroup`, `AssignRoleToGroup`, `WithdrawRoleFromGroup`, `AssignRoleToSystem`, `WithdrawRoleFromSystem`.
- Queries: `MembersOf`, `GroupsOf`, `SystemsOf`, `DeclaredRoles`, `DeclaredOperations`, `UndeclaredAssignments`,
  `AccessHistory`, `KnownTenants`.
- An outbox reactor that publishes every decision to the products.

```csharp
builder.Services.AddAccessControlAuthoring(options => options.DeclarationStores.Add("my-product"));
```

The TypeScript proxies are in the `@cratis/identity.access-control` npm package, the pages in
`@cratis/identity.access-control.react`.

See the [access control documentation](https://github.com/Cratis/Identity/blob/main/Documentation/access-control/README.md).
