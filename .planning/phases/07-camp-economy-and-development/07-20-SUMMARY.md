---
phase: 07-camp-economy-and-development
plan: "20"
subsystem: camp-structures
tags: [csharp, godot, camp, structures, orders, upgrade, repair, rebuild, payment, tier-1]
status: complete
requires:
  - phase: 07-17
    provides: "Structure record and order lifecycle (Destroy, Accrue, Complete), BuildData, StartFrame, TierRequirement, Access, Contributors, WorkMilliseconds, Defense.Maximum, Phase07OrderTests seeders"
  - phase: 07-07
    provides: "RunCampPeople.CompletedMainTier and Counts (FiresideLimit 8/12/16), Phase07RecruitTests Fund, Place, MainTier, Grow, Recruit"
  - phase: 07-10
    provides: "RunCampSafety.Threatened and Interior, Phase07SafetyTests.Seed and Threat"
  - phase: 07-06
    provides: "RunCampPayment.Charge and Funds"
provides:
  - "camp-upgrade, camp-repair and camp-rebuild priced commands {Site, Price} with current-state blocks and Charge last (D-12)"
  - "Repair accrual and closure in the sites tick (AccrueRepair, CloseRepair): 10 health per counted worker-second up to Defense.Maximum, one OrderCompleted, no money path"
  - "Per-structure camp-upgrade, camp-repair and camp-rebuild eligibility rows; no stub row left in RunCampActions.Build.cs"
  - "Destroyed public Sites rows report Tier = LastCompletedTier"
  - "Edges E124 to E138 and E167"
affects: [07-21, 07-22, 07-23, 07-24, 07-25, 07-26, 07-27]
actuals:
  tokens: 33300
  tasks: 4
  commits: 4
plan_head_before: 9adccdeeaaf4c1918b92b9a64c89e1dc3531a447
plan_head_after: c2090c06d4bc3705e791117d551b39ffba2e3d88
tech-stack:
  added: []
  patterns:
    - "One Purchase helper for every care purchase: new Sites section, OrderAccepted, optional world, then Charge for the configured price"
    - "Shared Block helpers decide both the handler status and the eligibility row status (Funds applied last on Accepted rows with a price)"
    - "Repair is a full-health target: the tick reads Defense.Maximum each step and closes at it"
key-files:
  created:
    - src/godot-game/tests/verification/Phase07RepairTests.cs
    - src/godot-game/tests/verification/Phase07UpgradeTests.cs
    - src/godot-game/tests/verification/Phase07RebuildTests.cs
  modified:
    - src/godot-game/core/RunCampActions.Build.cs
    - src/godot-game/core/RunCampSites.cs
    - src/godot-game/tests/verification/Phase07CampSeamTests.cs
    - src/godot-game/tests/verification/Phase07OrderTests.cs
key-decisions:
  - "Repair needs a living, completed Defense with Maximum set and CompletedTier at least 1; WorkDone counts the worker-seconds actually worked and Contributors the counted workers (07-22 amendment)"
  - "A repair order on a structure whose Defense is already at Maximum closes in the next tick with one OrderCompleted (only reachable by seeding; FullHealth blocks the purchase)"
  - "RebuildBlock checks TierRequirement for the last completed tier and then Access, so a rebuild never exceeds the completed main tier and still obeys the DT-09 tree and portal unlocks"
  - "Destroyed public Sites rows report LastCompletedTier as Tier; frames keep Tier 0 with OrderTier the target"
patterns-established:
  - "Phase07RepairTests holds the structure-care seeders (Completed, Destroyed, Seat, Body, Locate, Worker, Crew, Purse) and purchase helpers (Buy, Refused, Malformed, Rows, Mirror, Archer, Fire, Run, Count, Line, Health)"
