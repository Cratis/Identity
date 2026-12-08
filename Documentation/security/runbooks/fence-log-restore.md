# Recovery: independent fence log and restore

Status: Draft. Owner: Identity module maintainer with the infrastructure owner of the realm host. This runbook is documentation of the procedure; it is **not** evidence that independent custody is provisioned in production or that a restore drill has completed. Provisioning belongs to [Cratis/Infrastructure](https://github.com/Cratis/Infrastructure); the rehearsal is tracked in [#299](https://github.com/Cratis/Infrastructure/issues/299). Related Identity work: [#42](https://github.com/Cratis/Identity/issues/42) (revocation recovery) and [#18](https://github.com/Cratis/Identity/issues/18) (paused).

The independent fence log is the one store that must survive the restore of both consumers, the operational grant store and Chronicle. Without it a restored grant store can re-admit a refresh token that was revoked after the backup was taken. Read [revocation §§3 and 6–8](../../specs/identity-revocation-v1.md) and the [shared recovery rules](../compromise-matrix-v1.md#recovery-rules-shared-by-the-runbooks) first.

## What ships and what is operator work

| Item | Owner |
| --- | --- |
| Contract: `Cratis.Identity.FenceLog` (ports `IIndependentFenceLog`, `IReservationLog`, `IRecoveryLog`, records, `FenceLogOptions`) | this repository |
| MongoDB adapter: `Cratis.Identity.FenceLog.Mongo` (`MongoIndependentFenceLog`, `IndependentFenceLogConnection`) | this repository |
| Independent replica set, workload permissions, backup exclusion, unique `sequence` index | infrastructure owner |
| `fence-custody` metadata document for a new realm, recorded `InstanceId` and `MinimumSequence` | operator, from independent evidence |
| `RestoreId`, `RestoreKind`, `RestrictionsReestablished` declaration | operator, per restore |

The log must run on a replica set with a different replica-set identity than the operational store. The host reads the identity with the `replSetGetConfig` command and refuses equal or unreadable identities. It runs the command twice: once as the user in the operational connection string and once as the user in the fence-log connection string, so **both users** need a role that allows it. The built-in read-only `clusterMonitor` role on `admin` does; it grants no access to data. When one of them lacks it, `/readyz` stays at 503 with the health check `identity-restriction-recovery` reporting `Identity restriction recovery is unproven`, and the log shows a `MongoCommandException` whose text is withheld on purpose. The MongoDB server log names the cause: `not authorized on admin to execute command { replSetGetConfig: 1 }`. A second database, an alias or different connection text on the same deployment does not count as independent. The log is excluded from the operational and the Chronicle backup sets.

## Configuration

Bind `Identity:FenceLog` with the connection string injected from the approved secret mechanism. `Database`, `InstanceId` and `MinimumSequence` are non-secret and come from independent records. Never lower `MinimumSequence` to make startup pass. A host never initializes an empty log automatically.

## Choosing the restore kind

| What was restored | `RestoreKind` | Replay before readiness |
| --- | --- | --- |
| Operational grant store only | `Operational` | independent denials and cancellation markers replayed into the store; Chronicle delivery is not awaited |
| Chronicle only | `Chronicle` | delivery markers rebuilt and keyed replay to the watermark completed |
| Both | `Both` | both of the above |

Chronicle-only rollback needs an explicit declaration; it cannot be inferred from operational watermarks.

## Procedure

1. Quiesce all Identity replicas, workers, and use routes. Keep the independent log outside the restore. Wait for the previous recovery lease to expire. Complete any older in-progress restore using its original procedure before upgrading. Stop all old binaries before enabling the new procedure: they do not honor pending restore barriers. Existing custody without a pending marker needs no metadata migration. Keep the deployment quiesced through preparation and backup application.
2. Give the offline maintenance runner a fresh, opaque `RestoreId` and the `RestoreKind` in `Identity:FenceLog`, with the existing `InstanceId` and `MinimumSequence`. Invoke `IndependentFenceLogConnection.PrepareRestore(CancellationToken)` against the independently provisioned store, using the approved secret mechanism and operational database identity probe. This is a library entry point for an offline runner, not an HTTP route or a host startup action. Do not apply either backup until the operation confirms the pending epoch. If the outcome is uncertain, retry preparation with the same identity and kind before proceeding; never prepare a different declaration over a pending one.
3. Restore the declared consumer or consumers from backup. Before allowing traffic, start one recovery owner with that same declaration. Other replicas start without a declaration and remain closed while independent custody is pending, even if their checkpoints match.
4. The lease holder replays the required denials and cancellation markers, verifies consumer progress, and for a Chronicle restore confirms publication. Completion checks the lease, restore identity, epoch, and recorded progress before removing the pending barrier. Pre-restore capabilities stay in their old epoch; they are not upgraded.
5. Set `RestrictionsReestablished: true` on the recovery owner only after the accountable owners have independently reconstructed every uncovered restriction and invalidated every pre-epoch stateful capability. Successful grant replay alone does not clear those classes. After an unattested completion, use a separately prepared, fresh declaration to establish full clearance; never edit the clearance directly.
6. If the owner is interrupted while the restore is still pending, keep routes quiesced. Wait out its lease and start one replacement owner with the same ID and kind. Do not apply the backup again or prepare a new declaration on takeover. If completion already committed, remove the declaration and start normally. Use independent custody evidence to distinguish these cases.
7. Remove the declaration from normal starts after completion. Open routes only after checking the expected readiness and restriction coverage. Never delete a pending marker or reset an epoch directly.

Do not create the `fence-custody` marker to repair a lost or re-created log, and never copy it from a consumer backup. A lost log needs independent recovery of the original complete log plus external continuity proof; an empty replacement is refused.

## Chronicle workload credentials

The Chronicle connection of a hosted realm authenticates a workload. It must be issued by an authority that is not the people realm: not signed by, derived from or stored with the realm's signing keys, OpenIddict client secrets or upstream provider secrets, and held at its own secret-store path. Otherwise a realm compromise also yields the credential that rewrites realm events. The repository cannot prove who issued a credential; infrastructure provisioning does. See the [shared host runbook](shared-identity-host.md#chronicle-workload-credentials).
