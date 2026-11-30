// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.Integration.for_DeviceGrant;

[Requirement(Requirements.DeviceLifecycle)]
[Collection(IdentityCollection.Name)]
public class when_a_configured_device_client_pairs(IdentityHost host) : IAsyncLifetime
{
    JsonElement _start;
    string _review = string.Empty;
    (HttpStatusCode Status, JsonElement Body) _first;
    JsonElement _firstIntrospection;
    JsonElement _secondIntrospection;
    (HttpStatusCode Status, JsonElement Body) _refused;

    public async ValueTask InitializeAsync()
    {
        _start = await Start();
        var person = host.CreateBrowser();
        _review = await person.ReviewDevice(_start.GetProperty("user_code").GetString());
        using var approved = await person.VerifyDevice(_review, "approve");
        approved.EnsureSuccessStatusCode();
        var device = host.CreateBrowser();
        _first = await device.PollDevice(_start.GetProperty("device_code").GetString(), IdentityHost.DeviceClientId);
        (_, _firstIntrospection) = await device.Introspect(_first.Body.GetProperty("access_token").GetString());

        // A second pairing by the same client is a different device with a credential of its own.
        var again = await Start();
        var otherPerson = host.CreateBrowser();
        var secondReview = await otherPerson.ReviewDevice(again.GetProperty("user_code").GetString());
        using var secondApproved = await otherPerson.VerifyDevice(secondReview, "approve");
        secondApproved.EnsureSuccessStatusCode();
        var second = await device.PollDevice(again.GetProperty("device_code").GetString(), IdentityHost.DeviceClientId);
        (_, _secondIntrospection) = await device.Introspect(second.Body.GetProperty("access_token").GetString());

        // The client may only ask for the scopes it is configured with.
        _refused = await host.CreateBrowser().StartDevice("direct:work offline_access", IdentityHost.DirectMcp, IdentityHost.DeviceClientId);
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    async Task<JsonElement> Start()
    {
        var started = await host.CreateBrowser().StartDevice(client: IdentityHost.DeviceClientId);
        started.Status.ShouldEqual(HttpStatusCode.OK);
        return started.Body;
    }

    [Fact] void should_show_the_name_it_is_configured_with() => _review.Contains("Send to Direct", StringComparison.Ordinal).ShouldBeTrue();
    [Fact] void should_show_its_client_identifier() => _review.Contains(IdentityHost.DeviceClientId, StringComparison.Ordinal).ShouldBeTrue();
    [Fact] void should_issue_a_live_access_token() => _firstIntrospection.GetProperty("active").GetBoolean().ShouldBeTrue();
    [Fact] void should_issue_a_refresh_token_so_the_device_stays_paired() => string.IsNullOrEmpty(_first.Body.GetProperty("refresh_token").GetString()).ShouldBeFalse();
    [Fact] void should_carry_only_the_configured_scope_and_offline_access() => _firstIntrospection.GetProperty("scope").GetString().Split(' ').ShouldContainOnly("direct:mcp:read", "offline_access");
    [Fact] void should_name_the_client() => _firstIntrospection.GetProperty("client_id").GetString().ShouldEqual(IdentityHost.DeviceClientId);
    [Fact] void should_give_each_pairing_its_own_credential() => _firstIntrospection.GetProperty("credential_id").GetString().ShouldNotEqual(_secondIntrospection.GetProperty("credential_id").GetString());
    [Fact] void should_refuse_a_scope_outside_its_configuration() => _refused.Status.ShouldNotEqual(HttpStatusCode.OK);
}
