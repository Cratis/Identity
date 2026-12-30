// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Authoring.Ownership;

/// <summary>
/// Validates <see cref="SetProductOwner"/>.
/// </summary>
public class SetProductOwnerValidator : CommandValidator<SetProductOwner>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SetProductOwnerValidator"/> class.
    /// </summary>
    /// <param name="tenants">The <see cref="IKnownTenants"/> of the product.</param>
    public SetProductOwnerValidator(IKnownTenants tenants)
    {
        this.AddProductRules();
        RuleFor(command => command)
            .MustAsync((command, cancellationToken) => tenants.Exists(command.Product, command.OwnerTenant, cancellationToken))
            .WithMessage(command => $"The product has no tenant '{command.OwnerTenant.Value}'.")
            .When(command => command.Product is not null && command.Product.Value != Guid.Empty && !string.IsNullOrWhiteSpace(command.OwnerTenant?.Value));
    }
}
