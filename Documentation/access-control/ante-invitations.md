---
title: Invitations through Ante
description: How the Identity host, or an operator application, lists the people who accept an invitation and invites, revokes, sends again and lists invitations through an Ante lobby.
---

`Cratis.Identity.AccessControl.Ante` connects access control to an [Ante](https://github.com/Cratis/Ante) lobby. It references only `Cratis.Ante.Contracts`.

```csharp
builder.Services.AddAccessControlAuthoring();
builder.Services.AddAccessControlAnte(options => options.Lobbies.Add(new AnteLobby
{
    Product = productId,         // the access control product the lobby serves
    Store = "Ante",              // the lobby's event store, whose outbox carries its replies
    LobbyAudience = "ante",      // the audience the lobby reads requests for
    HostAudience = "identity",   // this host: requests come from it, and only replies for it are accepted
}));
```

The Identity host registers the package when `Identity:AccessControl:Ante:Lobbies` has an entry, with the same four settings per lobby, so its shell works alone.

## Members appear when they accept

When a person accepts an invitation to join or create an organization, the person is listed as a member of that tenant, their name and address are recorded, and they are given the roles the invitation carried. A role the product does not declare, or one the operator alone may give, is left out. Each decision is recorded once, so a redelivery changes nothing, and acceptances from before the package was added are not decided again.

## Invitations

The host's `IMemberInvitations` is implemented by appending the lobby's requests to the host's outbox, addressed to the lobby and marked as coming from the host: an invitation, its revocation, and a request to send the link again. An invitation is pending until it is revoked or the person it was for is a member of the tenant with the same address. The invitation email itself is sent by the application, for example with `Cratis.Showrunner.Herald.Ante`.
