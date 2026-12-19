// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Contracts.Accounts;
using Cratis.Identity.Upstream;

namespace Cratis.Identity.Accounts.SigningIn.for_SignInWithUpstreamKey;

public class when_the_replacement_issuer_authenticates_the_same_subject : Accounts.given.a_contract_vector
{
    readonly Dictionary<string, AccountSubject> _accounts = [];
    UpstreamLookupDigest _confirmedKey;
    VerifiedAuthentication _authentication;
    AccountSubject _signedInAccount;
    AccountSubject? _confirmedKeyOwner;
    AccountSubject? _replacementKeyOwner;

    async Task Establish()
    {
        await Load("different-issuer-same-sub-does-not-relink", "identity-federation-v1");
        var confirmed = _given.GetProperty("confirmed_link");
        var verified = _given.GetProperty("verified_authentication");
        var account = AccountSubject.New();
        _accounts.Add(Text(confirmed, "account"), account);
        UpstreamIssuer issuer = new(Text(confirmed, "idp"));
        UpstreamSubject subject = new(Text(confirmed, "idp_sub"));
        _clock.Now = DateTimeOffset.FromUnixTimeSeconds(verified.GetProperty("auth_time").GetInt64());
        _confirmedKey = _digester.Digest(issuer, subject);
        await Seed(account, issuer, subject);
        _authentication = new(Guid.NewGuid(), new(Text(verified, "idp")), new(Text(verified, "idp_sub")), _clock.Now, FactId.New());
    }

    async Task Because()
    {
        _signedInAccount = await SignIn(_authentication, "person@example.test", "Person", "display");
        await Refresh();
        _confirmedKeyOwner = (await _lookups.Find(_confirmedKey)) is { Active: true } confirmed ? confirmed.AccountSubject : null;
        var replacementKey = _digester.Digest(_authentication.IdpIssuer, _authentication.Subject);
        _replacementKeyOwner = (await _lookups.Find(replacementKey))?.AccountSubject;
    }

    [Fact]
    void should_not_sign_in_as_the_existing_account() =>
        (_signedInAccount == _accounts[Text(_when, "target_account")]).ShouldEqual(_then.GetProperty("account_automatically_relinked").GetBoolean());

    [Fact]
    void should_not_link_the_replacement_key_to_the_existing_account() =>
        (_replacementKeyOwner == _accounts[Text(_when, "target_account")]).ShouldEqual(_then.GetProperty("account_automatically_relinked").GetBoolean());

    [Fact]
    void should_preserve_the_existing_link() => _confirmedKeyOwner.ShouldEqual(_accounts[Text(_then, "existing_link_account")]);
}
