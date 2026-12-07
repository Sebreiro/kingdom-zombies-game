---
phase: 07-camp-economy-and-development
plan: "21"
subsystem: camp-territory
tags: [csharp, godot, camp, clearing, orders, payment, portals, tier-1]
status: complete
requires:
  - phase: 07-17
    provides: "Order type, Contributors, WorkMilliseconds, Access, BuildData shape, Phase07OrderTests helpers (Authored, Plain, Build, Row, Terms, Work, OrderJson, RoundTrip)"
  - phase: 07-10
    provides: "RunCampTerritory.Passable, RunCampSafety.Permit, Phase07SafetyTests Seed, Threat, Clearing, StepTo"
  - phase: 07-08
    provides: "Authored territory with destroyedPortals and derived barriers"
  - phase: 07-06
    provides: "RunCampPayment.Charge and Funds"
  - phase: 07-11
    provides: "camp-portal fixture start"
  - phase: 07-16
    provides: "Authored plants on the first Step"
provides:
  - "camp-clear {Site, Price} handler with ClearBlock (OutOfReach, OrderInProgress, NotEligible, PortalBlocks) then StaleQuote and Charge last (D-12)"
  - "Clearing order lifecycle in the territory slot (accrual, counted Contributors, completion once with OrderCompleted)"
  - "ORDER_KIND and CLEARING_UNKNOWN restore rules for clearing orders"
  - "Clearing Sites rows with order fields, Workers and Waiting (Night, Route, Danger, Worker)"
  - "One camp-clear eligibility row per uncleared DT-09 clearing; no camp stub row remains"
  - "Edges E103 to E109"
affects: [07-22, 07-24, 07-25, 07-26, 07-27, 07-29]
actuals:
  tokens: 20400
  tasks: 3
  commits: 3
plan_head_before: 19242360d1711b6c99a6caff30bd557df8ee9a9d
plan_head_after: 24edaaf5da001395de245ff28ec0dde7d3a63291
tech-stack:
  added: []
  patterns:
    - "ClearBlock decides both the handler status and the eligibility row status; Funded applies carried money last"
    - "The territory slot mirrors 07-17's Accrue: Contributors x WorkMilliseconds / 1000, capped at the captured total, Contributors rewritten every tick"
key-files:
  created:
    - src/godot-game/tests/verification/Phase07ClearingTests.cs
  modified:
    - src/godot-game/core/RunCampTerritory.cs
    - src/godot-game/core/RunCampActions.Clear.cs
    - src/godot-game/tests/verification/Phase07CampSeamTests.cs
    - src/godot-game/tests/verification/Phase07CampWireTests.cs
    - src/godot-game/tests/verification/Phase07SafetyTests.cs
key-decisions:
  - "Clearing reach is the DT-09 extent (6 u), inclusive, for the buyer and for workers"
  - "A clearing whose route from the main building crosses an active portal face cannot be bought (PortalBlocks through Passable); site unlocks stay with RunCampSites.Access"
  - "ORDER_KIND requires Kind Clearing with a WorkTotal on clearings (not relaxed: no seeded witness lacked a WorkTotal)"
  - "E087's seeded clearing order Contributors assertion now expects the workers counted in the latest tick (empty while the only worker flees)"
patterns-established:
  - "Phase07ClearingTests holds Camp(contactX), Clear, Request, Clearing, SeedOrder, Work, Finish, Order, ClearRows, BuildStatus, SiteRow and Waiting helpers"
requirements-completed: [BUILD-01]
coverage:
  - id: D1
    description: "Priced camp-clear purchase, check order, eligibility rows and idempotent receipts"
    requirement: BUILD-01
    verification:
      - kind: unit
        ref: "src/godot-game/tests/verification/Phase07ClearingTests.cs (ClearTracer, Clear_BlockedRequests, ClearEligibility, E103, E105, E106, E108, E109)"
        status: pass
    human_judgment: false
  - id: D2
    description: "Worker accrual, completion once, unlock through Access, plants and inventory untouched, portal states"
    requirement: BUILD-01
    verification:
      - kind: unit
        ref: "src/godot-game/tests/verification/Phase07ClearingTests.cs (ClearingWork, ClearingOrders_MalformedData, ClearingRows, PortalStates, E104, E107)"
        status: pass
    human_judgment: false
duration: 22min
completed: 2026-12-01
---

# Phase 7 Plan 21: Paid Tree Clearing and Site Unlocks Summary

