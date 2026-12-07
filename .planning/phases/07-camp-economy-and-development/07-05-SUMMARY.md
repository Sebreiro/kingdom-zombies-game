---
phase: 07-camp-economy-and-development
plan: "05"
subsystem: networking
tags: [csharp, wire-protocol, camp, projections, lan, privacy, tier-1]

requires:
  - phase: 07-camp-economy-and-development
    provides: "07-01 RunCamp seam (ActionKinds, Status, EventKind, section row builders, RunCampActions.Submit and Eligibilities); 07-02 RunDefinitions.Camp (Food.SalePrices, Jobs.MoneyItemId)"
provides:
  - "Protocol version 3 with the eight camp action kinds and the camp-view guest request"
  - "Public world Clock header and seven camp collections (Sites, Portals, Plants, Wildlife, People, Guards, CampEvents), validated and split into world parts"
  - "RunProjections.SurvivorOrdinal, the single D-22 ordinal derivation, projected as People.Ordinal"
  - "Private, requested, reach-gated camp scope (stash money, direct food stock, counts, eligibility rows without OutOfReach)"
  - "FoundationCoordinator.RequestRunCamp(bool open) for host-local and guest callers, with revocation on close, death and new control"
  - "Engine-free FoundationCampProtocol field tables, vocabularies and WIRE_CAMP_ validators, linked into the proof project"
  - "DEBUG fixture-structure-attack route to the RunCombatFixture.TriggerStructure stub; DEBUG automation accepts the camp kinds"
affects: [07-06, 07-07, 07-09, 07-11, 07-13, 07-18, 07-24, 07-25, 07-26, 07-27, 07-29, 07-30]

actuals:
  tokens: 29700
  tasks: 4
  commits: 4
plan_head_before: 433d8e51add70b7e255a40602ac67f0619bd162a
plan_head_after: 35e1cf097a0f2523233b3f4f864b6269e8e2481e

tech-stack:
  added: []
  patterns:
    - "Camp wire shapes live in FoundationCampProtocol; FoundationProtocol, FoundationPublicWorld and FoundationViewInbox delegate camp collections, the clock and the camp scope to it"
    - "Private scopes that exist only on request take an optional framework-value flag on FoundationSession.ReadRunViews (includeCamp) so unrequested views stay byte-identical to Phase 6"
    - "Per-peer request state that must die with control is stored as the requesting control epoch (CampEpoch) and reset when the view fence epoch differs"

key-files:
  created:
    - src/godot-game/core/RunProjections.Camp.cs
    - src/godot-game/game/foundation/FoundationCampProtocol.cs
    - src/godot-game/tests/verification/Phase07CampWireTests.cs
  modified:
    - src/godot-game/core/RunProjections.cs
    - src/godot-game/core/FoundationSession.cs
    - src/godot-game/core/RunCombatFixture.cs
    - src/godot-game/game/foundation/FoundationProtocol.cs
    - src/godot-game/game/foundation/FoundationPublicWorld.cs
    - src/godot-game/game/foundation/FoundationViewInbox.cs
    - src/godot-game/game/foundation/FoundationCoordinator.RunWire.cs
    - src/godot-game/game/foundation/FoundationPeerBinding.cs
    - src/godot-game/game/foundation/FoundationAutomation.cs
    - src/godot-game/tests/verification/KingdomZombies.Phase1.Tests.csproj
    - src/godot-game/tests/verification/FoundationLinkedSources.cs
    - src/godot-game/tests/verification/Phase06PublicationTests.cs
    - src/godot-game/tests/verification/FoundationLanProtocolTests.cs

key-decisions:
  - "07-05: RunStash.StashQuantity had not landed (07-06 not executed), so CampView uses a private RunProjections.StashStock fallback with 07-06's exact rule; 07-26/07-29 fold it into RunStash.StashQuantity (B-10 single authority)"
  - "07-05: Clock sits right after CampRight in the public world, and camp collections follow the delivered five, so world parts reassemble byte-equal"
  - "07-05: FoundationProtocol.Shape and Text moved into the internal member group (SCR0008 member order) when they became internal"
  - "07-05: Guest camp feedback is proved by unchanged camp and inventory instances plus a revision that advances only by the exchange's own host step, because every Room exchange steps the host session"

patterns-established:
  - "Feature plans change camp wire values only through their section row builders and eligibility rows; RunProjections*, FoundationProtocol, FoundationCampProtocol, FoundationPublicWorld and FoundationViewInbox are closed after 07-05"

requirements-completed: []

