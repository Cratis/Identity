// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Clients;

namespace Cratis.Identity.Configuration;

/// <summary>
/// Validates <see cref="DeviceGrantOptions.Clients"/> as part of the startup validation of <see cref="IdentityOptions"/>.
/// </summary>
internal static class DeviceClientOptionsValidation
{
    /// <summary>
    /// Validates the device clients.
    /// </summary>
    /// <param name="options">The <see cref="IdentityOptions"/>.</param>
    /// <returns>The failures; empty when the device clients are valid.</returns>
    internal static IEnumerable<string> Validate(IdentityOptions options)
    {
        var clients = options.DeviceGrant.Clients;
        if (clients.Count == 0)
        {
            yield break;
        }

        if (!options.DeviceGrant.Enabled)
        {
            yield return "Identity:Device:Clients needs Identity:Device:Enabled, because a device client pairs through the device flow.";
        }

        foreach (var duplicate in clients.GroupBy(_ => _.ClientId, StringComparer.Ordinal).Where(_ => _.Count() > 1))
        {
            yield return $"The device client \"{duplicate.Key}\" is configured more than once.";
        }

        var taken = options.IntrospectionClients.Select(_ => _.ClientId)
            .Concat(options.TokenExchange.Clients.Select(_ => _.ClientId))
            .Concat(options.OidcClients.Select(_ => _.ClientId))
            .Append(ClientDescriptors.CratisCli)
            .ToHashSet(StringComparer.Ordinal);
        var known = options.Resources.SelectMany(_ => _.Scopes).Select(_ => _.Name).ToHashSet(StringComparer.Ordinal);

        foreach (var client in clients)
        {
            if (string.IsNullOrWhiteSpace(client.ClientId))
            {
                yield return "A device client has no client identifier.";
                continue;
            }

            if (taken.Contains(client.ClientId))
            {
                yield return $"The device client \"{client.ClientId}\" collides with another client.";
            }

            if (client.Scopes.Count == 0)
            {
                yield return $"The device client \"{client.ClientId}\" needs at least one scope.";
            }

            if (client.RefreshTokenLifetime is { } lifetime && (lifetime <= TimeSpan.Zero || lifetime > options.Tokens.RefreshTokenLifetime))
            {
                yield return $"The refresh lifetime of device client \"{client.ClientId}\" must be positive and no longer than Identity:Tokens:RefreshTokenLifetime.";
            }

            foreach (var scope in client.Scopes.Where(scope => !known.Contains(scope)))
            {
                yield return $"The device client \"{client.ClientId}\" lists the scope \"{scope}\", which no resource server owns.";
            }
        }
    }
}
