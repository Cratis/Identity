// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using OpenIddict.Abstractions;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Cratis.Identity.Protocol.Stores.for_EventBackedApplications;

public class when_matching_the_configured_cli : given.client_facts
{
    static readonly string[] _explicitPermissions =
    [
        Permissions.Endpoints.Authorization,
        Permissions.Endpoints.Token,
        Permissions.Endpoints.Revocation,
        Permissions.GrantTypes.AuthorizationCode,
        Permissions.GrantTypes.RefreshToken,
        Permissions.ResponseTypes.Code,
        Permissions.Prefixes.Scope + CliScope,
        Permissions.Prefixes.Resource + ResourceIndicator
    ];

    IOpenIddictApplicationStore<ClientApplication> _configuredStore;
    IOpenIddictApplicationStore<ClientApplication> _registeredStore;
    ApplicationRead _configured;
    ApplicationRead _registered;
    string? _clientIdFromStoreId;
    string?[] _clientIdsFromRedirect;

    void Establish()
    {
        _configuredStore = ConfiguredStore();
        _registeredStore = StoreFor(Active);
    }

    async Task Because()
    {
        var token = TestContext.Current.CancellationToken;
        var configured = await _configuredStore.FindByClientIdAsync(CliId, token) ?? throw new InvalidOperationException("The configured CLI was not served.");
        var registered = await _registeredStore.FindByClientIdAsync(CliId, token) ?? throw new InvalidOperationException("The registered CLI was not served.");
        _configured = await Read(_configuredStore, configured, token);
        _registered = await Read(_registeredStore, registered, token);

        var storeId = await _registeredStore.GetIdAsync(registered, token) ?? throw new InvalidOperationException("The registered CLI has no store ID.");
        var byStoreId = await _registeredStore.FindByIdAsync(storeId, token);
        _clientIdFromStoreId = byStoreId is null ? null : await _registeredStore.GetClientIdAsync(byStoreId, token);
        _clientIdsFromRedirect = await ClientIdsAt(_registeredStore, Ipv4Callback);
    }

    [Fact] void should_match_the_client_identity_and_profile() => _registered.Profile.ShouldEqual(_configured.Profile);
    [Fact] void should_match_the_requirements() => _registered.Requirements.ShouldEqual(_configured.Requirements);
    [Fact] void should_match_the_permissions() => _registered.Permissions.ShouldEqual(_configured.Permissions);
    [Fact] void should_match_the_redirect_allowlist() => _registered.RedirectUris.ShouldEqual(_configured.RedirectUris);
    [Fact] void should_match_the_post_logout_redirect_allowlist() => _registered.PostLogoutRedirectUris.ShouldEqual(_configured.PostLogoutRedirectUris);
    [Fact] void should_not_return_a_secret_for_either_public_client() => (_registered.HasSecret || _configured.HasSecret).ShouldBeFalse();
    [Fact] void should_find_the_registered_cli_by_its_store_id() => _clientIdFromStoreId.ShouldEqual(CliId);
    [Fact] void should_find_the_registered_cli_by_an_allowed_redirect() => _clientIdsFromRedirect.ShouldEqual([CliId]);
    [Fact] void should_grant_only_the_explicit_permissions() => _registered.Permissions.ShouldEqual(Ordered(_explicitPermissions));

    static async Task<ApplicationRead> Read(IOpenIddictApplicationStore<ClientApplication> store, ClientApplication application, CancellationToken token) => new(
        (await store.GetClientIdAsync(application, token),
         await store.GetDisplayNameAsync(application, token),
         await store.GetClientTypeAsync(application, token),
         await store.GetApplicationTypeAsync(application, token),
         await store.GetConsentTypeAsync(application, token)),
        Ordered(await store.GetRequirementsAsync(application, token)),
        Ordered(await store.GetPermissionsAsync(application, token)),
        Ordered(await store.GetRedirectUrisAsync(application, token)),
        Ordered(await store.GetPostLogoutRedirectUrisAsync(application, token)),
        await store.GetClientSecretAsync(application, token) is not null);

    static string[] Ordered(IEnumerable<string> values) => values.Order(StringComparer.Ordinal).ToArray();

    sealed record ApplicationRead(
        (string? Id, string? Name, string? ClientType, string? ApplicationType, string? Consent) Profile,
        string[] Requirements,
        string[] Permissions,
        string[] RedirectUris,
        string[] PostLogoutRedirectUris,
        bool HasSecret);
}
