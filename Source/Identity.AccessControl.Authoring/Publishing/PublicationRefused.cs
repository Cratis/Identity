// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Authoring.Publishing;

/// <summary>
/// The exception that is thrown when the outbox refuses a decision. It fails the partition, so Chronicle delivers the
/// decision again instead of the publication being lost.
/// </summary>
/// <param name="decision">The type of decision that was refused.</param>
/// <param name="product">The product it was published for.</param>
/// <param name="errors">The number of errors the append reported.</param>
/// <param name="constraintViolations">The number of constraint violations the append reported.</param>
public class PublicationRefused(Type decision, string product, int errors, int constraintViolations)
    : Exception($"The outbox refused '{decision.Name}' for product '{product}' with {errors} error(s) and {constraintViolations} constraint violation(s).");
