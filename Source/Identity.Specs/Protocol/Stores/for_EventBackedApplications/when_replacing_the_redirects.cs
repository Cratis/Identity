// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.Protocol.Stores.for_EventBackedApplications;

public class when_replacing_the_redirects : given.client_facts
{
    const string ReplacementCallback = "http://127.0.0.1/replacement";

    string?[] _byReplacement;
    string?[] _byRemovedIpv4;
    string?[] _byRemovedIpv6;

    async Task Because()
    {
        var store = StoreFor(ReplaceRedirects(Active, ReplacementCallback));
        _byReplacement = await ClientIdsAt(store, ReplacementCallback);
        _byRemovedIpv4 = await ClientIdsAt(store, Ipv4Callback);
        _byRemovedIpv6 = await ClientIdsAt(store, Ipv6Callback);
    }

    [Fact] void should_find_the_cli_by_the_replacement_redirect() => _byReplacement.ShouldEqual([CliId]);
    [Fact] void should_not_find_the_cli_by_a_removed_redirect() => _byRemovedIpv4.Concat(_byRemovedIpv6).ShouldBeEmpty();
}
