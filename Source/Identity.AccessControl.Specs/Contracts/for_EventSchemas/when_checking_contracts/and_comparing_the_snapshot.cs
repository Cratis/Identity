// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;
using System.Text.Json.Nodes;
using Cratis.Chronicle.Compliance;
using Cratis.Chronicle.Compliance.GDPR;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.Schemas;
using Cratis.Identity.AccessControl.Authoring.Decisions;
using Cratis.Serialization;
using Cratis.Types;

namespace Cratis.Identity.AccessControl.Contracts.for_EventSchemas.when_checking_contracts;

public class and_comparing_the_snapshot : Specification
{
    const string ProjectFolder = "Identity.AccessControl.Contracts";
    const string ProjectFile = "Identity.AccessControl.Contracts.csproj";
    const string SnapshotName = "EventSchemas.snapshot.json";
    const string ReleasedName = "ReleasedEventSchemas.json";
    const string UpdateVariable = "ACCESSCONTROL_UPDATE_EVENT_SCHEMA_SNAPSHOT";
    static readonly JsonSerializerOptions _snapshotOptions = new() { WriteIndented = true };

    [Fact]
    void should_require_a_released_marker_for_every_snapshot_generation_and_preserve_its_schema()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, ProjectFolder, ProjectFile)))
        {
            directory = directory.Parent;
        }

        Assert.NotNull(directory);
        directory = new DirectoryInfo(Path.Combine(directory.FullName, ProjectFolder));
        var path = Path.Combine(directory.FullName, SnapshotName);
        var pii = new PIIMetadataProvider();
        var generator = new JsonSchemaGenerator(
            new ComplianceMetadataResolver(
                new KnownInstancesOf<ICanProvideComplianceMetadataForType>(pii),
                new KnownInstancesOf<ICanProvideComplianceMetadataForProperty>(pii)),
            new CamelCaseNamingPolicy(),
            Substitute.For<IDerivedTypes>());

        var receiptId = typeof(AccessControlDeclaredReceived).GetEventType().Id;
        var schemas = typeof(RoleAssignedToMember).Assembly.GetTypes()
            .Where(IsEventType)
            .Concat(typeof(AccessControlDeclaredReceived).Assembly.GetTypes()
                .Where(type => IsEventType(type) && type.GetEventType().Id == receiptId))
            .Select(type => (Type: type, EventType: type.GetEventType()))
            .OrderBy(entry => entry.EventType.Id.Value, StringComparer.Ordinal)
            .ThenBy(entry => entry.EventType.Generation.Value)
            .ToDictionary(
                entry => $"{entry.EventType.Id.Value}:{entry.EventType.Generation.Value}",
                entry => JsonNode.Parse(generator.Generate(entry.Type).ToJson()),
                StringComparer.Ordinal);

        Assert.NotEmpty(schemas);
        var existing = File.Exists(path)
            ? JsonSerializer.Deserialize<Dictionary<string, JsonNode>>(File.ReadAllText(path))
            : new Dictionary<string, JsonNode>(StringComparer.Ordinal);
        var releasedPath = Path.Combine(directory.FullName, ReleasedName);
        Assert.True(File.Exists(releasedPath), $"Missing released-generation marker: {releasedPath}");
        var released = JsonSerializer.Deserialize<string[]>(File.ReadAllText(releasedPath));
        var missingReleased = released.Where(key => !existing.ContainsKey(key) || !schemas.ContainsKey(key)).ToArray();
        Assert.True(missingReleased.Length == 0, $"Released event generations must remain in both the snapshot and code: {string.Join(", ", missingReleased)}.");
        var changedReleased = released.Where(key => existing.ContainsKey(key) && schemas.ContainsKey(key) && !JsonNode.DeepEquals(existing[key], schemas[key])).ToArray();
        Assert.True(changedReleased.Length == 0, $"Released event schemas changed: {string.Join(", ", changedReleased)}. Add a generation and a migration; never overwrite a released snapshot.");

        var unmarked = existing.Keys.Except(released, StringComparer.Ordinal).ToArray();
        Assert.True(unmarked.Length == 0, $"Every snapshot generation needs a released marker in {ReleasedName}: {string.Join(", ", unmarked)}.");

        if (Environment.GetEnvironmentVariable(UpdateVariable) == "1")
        {
            File.WriteAllText(path, JsonSerializer.Serialize(schemas, _snapshotOptions) + "\n");
            return;
        }

        var outOfDate = existing.Keys.Union(schemas.Keys).Where(key =>
            !existing.TryGetValue(key, out var previous) || !schemas.TryGetValue(key, out var current) ||
            !JsonNode.DeepEquals(previous, current)).ToArray();
        Assert.True(outOfDate.Length == 0, $"Event schema snapshot needs updating for: {string.Join(", ", outOfDate)}. Run {UpdateVariable}=1 with this specification, then commit the snapshot.");
    }

    static bool IsEventType(Type type) =>
        Attribute.IsDefined(type, typeof(EventTypeAttribute)) || Attribute.IsDefined(type, typeof(EventTypeGenerationForAttribute));
}
