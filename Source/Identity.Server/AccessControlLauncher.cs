// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Cratis.Identity.Server;

/// <summary>
/// Runs the access control host from the same image. The image is one, <c language="text">cratis/identity</c>, but it holds two hosts: the issuer
/// and access control, which is what an application behind AuthProxy needs. They are kept in two processes because Arc and Chronicle
/// find what to serve by the assemblies a process loads, and the issuer must not serve access control, nor access control the issuer.
/// This host stays the entry point and starts the other one when products are configured and no issuer is.
/// </summary>
internal static partial class AccessControlLauncher
{
    const string Products = "Identity:AccessControl:Products";
    const string Issuer = "Identity:Issuer";
    const int Terminate = 15;

    /// <summary>
    /// Gets whether this start is access control: products are configured and no issuer is.
    /// </summary>
    /// <param name="configuration">The configuration the host would run with.</param>
    /// <returns><see langword="true"/> when the access control host is to run.</returns>
    internal static bool IsRequested(IConfiguration configuration) =>
        string.IsNullOrWhiteSpace(configuration[Issuer]) && configuration.GetSection(Products).GetChildren().Any();

    /// <summary>
    /// Gets the configuration as the host reads it before it is built: the settings files, the environment and the arguments.
    /// </summary>
    /// <param name="args">The command line arguments.</param>
    /// <returns>The configuration.</returns>
    internal static IConfiguration ConfigurationOf(string[] args) => new ConfigurationBuilder()
        .SetBasePath(AppContext.BaseDirectory)
        .AddJsonFile("appsettings.json", optional: true)
        .AddEnvironmentVariables()
        .AddCommandLine(args)
        .Build();

    /// <summary>
    /// Runs the access control host to its end, hands it the signal to stop, and answers with how it ended.
    /// </summary>
    /// <param name="args">The command line arguments.</param>
    /// <returns>The exit code of the access control host.</returns>
    /// <exception cref="InvalidOperationException">The access control host did not start.</exception>
    internal static async Task<int> Run(string[] args)
    {
        var host = Path.Combine(AppContext.BaseDirectory, "access", "Cratis.Identity.Application.dll");
        var start = new ProcessStartInfo(Environment.ProcessPath ?? "dotnet") { UseShellExecute = false };
        start.ArgumentList.Add(host);
        foreach (var argument in args)
        {
            start.ArgumentList.Add(argument);
        }

        using var process = Process.Start(start) ?? throw new InvalidOperationException("The access control host did not start.");
        using var stop = PosixSignalRegistration.Create(PosixSignal.SIGTERM, context =>
        {
            context.Cancel = true;
            if (!process.HasExited)
            {
                kill(process.Id, Terminate);
            }
        });
        using var interrupt = PosixSignalRegistration.Create(PosixSignal.SIGINT, context =>
        {
            context.Cancel = true;
            if (!process.HasExited)
            {
                kill(process.Id, Terminate);
            }
        });

        await process.WaitForExitAsync();
        return process.ExitCode;
    }

    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libc", SetLastError = true)]
    private static partial int kill(int process, int signal);
}
