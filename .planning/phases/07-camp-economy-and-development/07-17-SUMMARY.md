---
phase: 07-camp-economy-and-development
plan: "17"
subsystem: camp-structures
tags: [csharp, godot, camp, structures, orders, frames, snapshot, projectiles]
requires:
  - phase: 07-01
    provides: "RunCampSites structure record, the single Order slot, RunCampActions seam, ApplyCampAction"
  - phase: 07-06
    provides: "RunCampPayment.Charge, Funds, CarriedMoney"
  - phase: 07-07
    provides: "RunCampPeople.CompletedMainTier and Counts, camp-recruit, Phase07RecruitTests helpers"
  - phase: 07-08
    provides: "Authored-camp helper (StartCamp), RunCampSites.Authored, authored sites"
  - phase: 07-09
    provides: "RunCampClock.Segments"
  - phase: 07-10
    provides: "RunCampSafety.Threatened and Interior, RunLocomotion.Trace(world), plain-session policy rule"
  - phase: 07-11
    provides: "camp-breach fixture and fixture-structure-attack"
  - phase: 07-12
    provides: "previous RunProjectiles and codec state"
provides:
  - "Priced camp-build command {Site, Price} that buys a tier-1 frame with a paid Construction order (D-12)"
  - "RunWorld.Defense.Maximum persisted as required nullable DefenseData.Maximum (B-10)"
  - "Order lifecycle in the sites tick: destruction ends, workers accrue, completion once at full health (B-16)"
  - "Hostile arrows hit every living defense; arrow tracing passes the world (B-11, 07-10 hand-off)"
  - "Main building as Structure main with a 600 of 600 Defense on authored starts"
  - "Edges E110 to E123"
affects: [07-20, 07-21, 07-22, 07-23, 07-24, 07-25, 07-26, 07-27]
actuals:
  tokens: 34400
  tasks: 4
  commits: 4
plan_head_before: 0a6b21f9952d443ff6c92ee75deb9155ead5784b
plan_head_after: 5d256822b9c9d0dfddb3672736c1c7c75dacd214
tech-stack:
  added: []
  patterns:
    - "Per-structure tick in ordinal ID order: Destroy then Accrue (Complete inside Accrue)"
    - "Shared BuildBlock status order for the handler and the eligibility rows"
    - "Plain-session snapshot seeding (Place, Body, Frame, Work) for tick-driven proofs"
key-files:
  created:
    - src/godot-game/tests/verification/Phase07OrderTests.cs
    - src/godot-game/tests/verification/Phase07StructureTests.cs
  modified:
    - src/godot-game/core/RunCampSites.cs
    - src/godot-game/core/RunCampActions.Build.cs
    - src/godot-game/core/RunWorld.cs
    - src/godot-game/core/RunSnapshotDocument.cs
    - src/godot-game/core/RunSnapshotCodec.cs
    - src/godot-game/core/RunProjectiles.cs
    - src/godot-game/core/FoundationSession.cs
    - src/godot-game/tests/verification/Phase07CampSeamTests.cs
    - src/godot-game/tests/verification/Phase07CampWireTests.cs
    - src/godot-game/tests/verification/Phase07WorldTests.cs
    - src/godot-game/tests/verification/Phase07CampFixtureTests.cs
key-decisions:
  - "Upgrade orders may keep a null WorkTotal in Validate (07-07's MainTier witnesses seed one); the tick never advances an order without WorkTotal"
  - "A dead Defense row with an order or a completed tier ends the order (OrderEnded, no refund) and drops CompletedTier to 0; only a dead never-completed frame loses its row"
  - "Defense gains only Maximum; kind, tiers and the order stay on the camp structure record with the same ID (B-10)"
  - "Phase07OrderTests.Authored builds the session directly with session ID combat so the Phase 6 controller, Join and Recruit helpers apply"
patterns-established:
  - "BuildBlock: OutOfReach, OrderInProgress, Destroyed, NotEligible, TierRequired, then Access; StaleQuote and Charge last"