coverage:
  - id: D1
    description: "Eight camp kinds travel SubmitRunAction → DispatchRunAction → RunProjections.Dispatch → RunCampActions.Submit on protocol 3; AccessLost for stale or dead control; unknown kinds rejected; version 2 incompatible"
    requirement: "ECON-01"
    verification:
      - kind: unit
        ref: "Phase07CampWireTests#CampCommand_GuestBuild_ReturnsUnavailableFeedback, CampCommand_HostLocalClear_ReplaysItsReceipt, CampCommand_StaleOrDeadControl_ReturnsAccessLost, CampEnvelope_EachCampKind_DecodesAndUnknownKindRejects"
        status: pass
    human_judgment: false
  - id: D2
    description: "Camp projection builders, D-22 SurvivorOrdinal, reach-gated CampView and FoundationCampProtocol tables pinned to Core enums"
    requirement: "ECON-02"
    verification:
      - kind: unit
        ref: "Phase07CampWireTests#CampPeople_FreshSession_ProjectsOrdinalsAndRoles, SurvivorOrdinal_CanonicalIds_ParseAndOthersReject, CampCollections_SeededCamp_SerializeEveryRow, CampView_StashReach_GatesStashValues, CampView_EligibilityRows_MirrorCoreWithoutOutOfReach, CampProtocol_Vocabularies_MatchCoreEnums, CampProtocol_BuilderOutput_ValidatesAndMutationsReject"
        status: pass
    human_judgment: false
  - id: D3
    description: "Public camp world validated and reassembled from world parts; private camp scope only on request; stash values never public; DEBUG structure-attack stub"
    verification:
      - kind: unit
        ref: "Phase07CampWireTests#CampWorld_SeededCamp_ReassemblesFromParts, CampWorld_MalformedCampData_Rejects, CampScope_PrivateRequest_AppendsOnlyWhenAsked, CampScope_ViewParts_DecodeAndForgeriesReject, CampPrivacy_PublicBytes_CarryNoStashValues, FixtureStructureAttack_LocalFixtureBinding_ReturnsStubStatus"
        status: pass
    human_judgment: false
  - id: D4
    description: "RequestRunCamp transport: host-local and guest convergence, other guests excluded, close revokes, death and forged requests leave nothing, inbox rejects duplicate pairs"
    verification:
      - kind: unit
        ref: "Phase07CampWireTests#CampScope_HostLocalRequest_AppearsOnlyWhileOpen, CampScope_GuestRequest_ConvergesWithHostProjection, CampScope_GuestClose_RevokesStaleScope, CampScope_DeathOrForgedRequest_GivesNothing, CampInbox_DuplicateEligibilityRows_RejectsTheScope"
        status: pass
      - kind: integration
        ref: "check.cjs --pr (874cf11a) and --group phase06.headless (bab7f277), including lan-privacy"
        status: pass
    human_judgment: false

duration: 26min
completed: 2026-12-01
status: complete
---

# Phase 7 Plan 05: Camp Wire Contract Summary

**Protocol version 3 now carries the whole camp wire contract. The eight camp commands route through the real dispatcher to the receipt-fenced `RunCampActions.Submit`. Every peer receives a validated `Clock` header and seven camp collections with the D-22 survivor ordinal. A requesting living controller can open a private, reach-gated `camp` scope with stash money, direct food stock and eligibility rows; it is revoked on close, death or new control, and never reaches other peers or public bytes.**

## Performance

- **Duration:** about 26 min (11:45Z to 12:11Z, 2026-12-01)
- **Tasks:** 4 of 4
- **Files:** 3 created, 13 modified (1659 insertions, 79 deletions)

## Accomplishments

