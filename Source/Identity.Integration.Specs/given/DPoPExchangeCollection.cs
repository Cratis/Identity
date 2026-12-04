// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.Integration.given;

/// <summary>Shares an opt-in sender-bound exchange host across its specs.</summary>
[CollectionDefinition(Name)]
public class DPoPExchangeCollection : ICollectionFixture<DPoPExchangeIdentityHost>
{
    public const string Name = "DPoPExchange";
}
