// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle.EventSequences;

namespace Cratis.Identity.AccessControl.Declaration;

/// <summary>
/// The exception that is thrown when the declaration of a product could not be appended to its outbox. The reporting service
/// tries again.
/// </summary>
/// <param name="product">The product.</param>
/// <param name="result">The result of the append.</param>
public class AccessControlDeclarationNotReported(Guid product, AppendResult result)
    : Exception($"The access control declared by product '{product}' could not be reported: {result.Errors.Count()} error(s) and {result.ConstraintViolations.Count()} constraint violation(s).");
