# Cratis.Identity.AccessControl.Contracts

The public contracts of Cratis Identity access control.

- `AccessControlDeclared`: a product reports the roles it declares and what its operations require.
- `RoleAssignedToMember`, `RoleWithdrawnFromMember`, `GroupDefined`, `GroupRenamed`, `GroupRemoved`, `MemberAddedToGroup`,
  `MemberRemovedFromGroup`, `RoleAssignedToGroup`, `RoleWithdrawnFromGroup`, `RoleAssignedToSystem`,
  `RoleWithdrawnFromSystem`: the operator's decisions, each with when (`DecidedAt`) and by whom (`DecidedBy`) it was taken.

The product id is the event source id of every event. The newest decision about a target and role wins.

See the [access control documentation](https://github.com/Cratis/Identity/blob/main/Documentation/access-control/README.md).