requirements-completed: [BUILD-04, BUILD-05, BUILD-06]
coverage:
  - id: D1
    description: "Flat-fee repair to full health with worker accrual, closure once, no top-up, survival of damage, workless waits, buyer death and disconnection"
    requirement: BUILD-05
    verification:
      - kind: unit
        ref: "src/godot-game/tests/verification/Phase07RepairTests.cs (RepairTracer, Repair_*, RepairEligibility, E128 to E131, E167)"
        status: pass
    human_judgment: false
  - id: D2
    description: "Upgrades keep the old tier at actual health until full-health completion; purchased main tiers raise the fireside limit"
    requirement: BUILD-04
    verification:
      - kind: unit
        ref: "src/godot-game/tests/verification/Phase07UpgradeTests.cs (Upgrade_*, UpgradeEligibility, MainUpgrade_PurchasedTiers_RaiseFiresideLimits, E124 to E127)"
        status: pass
    human_judgment: false
  - id: D3
    description: "Rebuild of destroyed walls and towers at the last completed tier; inner walls keep the border; destroyed main never revived"
    requirement: BUILD-06
    verification:
      - kind: unit
        ref: "src/godot-game/tests/verification/Phase07RebuildTests.cs (Rebuild_*, RebuildEligibility, DestroyedRow_PublicTier, E132 to E138) and Phase07RepairTests.MainDestruction_UpgradingMain_EndsWorkWithoutRevival"
        status: pass
    human_judgment: false
duration: 26min
completed: 2026-12-01
---

# Phase 7 Plan 20: Upgrades, Flat-Fee Repair and Rebuilding Summary

**Upgrades, repairs and rebuilds are now one priced button each. A player at a completed structure buys the next tier or a repair, and at a ruin buys a rebuild at its last completed tier. An upgrade keeps the old tier working at its actual health until workers finish, then restores full new-tier health once. A repair costs one flat fee (main 50/150/400, walls 10/40/110, towers 20/65/155). Workers then restore 10 health per worker-second up to Defense.Maximum, damage taken during the order is covered, and the order closes once. A rebuild starts a quarter-health frame at the last completed tier. Destruction ends any order without refund, and a destroyed main building can be neither repaired nor rebuilt. Edges E124 to E138 and E167 pass.**

## Performance

- **Duration:** about 26 min
- **Started:** 2026-12-01T20:23:54Z
- **Completed:** 2026-12-01T20:49:38Z
- **Tasks:** 4
- **Files modified:** 7 (3 created)

## Accomplishments

- `camp-repair`, `camp-upgrade` and `camp-rebuild` parse the strict `BuildData` `{Site, Price}`. Each evaluates its Block helper on the current root, then compares the configured price (StaleQuote). `RunCampPayment.Charge` runs last for the configured amount.
- `AccrueRepair` runs in `RunCampSites.Advance` after 07-17's `Destroy` and `Accrue`. A destruction committed in the step always ends the order first.
- `BuildEligibility` returns camp-build, camp-upgrade, camp-repair and camp-rebuild rows per structure; the three stub rows are gone.
- `Rows` projects Destroyed rows at `LastCompletedTier`.

## Task Commits

1. **Task 1: tracer flat-fee camp-repair, accrual and closure:** `0f32505` (feat)
2. **Task 2: camp-upgrade, E124 to E127, purchased main tiers:** `56419e9` (feat)
3. **Task 3: camp-rebuild, Destroyed-row tier, E132 to E138:** `082f340` (feat)
4. **Task 4: repair edges E128 to E131, E167, main destruction:** `c2090c0` (test)

## Delivered names and signatures

No symbol from "Artifacts this phase produces" was renamed. The additions are listed below.

**RunCampActions.Build.cs (all private static):**

- `RunCamp.Prepared Purchase(FoundationSession.RunPublication current, RunPopulation.Survivor actor, RunCampSites.State sites, RunWorld? world, string structureId, int price)`.
- `RunCamp.Status UpgradeBlock(root, actor, structure)`, in this order:
  1. OutOfReach;
  2. OrderInProgress;
  3. NotEligible when there is no Defense;
  4. Destroyed;
  5. NotEligible when the Defense is not Completed or CompletedTier < 1;
  6. otherwise `TierRequirement(root, Kind, CompletedTier + 1)`, which gives HighestTier, TierRequired or Accepted.
- `RunCamp.Status RepairBlock(root, actor, structure)`, in this order:
  1. OutOfReach;
  2. OrderInProgress;
  3. NotEligible when there is no Defense;
  4. Destroyed;
  5. NotEligible when the Defense is not Completed, CompletedTier < 1 or Maximum is null;
  6. FullHealth when Health ≥ Maximum;
  7. otherwise Accepted.
- `RunCamp.Status RebuildBlock(root, actor, structure)`, in this order:
  1. OutOfReach;
  2. OrderInProgress;
  3. NotEligible for Main, for a Defense that is absent or living, or for CompletedTier > 0 or LastCompletedTier < 1;
  4. `TierRequirement(root, Kind, LastCompletedTier)`;
  5. `Access(root, structure)`, which gives TreesBlock or PortalBlocks.
