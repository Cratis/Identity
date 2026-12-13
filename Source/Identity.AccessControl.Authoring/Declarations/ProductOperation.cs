// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.ReadModels;

namespace Cratis.Identity.AccessControl.Authoring.Declarations;

/// <summary>
/// An operation a product declares and what it requires.
/// </summary>
/// <param name="Kind">The kind of operation: <c language="text">Command</c> or <c language="text">Query</c>.</param>
/// <param name="Name">The name of the operation.</param>
/// <param name="Roles">The roles of which a caller must hold one.</param>
/// <param name="Policies">The authorization policies it requires.</param>
/// <param name="Scopes">The scopes it requires.</param>
/// <param name="AllowsAnonymous">Whether it allows anonymous callers.</param>
[ReadModel]
public record ProductOperation(string Kind, string Name, IEnumerable<RoleName> Roles, IEnumerable<string> Policies, IEnumerable<string> Scopes, bool AllowsAnonymous)
{
    /// <summary>
    /// Gets the operations a product declares in the environment configured for it, unless another environment is asked for.
    /// </summary>
    /// <param name="product">The product.</param>
    /// <param name="environment">The environment to read the declaration of; the configured one when not given.</param>
    /// <param name="readModels">The <see cref="IReadModels"/> of the operator's namespace.</param>
    /// <param name="options">The authoring options.</param>
    /// <returns>The operations, by kind and name.</returns>
    [Authorize(Policy = AccessControlPolicies.Read)]
    public static async Task<IEnumerable<ProductOperation>> DeclaredOperations(AccessControlProductId product, string? environment, IReadModels readModels, IOptions<AccessControlAuthoringOptions> options)
    {
        var access = await ProductAccessReader.Read(readModels, product, string.IsNullOrWhiteSpace(environment) ? options.Value.EnvironmentOf(product) : environment);
        return
        [
            .. access.DeclaredOperations
                .OrderBy(operation => operation.Kind, StringComparer.Ordinal)
                .ThenBy(operation => operation.Name, StringComparer.Ordinal)
                .Select(operation => new ProductOperation(operation.Kind, operation.Name, operation.Roles ?? [], operation.Policies ?? [], operation.Scopes ?? [], operation.AllowsAnonymous))
        ];
    }
}
