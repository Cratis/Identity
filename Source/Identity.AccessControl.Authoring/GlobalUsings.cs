// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

global using Cratis.Arc.Commands;
global using Cratis.Arc.Commands.ModelBound;
global using Cratis.Arc.Queries.ModelBound;
global using Cratis.Arc.Validation;
global using Cratis.Chronicle.Events;
global using Cratis.Identity.AccessControl.Authoring.Access;
global using Cratis.Identity.AccessControl.Authoring.Decisions;
global using Cratis.Identity.AccessControl.Authoring.Members;
global using Cratis.Identity.AccessControl.Authoring.Tenancy;
global using Cratis.Identity.AccessControl.Contracts;
global using FluentValidation;
global using Microsoft.AspNetCore.Authorization;
global using Microsoft.Extensions.Options;
global using AccessDecision = Cratis.Monads.Result<System.Collections.Generic.IEnumerable<object>, Cratis.Arc.Validation.ValidationResult>;
