---
phase: 07-camp-economy-and-development
plan: "01"
subsystem: core
tags: [csharp, run-publication, camp, snapshot, receipts, tier-1]

requires:
  - phase: 06-survivors-inventory-and-combat
    provides: "FoundationSession single writer, RunPublication, the strict Version 1 run snapshot codec and the ConsumeFood receipt pattern"
provides:
  - "Immutable RunCamp aggregate on every RunPublication, with its one-shot event journal, Status vocabulary (23 codes) and ActionKinds (8)"
  - "A single static camp tick in FinishStep in the fixed order clock, territory, sites, resources, guards, people; camp reconcile on every publish"
  - "Receipt-fenced FoundationSession.ApplyCampAction and PublishCamp; RunCampActions.Submit router with Unavailable handler and eligibility stubs"
  - "Required Camp and CampReceipts snapshot members at Version 1, validated by RunCamp.Validate and the CAMP_RECEIPT check"
  - "Pre-declared section files RunCampClock, RunCampTerritory, RunCampSites, RunCampPeople, RunCampResources, RunCampGuards with schemas, rows and validators"
  - "MovementControl NPC hook: unleased survivors walk on the people intent table"
affects: [07-02, 07-05, 07-06, 07-07, 07-08, 07-09, 07-10, 07-12, 07-16, 07-17, 07-19, 07-20, 07-21, 07-22, 07-23, 07-26]

actuals:
  tokens: 31200
  tasks: 4
  commits: 4
plan_head_before: 78ddf42b3c633a0f174fa8deecaf3a770cb907c9
plan_head_after: fd674319195f80f8bdd1a5f8a3b24c565ca7bca7

tech-stack:
  added: []
  patterns:
    - "Camp sections: static class with a nested immutable State, Initial, an identity Advance(Bundle, Interval) and Reconcile, Data, Capture (ordinal ID order), Restore, Validate(root, state) and row builders"
    - "Camp commands: a pure prepare delegate returns RunCamp.Prepared; only ApplyCampAction commits, through PublishCamp and TryPublish(camp:)"
    - "Snapshot rejection codes RUN_SNAPSHOT_CAMP_* through RunCamp.Require"

key-files:
  created:
    - src/godot-game/core/RunCamp.cs
    - src/godot-game/core/RunCampClock.cs
    - src/godot-game/core/RunCampTerritory.cs
    - src/godot-game/core/RunCampSites.cs
    - src/godot-game/core/RunCampPeople.cs
    - src/godot-game/core/RunCampResources.cs
    - src/godot-game/core/RunCampGuards.cs
    - src/godot-game/core/RunCampActions.cs
    - src/godot-game/core/RunCampActions.Economy.cs
    - src/godot-game/core/RunCampActions.Build.cs
    - src/godot-game/core/RunCampActions.Clear.cs
    - src/godot-game/tests/verification/Phase07CampSeamTests.cs
  modified:
    - src/godot-game/core/FoundationSession.cs
    - src/godot-game/core/RunSnapshotDocument.cs
    - src/godot-game/core/RunSnapshotCodec.cs

key-decisions:
  - "Run snapshot Version stays 1 with required Camp and CampReceipts members; Phase06_E122 keeps rejecting Version 2 (research A1)"
  - "Camp receipts are keyed by binding with (generation, sequence, kind, status); same sequence and kind replays, anything older or mismatched is StaleRequest, and access, kind and sequence failures record no receipt"
  - "Activity cargo and reservations hold long inventory item IDs, the RunInventory identity type"
  - "The camp tick is static inside FinishStep and returns a Bundle; a changed tick inventory must pass ValidInventory or the step throws RUN_CAMP_INVENTORY"

patterns-established:
  - "Feature plans edit only their section and action partial files; FoundationSession, RunSnapshotDocument, RunSnapshotCodec and RunCamp stay seam-owned"

requirements-completed: []