requirements-completed: [BUILD-02, BUILD-03]
coverage:
  - id: D1
    description: "camp-build buys a frame at an unlocked site with one priced command; blocks charge nothing; concurrent builds commit one order"
    requirement: BUILD-03
    verification:
      - kind: unit
        ref: "src/godot-game/tests/verification/Phase07OrderTests.cs (BuildTracer, Build_*, BuildEligibility, E117 to E123)"
        status: pass
    human_judgment: false
  - id: D2
    description: "Defense maximum, frames at 25 %, order lifecycle, damageable frames and world-aware arrow tracing"
    requirement: BUILD-03
    verification:
      - kind: unit
        ref: "src/godot-game/tests/verification/Phase07StructureTests.cs (DefenseMaximum_*, ArrowTrace_*)"
        status: pass
    human_judgment: false
  - id: D3
    description: "Main building structure, three-tier progression from the completed main tier and fireside limits 8, 12, 16"
    requirement: BUILD-02
    verification:
      - kind: unit
        ref: "src/godot-game/tests/verification/Phase07StructureTests.cs (MainBuilding_*, MainCompletion_*, E110 to E116)"
        status: pass
    human_judgment: false
duration: 31min
completed: 2026-12-01
status: complete
---

# Phase 7 Plan 17: Structures, Tiers, Frames and Construction Orders Summary

**A player standing at an unlocked wall or tower site now buys a frame with one priced `camp-build` command. The frame starts at 25 % of the tier-1 maximum (62.5 of 250, 75 of 300), and hostile arrows can damage it. Unassigned workers' Building records accrue exact worker-seconds, with exterior sites working in daylight only. The order completes once at full destination health, or ends without refund when its frame is destroyed. Authored starts hold the main building as Structure `main` with a 600 of 600 Defense, and real main upgrades raise the fireside limit to 12 and 16. Edges E110 to E123 pass.**

## Performance

- **Duration:** about 31 min
- **Started:** 2026-12-01T18:17:17Z
- **Completed:** 2026-12-01T18:48Z
- **Tasks:** 4
- **Files modified:** 13 (2 created)

## Accomplishments

- `camp-build {Site, Price}` with strict terms checks reach, order, destruction, tier and unlocks in a fixed order, then StaleQuote. `RunCampPayment.Charge` runs last and charges the configured price. Frame, order, OrderAccepted and Payment commit in one candidate.
- `RunWorld.Defense` gains `Maximum`, persisted as the required nullable `DefenseData.Maximum`. The snapshot version stays 1.
- The sites tick runs the order lifecycle: destruction first, then accrual, then completion at full health.
- Hostile arrows hit every living defense, so frames and the main building take damage. Arrow tracing stops at portal faces, as movement already does.
- `SeedMain` gives authored starts the main building. Main tiers 2 and 3 completed through the tick raise the fireside limit (B-15 re-verified).

## Task Commits

1. **Task 1: priced camp-build, frame and paid order (tracer)**: `adfd040` (feat)
2. **Task 2: Defense maximum in the single health authority**: `5f76538` (feat)
3. **Task 3: order lifecycle, damageable frames, world-aware arrow tracing**: `65359ff` (feat)
4. **Task 4: main building structure, tiers and fireside, E110 to E116**: `5d25682` (feat)

## Delivered names and signatures

No symbol from "Artifacts this phase produces" was renamed. Additions are marked.

**RunCampSites (internal static):**

- `const int HighestTier = 3`; `const string MainId = "main"`.
- `RunCampDefinitions.StructureKind? KindOf(SiteKind kind)`.
- `RunCampDefinitions.StructureTier TierOf(RunDefinitions definitions, SiteKind kind, int tier)`. A clearing, or a tier outside 1 to 3, throws `RUN_CAMP_TIER`.
- `RunCampDefinitions.Site? SiteOf(RunDefinitions definitions, string id)`.
- `Structure? Find(State state, string id)`, `RunWorld.Defense? DefenseOf(RunWorld world, string id)` and `State WithStructure(State state, Structure structure)`.
- `long ReachSubunits(RunDefinitions definitions, RunWorld world, Structure structure)`:
  - DT-09 radius for walls and towers;
  - stash range × 1 000 for Main;
  - **addition:** the local range for a wall or tower ID that has no DT-09 site.
