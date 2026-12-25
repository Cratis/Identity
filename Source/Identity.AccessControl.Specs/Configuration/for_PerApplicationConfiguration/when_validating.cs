// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Microsoft.Extensions.Configuration;

namespace Cratis.Identity.AccessControl.Configuration.for_PerApplicationConfiguration;

public class when_validating : Specification
{
    const string Product = "6b1c1a43-4a0e-4c8a-9d55-3a1d2b8e7f10";

    static Dictionary<string, string?> Complete() => new()
    {
        ["Cratis:Chronicle:ConnectionString"] = "chronicle://identity:secret@chronicle:35000",
        ["Identity:AccessControl:Products:shop:Product"] = Product,
        ["Identity:AccessControl:Products:shop:EventStore"] = "Shop",
        ["Identity:AccessControl:Ante:Lobbies:0:Product"] = Product,
        ["Identity:AccessControl:Ante:Lobbies:0:Store"] = "ante-shop",
        ["Identity:AccessControl:Ante:Lobbies:0:LobbyAudience"] = "shop.lobby",
        ["Identity:AccessControl:Ante:Lobbies:0:HostAudience"] = "shop.identity",
        ["Cratis:Arc:TrustForwardedIdentityHeaders"] = "true",
        ["Cratis:Arc:ForwardedIdentity:Enabled"] = "true",
        ["Cratis:Arc:ForwardedIdentity:Keys:0:KeyId"] = "one",
        ["Cratis:Arc:ForwardedIdentity:Keys:0:SecretBase64"] = "c2VjcmV0LXNlY3JldC1zZWNyZXQtc2VjcmV0LXNlY3JldA=="
    };

    static IReadOnlyList<string> Validate(Action<Dictionary<string, string?>>? change = null, bool development = false)
    {
        var settings = Complete();
        change?.Invoke(settings);
        return PerApplicationConfiguration.Validate(new ConfigurationBuilder().AddInMemoryCollection(settings).Build(), development);
    }

    [Fact] void should_accept_what_is_complete() => Validate().ShouldBeEmpty();
    [Fact] void should_need_the_chronicle_connection() => Validate(_ => _.Remove("Cratis:Chronicle:ConnectionString")).Count.ShouldEqual(1);
    [Fact]
    void should_need_a_product() => Validate(_ =>
    {
        foreach (var key in _.Keys.Where(key => key.StartsWith("Identity:AccessControl:", StringComparison.Ordinal)).ToArray())
        {
            _.Remove(key);
        }
    }).Count.ShouldEqual(1);
    [Fact] void should_refuse_a_product_without_an_id() => Validate(_ => _["Identity:AccessControl:Products:shop:Product"] = "not-a-guid").ShouldNotBeEmpty();
    [Fact] void should_refuse_a_product_without_an_event_store() => Validate(_ => _.Remove("Identity:AccessControl:Products:shop:EventStore")).Count.ShouldEqual(1);
    [Fact]
    void should_refuse_two_products_with_one_id() => Validate(_ =>
    {
        _["Identity:AccessControl:Products:other:Product"] = Product;
        _["Identity:AccessControl:Products:other:EventStore"] = "Other";
    }).Count.ShouldEqual(1);
    [Fact] void should_refuse_a_lobby_of_a_product_it_does_not_answer_for() => Validate(_ => _["Identity:AccessControl:Ante:Lobbies:0:Product"] = Guid.NewGuid().ToString()).Count.ShouldEqual(1);
    [Fact]
    void should_refuse_a_lobby_without_its_audiences() => Validate(_ =>
    {
        _.Remove("Identity:AccessControl:Ante:Lobbies:0:LobbyAudience");
        _.Remove("Identity:AccessControl:Ante:Lobbies:0:HostAudience");
    }).Count.ShouldEqual(2);
    [Fact] void should_refuse_forwarded_identity_that_is_not_trusted() => Validate(_ => _.Remove("Cratis:Arc:TrustForwardedIdentityHeaders")).Count.ShouldEqual(1);
    [Fact] void should_refuse_forwarded_identity_that_is_not_verified() => Validate(_ => _["Cratis:Arc:ForwardedIdentity:Enabled"] = "false").Count.ShouldEqual(1);
    [Fact] void should_refuse_verification_without_a_key() => Validate(_ => _.Remove("Cratis:Arc:ForwardedIdentity:Keys:0:SecretBase64")).Count.ShouldEqual(1);
    [Fact]
    void should_accept_unsigned_forwarded_identity_only_when_the_deployment_says_so() => Validate(_ =>
    {
        _["Cratis:Arc:ForwardedIdentity:Enabled"] = "false";
        _[PerApplicationConfiguration.AcceptUnsignedForwardedIdentity] = "true";
    }).ShouldBeEmpty();
    [Fact] void should_start_with_nothing_in_development() => PerApplicationConfiguration.Validate(new ConfigurationBuilder().Build(), true).ShouldBeEmpty();
    [Fact] void should_refuse_a_broken_product_in_development_too() => Validate(_ => _["Identity:AccessControl:Products:shop:Product"] = string.Empty, true).ShouldNotBeEmpty();
    [Fact] void should_name_the_setting_and_never_its_value() => string.Join(' ', Validate(_ => _["Cratis:Arc:ForwardedIdentity:Enabled"] = "false")).ShouldNotContain("c2VjcmV0");
}
