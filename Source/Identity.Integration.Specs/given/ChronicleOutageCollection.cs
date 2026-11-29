// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.Integration.given;

/// <summary>Runs dedicated outage hosts without overlapping startup with other integration collections.</summary>
[CollectionDefinition(DisableParallelization = true)]
public sealed class ChronicleOutageCollection;
