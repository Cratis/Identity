# Cratis.Identity.AccessControl.Ante

Optional Ante invitations for Cratis Identity access control. References only `Cratis.Ante.Contracts`.

```csharp
builder.Services.AddAccessControlAuthoring();
builder.Services.AddAccessControlAnte(options => options.Lobbies.Add(new AnteLobby
{
    Product = productId,            // the access control product the lobby serves
    Store = "Ante",                 // the lobby's event store, whose outbox carries the replies
    LobbyAudience = "ante",         // the audience the lobby reads requests for
    HostAudience = "identity",      // this host: its requests carry it, and only replies for it are accepted
}));
```

- A person who accepts an invitation to join or create an organization is listed as a member with their name and
  address, and holds the roles the invitation carried. A role the product does not declare is left out.
- The host's `IMemberInvitations` invites, revokes, sends again and lists pending invitations through the lobby.
