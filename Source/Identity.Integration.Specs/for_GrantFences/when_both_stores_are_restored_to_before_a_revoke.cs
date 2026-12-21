// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Chronicle;
using Cratis.Chronicle.Events;
using Cratis.Identity.Revocation;
using Cratis.Identity.Revocation.Events;
using Cratis.Identity.Revocation.Operational;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Bson;
using MongoDB.Driver;
using Testcontainers.MongoDb;

namespace Cratis.Identity.Integration.for_GrantFences;

[Collection<ChronicleOutageCollection>]
public class when_both_stores_are_restored_to_before_a_revoke : Specification
{
    const string OperationalDatabase = "identity";
    const string FenceDatabase = "fence";

    readonly RestoreConsumers _stores = new();
    readonly SecretStoreDirectory _secrets = new();
    readonly CancellationTokenSource _deadline = new(TimeSpan.FromMinutes(5));
    readonly string _instanceId = Guid.NewGuid().ToString("N");
    RestoreIdentityHost? _serving;
    string _accessToken;
    string _refreshToken;
    (HttpStatusCode Status, JsonElement Body) _refresh;
    (HttpStatusCode Status, JsonElement Body) _introspection;
    (HttpStatusCode Status, JsonElement Body) _freshRefresh;

    async Task Establish()
    {
        await _stores.Start(_deadline.Token);
        using var client = new MongoClient(_stores.FenceLog.GetConnectionString());
        await Custody(client).InsertOneAsync(
            new BsonDocument { { "_id", "metadata" }, { "instanceId", _instanceId }, { "allocated", 0L }, { "epoch", 0L } },
            cancellationToken: _deadline.Token);

        var notBefore = DateTimeOffset.UtcNow.AddHours(-2);
        _secrets.WriteKey("signing", "a", notBefore);
        _secrets.WriteKey("encryption", "a", notBefore);
        _secrets.WriteDataProtectionKey();
        _serving = new RestoreIdentityHost(_stores, FenceOptions(), OperationalDatabase, _secrets);
        await _serving.Register();
        await IdentityHost.WaitForRecovery(_serving.Services);

        var browser = _serving.CreateBrowser();
        using var browserClient = browser.Client;
        var (verifier, challenge) = Browser.Pkce();
        var (status, tokens) = await browser.RedeemCode(await browser.LoginForCode(challenge), verifier);
        status.ShouldEqual(HttpStatusCode.OK);
        _accessToken = tokens.GetProperty("access_token").GetString();
        _refreshToken = tokens.GetProperty("refresh_token").GetString();
        var before = await browser.Introspect(_accessToken);
        before.Status.ShouldEqual(HttpStatusCode.OK);
        before.Body.GetProperty("active").GetBoolean().ShouldBeTrue();
        await _stores.Snapshot(_deadline.Token);
    }

