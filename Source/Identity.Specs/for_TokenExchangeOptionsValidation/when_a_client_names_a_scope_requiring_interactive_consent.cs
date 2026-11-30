// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.for_TokenExchangeOptionsValidation;

public class when_a_client_names_a_scope_requiring_interactive_consent : given.a_token_exchange_configuration
{
    void Establish() => options.Resources[0].Scopes.Single(_ => _.Name == Client.Scopes.Single()).RequiresInteractiveConsent = true;
    void Because() => Validate();

    [Fact] void should_fail() => result.Failed.ShouldBeTrue();
}