**A player standing among a clearing's trees buys the clearing with one priced camp-clear command: 15, 25 or 35 money for ordinals 1 to 3 on either side. Counted unassigned workers within the 6 u extent turn the paid order into 30, 45 or 60 worker-seconds in the territory tick. The order completes once, sets Cleared and appends OrderCompleted. 07-17's `Access` then opens exactly the authored wall and tower pair, and only when the intervening portals are passable. Clearing mints no item and leaves the food plants unchanged. Edges E103 to E109 pass.**

## Performance

- **Duration:** about 22 min
- **Started:** 2026-12-01T20:51:19Z
- **Completed:** 2026-12-01T21:13:00Z
- **Tasks:** 3
- **Files modified:** 6 (1 created)

## Task Commits

1. **Task 1 (tracer): camp-clear purchase, ClearBlock, eligibility rows, CampSeam and CampWire scoped edits:** `ac202de` (feat)
2. **Task 2: territory tick lifecycle, ORDER_KIND and CLEARING_UNKNOWN, Waiting, E087 single assertion:** `3724601` (feat)
3. **Task 3: edges E103 to E109:** `24edaaf` (test)

Plan start revision (Task 1 Step 0): `1924236` (19242360d1711b6c99a6caff30bd557df8ee9a9d).

## Delivered names and signatures

No symbol from "Artifacts this phase produces" was renamed.

**RunCampTerritory.cs**

- `internal static RunCampDefinitions.Clearing? Definition(RunDefinitions definitions, string id)`
- `internal static Clearing? Find(State state, string id)`
- `internal static State WithClearing(State state, Clearing clearing)` (keeps ordinal ID order and the portals)
- `internal static RunCampDefinitions.ClearingPrice Terms(RunDefinitions definitions, RunCampDefinitions.Clearing site)`
- `internal static long ReachSubunits(RunCampDefinitions.Clearing site)`, which returns `site.ExtentSubunits`.
- `internal static bool InReach(RunWorld world, Clearing clearing, long reachSubunits, RunPopulation.Survivor survivor)`. It repeats `RunCampSites.Within`'s inclusive checked Euclidean rule, because that helper is private to RunCampSites.cs, a file this plan does not own.
- **Addition:** `Clearing.WithOrder(RunCampSites.Order? order)`.
- `Advance` visits clearings in ordinal ID order through the private `Accrue(candidate, interval, id)`. It needs an uncleared clearing with a Clearing order that has a WorkTotal and a DT-09 definition. It sets WorkDone = min(total, WorkDone + counted × WorkMilliseconds / 1000), writes Contributors = counted (orchestrator amendment: Workers N after one Step with N working records), and returns the same bundle when nothing changes. At WorkTotal it sets Cleared, sets Order to null and appends `OrderCompleted(at: interval.Now, subject: clearing ID)`. It touches only the camp's Territory section and events.
- `Validate`, for an ordered clearing: `ORDER_KIND` (Kind Clearing and WorkTotal not null) and `CLEARING_UNKNOWN` (a DT-09 clearing). Captured terms are not compared with the current configuration.
- `ClearingRows` builds `RunCampSites.Row` with named arguments: Tier 0, Health and Maximum null, Order, OrderTier, WorkDone, WorkTotal and Workers = Contributors.Length. Waiting comes from the private `Waiting(root, clearing)`.

**Waiting rule:** Waiting is null without an order or when Contributors is not empty. Otherwise it is `RunCampSafety.Permit(root.Camp, root.World, MainBuilding.X, clearing.X)` (Night, Route or Danger), and Worker when Permit allows the route.

**RunCampActions.Clear.cs**

- The private `ClearData { required string Site; required int Price }` is parsed with `_strict`.
- `ClearBlock(root, actor, clearing, site)` checks, in this order:
  1. OutOfReach (`InReach` with the extent);
  2. OrderInProgress;
  3. NotEligible (Cleared);
  4. PortalBlocks (`RunCampTerritory.Passable(world, MainBuilding.X, clearing.X)`);
  5. Accepted.
- `Clear` handles the request in this order:
  1. InvalidAction for an invalid Site;
  2. NotEligible when the territory has no such clearing or it has no DT-09 definition;
  3. ClearBlock;
  4. StaleQuote when Price is not the configured price;
  5. `RunCampPayment.Charge` with the configured price on a candidate that holds the Clearing order (TargetTier = ordinal, Paid = price, WorkTotal = workerMilliseconds / 1000, WorkDone 0, no contributors, AcceptedAt = elapsed) and OrderAccepted.
