// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Clients;
using Cratis.Identity.Configuration;
using Cratis.Identity.given;
using Microsoft.Extensions.Hosting.Internal;
using Microsoft.Extensions.Options;

namespace Cratis.Identity.for_IdentityOptionsValidation;

public class when_device_clients_are_not_valid : Specification
{
    static DeviceClientOptions Good => new() { ClientId = "send-to-direct", Scopes = ["direct:work"] };

    bool _valid;
    ValidateOptionsResult[] _invalid;

    void Because()
    {
        var validator = new IdentityOptionsValidation(new HostingEnvironment { EnvironmentName = "Development" });
        _valid = validator.Validate(null, With(true, Good)).Succeeded;
        _invalid =
        [
            validator.Validate(null, With(false, Good)),
            validator.Validate(null, With(true, Good, Good)),
            validator.Validate(null, With(true, new DeviceClientOptions { ClientId = ClientDescriptors.CratisCli, Scopes = ["direct:work"] })),
            validator.Validate(null, With(true, new DeviceClientOptions { ClientId = " ", Scopes = ["direct:work"] })),
            validator.Validate(null, With(true, new DeviceClientOptions { ClientId = "send-to-direct", Scopes = [] })),
            validator.Validate(null, With(true, new DeviceClientOptions { ClientId = "send-to-direct", Scopes = ["nobody:owns:this"] }))
        ];
    }

    [Fact] void should_accept_a_device_client_with_the_flow_enabled_and_a_known_scope() => _valid.ShouldBeTrue();
    [Fact] void should_refuse_each_invalid_device_client() => _invalid.All(_ => _.Failed).ShouldBeTrue();
    [Fact] void should_exercise_every_refusal() => _invalid.Length.ShouldEqual(6);

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(61)]
    public void should_refuse_a_refresh_lifetime_outside_the_global_limit(int minutes)
    {
        var client = Good;
        client.RefreshTokenLifetime = TimeSpan.FromMinutes(minutes);
        var options = With(true, client);
        options.Tokens.RefreshTokenLifetime = TimeSpan.FromHours(1);
        var validator = new IdentityOptionsValidation(new HostingEnvironment { EnvironmentName = "Development" });

        validator.Validate(null, options).Failed.ShouldBeTrue();
    }

    static IdentityOptions With(bool deviceFlow, params DeviceClientOptions[] clients)
    {
        var options = Configurations.TwoResourceServers();
        options.DeviceGrant.Enabled = deviceFlow;
        options.DeviceGrant.Clients = [.. clients];
        return options;
    }
}
