// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Authoring.Access;

/// <summary>
/// The rules of the input of every access control command, checked before the decision is taken.
/// </summary>
public static class DecisionRules
{
    /// <summary>
    /// Adds the rules of a decision about a product: the product is named.
    /// </summary>
    /// <typeparam name="TCommand">The type of command.</typeparam>
    /// <param name="validator">The validator of the command.</param>
    public static void AddProductRules<TCommand>(this AbstractValidator<TCommand> validator)
        where TCommand : IAccessDecisionCommand =>
        validator.RuleFor(command => command.Product).Must(product => product is not null && product.Value != Guid.Empty).WithMessage("Say which product the decision is for.");

    /// <summary>
    /// Adds the rules of a decision about a tenant of a product: the product and tenant are named, and the product has the tenant.
    /// </summary>
    /// <typeparam name="TCommand">The type of command.</typeparam>
    /// <param name="validator">The validator of the command.</param>
    /// <param name="tenants">What the operator side knows of the tenants of a product.</param>
    public static void AddTenantRules<TCommand>(this AbstractValidator<TCommand> validator, IKnownTenants tenants)
        where TCommand : ITenantDecisionCommand
    {
        validator.AddProductRules();
        validator.RuleFor(command => command.Tenant).Must(tenant => !string.IsNullOrWhiteSpace(tenant?.Value)).WithMessage("Name the tenant.");
        validator.RuleFor(command => command)
            .MustAsync((command, cancellationToken) => tenants.Exists(command.Product, command.Tenant, cancellationToken))
            .WithMessage(command => $"The product has no tenant '{command.Tenant.Value}'.")
            .When(command => command.Product is not null && command.Product.Value != Guid.Empty && !string.IsNullOrWhiteSpace(command.Tenant?.Value));
    }

    /// <summary>
    /// Adds the rule that a member is named by both identity provider and subject.
    /// </summary>
    /// <typeparam name="TCommand">The type of command.</typeparam>
    /// <param name="validator">The validator of the command.</param>
    /// <param name="member">Gets the member of the command.</param>
    public static void AddMemberRules<TCommand>(this AbstractValidator<TCommand> validator, Func<TCommand, Member?> member) =>
        validator.RuleFor(command => member(command))
            .Must(value => !string.IsNullOrWhiteSpace(value?.IdentityProvider) && !string.IsNullOrWhiteSpace(value?.Subject))
            .WithName("Member")
            .WithMessage("Name the member by identity provider and subject.");

    /// <summary>
    /// Adds the rule that a role is named.
    /// </summary>
    /// <typeparam name="TCommand">The type of command.</typeparam>
    /// <param name="validator">The validator of the command.</param>
    /// <param name="role">Gets the role of the command.</param>
    public static void AddRoleRules<TCommand>(this AbstractValidator<TCommand> validator, Func<TCommand, RoleName?> role) =>
        validator.RuleFor(command => role(command))
            .Must(value => !string.IsNullOrWhiteSpace(value?.Value))
            .WithName("Role")
            .WithMessage("Name the role.");

    /// <summary>
    /// Adds the rule that a group is named.
    /// </summary>
    /// <typeparam name="TCommand">The type of command.</typeparam>
    /// <param name="validator">The validator of the command.</param>
    /// <param name="group">Gets the group of the command.</param>
    public static void AddGroupRules<TCommand>(this AbstractValidator<TCommand> validator, Func<TCommand, GroupId?> group) =>
        validator.RuleFor(command => group(command))
            .Must(value => value is not null && value.Value != Guid.Empty)
            .WithName("Group")
            .WithMessage("Say which group.");

    /// <summary>
    /// Adds the rule that a group name is given.
    /// </summary>
    /// <typeparam name="TCommand">The type of command.</typeparam>
    /// <param name="validator">The validator of the command.</param>
    /// <param name="name">Gets the name of the command.</param>
    public static void AddGroupNameRules<TCommand>(this AbstractValidator<TCommand> validator, Func<TCommand, GroupName?> name) =>
        validator.RuleFor(command => name(command))
            .Must(value => !string.IsNullOrWhiteSpace(value?.Value))
            .WithName("Name")
            .WithMessage("Name the group.");
}