coverage:
  - id: D1
    description: "Every publication carries one RunCamp; one tick per Step without publishing; event retention and cap"
    requirement: "ECON-01"
    verification:
      - kind: unit
        ref: "Phase07CampSeamTests#CampSeam_EveryPublication_CarriesTheCamp, CampSeam_Step_TicksOnceAndExpiresOldEvents"
        status: pass
    human_judgment: false
  - id: D2
    description: "Receipt-fenced camp commands commit at most once and change nothing when rejected"
    requirement: "BUILD-03"
    verification:
      - kind: unit
        ref: "Phase07CampSeamTests#CampSeam_RepeatedCommand_CommitsOnceAndReplaysItsReceipt, CampSeam_StaleOrForeignRequests_ChangeNothing, CampSeam_RejectedOrInvalidCandidates_ChangeNothing"
        status: pass
    human_judgment: false
  - id: D3
    description: "Camp data and receipts round-trip byte for byte through the Version 1 snapshot; malformed data rejects atomically"
    verification:
      - kind: unit
        ref: "Phase07CampSeamTests#CampSeam_SnapshotRoundTrip_KeepsCampAndReceipts, CampSeam_MalformedCampData_RejectsAtomically, CampSeam_Malformed*"
        status: pass
    human_judgment: false
  - id: D4
    description: "Six camp sections with schemas, rows and validators; NPC intents move only unleased survivors"
    verification:
      - kind: unit
        ref: "Phase07CampSeamTests#CampSeam_CampIntent_MovesOnlyUnleasedSurvivors and the section tests"
        status: pass
    human_judgment: false
  - id: D5
    description: "RunCampActions routes all eight kinds to Unavailable stubs through the real session"
    verification:
      - kind: unit
        ref: "Phase07CampSeamTests#CampSeam_EveryActionKind_ReportsUnavailableWithoutEffect, CampSeam_InvalidSubmissions_RecordNothing"
        status: pass
    human_judgment: false

duration: 30min
completed: 2026-12-01
status: complete
---

# Phase 7 Plan 01: Camp Root Seam Summary

**An immutable `RunCamp` now rides on every `RunPublication`. It ticks once per `Step` inside the static `FinishStep`, commits commands once through the receipt-fenced `ApplyCampAction`, and round-trips through the strict Version 1 snapshot. Six pre-declared section files and an eight-kind action router let later feature plans add behavior without touching the session, document or codec hubs.**

## Performance

- **Duration:** about 30 min (10:17Z to 10:47Z, 2026-12-01)
- **Tasks:** 4 of 4
- **Files:** 12 created, 3 modified (2754 insertions, 17 deletions)

## Step 0 baseline (A-06 part b)

This is the baseline record that every later `--pr` gate in Phase 7 compares against.

- **Free space before the run:** 122.7 GiB on the checkout drive (D:) and 12.9 GiB on the profile drive (C:), per `node src/godot-game/tools/workspace-cleanup.cjs`.
- **Revision:** `78ddf42b3c633a0f174fa8deecaf3a770cb907c9`.
- **`git log --oneline origin/dev..HEAD -- src/`:** empty after `git fetch origin dev`. The baseline is the starting revision and contains no Phase 7 code.
- **Command:** `node src/godot-game/tools/game-tests/check.cjs --pr`.
- **Invocation:** `d9838c4d-73b6-4f20-82e1-cb39604b3e64`, clean tree, 74 150 ms.
- **Exit status:** 0, `PASS 4/4 objective checks`.
- **Cases:**

  | Case | Outcome |
  |---|---|
  | basic.strict-build | pass |
  | basic.repository | pass |
  | basic.pure | pass |
  | basic.headless | pass |

- **Failing cases or tests:** none failed. The `failures` list is empty, so there is no pre-existing failure.

## Plan-close verification

| Command | Revision | Invocation | Result |
|---|---|---|---|
| `node src/godot-game/tools/workspace-cleanup.cjs` | fd67431 | n/a | 122.7 GiB on the checkout drive, 12.9 GiB on the profile drive |
| `node src/godot-game/tools/game-tests/check.cjs --pr` | fd674319195f80f8bdd1a5f8a3b24c565ca7bca7 | `fbe23bfc-dd00-4f7f-bf98-569f5e7dc150` | exit 0. PASS 4/4: basic.strict-build pass, basic.repository pass, basic.pure pass, basic.headless pass. No failures (75 586 ms) |
| `node src/godot-game/tools/game-tests/check.cjs --group phase06.headless` | fd674319195f80f8bdd1a5f8a3b24c565ca7bca7 | `f7ff77fb-646d-447e-8d77-dce2457bcc88` | exit 0. PASS 6/6: world, start, inventory, combat, lifecycle and lan-privacy all pass (50 596 ms) |

Per-task cadence, rerun after every task:

- `node src/godot-game/tools/game-tests/check.cjs --case basic.strict-build` exited 0 after each task.
- `dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class *Phase07CampSeamTests` passed every time with nothing failed or skipped. The totals grew as tests were added: 8 after Task 1, 12 after Task 2, 17 after Task 3 and 21 after Task 4.
- Task 1 also ran `--filter-class *Phase06SnapshotTests`: 8/8 passed, including Phase06_E122.
- The Task 3 tick-order `node -e` check exited 0.
- The tracer gate after Task 1 re-ran the automated `<verify>` checks, and they passed.

No game window was opened. No rendered group, rule suite, edge census or binding chain ran.

## Draft pull request (A-14)

- `git push -u origin feature/07-camp-economy-and-development` created the remote branch.
- `gh pr list --head feature/07-camp-economy-and-development --state open` found no open pull request, so a new draft was opened: **https://github.com/Sebreiro/kingdom-zombies-game/pull/18** (draft, base `dev`).
- The body was written to `.local/temp/phase07-pr.md` (ignored). It covers the scope, the branch, the worktree path, completed and pending verification, and a How to reproduce section. It ends with the attribution line.

## Accomplishments

- **Task 1, tracer (8056295):**
  - `RunPublication.Camp` is set at all four construction sites. The ctor uses `RunCamp.Initial(definitions, fixtureMode ?? sessionId)`.
  - `TryPublish(camp:)` passes `camp ?? current.Camp` through `RunCamp.Reconcile` after `RunSuccession.Settle`.
  - The static `FinishStep` calls `AdvanceCamp`, which calls `RunCamp.Advance` exactly once.
  - `MovementControl` gives unleased survivors `Camp.IntentFor`.
  - Commands commit through `_campRequests`, `ApplyCampAction`, `CommitCamp` and `PublishCamp`. The receipts are captured, installed, removed with their participant and cleared on `Close`.
  - The snapshot gains `Camp`, `CampReceipts` and `CampReceiptData`. The codec gains `Capture(..., campReceipts)`, a `RunCamp.Restore` call in `Decode`, a `RunCamp.Validate` call in `ValidateRun`, and the `CAMP_RECEIPT` check.
- **Task 2 (2a8df77):** `RunCampClock` (with `HeaderRow`), `RunCampTerritory` (portals, clearings, `PortalRows`, `ClearingRows`) and `RunCampSites` (the single `Structure` and `Order` records, `ValidOrder`, and `Rows` built from `RunWorld.Defense`).
- **Task 3 (1f05f66):**
  - `RunCampPeople`: the activity, intent and reservation records, `NextRecruitOrdinal = SurvivorCount + 1`, `IntentFor`, `Rows`, and `Capacity`, which returns null.
  - `RunCampResources`: plants, animals, a separate FNV-1a wildlife seed over `camp.wildlife:` + session key, the pinned runtime contract, and the `RefillPlants` and `IntroduceWildlife` dawn hooks.
  - `RunCampGuards`: archer slots.
  - The tick now runs in its full fixed order.
- **Task 4 (fd67431):**
  - `RunCampActions.Submit` returns InvalidAction for a non-object request and records no receipt.
  - An ordinal `Dispatch` routes each kind to the Economy, Build and Clear partials.
  - Also added: the strict `_strict` options with a `Parse<T>` helper, the `Eligibility` rows and `Eligibilities`.

## Delivered names that later plans consume

- **RunCamp:**
  - Constants: `EventRetentionMilliseconds` = 10 000 and `MaximumEvents` = 256.
  - Members: `Events`, `NextEventSequence`, `WithEvent(kind, at, subject)`, `EventKind` (11 kinds) and `Status` (23 codes).
  - Action kinds, in order: `ActionKinds` = `camp-recruit`, `camp-role`, `camp-sell`, `camp-build`, `camp-upgrade`, `camp-repair`, `camp-rebuild`, `camp-clear`.
  - Records: `Candidate(camp, population?, inventory?, world?)`, `Prepared(status, candidate?)`, `Interval(previous, now, definitions)` and `Bundle(camp, population, inventory, world, combat)` with `WithCamp` and `WithInventory`.
  - Lifecycle: `Advance`, `Reconcile`, `IntentFor`, `Initial`, `Data`, `Capture`, `Restore` and `Validate`.
  - Helpers: `Require` (throws `RUN_SNAPSHOT_CAMP_*`), `ValidId` and `ValidX`.
  - Section copy helpers: `WithClock`, `WithTerritory`, `WithSites`, `WithPeople`, `WithResources` and `WithGuards`.