- `ImmutableArray<Eligibility> UpgradeRows / RepairRows / RebuildRows(root, actor)`.
- **Additions:** `IEnumerable<Structure> Serviced(root)` (a living, completed Defense with CompletedTier ≥ 1, in ordinal order) and `RunCamp.Status Funded(root, actor, status, int? price)`.

**RunCampSites.cs:**

- `private static RunCamp.Bundle AccrueRepair(RunCamp.Bundle candidate, RunCamp.Interval interval, string id)`.
- **Addition:** `private static RunCamp.Bundle CloseRepair(candidate, interval, Structure structure, RunWorld.Defense defense)`.
- `Rows` gained an XML summary.
- The `Order` record gained an XML summary that documents the Repair semantics.
- `Contributors`, `WorkMilliseconds` and the `Row` record are unchanged.

**Wire requests:** camp-upgrade, camp-repair and camp-rebuild each take exactly `{"Site": string, "Price": integer}`. Outcomes:

- InvalidAction;
- NotEligible;
- OutOfReach;
- OrderInProgress;
- Destroyed (repair and upgrade);
- TierRequired;
- HighestTier (upgrade);
- FullHealth (repair);
- TreesBlock and PortalBlocks (rebuild);
- StaleQuote;
- InsufficientMoney or Rejected (from Charge);
- Accepted.

**Destroyed-row Tier projection:** a Destroyed row (Defense not Living) reports `Tier = LastCompletedTier`. Every other row keeps `CompletedTier`. A rebuild frame therefore reads Tier 0 with OrderTier set to the target tier.

## Scoped edits to earlier Phase 7 test classes

