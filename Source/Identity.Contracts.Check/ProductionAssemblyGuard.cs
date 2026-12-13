// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Reflection;
using System.Xml.Linq;

namespace Cratis.Identity.Contracts.Check;

/// <summary>Ensures the explicit build inputs cover every production project in the solution.</summary>
/// <remarks>
/// A project that declares <c language="xml">&lt;IdentityEventCatalogue&gt;Excluded&lt;/IdentityEventCatalogue&gt;</c> is not part of
/// the Identity event catalogue (identity-events-v1 section 1.1) and guards its own public events, so it is not required here.
/// </remarks>
internal static class ProductionAssemblyGuard
{
    /// <summary>The project property that excludes a project from the Identity event catalogue.</summary>
    internal const string CatalogueProperty = "IdentityEventCatalogue";

    /// <summary>The value of <see cref="CatalogueProperty"/> that excludes a project.</summary>
    internal const string Excluded = "Excluded";

    /// <summary>Reports production outputs omitted from discovery.</summary>
    /// <param name="solution">The solution whose production projects must be scanned.</param>
    /// <param name="assemblies">The assemblies supplied by the checker's project references.</param>
    /// <returns>Diagnostics for missing outputs, or an empty production project set.</returns>
    internal static IReadOnlyList<string> Check(string solution, IEnumerable<Assembly> assemblies)
    {
        var projects = ProductionProjects(solution);
        if (projects.Count == 0) return ["event-content $ production_projects_empty"];
        var scanned = assemblies.Select(assembly => assembly.GetName().Name).ToHashSet(StringComparer.Ordinal);
        return projects.Where(project => !project.Excluded).Select(project => project.AssemblyName)
            .Where(name => !scanned.Contains(name)).Order(StringComparer.Ordinal)
            .Select(name => $"event-content {name} production_assembly_not_scanned").ToArray();
    }

    /// <summary>Gets the assemblies of the production projects excluded from the catalogue.</summary>
    /// <param name="solution">The solution.</param>
    /// <returns>The assembly names; a project reference can bring them into the checker's inputs, but they are not scanned.</returns>
    internal static IReadOnlySet<string> ExcludedAssemblies(string solution) =>
        ProductionProjects(solution).Where(project => project.Excluded).Select(project => project.AssemblyName).ToHashSet(StringComparer.Ordinal);

    static IReadOnlyList<(string AssemblyName, bool Excluded)> ProductionProjects(string solution)
    {
        var root = Path.GetDirectoryName(Path.GetFullPath(solution))!;

        // Only the checker and specification projects are tools rather than production outputs.
        // New production projects fail closed until they are referenced by the checker.
        return [.. XDocument.Load(solution).Descendants("Project")
            .Select(project => (string)project.Attribute("Path")!)
            .Where(path => !path.EndsWith(".Specs.csproj", StringComparison.Ordinal) &&
                Path.GetFileName(path) != "Identity.Contracts.Check.csproj")
            .Select(path => (Path: path, Project: XDocument.Load(Path.Combine(root, path))))
            .Select(project => (
                project.Project.Descendants("AssemblyName").SingleOrDefault()?.Value ?? Path.GetFileNameWithoutExtension(project.Path),
                string.Equals(project.Project.Descendants(CatalogueProperty).SingleOrDefault()?.Value, Excluded, StringComparison.Ordinal)))];
    }
}
