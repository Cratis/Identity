// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using DeclarationV1 = Cratis.Identity.AccessControl.Contracts.Generation1.AccessControlDeclared;

namespace Cratis.Identity.AccessControl.Authoring.Decisions.Generation1;

/// <summary>
/// The released generation 1 receipt. The CLR name is retained for the schema title.
/// </summary>
/// <param name="Declaration">The declaration the product published.</param>
[EventTypeGenerationFor<Decisions.AccessControlDeclaredReceived>(1)]
internal record AccessControlDeclaredReceived(DeclarationV1 Declaration);