- `bool InReach(RunWorld world, RunDefinitions definitions, RunPopulation.Survivor survivor, Structure structure)`: inclusive Euclidean distance to (X, ground), checked long arithmetic.
- `RunCamp.Status TierRequirement(FoundationSession.RunPublication root, SiteKind kind, int tier)` and `RunCamp.Status Access(FoundationSession.RunPublication root, Structure structure)`.
- `decimal FrameHealth(RunDefinitions definitions, SiteKind kind, int tier)`.
- `(RunWorld world, State state) StartFrame(RunWorld world, State state, Structure structure, RunDefinitions definitions, OrderKind kind, int tier, int paid, decimal workTotal, long now)`:
  - Construction or Rebuild only; any other kind throws `RUN_CAMP_ORDER`;
  - replaces any Defense row with the same ID;
  - the frame's `maximum` is the destination tier maximum.
- `ImmutableArray<string> Contributors(RunCamp.Bundle candidate, RunDefinitions definitions, string targetId, RunCampPeople.ActivityKind kind, long x, long reachSubunits)`.
- `decimal WorkMilliseconds(RunCamp.Bundle candidate, RunCamp.Interval interval, long x)`.
- `(State state, RunWorld world) SeedMain(State state, RunWorld world, RunDefinitions definitions)`. It throws `RUN_CAMP_MAIN` when a Main structure or the `main` ID already exists.
- `Advance` holds the lifecycle. Private helpers: `Destroy`, `Accrue`, `Complete`, `ValidKind` and `Within`.
- `Rows` fills Maximum from the Defense row. **Addition:** `OrderRow(..., decimal? maximum = null)` takes an optional last parameter, so `RunCampTerritory.ClearingRows` stays untouched.

**camp-build request and outcomes:**

- Request: exactly `{"Site": string, "Price": integer}`, parsed into the private `BuildData`.
- Outcomes:
  - InvalidAction: bad JSON, an extra or duplicate member, a null member, a wrong type, or an invalid ID;
  - NotEligible: an unknown ID, a clearing, Main, or a living Defense row;
  - OutOfReach, OrderInProgress, Destroyed, TierRequired, TreesBlock, PortalBlocks, StaleQuote;
  - InsufficientMoney or Rejected from Charge;
  - Accepted.
- Eligibility: one `camp-build` row per Wall or Tower structure without a Defense row, in ordinal ID order. The status is BuildBlock, then Funds. The camp-upgrade, camp-repair and camp-rebuild rows stay single Unavailable stubs.

**Order units:**

- `WorkTotal` and `WorkDone` are worker-seconds: configuration worker-milliseconds ÷ 1000.
- Paid, TargetTier, WorkTotal and AcceptedAt are captured at acceptance.
- `Contributors` are the workers counted in the latest tick, and `Row.Workers` is their count.

## Order kind rules as implemented (`ORDER_KIND`, `STRUCTURE_DEFENSE`)

- **Construction:** TargetTier 1, CompletedTier 0, LastCompletedTier 0, WorkTotal set.
- **Upgrade:** CompletedTier ≥ 1 and TargetTier = CompletedTier + 1. **The Step 1 guard relaxed one rule: WorkTotal may be null.** `Phase07RecruitTests.MainTier` (07-07, not edited) seeds an Upgrade order with `WorkTotal: null`. The tick never accrues or completes an order without WorkTotal.
- **Rebuild:** CompletedTier 0, LastCompletedTier ≥ 1, TargetTier = LastCompletedTier, WorkTotal set.
- **Repair:** CompletedTier ≥ 1 and WorkTotal null.
- **Clearing:** never valid on a structure.
- **Main:** holds only Upgrade or Repair orders.
- **`STRUCTURE_DEFENSE`:** a Defense row with the structure's ID must have IsWall equal to (Kind == Wall). Structures without a Defense row stay valid.

## Scoped edits to earlier Phase 7 test classes

- **Phase07CampSeamTests (07-01):** `StubKinds` also excludes `camp-build`, and its summary now says the order tests own camp-build. No seam method used camp-build as a handler sample. The `camp-build` uses there go through `ApplyCampAction` with test-supplied prepare delegates. No seed broke a rule.
- **Phase07CampWireTests (07-05):**
  - Renamed to `CampCommand_GuestBuild_ReturnsCoreStatusFeedback`; it now expects `InvalidAction` for `{}`. The existing `before + 1` host-revision assertion still holds unchanged; it comes from the wire exchange.
  - `CampView_EligibilityRows_MirrorCoreWithoutOutOfReach` asserts only camp-clear as Unavailable.