- **Task 1, tracer (00c0051):** `RunProjections.Dispatch` has one arm for the eight camp kinds that calls the private `CampAction`, which returns the `RunCampActions.Submit` status name. `FoundationProtocol.Version` is 3, `KnownAction` accepts the camp kinds, and `Shape` and `Text` are internal. The Phase 6 version pin reads 3, the LAN invalid-document set rejects `ProtocolVersion` 2, and `Phase06PublicationTests.Room` and `Session` are internal. The tracer gate re-ran the automated checks after the commit, and they passed.
- **Task 2 (6003a6f):** `RunProjections.Camp.cs` adds `CampClock`, the seven collection builders, `SurvivorOrdinal` (`RUN_CAMP_ORDINAL`) and `CampView`. `FoundationCampProtocol.cs` adds the field tables, the ten vocabularies and `IsCollection`, `ValidateClock`, `ValidateRow` and `ValidCampScope`. The proof project links the file and `FoundationLinkedSources.Paths` lists it (orchestrator amendment). The DEBUG automation routes `fixture-structure-attack` and accepts the camp kinds in `phase06-action`.
- **Task 3 (07c9485):** `Public` carries `Clock` and the seven collections. `Private(..., bool includeCamp = false)` appends the camp scope last, only for generation > 0, in both branches. The status JSON moved to `StatusView` and the append to `WithCamp`. `FoundationProtocol` validates the clock, camp collections, the camp scope and `camp-view`. `FoundationPublicWorld` adds the camp collections and copies `Clock` into the part header. `RunCombatFixture.TriggerStructure` is the DEBUG stub.
- **Task 4 (35e1cf0):** `ReadRunViews(..., bool includeCamp = false)` passes the flag through. `FoundationPeerBinding.CampEpoch` holds the requesting epoch. `RequestRunCamp(bool open)` stores `_localCamp` on a host and sends `camp-view` from a guest. `ChangeCampView`, the `CompleteRunAction` exemption, `PublishPeerRunViews` epoch matching and the `RevokeChangedItemViews` exclusion handle transport. `FoundationViewInbox` keys camp rows by (Kind, TargetId) and clears `camp` with the other private scopes.

## Final wire names

All names match "Artifacts this phase produces". There is no rename.

- **Public world (protocol 3):**
  - Members: `Elapsed`, `OriginX`, `Ground`, `CampLeft`, `CampRight`, `Clock`, `Actors`, `Corpses`, `Defenses`, `Loot`, `Arrows`, `Sites`, `Portals`, `Plants`, `Wildlife`, `People`, `Guards` and `CampEvents`.
  - The world-part header is `Elapsed`, `OriginX`, `Ground`, `CampLeft`, `CampRight` and `Clock`.
- **Clock:** `Day`, `Night`, `PhaseStartedAt` and `PhaseEndsAt`.
- **Collections:**
  - `Sites`: `Id`, `Kind`, `Side`, `X`, `Tier`, `State`, `Health`, `Maximum`, `Order`, `OrderTier`, `WorkDone`, `WorkTotal`, `Workers` and `Waiting`. Structure rows and clearing rows are merged and ordered by Id.
  - `Portals`: `Id`, `X` and `Active`.
  - `Plants`: `Id`, `Food`, `X` and `Stock`.
  - `Wildlife`: `Id`, `Species`, `X` and `Facing`.
  - `People`: `Id`, `Ordinal`, `Role`, `Activity`, `TargetId`, `Reason`, `AtMainBuilding` and `ControllerSlot`.
  - `Guards`: `Id`, `StructureId` and `TargetId`.
  - `CampEvents`: `Id` (the event sequence), `Kind`, `At` and `Subject`.
- **Private `camp` scope:** token 0, epoch equal to the control generation.
  - Header: `AtMainBuilding`, `StashMoney`, `Foods` (`DefinitionId`, `Stock`), `Fireside`, `FiresideLimit`, `Population` and `PopulationCap`.
  - Rows: `Kind`, `TargetId`, `Price` and `Status`.
- **Guest request:** kind `camp-view` with body exactly `{"Open": bool}`. The outcome is Ready, InvalidAction or AccessLost.
- **DEBUG:** the fixture action `fixture-structure-attack`. The `phase06-action` whitelist also accepts the eight camp kinds.
- **Validation codes:** `WIRE_CAMP_CLOCK`, `WIRE_CAMP_SITE`, `WIRE_CAMP_PLANT`, `WIRE_CAMP_WILDLIFE`, `WIRE_CAMP_PERSON`, `WIRE_CAMP_EVENT`, `WIRE_CAMP_COLLECTION`, `WIRE_CAMP_TEXT`, `WIRE_CAMP_NAME`, `WIRE_CAMP_FLAG` and `WIRE_CAMP_NUMBER`. `ValidCampScope` returns false for scope-level violations.

## Stash quantity branch (Task 2 Step 0)

`grep -c "internal static int StashQuantity(" src/godot-game/core/RunStash.cs` printed 0, because 07-06 had not landed. **The private `RunProjections.StashStock` fallback was used.** It computes the checked sum of `Quantity` over items whose `Location` is a `RunInventory.StashCell` and whose `DefinitionId` matches ordinally. Food inside a container stored in the stash is excluded, which `CampView_StashReach_GatesStashValues` proves. 07-26 or 07-29 must replace it with `RunStash.StashQuantity` so that one authority remains (B-10). This is recorded in `.planning/WINDOWS.md`.

