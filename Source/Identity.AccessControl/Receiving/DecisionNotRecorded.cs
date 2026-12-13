// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Receiving;

/// <summary>
/// The exception that is thrown when a decision could not be recorded in the product's store. It fails the partition, so
/// the inbox delivers the decision again.
/// </summary>
/// <param name="decision">The name of the decision.</param>
/// <param name="namespace">The namespace it was to be recorded in.</param>
/// <param name="operatorStore">The operator store it came from.</param>
public class DecisionNotRecorded(string decision, string @namespace, string operatorStore)
    : Exception($"The decision '{decision}' from operator store '{operatorStore}' could not be recorded in namespace '{@namespace}'.");
