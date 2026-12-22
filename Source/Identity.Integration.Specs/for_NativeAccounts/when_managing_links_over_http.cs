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
    [Fact]
    public async Task should_require_a_request_token_for_the_signed_in_account_before_rejecting()
    {
        var cancellation = TestContext.Current.CancellationToken;
        using var owner = new LinkedAccountsBrowser(host);
        using var other = new LinkedAccountsBrowser(host);
        var ownerAccount = await owner.SignIn(cancellation);
        var otherAccount = await other.SignIn(cancellation);
        (otherAccount != ownerAccount).ShouldBeTrue();
        var ownerToken = await owner.FetchRequestToken(cancellation);

        // Use the owner's valid antiforgery cookie for both token fetches, so the other token differs in principal,
        // not in which cookie it is valid with. The session cookies remain independent.
        other.UseAntiforgeryCookieFrom(owner);
        var otherToken = await other.FetchRequestToken(cancellation);
        other.SharesAntiforgeryCookieWith(owner).ShouldBeTrue();

        await using var scope = host.Services.CreateAsyncScope();
        var realm = await OpenRealm(scope.ServiceProvider);
        var proposal = await SeedProposal(realm, ownerAccount);
        var before = await realm.EventLog.GetNextSequenceNumber();
        var path = $"proposals/{proposal}/reject";

        using var missing = await owner.Post(path, null, cancellation);
        await ExpectInvalidRequest(missing, cancellation);
        await ExpectNoAccountEvents(realm, before, ownerAccount, otherAccount);

        using var foreign = await owner.Post(path, otherToken, cancellation);
        await ExpectInvalidRequest(foreign, cancellation);
        await ExpectNoAccountEvents(realm, before, ownerAccount, otherAccount);

        using var rejected = await owner.Post(path, ownerToken, cancellation);
        rejected.StatusCode.ShouldEqual(HttpStatusCode.NoContent);
        var appended = (await realm.EventLog.GetFromSequenceNumber(before)).Single(@event => @event.Content is UpstreamKeyLinkRejected);
        appended.Context.EventSourceId.Value.ShouldEqual(ownerAccount);
        ((UpstreamKeyLinkRejected)appended.Content).LinkProposalId.Value.ShouldEqual(proposal);
    }

    [Fact]
    public async Task should_refuse_unavailable_links_and_unguarded_actions_without_appending_events()
    {
        var cancellation = TestContext.Current.CancellationToken;
        using var owner = new LinkedAccountsBrowser(host);
        using var other = new LinkedAccountsBrowser(host);
        var ownerAccount = await owner.SignIn(cancellation);
        var otherAccount = await other.SignIn(cancellation);
        var ownerToken = await owner.FetchRequestToken(cancellation);
        var otherToken = await other.FetchRequestToken(cancellation);

        await using var scope = host.Services.CreateAsyncScope();
        var realm = await OpenRealm(scope.ServiceProvider);
        var otherState = await realm.ReadModels.GetInstanceById<AccountLinkState>(otherAccount);
        var otherLink = otherState.Links.Keys.Single();

        // With only one key on the requesting account the last-key check would mask the ownership check.
        var extraLink = await SeedExtraLink(realm, scope.ServiceProvider, ownerAccount);
        (await realm.ReadModels.GetInstanceById<AccountLinkState>(ownerAccount)).Links.Count.ShouldEqual(2);
        var pending = await SeedProposal(realm, ownerAccount);
        var terminal = await SeedProposal(realm, ownerAccount);
        (await realm.EventLog.Append(ownerAccount, new UpstreamKeyLinkRejected(terminal, "owner_rejected"))).IsSuccess.ShouldBeTrue();
        var before = await realm.EventLog.GetNextSequenceNumber();

        using var foreign = await owner.Post($"{otherLink}/unlink", ownerToken, cancellation);
        using var unknown = await owner.Post($"{Guid.NewGuid()}/unlink", ownerToken, cancellation);
        using var last = await other.Post($"{otherLink}/unlink", otherToken, cancellation);
        using var closed = await owner.Post($"proposals/{terminal}/reject", ownerToken, cancellation);
        foreign.StatusCode.ShouldEqual(HttpStatusCode.NotFound);
        var foreignBody = await foreign.Content.ReadAsByteArrayAsync(cancellation);
        foreach (var response in new[] { unknown, last, closed })
        {
            response.StatusCode.ShouldEqual(foreign.StatusCode);
            (await response.Content.ReadAsByteArrayAsync(cancellation)).SequenceEqual(foreignBody).ShouldBeTrue();
        }

        (await foreign.Content.ReadAsStringAsync(cancellation)).ShouldEqual(/*lang=json*/ """{"error":"link_not_available"}""");
        using var confirm = await owner.Post($"proposals/{pending}/confirm", ownerToken, cancellation);
        confirm.StatusCode.ShouldEqual(HttpStatusCode.Forbidden);
        (await confirm.Content.ReadAsStringAsync(cancellation)).ShouldEqual(/*lang=json*/ """{"error":"fresh_proof_required"}""");
        using var generic = await owner.PostGenericUnlink(extraLink, cancellation);
        generic.StatusCode.ShouldEqual(HttpStatusCode.Forbidden);

        await ExpectNoAccountEvents(realm, before, ownerAccount, otherAccount);
    }

    [Fact]
    public async Task should_append_an_unlink_only_for_the_selected_key_of_the_signed_in_account()
    {
        var cancellation = TestContext.Current.CancellationToken;
        using var owner = new LinkedAccountsBrowser(host);
        var account = await owner.SignIn(cancellation);
        var token = await owner.FetchRequestToken(cancellation);
        await using var scope = host.Services.CreateAsyncScope();
        var realm = await OpenRealm(scope.ServiceProvider);
        var link = await SeedExtraLink(realm, scope.ServiceProvider, account);
        var before = await realm.EventLog.GetNextSequenceNumber();

        using var unlinked = await owner.Post($"{link}/unlink", token, cancellation);

        unlinked.StatusCode.ShouldEqual(HttpStatusCode.NoContent);
        var appended = (await realm.EventLog.GetFromSequenceNumber(before)).Single(@event => @event.Content is UpstreamKeyUnlinkRecorded);
        appended.Context.EventSourceId.Value.ShouldEqual(account);
        ((UpstreamKeyUnlinkRecorded)appended.Content).LinkId.Value.ShouldEqual(link);
    }

    static Task<IEventStore> OpenRealm(IServiceProvider services) =>
        services.GetRequiredService<IChronicleClient>().GetEventStore("Identity", EventStoreNamespaceName.Default);

    static async Task<Guid> SeedProposal(IEventStore realm, string account)
    {
        var proposal = Guid.NewGuid();
        var candidate = UpstreamUserIds.Next().ToString(CultureInfo.InvariantCulture);
        (await realm.EventLog.Append(account, new UpstreamKeyLinkProposed(proposal, GitHubConnection.FixedConnectionId, GitHubConnection.Issuer, candidate))).IsSuccess.ShouldBeTrue();
        return proposal;
    }

    static async Task<Guid> SeedExtraLink(IEventStore realm, IServiceProvider services, string account)
    {
        var link = Guid.NewGuid();
        var candidate = UpstreamUserIds.Next().ToString(CultureInfo.InvariantCulture);
        var digest = services.GetRequiredService<UpstreamKeyDigester>().Digest(GitHubConnection.Issuer, candidate);
        var now = services.GetRequiredService<TimeProvider>().GetUtcNow();
        var seeded = await realm.EventLog.AppendMany(account,
        [
            new UpstreamKeyLinkRecorded(link, GitHubConnection.FixedConnectionId, GitHubConnection.Issuer, digest, Guid.NewGuid(), now, FactId.New()),
            new UpstreamKeySubjectRecorded(link, GitHubConnection.Issuer, candidate)
        ]);
        seeded.IsSuccess.ShouldBeTrue();
        return link;
    }

    static async Task ExpectNoAccountEvents(IEventStore realm, EventSequenceNumber before, params string[] accounts)
    {
        // The shared host's recovery and publication workers can append unrelated facts concurrently.
        foreach (var account in accounts)
        {
            (await realm.EventLog.GetFromSequenceNumber(before, account)).ShouldBeEmpty();
        }
    }

    static async Task ExpectInvalidRequest(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        response.StatusCode.ShouldEqual(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync(cancellationToken)).ShouldEqual(/*lang=json*/ """{"error":"invalid_request"}""");
    }
}
