// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Authorization.TokenExchange;
using Cratis.Identity.Tenants;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Cratis.Identity.for_TokenExchangeGrant;

public class when_the_subject_token_is_about_to_expire : given.a_token_exchange_request
{
    bool _replayKeyWasUnclaimed;

    void Establish()
    {
        _subject = _subject with { Expiry = _time.Now.AddSeconds(20) };
        _validator.Validate(default!, default!, default).ReturnsForAnyArgs(Task.FromResult(SubjectTokenResult.Accepted(_subject)));
        _tenants.SelectableTenants(default!, default!, default).ReturnsForAnyArgs(_ =>
        {
            _time.Now = _subject.Expiry.AddSeconds(-1);
            return Task.FromResult<TenantLookup>(new TenantsListed([new SelectableTenant("cratis", "Cratis")]));
        });
    }

    async Task Because()
    {
        await Handle();
        _replayKeyWasUnclaimed = _replay.TryRecord(_subject.ReplayKey, _time.Now.AddMinutes(1));
    }

    [Fact] void should_refuse_without_consuming_replay_capacity() => _replayKeyWasUnclaimed.ShouldBeTrue();
    [Fact] void should_reject_the_exchange() => Error.ShouldEqual(Errors.InvalidGrant);
}
