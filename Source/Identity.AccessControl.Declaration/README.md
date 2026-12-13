# Cratis.Identity.AccessControl.Declaration

The product side of Cratis Identity access control. It reads the roles an Arc application declares
(`[assembly: DeclareRole(...)]` or `arc.Authorization.DeclareRole(...)`) and what its commands and queries require from Arc's
`IAuthorizationManifest`, and reports them as `AccessControlDeclared` to the product's outbox when the host starts. It reports
only when the declaration differs from the last one reported for the environment, which it reads back from the outbox.

```csharp
builder.Services.AddAccessControlDeclaration(options => options.Product = Guid.Parse("6b1c1a43-4a0e-4c8a-9d55-3a1d2b8e7f10"));
```

See [Declare roles from a product](https://github.com/Cratis/Identity/blob/main/Documentation/access-control/declare-roles.md).