- **Phase07WorldTests (07-08):** `AuthoredCamp_ProductionStart_SeedsSitesPortalsAndClearings` now checks three things. The sixteen-site and all-unbuilt expectations are scoped to non-Main structures. The Defense list is exactly `[main]`. The Unbuilt-rows check is scoped to non-Main rows.
- **Phase07CampFixtureTests (07-11):** `CampFixture_OrdinaryStart_HasNoFixtureState` now expects the Defense list to be exactly `[main]` instead of empty. No 07-11 arrow met the main Defense, so no target moved.

All four edits were needed only because camp-build stopped being a stub, or because authored starts now hold Structure and Defense `main`.

## Deviations from Plan

### Auto-fixed or adjusted

1. **[Rule 3 - Blocking] The `Authored` helper does not use `Phase07SafetyTests.Camp`.** That helper's session ID is `safety`. `Phase06DeathTests.Join`, `Phase06MeleeTests.Control` and `Phase07RecruitTests.Recruit` all use `combat`. `Phase07OrderTests.Authored` therefore constructs the same authored session directly with session ID `combat`.
2. **[Rule 3 - Body limit] InvalidAction cases moved to their own method.** They are in `Build_MalformedRequests_ReturnInvalidAction`, so that `Build_BlockedRequests_RejectWithoutCharge` stays under the 60-line limit. The method also covers null Site and null Price.
3. **[Rule 2] Upgrade with a null WorkTotal is accepted** (Step 1 guard; see the kind rules above).
4. **`OrderRow` gained an optional last parameter `maximum`** instead of an edit to RunCampTerritory.cs, which is outside this plan's files.
5. **Task 4 also edited Phase07OrderTests.cs.** It made `Others` internal for E111. The file is in the plan's `files_modified`.
6. **The eligibility proof uses three positions:**
   - −25 000 gives Accepted.
   - −21 000 gives InsufficientMoney: 25 money against the tower's 40.
   - −75 000 gives TreesBlock.
   - Every other row reads OutOfReach.
7. **[TDD note]** The tdd tasks committed their tests with the implementation, because the hooked strict build rejects test code that does not compile, as in 07-01 to 07-16. The arrow-trace RED was demonstrated by removing `world: current.World`: the trace proof failed, and passed again once the argument was restored. Recorded in `.planning/WINDOWS.md`.

**Scope check:** no edits to the files of 07-14, 07-15, 07-16 or 07-18.

## Plan-close verification

Tested revision: `5d256822b9c9d0dfddb3672736c1c7c75dacd214` (clean).

| Command | Invocation | Result |
|---|---|---|
| `node src/godot-game/tools/workspace-cleanup.cjs` | n/a | 119.0 GiB free on the checkout drive, 12.6 GiB on the profile drive |
| `node src/godot-game/tools/game-tests/check.cjs --pr` | `06ec0d39-df8d-426d-8f58-2c8eea8d037e` | Exit 0, PASS 4/4 (strict-build, repository, pure, headless). basic.pure: 575 passed, 0 failed, 0 skipped; `failures` empty, `clean: true` |
| `node src/godot-game/tools/game-tests/check.cjs --group phase06.headless` | `5b34c172-a454-459f-807a-c11869108c65` | Exit 0, PASS 6/6 |
| Task 4 partial edge census (`node -e ... edge-check.cjs 7`) | n/a | Exit 0. E110 to E123 are discovered; the remaining missing IDs belong to other plans |

Per-task cadence (test DLL with `PHASE1_ROOT` set; every run Failed 0, Skipped 0):

- **Task 1:**
  - Strict build `fb81d948-8da2-4b6c-9040-f6edfa037f28` PASS.
  - Order 5/5, CampSeam 21/21, CampWire 22/22, Population 8/8.
- **Task 2:**
  - Strict build `398adf7c-2d4e-4e04-852d-1a2241ec9d9f` PASS.
  - Structure 4/4, Order 5/5, Phase06Snapshot 8/8, Phase06World 6/6.
