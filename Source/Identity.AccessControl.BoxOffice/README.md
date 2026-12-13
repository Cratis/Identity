# Cratis.Identity.AccessControl.BoxOffice

An optional tenant source for Cratis Identity access control authoring: it knows the tenants Box Office registers for a
product (`TenantRegistered`, `TenantProvisioned`, `TenantNotProvisioned`, `TenantClosing` in the outbox of the operator's
store), so a decision about any other tenant is refused, and it makes the creator of a registered tenant its first access
administrator.

It references only `Cratis.Showrunner.BoxOffice.Contracts`, never a Showrunner runtime package.

```csharp
builder.Services
    .AddAccessControlAuthoring()
    .AddAccessControlBoxOffice(options => options.Stores.Add("Direct"));
```