    async Task Because()
    {
        var serving = _serving;
        var browser = serving.CreateBrowser();
        using var browserClient = browser.Client;
        var (revoked, _) = await browser.Revoke(_refreshToken);
        revoked.ShouldEqual(HttpStatusCode.OK);
        var log = serving.Services.GetRequiredService<IRecoveryLog>();
        var fence = (await log.Read(0, _deadline.Token)).Single().Fence;
        await WaitFor(() => Published(serving, fence), "the original revocation to reach Chronicle");
        (await HoldsFence(_stores.Operational, fence)).ShouldBeTrue();
        (await HoldsFence(_stores.ChronicleStorage, fence)).ShouldBeTrue();

        await serving.DisposeAsync();
        _serving = null;
        await _stores.StopChronicle(_deadline.Token);

        var declaration = FenceOptions();
        declaration.RestoreId = Guid.NewGuid().ToString("N");
        declaration.RestoreKind = RestoreKind.Both;
        declaration.MinimumSequence = fence.Sequence;
        var epoch = await PrepareRestore(declaration);
        await _stores.Restore(_deadline.Token);

        // The restore must really have rolled both stores back to before the revoke, or recovery has nothing to prove.
        (await HoldsFence(_stores.Operational, fence)).ShouldBeFalse();
        (await HoldsFence(_stores.ChronicleStorage, fence)).ShouldBeFalse();
        var restoredGrant = await ReadOperationalGrant(fence.GrantId);
        restoredGrant.ShouldNotBeNull();
        restoredGrant.Fence.ShouldBeNull();
        await _stores.StartChronicle(_deadline.Token);

        // This isolated realm made no restriction change after the snapshot other than the logged revoke.
        // There are no uncovered restrictions to reconstruct, and the epoch invalidates the old capabilities.
        declaration.RestrictionsReestablished = true;
        await using var recovery = new RestoreIdentityHost(_stores, declaration, OperationalDatabase, _secrets);
        var recoveryLog = recovery.Services.GetRequiredService<IRecoveryLog>();
        var gate = recovery.Services.GetRequiredService<RecoveryGate>();
        await WaitFor(
            async () => (await recoveryLog.Custody(_deadline.Token)).PendingRestore is null && gate.Ready,
            "the recovery owner to complete replay and open credential routes");
        (await recoveryLog.RecoveryEpoch(_deadline.Token)).ShouldEqual(epoch);
        await using var scope = recovery.Services.CreateAsyncScope();
        var grant = await scope.ServiceProvider.GetRequiredService<IFenceStore>().Read(fence.GrantId, _deadline.Token);
        (grant?.Fence?.Id).ShouldEqual((Guid?)fence.Id);
        (await Published(recovery, fence)).ShouldBeTrue();

        var recoveredBrowser = recovery.CreateBrowser();
        using var recoveryClient = recoveredBrowser.Client;
        _introspection = await recoveredBrowser.Introspect(_accessToken);
        _refresh = await recoveredBrowser.Refresh(_refreshToken);
        DiagnoseServerError("introspection", _introspection, gate);
        DiagnoseServerError("refresh", _refresh, gate);

        // A token issued after recovery was never revoked, so refusing everything cannot satisfy the spec.
        var (verifier, challenge) = Browser.Pkce();
        var (redeemed, tokens) = await recoveredBrowser.RedeemCode(await recoveredBrowser.LoginForCode(challenge), verifier);
        redeemed.ShouldEqual(HttpStatusCode.OK);
        _freshRefresh = await recoveredBrowser.Refresh(tokens.GetProperty("refresh_token").GetString());
        DiagnoseServerError("fresh refresh", _freshRefresh, gate);
    }

    async Task Destroy()
    {
        var failures = new List<Exception>();
        if (_serving is not null)
        {
            await Attempt(() => _serving.DisposeAsync().AsTask(), failures);
        }

        await Attempt(() => _stores.DisposeAsync().AsTask(), failures);
        await Attempt(
            () =>
            {
                _secrets.Dispose();
                return Task.CompletedTask;
            },
            failures);
        await Attempt(
            () =>
            {
                _deadline.Dispose();
                return Task.CompletedTask;
            },
            failures);
        if (failures.Count > 0)
        {
            throw new AggregateException("Cleanup of the restore spec failed.", failures);
        }
    }

    [Fact]
    void should_refuse_refresh_after_recovery()
    {
        _refresh.Status.ShouldEqual(HttpStatusCode.BadRequest);
        _refresh.Body.GetProperty("error").GetString().ShouldEqual("invalid_grant");
    }

    [Fact]
    void should_still_refresh_a_token_that_was_never_revoked()
    {
        _freshRefresh.Status.ShouldEqual(HttpStatusCode.OK);
        _freshRefresh.Body.GetProperty("refresh_token").GetString().ShouldNotBeEmpty();
    }

    [Fact]
    void should_report_the_access_token_inactive_after_recovery()
    {
        _introspection.Status.ShouldEqual(HttpStatusCode.OK);
        _introspection.Body.GetProperty("active").GetBoolean().ShouldBeFalse();
    }

    static void DiagnoseServerError(string endpoint, (HttpStatusCode Status, JsonElement Body) response, RecoveryGate gate)
    {
        if (response.Status != HttpStatusCode.InternalServerError)
        {
            return;
        }

        // Recognize the recovery rejection without printing response bodies or credentials.
        var recoveryRejection = response.Body.ValueKind == JsonValueKind.Object &&
            response.Body.TryGetProperty("error", out var error) && error.ValueKind == JsonValueKind.String && error.ValueEquals("server_error") &&
            response.Body.TryGetProperty("error_description", out var description) && description.ValueKind == JsonValueKind.String &&
            description.ValueEquals("The server is recovering its restriction state.");
        throw new InvalidOperationException($"{endpoint} returned HTTP 500 (recovery rejection: {recoveryRejection}, ready: {gate.Ready}, epoch: {gate.Epoch}).");
    }

