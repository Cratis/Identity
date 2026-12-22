// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Globalization;
using Cratis.Chronicle;
using Cratis.Chronicle.Events;
using Cratis.Identity.Accounts.Linking;
using Cratis.Identity.Accounts.Lookup;
using Cratis.Identity.Contracts.Accounts;
using Cratis.Identity.Contracts.Accounts.Events;
using Cratis.Identity.Integration.for_NativeAccounts.given;
using Cratis.Identity.Upstream;
using Microsoft.Extensions.DependencyInjection;

namespace Cratis.Identity.Integration.for_NativeAccounts;

[Collection(IdentityCollection.Name)]
public class when_managing_links_over_http(IdentityHost host)
{
    const string Root = "/connect/linked-accounts";

    [Fact]
    public async Task should_refuse_foreign_and_unknown_links_without_disclosing_or_changing_them()
    {
        var owner = host.CreateBrowser($"{UpstreamUserIds.Next()}:link-owner");
        var other = host.CreateBrowser($"{UpstreamUserIds.Next()}:link-other");
        using var ownerClient = owner.Client;
        using var otherClient = other.Client;
        var ownerAccount = await SignIn(owner);
        var otherAccount = await SignIn(other);
        var cancellation = TestContext.Current.CancellationToken;

        await using var scope = host.Services.CreateAsyncScope();
        var chronicle = scope.ServiceProvider.GetRequiredService<IChronicleClient>();
        var realm = await chronicle.GetEventStore("Identity", EventStoreNamespaceName.Default);
        var otherState = await realm.ReadModels.GetInstanceById<AccountLinkState>(otherAccount);
        var otherLink = otherState.Links.Keys.Single();
        var extraLink = Guid.NewGuid();
        var candidate = UpstreamUserIds.Next().ToString(CultureInfo.InvariantCulture);
        var digest = scope.ServiceProvider.GetRequiredService<UpstreamKeyDigester>().Digest(GitHubConnection.Issuer, candidate);
        var now = scope.ServiceProvider.GetRequiredService<TimeProvider>().GetUtcNow();
        var proposal = Guid.NewGuid();

        // Use the same event fixtures as the native account specs. With only one key the last-key rule would mask the ownership check.
        var seeded = await realm.EventLog.AppendMany(ownerAccount,
        [
            new UpstreamKeyLinkRecorded(extraLink, GitHubConnection.FixedConnectionId, GitHubConnection.Issuer, digest, Guid.NewGuid(), now, FactId.New()),
            new UpstreamKeySubjectRecorded(extraLink, GitHubConnection.Issuer, candidate),
            new UpstreamKeyLinkProposed(proposal, GitHubConnection.FixedConnectionId, GitHubConnection.Issuer, "pending-link-candidate")
        ]);
        seeded.IsSuccess.ShouldBeTrue();
        (await realm.ReadModels.GetInstanceById<AccountLinkState>(ownerAccount)).Links.Count.ShouldEqual(2);
        var before = await realm.EventLog.GetTailSequenceNumber();

        using var foreign = await Post(ownerClient, $"{otherLink}/unlink", cancellation);
        using var unknown = await Post(ownerClient, $"{Guid.NewGuid()}/unlink", cancellation);
        using var last = await Post(otherClient, $"{otherLink}/unlink", cancellation);
        foreign.StatusCode.ShouldEqual(HttpStatusCode.NotFound);
        unknown.StatusCode.ShouldEqual(foreign.StatusCode);
        last.StatusCode.ShouldEqual(foreign.StatusCode);
        var foreignBody = await foreign.Content.ReadAsByteArrayAsync(cancellation);
        (await unknown.Content.ReadAsByteArrayAsync(cancellation)).SequenceEqual(foreignBody).ShouldBeTrue();
        (await last.Content.ReadAsByteArrayAsync(cancellation)).SequenceEqual(foreignBody).ShouldBeTrue();
        (await foreign.Content.ReadAsStringAsync(cancellation)).ShouldEqual("{\"error\":\"link_not_available\"}");

        using var confirm = await Post(ownerClient, $"proposals/{proposal}/confirm", cancellation);
        confirm.StatusCode.ShouldEqual(HttpStatusCode.Forbidden);
        (await confirm.Content.ReadAsStringAsync(cancellation)).ShouldEqual("{\"error\":\"fresh_proof_required\"}");
        using var generic = await ownerClient.PostAsJsonAsync("/api/accounts/linking/unlinking/unlink-upstream-key", new { LinkId = extraLink }, cancellation);
        generic.StatusCode.ShouldEqual(HttpStatusCode.Forbidden);

        var added = await realm.EventLog.GetFromSequenceNumber(before.Next());
        added.Select(@event => @event.Content).OfType<UpstreamKeyUnlinkRecorded>().ShouldBeEmpty();
        (await realm.ReadModels.GetInstanceById<AccountLinkState>(otherAccount)).Links.ContainsKey(otherLink).ShouldBeTrue();

        using var reject = await Post(ownerClient, $"proposals/{proposal}/reject", cancellation);
        reject.StatusCode.ShouldEqual(HttpStatusCode.NoContent);
        using var terminal = await Post(ownerClient, $"proposals/{proposal}/reject", cancellation);
        terminal.StatusCode.ShouldEqual(foreign.StatusCode);
        (await terminal.Content.ReadAsByteArrayAsync(cancellation)).SequenceEqual(foreignBody).ShouldBeTrue();
        using var unlink = await Post(ownerClient, $"{extraLink}/unlink", cancellation);
        unlink.StatusCode.ShouldEqual(HttpStatusCode.NoContent);
        (await realm.ReadModels.GetInstanceById<AccountLinkState>(ownerAccount)).Links.ContainsKey(extraLink).ShouldBeFalse();
    }

    static async Task<string> SignIn(Browser browser)
    {
        using var consent = await browser.Authorize(Browser.CliAuthorization(Browser.Pkce().Challenge));
        consent.StatusCode.ShouldEqual(HttpStatusCode.OK);
        using var mine = await browser.Client.GetAsync("/api/accounts/mine", TestContext.Current.CancellationToken);
        mine.StatusCode.ShouldEqual(HttpStatusCode.OK);
        var result = await mine.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        return result.GetProperty("data").GetProperty("id").GetString();
    }

    static async Task<HttpResponseMessage> Post(HttpClient client, string path, CancellationToken cancellation)
    {
        using var antiforgery = await client.GetAsync($"{Root}/antiforgery", cancellation);
        antiforgery.StatusCode.ShouldEqual(HttpStatusCode.OK);
        antiforgery.Headers.CacheControl!.NoStore.ShouldBeTrue();
        var result = await antiforgery.Content.ReadFromJsonAsync<JsonElement>(cancellation);
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{Root}/{path}");
        request.Headers.Add("RequestVerificationToken", result.GetProperty("token").GetString());
        return await client.SendAsync(request, cancellation);
    }
}