- **Sections:**
  - `RunCampClock.State(Day, Night, PhaseStartedAt, PhaseEndsAt?, Processed)` and `Header(camp)` returning `HeaderRow`.
  - `RunCampSites`:
    - Enums: `Side`, `SiteKind`, `SiteState`, `OrderKind` and `Waiting`.
    - Records: `Order(Kind, TargetTier, Paid, WorkTotal?, WorkDone, Contributors, AcceptedAt)` and `Structure(Id, Kind, Side, X, CompletedTier, LastCompletedTier, Order?)`.
    - Members: `ValidOrder`, `CaptureOrder`, `RestoreOrder`, `Rows(root)`, `OrderRow(...)` and the full 14-field `Row`.
  - `RunCampTerritory`: `Portal`, `Clearing`, `PortalRow`, `PortalRows` and `ClearingRows`.
  - `RunCampPeople`:
    - Enums: `ActivityKind` (19 kinds) and `Interruption`.
    - Records: `Activity(SurvivorId, Kind, TargetId?, Stage, Reason?, Cargo: long[], DecidedAt?)`, `Intent(SurvivorId, Direction)` and `Reservation(ItemId: long, SurvivorId, Quantity)`.
    - Members: `NextRecruitOrdinal`, `IntentFor`, `Rows(root)` returning `Row(SurvivorId, Role, Activity, TargetId?, Reason?, AtMainBuilding, ControllerSlot?)`, and `Capacity(root)` returning `Limits?`.
  - `RunCampResources`: `Plant`, `Animal`, `WildlifeSeed`, `WildlifeDraw`, `RefillPlants(candidate, day)`, `IntroduceWildlife(candidate, day)`, `PlantRows` and `WildlifeRows`.
  - `RunCampGuards`: `Slot(Id, StructureId, ReadyAt, TargetId?)` and `Rows(root)` returning `GuardRow`.
- **Session entry:** `(RunCamp.Status status, bool replayed) FoundationSession.ApplyCampAction(RunItemActions.Controller controller, long sequence, string kind, Func<RunPublication, RunPopulation.Survivor, RunCamp.Prepared> prepare)`.
- **Router entry:** `(RunCamp.Status status, bool replayed) RunCampActions.Submit(FoundationSession session, RunItemActions.Controller controller, long sequence, string kind, JsonElement request)`. It is the entry 07-05 calls from `RunProjections.Dispatch`.
- **Handler signature:** `private static RunCamp.Prepared X(FoundationSession.RunPublication current, RunPopulation.Survivor actor, JsonElement request)`. The stubs are `Recruit`, `ChangeRole`, `Sell`, `Build`, `Upgrade`, `Repair`, `Rebuild` and `Clear`.
- **Eligibility stubs:** `EconomyEligibility`, `BuildEligibility` and `ClearEligibility`.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Type correctness] Inventory item IDs are long**
- **Found during:** Task 3.
- **Issue:** The plan typed `Activity.Cargo` as `ImmutableArray<string>` and `Reservation.ItemId` as `string`. `RunInventory.Item.Id` is `long`, and validation must look items up with `Inventory.Find(itemId)`.
- **Fix:** Cargo is `ImmutableArray<long>` and `Reservation.ItemId` is `long`, in both the records and the Data DTOs.
- **Files modified:** RunCampPeople.cs.
- **Commit:** 1f05f66.

**2. [Rule 3 - Blocking] Row records renamed where they clashed with their builder**
- **Found during:** Tasks 2 and 3.
- **Issue:** C# does not allow a nested type and a method of the same name in one class.
- **Fix:** The clock header record is `RunCampClock.HeaderRow`, built by `Header(RunCamp camp)`. The capacity record is `RunCampPeople.Limits`, returned by `Capacity(root)`. `Limits` is internal rather than private, because an internal method returns it.
- **Files modified:** RunCampClock.cs, RunCampPeople.cs.
- **Commits:** 2a8df77, 1f05f66.

