// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Revocation;
using Microsoft.Extensions.Logging;

namespace Cratis.Identity.RevocationSpecs;

public class when_a_deployment_probe_is_refused : Specification
{
    ILogger _logger;
    object?[] _arguments;

    void Establish()
    {
        _logger = Substitute.For<ILogger>();
        _logger.IsEnabled(LogLevel.Warning).Returns(true);
    }

    void Because()
    {
        RecoveryFailureDiagnostics.Warn(_logger, new DeploymentProbeFailed("synthetic-submitted-value", 13));
        _arguments = _logger.ReceivedCalls().Single(call => call.GetMethodInfo().Name == nameof(ILogger.Log)).GetArguments();
    }

    [Fact] void should_name_the_failing_probe() => _arguments[2].ToString().ShouldContain("fence-log");
    [Fact] void should_not_echo_an_arbitrary_probe_label() => _arguments[2].ToString().ShouldNotContain("synthetic-submitted-value");
    [Fact] void should_name_the_code_name() => _arguments[2].ToString().ShouldContain("Unauthorized");
    [Fact] void should_name_the_code() => _arguments[2].ToString().ShouldContain("13");
}