- **Task 3:**
  - Strict build `d5b02b8f-498e-4b43-bd33-e5a506aca14b` PASS.
  - Order 11/11, Structure 5/5, Phase06Bow 12/12, World 16/16, CampFixture 42/42, Wildlife 19/19, CampSeam 21/21, Roles 26/26.
  - The Trace node check exits 0.
- **Task 4:**
  - Strict build `25d30652-b1d7-41a9-ac5f-51843afc3ae1` PASS.
  - Structure 15/15, World 16/16, CampFixture 42/42, Population 8/8, Recruit 8/8, Phase06Load 7/7, Order 11/11.
  - Partial census exit 0.

All acceptance greps pass:

- RunCampActions.Build.cs: BuildData 1, `EventKind.OrderAccepted` 1, `RunCampPayment.Charge(` 1.
- RunCampSites.cs:
  - TierRequirement and Access 2, StartFrame ≥ 1, UnfinishedHealthFraction ≥ 1, ORDER_KIND ≥ 1;
  - OrderCompleted, OrderEnded, `RunCampClock.Segments(`, Contributors and MaximumWorkers each 1;
  - SeedMain 1, RUN_CAMP_MAIN 1;
  - the publishing-method grep prints 0.
- RunWorld.cs, RunSnapshotDocument.cs and RunSnapshotCodec.cs: the Maximum greps each print 1, and `private const int Version = 1;` is still there.
- RunProjectiles.cs: `defense is { Completed: true, Living: true }` prints 0.
- FoundationSession.cs: `RunCampSites.SeedMain(` 1, and `private static RunPublication FinishStep` is unchanged.
- Edge methods: Phase07OrderTests has 7 for E117 to E123, Phase07StructureTests has 7 for E110 to E116, and `CampCommand_GuestBuild_ReturnsCoreStatusFeedback` appears 1 time.

Known and not a `--pr` failure: R-67.positive (`SuppressionTests.Scan_ActualRepository_AcceptsExactPermissions`) is outside Tier 1 and was not run. 07-30 rebinds it. No game window opened, and no rendered group, rule suite, full census or binding chain ran.

## Cleanup

Evidence was recorded above first. Then `workspace-cleanup.cjs --apply --path` deleted the two `imported-game` payloads:

- `.local/runs/game-tests/06ec0d39-.../basic.headless/2d1a1f65-.../imported-game`;
- `.local/runs/game-tests/5b34c172-.../40ff0042-.../imported-game`.

Free space afterwards was 118.8 GiB. All reports are kept.

## Hand-offs to later plans (verbatim from the plan)

- **07-20 (upgrades, repair, rebuild; wave 6, next writer of RunCampSites.cs and RunCampActions.Build.cs).**
  - Purchases: build Upgrade on `TierRequirement(root, kind, CompletedTier + 1)` and the 07-01 order type. Build Rebuild with `StartFrame(..., OrderKind.Rebuild, tier: LastCompletedTier, paid, workTotal: RebuildWorkerMilliseconds / 1000, now)`.
  - Completion: this plan's lifecycle already completes Upgrade and Rebuild orders once with full destination health.
  - Destruction: it already ends any order, sets CompletedTier 0, keeps LastCompletedTier, and removes only never-completed frames.
  - Repair: add repair accrual in `Advance` with `Contributors(..., ActivityKind.Repairing, ...)` and 10 health per worker-second up to `Defense.Maximum`. Repair orders keep WorkTotal null (Validate).
  - Main: it holds only Upgrade or Repair, and its destruction sets CompletedTier 0, so the fireside limit and wall prerequisites fall with it. Block its repair and rebuild after destruction (AC-32).
  - Proofs: re-prove the B-15 fireside witnesses through a purchased main upgrade. Replace the three stub rows in `BuildEligibility`.
