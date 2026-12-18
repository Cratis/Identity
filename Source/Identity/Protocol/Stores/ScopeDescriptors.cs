// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using OpenIddict.Abstractions;

namespace Cratis.Identity.Protocol.Stores;

/// <summary>Builds one protocol descriptor per scope name.</summary>
internal static class ScopeDescriptors
{
    /// <summary>Combines the audiences that declare each scope, keeping the first description.</summary>
    /// <param name="scopes">The scope declarations and their audiences.</param>
    /// <returns>The grouped scope descriptors.</returns>
    internal static IReadOnlyList<ResourceScope> Group(IEnumerable<(string Audience, string Name, string? Description)> scopes) => scopes
        .GroupBy(scope => scope.Name, StringComparer.Ordinal)
        .Select(group =>
        {
            var descriptor = new OpenIddictScopeDescriptor { Name = group.Key, Description = group.First().Description };
            descriptor.Resources.UnionWith(group.Select(scope => scope.Audience));
            return new ResourceScope(descriptor);
        }).ToList().AsReadOnly();
}