## Notes for consumers

- **07-09 and 07-25:** key audio and one-shot cues on `CampEvents.Id`, which is the event sequence.
- **07-13 and 07-24:**
  - Call `FoundationCoordinator.RequestRunCamp(true)` when the camp window or site panel opens, and `RequestRunCamp(false)` when it closes.
  - Read `Views["camp"]` from `ReadRunRender()`.
  - `AtMainBuilding` is the main-building signal. A `TargetId` present in the rows is in the actor's reach.
  - A host request does not survive the controller's death or new control. Reopen after respawn.
- **07-18:** format `People.Ordinal` with `FoundationCampCopy.SurvivorName`. The wire carries no display text.
- **07-07:**
  - Keep (Kind, TargetId) unique. Encode two keys in `TargetId` within 128 characters.
  - The capacity reader drives the four counts, which must be all null or all non-negative.
  - `SurvivorOrdinal` accepts only `survivor-` followed by at least two ASCII digits, value ≥ 1. Recruit IDs must use `D2` formatting.
- **07-06:**
  - camp-sell rows travel unchanged through `CampView`, with OutOfReach rows dropped.
  - No assertion in this plan hard-codes camp-sell as Unavailable.
- **07-11:** implement `RunCombatFixture.TriggerStructure`. It already has the fixture access guard and is reached from automation through `FixtureAction`.
- **07-27:** submit camp kinds through `phase06-action`. Use the `fixture-structure-attack` fixture action for structure attacks.
- **07-26:** measure the 100-survivor camp world against `MaximumParts` 2048, `MaximumRows` 262 144 and 32 768 B. A world above one message already travels as world parts; `CampWorld_SeededCamp_ReassemblesFromParts` splits a 601-plant world.
- **07-30:** rebind every changed C# file listed in key-files, the test project and `docs/code/engine-generated-spans.json`. `current-replay.cjs` and `ac08-bindings.cjs` were not run here.

## Plan-close verification

| Command | Revision | Invocation | Result |
|---|---|---|---|
| `node src/godot-game/tools/workspace-cleanup.cjs` | 35e1cf0 | n/a | 121.4 GiB free on the checkout drive, 12.9 GiB on the profile drive |
| `node src/godot-game/tools/game-tests/check.cjs --pr` | 35e1cf097a0f2523233b3f4f864b6269e8e2481e (clean) | `874cf11a-2bb4-4f53-a3a6-6fc678f11894` | exit 0. PASS 4/4: basic.strict-build, basic.repository, basic.pure and basic.headless all pass. `failures` is empty (77 315 ms) |
| `node src/godot-game/tools/game-tests/check.cjs --group phase06.headless` | 35e1cf097a0f2523233b3f4f864b6269e8e2481e (clean) | `bab7f277-ea32-4d85-be45-2401abf84de6` | exit 0. PASS 6/6: world, start, inventory, combat, lifecycle and lan-privacy all pass (53 385 ms) |

There are no pre-existing failures to name. `--pr` passed outright.

Per-task cadence:

- `check.cjs --case basic.strict-build` exited 0 after each task. Earlier failing runs were fixed before the commit; they failed on SCR0007, MA0006, MA0002, CA1861 and IDE0055.
- `--filter-class *Phase07CampWireTests` passed with nothing failed or skipped. The totals were 4 after Task 1, 11 after Task 2, 17 after Task 3 and 22 after Task 4.
- Phase 6 classes run during the tasks: `Phase06PublicationTests` passed 13/13 after Tasks 1, 3 and 4. `FoundationLanProtocolTests` passed 1/1 after Tasks 1 and 4. `Phase06FixtureTests` passed 9/9 after Tasks 3 and 4. `Phase06InventoryInteractionTests` passed 14/14 after Task 4.
- `check.cjs --tier 1` (`3673d770`) passed after the Task 3 edits, before that commit.

Known, not a `--pr` failure: R-67.positive, `SuppressionTests.Scan_ActualRepository_AcceptsExactPermissions`, is a verification case outside Tier 1. It fails on the stale `phase1-baseline-mtp` proof-project hash, at `EngineGeneratedTests.VerifyProducer`, after this plan's test-project link change. This is the same signature as WINDOWS entry 37, and 07-30 rebinds it. The other two `SuppressionTests` methods pass, including the linked-source equality check that the orchestrator amendment requires.

