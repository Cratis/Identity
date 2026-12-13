// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.AccessControl.Declaration.for_AccessControlDeclarationReporter.when_reporting;

/// <summary>
/// Two instances of the product start together with the same declaration: the outbox is told once.
/// </summary>
public class two_instances_starting_together : given.a_product_reporting
{
    async Task Because()
    {
        await Task.WhenAll(ReporterFor(MaintainerAndSupport).Report(_eventStore), ReporterFor(MaintainerAndSupport).Report(_eventStore));
        await ReadReported();
    }

    [Fact] void should_have_reported_once() => _reported.Count.ShouldEqual(1);
}