- `ClearEligibility` returns one row per uncleared territory clearing that has a definition, in ordinal ID order, with the configured price. Its status is ClearBlock, then `Funded` (InsufficientMoney).

**Wire request camp-clear:** exactly `{"Site": string, "Price": integer}`. Outcomes: Accepted, InvalidAction, NotEligible, OutOfReach, OrderInProgress, PortalBlocks, StaleQuote, InsufficientMoney or Rejected (from Charge).

**Clearing reach:** the DT-09 extent (6 u), inclusive, for the buyer and for workers.

## Scoped edits to earlier Phase 7 test classes

- **Phase07CampSeamTests (07-01):** `StubKinds` now also excludes camp-clear, so **StubKinds is empty**. Two methods used camp-clear `{}` as their sample:
  - in `CampSeam_InvalidSubmissions_RecordNothing`, the two camp-clear expectations change from Unavailable to InvalidAction;
  - in `CampSeam_SubmittedReceipt_ReplaysAfterRestore`, the two camp-clear expectations change the same way.

  The handler now rejects `{}` as InvalidAction through the session camp command, which still records the receipt, so the receipt-count and replay assertions are unchanged. `CampSeam_EveryActionKind_ReportsUnavailableWithoutEffect` and `CampSeam_Eligibilities_ListEveryKindUnavailable` already iterate StubKinds and pass with it empty, so neither was edited. No edge method was added.
- **Phase07CampWireTests (07-05):**
  - `CampCommand_HostLocalClear_ReplaysItsReceipt` keeps its name and its `{}` body. Its expected statuses change from Unavailable to InvalidAction, and the replayed false-then-true and unchanged-revision assertions stay.
  - In `CampView_EligibilityRows_MirrorCoreWithoutOutOfReach`, the loop that asserted camp-clear as an Unavailable stub was removed, because camp-clear was its only kind. The generic Core comparison stays.
- **Phase07SafetyTests (07-10), Task 2 Step 4:** `ORDER_KIND` was **not** relaxed, because the seeded order has WorkTotal 20. E087 failed only on the seeded clearing order's Contributors: WorkDone 2.5 held, and Paid and AcceptedAt are not asserted. One assertion changed (outline deviation, for 07-29 review):
  - before: `kept.Contributors.ShouldBe(expected: [Worker]);`
  - after: `kept.Contributors.ShouldBeEmpty(customMessage: "the workers counted in the latest tick; the only one flees");`
  - Why: 07-17's Contributors semantics now apply to clearings, and the only worker is threatened (stand-in 5 u away), so nobody counts. `SafetyTracer_DistantThreat_LeavesTheWorkerAlone` still expects `[Worker]` and passes, because a worker 12.001 u from the stand-in still counts.

## Deviations from Plan