No game window opened. No rendered group, rule suite, edge census or binding chain ran.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Test correctness] Guest command revision check**
- **Found during:** Task 1.
- **Issue:** The behavior said the host revision is unchanged after one exchange. Every `Room.Exchange` calls `Host.Update`, which steps the session and raises the revision by one whether or not a command ran.
- **Fix:** The test checks three things:
  - the camp and inventory instances are unchanged;
  - the revision rose by exactly the exchange's one step;
  - the host-local and stale-control tests still assert an unchanged revision.
- **Files modified:** Phase07CampWireTests.cs.
- **Commit:** 00c0051.

**2. [Rule 3 - Blocking] Analyzer-driven shape**
- `Shape` and `Text` moved into the internal member group because of SCR0008.
- The public collection list in `FoundationProtocol` became a static field because of CA1861.
- Tests use a `ViewScope` tuple alias, because explicit types are required (IDE0008).
- **Commits:** 00c0051, 07c9485, 35e1cf0.

**3. [Rule 3 - Blocking] Guest death setup**
- **Issue:** `Kill` on a guest standing at the shared start position hit another survivor first.
- **Fix:** The death test moves the guest for 2 s first, as the delivered oversized-frames test does.
- **Commit:** 35e1cf0.

**4. [Rule 2 - Correctness] Extra checks beyond the listed mutations**
- `ValidCampScope` also rejects a negative `Price`, a negative food stock and duplicate food IDs.
- Tests also cover:
  - a missing `Foods` member;
  - a single non-null count;
  - Epoch 0;
  - an unknown People activity;
  - an unknown collection name.

### TDD note

Tasks 2 to 4 carry `tdd="true"` on an `execute` plan. As in 07-01, each task's tests were written with its implementation and committed in the same task commit. The hooked strict build rejects test code that does not compile, so there is no separate RED commit. This is recorded in `.planning/WINDOWS.md` as a deviation.

### Requirements credit

`requirements: [ECON-01, ECON-02]` are contributions only (A-19). Credit stays with 07-06, so `requirements-completed` is empty and REQUIREMENTS.md is not marked.

## Known Stubs

| File | Stub | Owner |
|---|---|---|
| src/godot-game/core/RunCombatFixture.cs | `TriggerStructure` returns Unavailable after the access guard (DEBUG only) | 07-11 |
| src/godot-game/core/RunProjections.Camp.cs | `StashStock` duplicates 07-06's stash quantity rule until `RunStash.StashQuantity` is the single authority | 07-26 / 07-29 |

The counts `Fireside`, `FiresideLimit`, `Population` and `PopulationCap` are null because the 07-01 capacity reader returns null until 07-07. This is by design.

## Threat surface

The plan's threat register covers every new surface:

- T-07-21: guest commands.
- T-07-22: spectators and stale controllers.
- T-07-23: stash disclosure.
- T-07-24: parsing.
- T-07-25: size.

This plan added no endpoint, file access or trust boundary beyond them.

## Cleanup

The results above were recorded first. Then `node src/godot-game/tools/workspace-cleanup.cjs --apply --path <entry>` deleted only the bulky `imported-game` payloads of this plan's two game-test runs:

- `.local/runs/game-tests/874cf11a-2bb4-4f53-a3a6-6fc678f11894/basic.headless/89c789a0-8bc7-418c-b92f-1dac8a87ad70/imported-game`
- `.local/runs/game-tests/bab7f277-ea32-4d85-be45-2401abf84de6/fe7d40be-7713-4dcc-9401-0237c863dd41/imported-game`

All reports, summaries, logs and the small strict-build and tier-1 runs stay until the phase ends.

## How to reproduce

From the worktree root `D:/GitWorktrees/KingdomZombies/kz-07-camp-economy-and-development` at 35e1cf0, with `PHASE1_ROOT` set to that root for direct DLL runs:

```
node src/godot-game/tools/workspace-cleanup.cjs
node src/godot-game/tools/game-tests/check.cjs --case basic.strict-build
dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class *Phase07CampWireTests
dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class *Phase06PublicationTests
dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class *Phase06FixtureTests
dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class *Phase06InventoryInteractionTests
dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class *FoundationLanProtocolTests
node src/godot-game/tools/game-tests/check.cjs --pr
node src/godot-game/tools/game-tests/check.cjs --group phase06.headless
```

## Self-Check: PASSED

All three created files and this summary exist. Commits 00c0051, 6003a6f, 07c9485 and 35e1cf0 are on HEAD. WINDOWS.md entries 38 (stub), 39 and 40 (deviations) record the open items.
