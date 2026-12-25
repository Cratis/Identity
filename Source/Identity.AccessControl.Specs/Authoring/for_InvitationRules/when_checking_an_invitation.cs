// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Arc.Validation;
using Cratis.Identity.AccessControl.Authoring.Access;
using Cratis.Identity.AccessControl.Authoring.Invitations;
using Cratis.Identity.AccessControl.given;

namespace Cratis.Identity.AccessControl.Authoring.for_InvitationRules;

public class when_checking_an_invitation : Specification
{
    ProductAccess _access;
    Caller _administrator;
    Caller _operator;
    Caller _elsewhere;
    RoleName _operatorOnly;
    ValidationResult? _fine;
    ValidationResult? _notAnAddress;
    ValidationResult? _noRole;
    ValidationResult? _undeclared;
    ValidationResult? _operatorOnlyByAdministrator;
    ValidationResult? _operatorOnlyByOperator;
    ValidationResult? _otherTenant;
    IReadOnlyList<RoleName> _invitableByAdministrator;
    IReadOnlyList<RoleName> _invitableByOperator;

    void Establish()
    {
        _operatorOnly = Examples.Declared.First(role => role.OperatorOnly).Name;
        _access = ProductAccess.Empty(Examples.Product).Declaring(new AccessControlDeclared("Production", Examples.Declared, []));
        _administrator = new Caller(Examples.Ada, new Decider(Examples.Ada.Subject, "Ada", null), false, Examples.Acme, Examples.Monday);
        _operator = _administrator with { IsOperator = true, Member = null, RequestTenant = TenantId.NotSet };
        _elsewhere = _administrator with { RequestTenant = new TenantId("other") };
    }

    void Because()
    {
        static MemberInvitation Invite(string email, params RoleName[] roles) => new(email, "Jane", roles);
        var plain = Examples.Declared.First(role => !role.OperatorOnly && !role.SystemOwner).Name;
        _fine = InvitationRules.Check(_access, _administrator, Examples.Acme, Invite("jane@example.com", plain));
        _notAnAddress = InvitationRules.Check(_access, _administrator, Examples.Acme, Invite("jane", plain));
        _noRole = InvitationRules.Check(_access, _administrator, Examples.Acme, Invite("jane@example.com"));
        _undeclared = InvitationRules.Check(_access, _administrator, Examples.Acme, Invite("jane@example.com", "no-such-role"));
        _operatorOnlyByAdministrator = InvitationRules.Check(_access, _administrator, Examples.Acme, Invite("jane@example.com", _operatorOnly));
        _operatorOnlyByOperator = InvitationRules.Check(_access, _operator, Examples.Acme, Invite("jane@example.com", _operatorOnly));
        _otherTenant = InvitationRules.Check(_access, _elsewhere, Examples.Acme, Invite("jane@example.com", plain));
        _invitableByAdministrator = InvitationRules.InvitableRoles(_access, _administrator);
        _invitableByOperator = InvitationRules.InvitableRoles(_access, _operator);
    }

    [Fact] void should_allow_a_valid_invitation() => _fine.ShouldBeNull();
    [Fact] void should_refuse_an_address_that_is_not_one() => _notAnAddress.ShouldNotBeNull();
    [Fact] void should_refuse_an_invitation_without_a_role() => _noRole.ShouldNotBeNull();
    [Fact] void should_refuse_a_role_the_product_does_not_declare() => _undeclared.ShouldNotBeNull();
    [Fact] void should_refuse_an_operator_only_role_from_an_administrator() => _operatorOnlyByAdministrator.ShouldNotBeNull();
    [Fact] void should_let_the_operator_invite_with_an_operator_only_role() => _operatorOnlyByOperator.ShouldBeNull();
    [Fact] void should_refuse_inviting_into_another_tenant_than_the_one_signed_in_to() => _otherTenant.ShouldNotBeNull();
    [Fact] void should_not_offer_an_administrator_the_operator_only_roles() => _invitableByAdministrator.ShouldNotContain(_operatorOnly);
    [Fact] void should_offer_the_operator_every_declared_role_that_is_not_for_the_system_owner() => _invitableByOperator.ShouldContain(_operatorOnly);
}
