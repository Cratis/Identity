// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.ReadModels;

namespace Cratis.Identity.AccessControl.Authoring.Ownership;

/// <summary>
/// Which tenant owns a product, and whether its people may enter every tenant, as the operator decided it or, while it has not, as the
/// product is configured.
/// </summary>
/// <param name="OwnerTenant">The owner tenant; empty when there is none.</param>
/// <param name="OwnerMembersMayEnterAnyTenant">Whether the people who hold a system owner role in the owner tenant may enter every tenant.</param>
/// <param name="IsDecided">Whether the operator decided it, and the configuration is not what stands.</param>
[ReadModel]
public record ProductOwner(TenantId OwnerTenant, bool OwnerMembersMayEnterAnyTenant, bool IsDecided)
{
    /// <summary>
    /// Reads the ownership of a product. Only the operator sees it.
    /// </summary>
    /// <param name="product">The product.</param>
    /// <param name="readModels">The <see cref="IReadModels"/>.</param>
    /// <param name="options">The authoring options: the owner tenants the product is configured with.</param>
    /// <returns>The ownership.</returns>
    [Authorize(Policy = AccessControlPolicies.Operate)]
    public static async Task<ProductOwner> OwnerOf(AccessControlProductId product, IReadModels readModels, IOptions<AccessControlAuthoringOptions> options)
    {
        var access = await ProductAccessReader.Read(readModels, product, ProductAccess.DefaultEnvironment);
        if (access.Ownership is { } decided)
        {
            return new(decided.Tenant ?? TenantId.NotSet, decided.MembersMayEnterAnyTenant, true);
        }

        return new(options.Value.OwnerTenantOf(product) ?? TenantId.NotSet, false, false);
    }
}