    static async Task Attempt(Func<Task> cleanup, List<Exception> failures)
    {
        try
        {
            await cleanup();
        }
        catch (Exception exception)
        {
            failures.Add(exception);
        }
    }

    static IMongoCollection<BsonDocument> Custody(IMongoClient client) => client.GetDatabase(FenceDatabase).GetCollection<BsonDocument>("fence-custody");

    static async Task<bool> Published(RestoreIdentityHost host, GrantFence fence)
    {
        await using var scope = host.Services.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<IEventStore>();
        var source = new EventSourceId(OutboxEntry.Source(fence.GrantId).ToString("D"));
        var events = await store.EventLog.GetFromSequenceNumber(EventSequenceNumber.First, source);
        return events.Any(entry => entry.Content is RefreshTokenFamilyRevocationRecorded revoked && revoked.FenceId.Value == fence.Id);
    }

    async Task<bool> HoldsFence(MongoDbContainer mongo, GrantFence fence)
    {
        // The fence identity is only minted by the revoke, so any retained trace of it in a store means the revocation survived there.
        using var client = new MongoClient(mongo.GetConnectionString());
        var marker = fence.Id.ToString("D");
        using var databases = await client.ListDatabaseNamesAsync(_deadline.Token);
        foreach (var name in await databases.ToListAsync(_deadline.Token))
        {
            if (string.Equals(name, "admin", StringComparison.Ordinal) || string.Equals(name, "config", StringComparison.Ordinal) || string.Equals(name, "local", StringComparison.Ordinal))
            {
                continue;
            }

            var database = client.GetDatabase(name);
            using var collections = await database.ListCollectionNamesAsync(cancellationToken: _deadline.Token);
            foreach (var collection in await collections.ToListAsync(_deadline.Token))
            {
                using var documents = await database.GetCollection<BsonDocument>(collection).Find(FilterDefinition<BsonDocument>.Empty).ToCursorAsync(_deadline.Token);
                while (await documents.MoveNextAsync(_deadline.Token))
                {
                    if (documents.Current.Any(document => document.ToJson().Contains(marker, StringComparison.OrdinalIgnoreCase)))
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }

    async Task<GrantState?> ReadOperationalGrant(string grantId)
    {
        using var client = new MongoClient(_stores.Operational.GetConnectionString());
        var document = await client.GetDatabase(OperationalDatabase).GetCollection<BsonDocument>("grant-fences")
            .Find(new BsonDocument("_id", grantId)).FirstOrDefaultAsync(_deadline.Token);
        return document?.Contains("payload") == true ? JsonSerializer.Deserialize<GrantState>(document["payload"].AsString) : null;
    }

    FenceLogOptions FenceOptions() => new()
    {
        ConnectionString = _stores.FenceLog.GetConnectionString(),
        Database = FenceDatabase,
        InstanceId = _instanceId,
        MinimumSequence = 0
    };

    async Task<long> PrepareRestore(FenceLogOptions declaration)
    {
        using var independent = new MongoClient(declaration.ConnectionString);
        using var operational = new MongoClient(_stores.Operational.GetConnectionString());
        await WaitFor(
            async () =>
            {
                var current = await Custody(independent).Find(new BsonDocument("_id", "metadata")).SingleAsync(_deadline.Token);
                return !current.TryGetValue("leaseUntil", out var until) || until.ToUniversalTime() <= DateTime.UtcNow;
            },
            "the stopped writer's custody lease to expire",
            TimeSpan.FromMinutes(2));

        using var offline = new IndependentFenceLogConnection(declaration, operational.GetDatabase(OperationalDatabase));
        return await offline.PrepareRestore(_deadline.Token);
    }

    async Task WaitFor(Func<Task<bool>> condition, string operation, TimeSpan? timeout = null)
    {
        var deadline = DateTimeOffset.UtcNow.Add(timeout ?? TimeSpan.FromSeconds(45));
        while (!await condition())
        {
            if (DateTimeOffset.UtcNow >= deadline)
            {
                throw new TimeoutException($"Timed out waiting for {operation}.");
            }

            await Task.Delay(TimeSpan.FromMilliseconds(250), _deadline.Token);
        }
    }
}