- **Phase07CampSeamTests (07-01):** `StubKinds` now also excludes camp-upgrade, camp-repair and camp-rebuild. The sample stub kind was camp-repair (not camp-upgrade as 07-17's note said), used in `CampSeam_InvalidSubmissions_RecordNothing` and `CampSeam_SubmittedReceipt_ReplaysAfterRestore`. It moved to camp-clear, the first remaining StubKinds entry, because 07-21 has not run. The expected stub outcomes did not change. The empty-StubKinds rule did not apply, and no existing camp-clear line was edited.
- **Phase07OrderTests (07-17):** in `BuildEligibility_SiteRows_MirrorHandlerStatus`, only the assertion that the three kinds stay single Unavailable stub rows was deleted.
- **Phase07CampWireTests (07-05):** no edit. No assertion used the three kinds as stubs, and no assertion reads a seeded destroyed row's Tier.

## Deviations from Plan

1. **[Rule 3 - Blocking] `Phase07RepairTests.Refused` funds through a new `Purse` helper.** `Phase07RecruitTests.Fund` refuses amounts above 100, and rebuild and upgrade boundaries need up to 500. `Purse` fills the free shirt and trouser cells in stacks of at most 100. Task 2 and Task 3 commits touched Phase07RepairTests.cs for these shared helpers (`Purse`, `Crew`, and `Ineligible` made internal with an `unbounded` flag); the file is in `files_modified`.
2. **`Completed`, `Destroyed` and the other seeders write the structure record and its Defense in one snapshot edit** (`Seat`), not a snapshot edit plus `TryReplaceRunWorld`. Defense rows with `Maximum: null` stay possible through `Body`.
3. **The Rebuild handler returns NotEligible if a wall or tower tier has no configured rebuild price or work.** This is a defensive guard; DT-10 sets both for every wall and tower tier.
4. **E129's night case seeds the two Repair orders directly** and steps 599 500 ms before seeding the workers, then one 1 000 ms Step across nightfall. In that step the tower gains +5 and the main building +10.
5. **E167's buyer death moves the buyer to x 0 after the purchase**, so the archer's arrow at 10 u does not meet the wall first.
6. **[TDD note]** Tests were committed together with the implementation, because the hooked strict build rejects test code that does not compile (as in 07-01 to 07-19). RED was demonstrated for the tracer: an early return in `AccrueRepair` made `RepairTracer_DamagedWall_RepairsToFullOnce` fail on Health (strict build `3ad15b6d`), and the test passed again once the return was removed.

**Task 4 fix to AccrueRepair:** none; no edge exposed a defect.

**Scope check:** no edits to RunWorld.cs, RunCampTerritory.cs, Phase07SafetyTests.cs or any file of 07-19, 07-21, 07-22, 07-23 or 07-24.

## Plan-close verification

Tested revision: `c2090c06d4bc3705e791117d551b39ffba2e3d88` (clean).

| Command | Invocation | Result |
|---|---|---|
| `node src/godot-game/tools/workspace-cleanup.cjs` | n/a | 117.7 GiB free on the checkout drive, 12.5 GiB on the profile drive |
| `node src/godot-game/tools/game-tests/check.cjs --pr` | `2467fd33-7f23-4f1a-bb00-1912fc824183` | Exit 0, PASS 4/4 (strict-build, repository, pure, headless); basic.pure 646 total, 646 succeeded, 0 failed, 0 skipped; `failures` empty, `clean: true` |
| Task 4 partial edge census (`node -e ... edge-check.cjs 7`) | n/a | Exit 0; E124 to E138 and E167 discovered; the remaining missing IDs (E089 to E095, E103 to E109, E139 to E152, E155, E157 to E164) belong to other plans |

Per-task cadence (test DLL with `PHASE1_ROOT` set; every run Failed 0, Skipped 0):

- **Task 1:** strict build `1d24d6a6-9b88-425f-8676-1c7b2f56cb7b` PASS. Repair 3/3, CampSeam 21/21, Order 11/11, Structure 15/15, CampWire 22/22.
- **Task 2:** strict build `f2ddc321-7cc7-4477-84ce-9f5d934f805b` PASS. Upgrade 7/7, CampWire 22/22, Structure 15/15, Population 8/8, Repair 3/3.
- **Task 3:** strict build `57e54c78-2b00-48e9-9b39-6bb543329dd8` PASS. Rebuild 10/10, Order 11/11, World 16/16, CampSeam 21/21, CampWire 22/22, Upgrade 7/7, Structure 15/15.
- **Task 4:** strict build `d387f266-5186-471d-a137-5279d49a49f5` PASS. Repair 9/9, Structure 15/15. Partial census exit 0.

All acceptance greps pass:

- RunCampActions.Build.cs: `RepairBlock(` 3, `RepairFee` 2, `UpgradeBlock(` 3, `OrderKind.Upgrade` 1, `RebuildBlock(` 3, `OrderKind.Rebuild` 1, `RebuildPrice` 2, `Status.Unavailable` 0.
- RunCampSites.cs: `RepairHealthPerWorkerSecond` 1, `RunCampPayment` 0.
- Edge methods: Upgrade E124 to E127 = 4; Rebuild E132 to E138 = 7; Repair E128 to E131 = 4 and E167 = 1. `RepairTracer_` 1, `MainUpgrade_PurchasedTiers_RaiseFiresideLimits` 1, `MainDestruction_UpgradingMain_EndsWorkWithoutRevival` 1.

The 07-22 amendment holds: after one Step with N working records, the public row reports Workers N. The tracer shows 1 Repairing worker and E129 shows 3 (the fourth is capped). Upgrade and Rebuild accrue through 07-17's `Accrue`, which writes Contributors.

Known and not a `--pr` failure: R-67.positive (`SuppressionTests.Scan_ActualRepository_AcceptsExactPermissions`) is outside Tier 1 and was not run; 07-30 rebinds it. No game window opened, and no rendered group, rule suite, full census or binding chain ran. No same-wave class failed.

## Cleanup

Evidence was recorded above first. Then `workspace-cleanup.cjs --apply --path` deleted `.local/runs/game-tests/2467fd33-.../basic.headless/b1cf1594-.../imported-game`. Free space afterwards was 117.7 GiB. All reports are kept.

## Hand-offs to later plans (verbatim from the plan)

- **07-22 (worker dispatch, same wave).** A repair order accrues only from `ActivityKind.Repairing` records with TargetId the structure ID, Reason null, the initial role, no lease, not threatened and within `ReachSubunits` (3 u walls and towers, 4 u main), at most `MaximumWorkers` in ordinal ID order. Upgrade and Rebuild accrue from Building records (07-17). Contributors are rewritten every tick; Waiting is yours. If 07-22 runs before this plan, its seeded repair orders start gaining health when this plan lands.
- **07-23 (structural guards, same wave).** An upgrading tower keeps its old tier's guards until the upgrade completes; a rebuild frame has none. A destroyed main building reads CompletedTier 0 with a dead Defense, so its attachments stop (AC-32, AC-39).
- **07-24 (site panel and Main building tab, same wave).** Submit camp-upgrade, camp-repair and camp-rebuild as `{"Site", "Price"}` with the row's Price. A row present in the camp scope means the actor is in reach. Upgrade rows read HighestTier with Price null at tier 3 and repair rows read FullHealth at full health; when both are blocked that way the Orders column shows its empty state. "Rebuild at tier {n}" takes n from the Destroyed row's Tier. The paid-repair line is "Health {current} / {maximum}" from the row's Health and Maximum (D-16); upgrade and rebuild lines use WorkDone and WorkTotal.
- **07-25 (world presenters).** A Destroyed row's Tier is the ruin or defeated tier. The paid-repair bar fills by Health / Maximum (UA-13). Repair closure appends `OrderCompleted` like construction completion; tell them apart by the Order kind on the previous row ("Repair complete. Full health." versus "{Structure} tier {n} complete. Full health restored."). Play AU-14 on OrderAccepted and OrderCompleted.
- **07-26 (coherence).** The repair target is the stored `Defense.Maximum` (DT-10 `paidRepair` retain-full-health-target); Paid, TargetTier and WorkTotal are captured at acceptance (AC-44). Guest projection of the Sites rows is unproven here (B-18). A failing same-wave class that this plan could not edit is listed in 07-20-SUMMARY.md.
- **07-27 (headless scenarios).** Upgrade, repair and rebuild rows: stand within 3 u of a wall or tower (4 u of main) and submit the priced request. Damage structures with fixture-structure-attack in camp-breach (07-11). Step at most 1 s around completions, closures and destructions. Research Validation Architecture names a headless upgrade row, a solo site repair row and a headless rebuild row.
- **07-21 (clearing, same wave; orchestrator).** This plan removes camp-upgrade, camp-repair and camp-rebuild from `Phase07CampSeamTests.StubKinds` and moves 07-17's camp-upgrade sample to the first remaining StubKinds entry, the rule 07-21 applies to camp-clear. Run first, it leaves the sample on camp-clear for 07-21's Step 3 to move; run second, it finds the list empty and applies the iterate-StubKinds change. It never edits an existing camp-clear line in Phase07CampSeamTests or Phase07CampWireTests. If StubKinds is empty after both plans, 07-21's Task 1 Step 3 handles it when 07-21 runs second; when this plan runs second, Task 1 Step 3 applies the same iterate-StubKinds change. The signatures of `RunCampSites.Contributors`, `WorkMilliseconds` and the `Row` record are unchanged here; only the `Rows` builder's Tier for Destroyed structure rows changes. Phase07SafetyTests.cs and RunCampTerritory.cs are read, never modified.

**Additional hand-off notes from execution:**

- **07-21:** 07-20 ran first. StubKinds now holds only camp-clear. The seam sample (it was camp-repair) is on camp-clear in `CampSeam_InvalidSubmissions_RecordNothing` and `CampSeam_SubmittedReceipt_ReplaysAfterRestore`. Those are the lines 07-21's Step 3 moves or iterates.
- **Every later test writer:** `Phase07RepairTests` exposes these helpers:
  - seeders: `Completed`, `Destroyed`, `Seat`, `Body`, `Locate`, `Worker`, `Crew`, `Purse` (money above 100);
  - purchase helpers: `Buy` (local wire or guest seam), `Refused`, `Malformed`, `Rows`, `Mirror`, `Ineligible`;
  - damage and time helpers: `Archer`, `Fire`, `Run`, `Count`, `Line`, `Health`.

## Known Stubs

None in this plan's kinds. camp-clear stays the 07-01 stub on purpose; 07-21 owns it.

## Threat Flags

None. The surface stays inside the plan's register:

- T-07-96: strict BuildData, configured price and StaleQuote.
- T-07-97: reach first, lease payer, TierRequirement and Access; a destroyed main is never repaired or rebuilt.
- T-07-98: receipt fence and OrderInProgress, and no money path in the tick (grep 0).
- T-07-99: destruction before AccrueRepair, a cap at Maximum, at most three workers, exact decimals.
- T-07-100: restore changes nothing (E126, E130, E137).

## Self-Check: PASSED

- The three created test files exist, and the four modified files are committed.
- Commits `0f32505`, `56419e9`, `082f340` and `c2090c0` are ancestors of HEAD.