**3. [Rule 3 - Blocking] Analyzer-driven shape adjustments**
- **Issue:** The strict analyzers flag unused parameters, members that could be static, member order, object-initializer layout and other style rules.
- **Fix:**
  - Identity section methods and stubs use `ArgumentNullException.ThrowIfNull` on their unused inputs.
  - Task 1's transitional `IntentFor` used `_ = this` until Task 3 delegated it to the people table.
  - Handlers share a `NotImplemented` helper.
  - `RunCampActions` gained an internal `Parse<T>` helper so that the strict options are used.
  - `RunCampSites.OrderRow` builds the full 14-parameter `Row`, which `ClearingRows` reuses.
- **Commits:** all four.

**4. [Rule 2 - Correctness] Extra validation**
- Order contributors must be distinct, non-hostile survivors.
- A structure's Kind must not be Clearing.
- Every position must be within the codec's ±1 000 000 000 bound.
- `CampReceipts` binding IDs must be unique.

### TDD note

Tasks 2 to 4 carry `tdd="true"` on an `execute` plan. Each task's tests were written alongside its implementation and committed in the same task commit. There is no separate RED commit, because every commit passes through the hooked strict build, which rejects tests that do not compile. This is recorded in `.planning/WINDOWS.md` as a deviation.

### Requirements credit

The plan's `requirements: [ECON-01, BUILD-03]` are contributions only (A-19). Credit stays with the owners 07-06 and 07-17, so `requirements-completed` is empty and REQUIREMENTS.md is not marked complete for them.

## Known Stubs

All of these are intentional seams that the plan pre-declares, and each names its owner:

| File | Stub | Owner |
|---|---|---|
| src/godot-game/core/RunCampActions.Economy.cs | `Recruit` and `ChangeRole` return Unavailable | 07-07 |
| src/godot-game/core/RunCampActions.Economy.cs | `Sell` returns Unavailable | 07-06 |
| src/godot-game/core/RunCampActions.Economy.cs | `EconomyEligibility` returns Unavailable rows | 07-06, 07-07 |
| src/godot-game/core/RunCampActions.Build.cs | `Build` and `BuildEligibility` | 07-17 |
| src/godot-game/core/RunCampActions.Build.cs | `Upgrade`, `Repair` and `Rebuild` | 07-20 |
| src/godot-game/core/RunCampActions.Clear.cs | `Clear` and `ClearEligibility` | 07-21 |
| src/godot-game/core/RunCamp*.cs | Every section `Advance` and `Reconcile` returns its input unchanged | Each section's owner plan |
| src/godot-game/core/RunCampResources.cs | `RefillPlants` and `IntroduceWildlife` return the candidate unchanged | 07-16, 07-12 (called by 07-09) |
| src/godot-game/core/RunCampPeople.cs | `Capacity` returns null | 07-07 |

The handler stubs are recorded in `.planning/WINDOWS.md` as one stub entry.

## Threat surface

The plan's threat model covers the new surfaces (T-07-01 to T-07-05). `ApplyCampAction` checks access, kind and sequence before any handler runs. Snapshot camp data is validated before it is installed. The tick is static and validates inventory. No other network endpoint, file access or trust boundary was added.

## Cleanup

Results were recorded above first. Then `node src/godot-game/tools/workspace-cleanup.cjs --apply --path <entry>` deleted only the bulky `imported-game` payload of this plan's three game-test runs:

- `.local/runs/game-tests/d9838c4d-73b6-4f20-82e1-cb39604b3e64/basic.headless/c2202b65-2610-4cbd-b1dd-0666d6751f39/imported-game`
- `.local/runs/game-tests/fbe23bfc-dd00-4f7f-bf98-569f5e7dc150/basic.headless/1b054913-bb29-4385-acc3-cec440485203/imported-game`
- `.local/runs/game-tests/f7ff77fb-646d-447e-8d77-dce2457bcc88/bb0cb532-9fee-4b4d-80e8-20a17e87661b/imported-game`

All reports, summaries, logs and the small strict-build runs stay until the phase ends.

## How to reproduce

From the worktree root `D:/GitWorktrees/KingdomZombies/kz-07-camp-economy-and-development` at fd67431:

```
node src/godot-game/tools/workspace-cleanup.cjs
node src/godot-game/tools/game-tests/check.cjs --case basic.strict-build
dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class *Phase07CampSeamTests
dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class *Phase06SnapshotTests
node src/godot-game/tools/game-tests/check.cjs --pr
node src/godot-game/tools/game-tests/check.cjs --group phase06.headless
```

## Self-Check: PASSED

All 12 created files exist, and commits 8056295, 2a8df77, 1f05f66 and fd67431 are on HEAD.