1. **[Rule 3] `RunCampTerritory.InReach` repeats the reach arithmetic.** `RunCampSites.Within` is private to a file outside this plan.
2. **`ClearingRows` constructs `RunCampSites.Row` directly** instead of calling `RunCampSites.OrderRow`. `OrderRow` hard-codes Waiting to null, and `Row` has no init accessors.
3. **The CampWire `{}` body yields InvalidAction** (the plan's first named case). No body in either shared class named a missing clearing, so NotEligible was not needed there.
4. **E103's exact-total boundary** steps one worker by 1 ms (0.001 worker-seconds) from 29.998 to 29.999 (uncleared) and then to 30 (cleared).
5. **E109 records the host order through its branch.** When the Step commits first, the build is Accepted and its Payment follows OrderCompleted. When the build commits first, it returns TreesBlock with no charge and no wall order. Both branches assert the matching invariants.
6. **[TDD note]** Tests were committed together with the implementation, because the hooked strict build rejects test code that does not compile (as in 07-01 to 07-20).

**Task 3 defect fixes:** none; no edge exposed a defect in RunCampTerritory.cs or RunCampActions.Clear.cs.

## Verification

- Per task: `check.cjs --case basic.strict-build` passed. Focused DLL runs with `PHASE1_ROOT` set passed:
  - Phase07ClearingTests: 3 tests after Task 1, 7 after Task 2, 14 after Task 3;
  - Phase07CampSeamTests, Phase07CampWireTests and Phase07OrderTests;
  - in Task 2, also Phase07SafetyTests (after the E087 edit), Phase07WorldTests and Phase07CampFixtureTests.

  Every run had Failed 0 and Skipped 0.
- Plan close at revision `24edaaf`:
  - Free space: checkout drive 117.7 GiB, profile drive 12.5 GiB.
  - `node src/godot-game/tools/game-tests/check.cjs --pr`: invocation `1e022a51-34c7-4938-a98d-76b00bf8d8af`, exit 0, PASS 4/4. basic.strict-build, basic.repository, basic.pure (660/660 Tier-1 tests) and basic.headless passed. No pre-existing failure was involved.
  - Partial edge census (`edge-check.cjs 7` wrapper): exit 0. E103 to E109 were discovered, and 30 other edges remain missing for later plans, with no UNEXPECTED or DUPLICATE edge.
- Cleanup: `.local/runs/game-tests/1e022a51-…/basic.headless/33b850f9-…/imported-game` was deleted with `workspace-cleanup.cjs --apply --path`. Every report was kept.

## Known Stubs

None. `RunCampActions.NotImplemented` and `Unavailable` in RunCampActions.cs (07-01) no longer have callers. They are left in place because that file is outside this plan, and the strict build accepts them.

## Hand-offs to later plans

- **07-22 (worker dispatch, same wave).** A clearing worker counts only with an activity record of Kind Clearing, TargetId the clearing ID, Reason null, the initial role, no lease, not threatened, and within `RunCampTerritory.ReachSubunits(Definition(...))` (the DT-09 extent, 6 u) of the clearing X; at most `Work.MaximumWorkers` by ordinal ID. Order and Contributors are the selector's input (DT-07 priority `paid-clearing`). Clearing rows already carry Waiting from `Permit` and the counted contributors, so 07-22 needs no edit to RunCampTerritory.cs. Clearings behind an active portal cannot be bought, so dispatch never meets an ordered clearing whose route is blocked, except in seeded test states.
- **07-20 (same wave).** Keep the signatures of `RunCampSites.Contributors`, `WorkMilliseconds` and the `Row` record: ClearingRows constructs `RunCampSites.Row` with named arguments, and the territory tick calls the two helpers. A Row member added in wave 6 would need a ClearingRows update in this plan's file.
- **07-20 and 07-21 together (orchestrator rule).** This plan removes only camp-clear from `Phase07CampSeamTests.StubKinds` and only the camp-clear assertions in `Phase07CampWireTests`. Whichever of the two runs second may find StubKinds empty; Task 1 Step 3 handles that case for this plan.
- **07-24 (site panel).** Submit camp-clear as `{"Site", "Price"}` with the row's Price (**Clear trees · {price} money**). A camp-clear row present in the camp scope means the clearing is in reach; a cleared clearing has no row. Blocked reasons: OrderInProgress, NotEligible, PortalBlocks ("Unreachable: an active portal blocks the route."), StaleQuote and InsufficientMoney. The clearing's Sites row (Kind Clearing) gives **Paid clearing · {done} / {total} worker-seconds**, Workers and the Waiting reason (D-18).
- **07-25 (world presenters).** A Sites row with Kind Clearing and State Completed has no trees; plants stay. The Clearing work bar fills from WorkDone / WorkTotal while Workers is above 0; the waiting marker shows when an ordered clearing has Workers 0. Play AU-14 on OrderAccepted and OrderCompleted with a clearing ID subject.
- **07-26 (coherence).** Clearing orders capture Paid, TargetTier and WorkTotal; the tick reads only the captured WorkTotal, so a configuration change keeps accepted terms (AC-44). Prove the clearing half of AC-43 in the whole-camp round trip and the guest projection of clearing rows (B-18). E164's four-participant form may include camp-clear.
- **07-27 (headless scenarios).** Buy left.clearing.1 by standing within 6 u of −50 u; buy left.clearing.2 and build left.wall.3 in the camp-portal fixture (left.portal.1 destroyed); right.clearing.2 returns PortalBlocks there. The `camp` fixture's stand-ins at −40 u give left.clearing.1 the Danger waiting reason and stop its workers. Step at most 1 s around completions and nightfall. Production priority between clearing and other paid work is re-verified there (B-15).
- **07-29 (review).** If Task 2 Step 4 changed the E087 Contributors assertion in Phase07SafetyTests, review that edit against 07-10's intent (retained progress) and 07-17's Contributors semantics. **It did change (see above).**

## Self-Check: PASSED

- FOUND: src/godot-game/tests/verification/Phase07ClearingTests.cs, src/godot-game/core/RunCampTerritory.cs, src/godot-game/core/RunCampActions.Clear.cs
- FOUND commits: ac202de, 3724601, 24edaaf (all ancestors of HEAD)
