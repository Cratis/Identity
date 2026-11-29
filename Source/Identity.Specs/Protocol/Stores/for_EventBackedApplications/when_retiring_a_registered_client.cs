// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Contracts.Clients.Events;

namespace Cratis.Identity.Protocol.Stores.for_EventBackedApplications;

public class when_retiring_a_registered_client : given.client_facts
{
    string _formerStoreId;
    ClientApplication? _byClientId;
    ClientApplication? _byStoreId;
    ClientApplication? _unknown;
    string?[] _byIpv4Callback;
    string?[] _byIpv6Callback;
    string?[] _listed;

    async Task Establish()
    {
        var token = TestContext.Current.CancellationToken;
        var store = StoreFor(Active);
        var client = await store.FindByClientIdAsync(CliId, token) ?? throw new InvalidOperationException("The active CLI was not served.");
        _formerStoreId = await store.GetIdAsync(client, token) ?? throw new InvalidOperationException("The active CLI has no store ID.");
    }

    async Task Because()
    {
        var token = TestContext.Current.CancellationToken;
        var retired = Reducer.On(new ClientRetired("owner_retired", RegisteredAt.AddDays(1)), Active, Context);
        var store = StoreFor(retired);
        _byClientId = await store.FindByClientIdAsync(CliId, token);
        _byStoreId = await store.FindByIdAsync(_formerStoreId, token);
        _byIpv4Callback = await ClientIdsAt(store, Ipv4Callback);
        _byIpv6Callback = await ClientIdsAt(store, Ipv6Callback);
        _listed = await ClientIds(store, store.ListAsync(null, null, token));
        _unknown = await store.FindByClientIdAsync("never-registered", token);
    }

    [Fact] void should_not_find_the_retired_client_by_client_id() => _byClientId.ShouldBeNull();
    [Fact] void should_not_find_the_retired_client_by_its_former_store_id() => _byStoreId.ShouldBeNull();
    [Fact] void should_not_find_the_retired_client_by_its_former_redirects() => _byIpv4Callback.Concat(_byIpv6Callback).ShouldBeEmpty();
    [Fact] void should_exclude_the_retired_client_from_enumeration() => _listed.ShouldBeEmpty();
    [Fact] void should_not_find_a_never_registered_client() => _unknown.ShouldBeNull();
}
