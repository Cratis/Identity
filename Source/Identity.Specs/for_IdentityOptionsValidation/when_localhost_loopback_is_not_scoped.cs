// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Clients.MetadataDocuments;
using Cratis.Identity.Configuration;
using Cratis.Identity.given;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Cratis.Identity.for_IdentityOptionsValidation;

public class when_localhost_loopback_is_not_scoped : Specification
{
    const string Client = "https://client.example/cimd.json";
    List<(bool OptionsAccepted, bool Refused, int Warnings)> _unscopedOptions;
    ValidateOptionsResult _invalidClientResult;
    ValidateOptionsResult _invalidResourceResult;

    void Because()
    {
        _unscopedOptions =
        [
            Apply(Configuration([], [Configurations.DirectMcp])),
            Apply(Configuration([Client], [])),
            Apply(Configuration([], []))
        ];
        _invalidClientResult = Validate(Configuration(["https://client.example/"], [Configurations.DirectMcp]));
        _invalidResourceResult = Validate(Configuration([Client], ["http://resource.example/mcp"]));
    }

    [Fact] void should_not_prevent_startup_when_either_allowlist_is_empty() => _unscopedOptions.TrueForAll(result => result.OptionsAccepted).ShouldBeTrue();
    [Fact] void should_refuse_localhost_when_either_allowlist_is_empty() => _unscopedOptions.TrueForAll(result => result.Refused).ShouldBeTrue();
    [Fact] void should_warn_when_either_allowlist_is_empty() => _unscopedOptions.TrueForAll(result => result.Warnings == 1).ShouldBeTrue();
    [Fact] void should_reject_an_invalid_client_metadata_url() => _invalidClientResult.Failed.ShouldBeTrue();
    [Fact] void should_reject_a_resource_that_is_not_https() => _invalidResourceResult.Failed.ShouldBeTrue();

    static (bool OptionsAccepted, bool Refused, int Warnings) Apply(IdentityOptions configuration)
    {
        var logger = Substitute.For<ILogger<IdentityOptionsValidation>>();
        logger.IsEnabled(LogLevel.Warning).Returns(true);
        var optionsAccepted = Validate(configuration, logger).Succeeded;
        var parser = new MetadataDocumentParser(configuration.Clients.MetadataDocuments);
        var parsed = parser.Parse(Client, /*lang=json,strict*/ """{"client_id":"https://client.example/cimd.json","redirect_uris":["http://localhost/callback"]}"""u8.ToArray());
        var warnings = logger.ReceivedCalls().Count(call => call.GetMethodInfo().Name == nameof(ILogger.Log) && Equals(call.GetArguments()[0], LogLevel.Warning));
        return (optionsAccepted, parsed.Descriptor is null, warnings);
    }

    static IdentityOptions Configuration(ICollection<string> clients, ICollection<string> resources)
    {
        var configuration = Configurations.TwoResourceServers();
        var metadata = configuration.Clients.MetadataDocuments;
        metadata.AllowLocalhostLoopback = true;
        metadata.LocalhostLoopbackClientIds = clients;
        metadata.LocalhostLoopbackResources = resources;
        return configuration;
    }

    static ValidateOptionsResult Validate(IdentityOptions configuration, ILogger<IdentityOptionsValidation>? logger = null) =>
        new IdentityOptionsValidation(new HostingEnvironment { EnvironmentName = Environments.Development }, logger).Validate(null, configuration);
}
