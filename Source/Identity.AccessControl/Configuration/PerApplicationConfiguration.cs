// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Microsoft.Extensions.Configuration;

namespace Cratis.Identity.AccessControl.Configuration;

/// <summary>
/// What the per-application Cratis Identity needs before it starts: where its Chronicle is, which products it answers for, that the
/// identity AuthProxy forwards is verified, and that every Ante lobby it listens to belongs to one of those products. It says what is
/// missing by the name of the setting and never by its value.
/// </summary>
public static class PerApplicationConfiguration
{
    /// <summary>
    /// The setting holding the Chronicle connection string.
    /// </summary>
    public const string ChronicleConnectionString = "Cratis:Chronicle:ConnectionString";

    /// <summary>
    /// The setting naming the event store the host keeps its own work in.
    /// </summary>
    public const string EventStore = "Identity:Application:EventStore";

    /// <summary>
    /// The setting that lets the host answer for an identity that was forwarded without a signature.
    /// </summary>
    public const string AcceptUnsignedForwardedIdentity = "Identity:Application:AcceptUnsignedForwardedIdentity";

    /// <summary>
    /// The event store the host keeps its own work in when none is named.
    /// </summary>
    public const string DefaultEventStore = "Identity";

    const string Products = "Identity:AccessControl:Products";
    const string Lobbies = "Identity:AccessControl:Ante:Lobbies";
    const string TrustForwardedIdentity = "Cratis:Arc:TrustForwardedIdentityHeaders";
    const string ForwardedIdentityEnabled = "Cratis:Arc:ForwardedIdentity:Enabled";
    const string ForwardedIdentityKeys = "Cratis:Arc:ForwardedIdentity:Keys";

    /// <summary>
    /// Gets the event store the host keeps its own work in.
    /// </summary>
    /// <param name="configuration">The configuration.</param>
    /// <returns>The name of the event store.</returns>
    public static string EventStoreOf(IConfiguration configuration) =>
        configuration[EventStore] is { Length: > 0 } named ? named : DefaultEventStore;

    /// <summary>
    /// Finds what is missing or wrong.
    /// </summary>
    /// <param name="configuration">The configuration.</param>
    /// <param name="development">Whether the host runs in development, where only what cannot work at all is refused.</param>
    /// <returns>One line per problem; empty when the host may start.</returns>
    public static IReadOnlyList<string> Validate(IConfiguration configuration, bool development)
    {
        var failures = new List<string>();
        var products = ValidateProducts(configuration, failures);
        ValidateLobbies(configuration, products, failures);
        if (development)
        {
            return failures;
        }

        if (string.IsNullOrWhiteSpace(configuration[ChronicleConnectionString]))
        {
            failures.Add($"{ChronicleConnectionString} is required.");
        }

        if (products.Count == 0)
        {
            failures.Add($"{Products} needs at least one product: without one the host answers for nothing.");
        }

        ValidateForwardedIdentity(configuration, failures);
        return failures;
    }

    static HashSet<Guid> ValidateProducts(IConfiguration configuration, List<string> failures)
    {
        var known = new HashSet<Guid>();
        foreach (var product in configuration.GetSection(Products).GetChildren())
        {
            var setting = $"{Products}:{product.Key}";
            if (!Guid.TryParse(product["Product"], out var id) || id == Guid.Empty)
            {
                failures.Add($"{setting}:Product must be the id of the product, a Guid, as the operator knows it.");
            }
            else if (!known.Add(id))
            {
                failures.Add($"{setting}:Product is the id of another configured product too.");
            }

            if (string.IsNullOrWhiteSpace(product["EventStore"]))
            {
                failures.Add($"{setting}:EventStore is required: the decisions about the product are recorded there.");
            }
        }

        return known;
    }

    static void ValidateLobbies(IConfiguration configuration, HashSet<Guid> products, List<string> failures)
    {
        foreach (var lobby in configuration.GetSection(Lobbies).GetChildren())
        {
            var setting = $"{Lobbies}:{lobby.Key}";
            if (!Guid.TryParse(lobby["Product"], out var product) || !products.Contains(product))
            {
                failures.Add($"{setting}:Product must be the id of a product in {Products}.");
            }

            foreach (var required in new[] { "LobbyAudience", "HostAudience" })
            {
                if (string.IsNullOrWhiteSpace(lobby[required]))
                {
                    failures.Add($"{setting}:{required} is required.");
                }
            }
        }
    }

    static void ValidateForwardedIdentity(IConfiguration configuration, List<string> failures)
    {
        // Everything the host answers is about the person AuthProxy says signed in, so who that is must not be something a caller can make up.
        if (!IsTrue(configuration[TrustForwardedIdentity]))
        {
            failures.Add($"{TrustForwardedIdentity} must be true: the person comes from the identity AuthProxy forwards.");
        }

        if (IsTrue(configuration[AcceptUnsignedForwardedIdentity]))
        {
            return;
        }

        var keys = configuration.GetSection(ForwardedIdentityKeys).GetChildren()
            .Count(key => !string.IsNullOrWhiteSpace(key["KeyId"]) && !string.IsNullOrWhiteSpace(key["SecretBase64"]));
        if (!IsTrue(configuration[ForwardedIdentityEnabled]) || keys == 0)
        {
            failures.Add($"{ForwardedIdentityEnabled} must be true with at least one key in {ForwardedIdentityKeys}, the key AuthProxy signs with. Set {AcceptUnsignedForwardedIdentity} only where nothing but AuthProxy can reach the host.");
        }
    }

    static bool IsTrue(string? value) => bool.TryParse(value, out var parsed) && parsed;
}
