// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle;
using Cratis.Identity.AccessControl.Declaration;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Extension methods for reporting what a product declares about access.
/// </summary>
public static class AccessControlDeclarationServiceCollectionExtensions
{
    /// <summary>
    /// Reports the roles the Arc application declares, and what its commands and queries require, to the product's outbox as
    /// <see cref="Cratis.Identity.AccessControl.Contracts.AccessControlDeclared"/> when the host starts, once per change.
    /// The options are bound from <see cref="AccessControlDeclarationOptions.Section"/>; <paramref name="configure"/> runs after.
    /// </summary>
    /// <param name="services">The <see cref="IServiceCollection"/> to add to.</param>
    /// <param name="configure">Configures the declaration; optional.</param>
    /// <returns>The service collection for continuation.</returns>
    /// <remarks>
    /// Requires Arc (for its authorization manifest) and a Chronicle client. The product must be set; the host refuses to
    /// start without it.
    /// </remarks>
    public static IServiceCollection AddAccessControlDeclaration(this IServiceCollection services, Action<AccessControlDeclarationOptions>? configure = null)
    {
        var options = services.AddOptions<AccessControlDeclarationOptions>().BindConfiguration(AccessControlDeclarationOptions.Section);
        if (configure is not null)
        {
            options.Configure(configure);
        }

        options
            .PostConfigure<IHostEnvironment, IOptions<ChronicleClientOptions>>((declaration, environment, chronicle) =>
            {
                if (string.IsNullOrWhiteSpace(declaration.Environment))
                {
                    declaration.Environment = environment.EnvironmentName;
                }

                if (string.IsNullOrWhiteSpace(declaration.EventStore))
                {
                    declaration.EventStore = chronicle.Value.EventStore;
                }
            })
            .Validate(declaration => declaration.Product != Guid.Empty, $"Access control declaration needs the product: set '{AccessControlDeclarationOptions.Section}:Product'.")
            .ValidateOnStart();

        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<AccessControlDeclarationReporter>();
        services.AddHostedService<AccessControlDeclarationService>();
        return services;
    }
}
