// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Authoring.Declarations;

/// <summary>
/// The exception that is thrown when a product's declaration could not be recorded. It fails the partition, so the inbox
/// delivers the declaration again.
/// </summary>
/// <param name="productStore">The store the declaration came from.</param>
/// <param name="product">The product.</param>
public class DeclarationNotRecorded(string productStore, string product)
    : Exception($"The declaration of product '{product}' from store '{productStore}' could not be recorded.");
