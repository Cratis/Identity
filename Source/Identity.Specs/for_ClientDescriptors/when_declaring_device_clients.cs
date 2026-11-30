// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Clients;
using Cratis.Identity.Configuration;
using Cratis.Identity.given;
using Cratis.Identity.Resources;
using OpenIddict.Abstractions;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Cratis.Identity.for_ClientDescriptors;

public class when_declaring_device_clients : Specification
{
    const string ClientId = "send-to-direct";

    OpenIddictApplicationDescriptor _device;
    OpenIddictApplicationDescriptor[] _withDeviceFlow;
    OpenIddictApplicationDescriptor[] _withoutDeviceFlow;

    void Because()
    {
        _withDeviceFlow = [.. Descriptors(deviceFlow: true).All()];
        _withoutDeviceFlow = [.. Descriptors(deviceFlow: false).All()];
        _device = _withDeviceFlow.Single(_ => _.ClientId == ClientId);
    }

    [Fact] void should_be_a_public_client() => _device.ClientType.ShouldEqual(ClientTypes.Public);
    [Fact] void should_be_shown_to_the_person_by_its_display_name() => _device.DisplayName.ShouldEqual("Send to Direct");
    [Fact] void should_require_explicit_consent() => _device.ConsentType.ShouldEqual(ConsentTypes.Explicit);
    [Fact] void should_allow_the_device_endpoint_the_token_endpoint_and_revocation() => _device.Permissions.Where(_ => _.StartsWith(Permissions.Prefixes.Endpoint)).ShouldContainOnly(Permissions.Endpoints.DeviceAuthorization, Permissions.Endpoints.Token, Permissions.Endpoints.Revocation);
    [Fact] void should_allow_only_the_device_code_and_refresh_grants() => _device.Permissions.Where(_ => _.StartsWith(Permissions.Prefixes.GrantType)).ShouldContainOnly(Permissions.GrantTypes.DeviceCode, Permissions.GrantTypes.RefreshToken);
    [Fact] void should_not_allow_the_authorization_endpoint() => _device.Permissions.ShouldNotContain(Permissions.Endpoints.Authorization);
    [Fact] void should_have_no_redirect_uris() => _device.RedirectUris.ShouldBeEmpty();
    [Fact] void should_allow_only_the_listed_scope() => _device.Permissions.Where(_ => _.StartsWith(Permissions.Prefixes.Scope)).ShouldContainOnly(Permissions.Prefixes.Scope + "direct:work");
    [Fact] void should_allow_only_the_indicators_of_the_resource_owning_the_scope() => _device.Permissions.Where(_ => _.StartsWith(Permissions.Prefixes.Resource)).ShouldContainOnly(Permissions.Prefixes.Resource + Configurations.DirectMcp);
    [Fact] void should_not_exist_while_the_device_flow_is_off() => _withoutDeviceFlow.Any(_ => _.ClientId == ClientId).ShouldBeFalse();

    static ClientDescriptors Descriptors(bool deviceFlow)
    {
        var options = Configurations.TwoResourceServers();
        options.DeviceGrant.Enabled = deviceFlow;
        options.DeviceGrant.Clients = [new DeviceClientOptions { ClientId = ClientId, DisplayName = "Send to Direct", Scopes = ["direct:work"] }];
        var asOptions = options.AsOptions();
        return new ClientDescriptors(new ResourceCatalog(asOptions), asOptions);
    }
}