- **07-20 and 07-21 together (wave 6; orchestrator).** Both make stub kinds real. Both would edit `Phase07CampSeamTests.StubKinds`, and 07-21 also edits the camp-clear assertion in `Phase07CampWireTests`. The orchestrator must give those edits to one of the two plans or sequence them, because same-wave plans cannot share a file.
- **07-21 (clearing and unlocks).** Clearing orders on `RunCampTerritory.Clearing` use the same Order type with kind Clearing and WorkTotal from DT-10 clearing work. Accrue them with `RunCampSites.Contributors(..., ActivityKind.Clearing, ...)` and `WorkMilliseconds`. A cleared clearing unlocks its sites through `RunCampSites.Access`; prove E103 to E109 through camp-build eligibility rows (TreesBlock, then PortalBlocks or Accepted). Do not add a second unlock predicate.
- **07-22 (worker dispatch).** A worker counts only with an activity record of Kind Building (Repairing for repair, Clearing for clearing), TargetId the site, Reason null, the initial role, no lease, not threatened, and within `ReachSubunits` of the site (3 u walls and towers, 4 u main). Accrual caps at `Work.MaximumWorkers` by ordinal ID. Order and Contributors are the selector's input; Waiting is yours to fill. This plan's tick-driven tests run in plain sessions, so dispatch cannot change them.
- **07-23 (structural guards).** Towers guard only while their Defense is Completed and Living. Main attachments read the Main structure's CompletedTier 3 and the main Defense's health. Hostile arrows now test every living defense, and tower arrows (friendly) still skip defenses.
- **07-24 (site panel and Main building tab).** Submit camp-build as `{"Site", "Price"}`. A camp-build row present in the camp scope means the site is in reach. Show Frame rows with Health and Maximum.
- **07-25 (world presenters).** Sites rows carry State Frame, Completed and Destroyed, with Health and Maximum. A never-completed destroyed frame disappears (no ruin). Play AU-14 on OrderAccepted and OrderCompleted.
- **07-26 (coherence).** Maximum is stored on the Defense, and completion uses the current configuration's tier maximum. WorkTotal, Paid and TargetTier are captured at acceptance (AC-44). A changed maximum-health configuration with health above the new maximum is Phase 9's; record it, do not clamp. Guest projection of Sites rows is unproven here (B-18).
- **07-27 (headless scenarios).** Build at left.wall.1 by standing within 3 u and submitting camp-build. Damage frames and the main building with fixture-structure-attack (camp-breach reaches main). Step at most 1 s around completions.
- **07-14 (warriors, same wave; closed).** Guards read only `Defense.Id`, `Contact`, `IsWall`, `Completed` and `Living` for Defense rows keyed by a `SiteKind.Wall` site ID. Those semantics hold here:
  - a frame stays Completed false until its order completes;
  - an upgrading structure stays Completed true until the upgrade completes;
  - a destroyed completed wall keeps its Defense row (Living false);
  - only a dead frame that never completed loses its row;
  - the six-argument constructor is unchanged, so 07-14's wall seeding needs no adaptation.
  Building and Repairing activities target a site ID (07-18 convention).
- **07-07 (closed).** E054 and E056's seeded tier-2 and tier-3 witnesses are re-verified through a real completion by `MainCompletion_RealUpgrade_RaisesFiresideLimits` and E116.
- **07-11 (closed).** The main building is a fixture-structure-attack target (`MainBuilding_CampBreach_TakesStructureAttack`). The six-argument Defense constructor is unchanged, and Defense rows without a camp structure stay valid with Maximum null.

**Additional hand-off notes from execution:**

- **07-20, 07-22 and 07-26:** an Upgrade order with a null WorkTotal passes Validate (07-07's seed) but never advances. 07-20's purchased upgrades must capture WorkTotal.
- **Every later test writer:** `Phase07OrderTests` exposes these plain-session seeders:
  - `Plain`, `Authored` and `Relative`;
  - `Place`, `Body`, `Frame`, `OrderJson` and `Work`;
  - `Shoot`, `OrderEvents`, `Others`, `Crew` and `Build`.
  `Phase07StructureTests.Archer` arms a hostile archer.

## Known Stubs

None. The camp-upgrade, camp-repair and camp-rebuild handlers and rows stay 07-01 stubs on purpose. 07-20 owns them.

## Threat Flags

None. The plan's threat register covers T-07-81 to T-07-85:

- strict BuildData;
- reach first, with the lease actor as payer;
- the receipt fence and OrderInProgress (E122, E123);
- DefenseData.Maximum, ORDER_KIND and STRUCTURE_DEFENSE validation;
- destruction before accrual, and no publishing in the tick (grep 0).

## Self-Check: PASSED

- The two created test files exist, and the 11 modified files are committed.
- Commits `adfd040`, `5f76538`, `65359ff` and `5d25682` are ancestors of HEAD.
