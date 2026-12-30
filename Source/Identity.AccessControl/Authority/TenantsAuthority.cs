// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.AccessControl.Configuration;

namespace Cratis.Identity.AccessControl.Authority;

/// <summary>
/// Answers which tenants of a product a person may enter: the ones the operator gave them a place in, and every tenant
/// when they hold a system owner role in the product's owner tenant and the product lets the owner's people enter any tenant.
/// Any other role held in the owner tenant, or a membership of a group there that carries no system owner role, gives a place
/// in the owner tenant only.
/// </summary>
/// <param name="records">What is recorded in the product's event store.</param>
public class TenantsAuthority(IAccessControlRecords records)
{
    /// <summary>
    /// Gets the name a person reads for a tenant: its id with the words capitalized, so fjordkraft-as reads Fjordkraft As.
    /// </summary>
    /// <param name="id">The id of the tenant.</param>
    /// <returns>The name.</returns>
    public static string NameOf(string id)
    {
        var words = id.Split(['-', '_', ' '], StringSplitOptions.RemoveEmptyEntries);
        return words.Length == 0 ? id : string.Join(' ', words.Select(word => string.Concat(char.ToUpperInvariant(word[0]).ToString(), word.AsSpan(1))));
    }

    /// <summary>
    /// Gets the tenants a person may enter.
    /// </summary>
    /// <param name="product">The product.</param>
    /// <param name="member">The person.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken"/>.</param>
    /// <returns>The tenants, ordered by name.</returns>
    public async Task<IReadOnlyList<SelectableTenant>> TenantsFor(AccessControlProductOptions product, Member member, CancellationToken cancellationToken = default)
    {
        var tenants = await records.Tenants(product, cancellationToken);
        var ownership = await records.Ownership(product, cancellationToken);
        if (ownership.Owner is { } owner && ownership.MembersMayEnterAnyTenant && await HoldsSystemOwnerRole(product, owner, member, cancellationToken))
        {
            return [.. tenants.Select(Choice)];
        }

        var entered = new List<TenantId>();
        foreach (var tenant in tenants)
        {
            if ((await records.Tenant(product, tenant, cancellationToken)).Includes(member))
            {
                entered.Add(tenant);
            }
        }

        return [.. entered.Select(Choice)];
    }

    static SelectableTenant Choice(TenantId tenant) => new(tenant.Value, NameOf(tenant.Value));

    async Task<bool> HoldsSystemOwnerRole(AccessControlProductOptions product, TenantId owner, Member member, CancellationToken cancellationToken)
    {
        var systemOwner = (await records.DeclaredRoles(product, cancellationToken)).Where(role => role.SystemOwner).Select(role => role.Name).ToHashSet();
        return systemOwner.Count > 0 && (await records.Tenant(product, owner, cancellationToken)).HeldBy(member).Any(systemOwner.Contains);
    }
}
