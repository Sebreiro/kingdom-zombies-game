---
phase: 07-camp-economy-and-development
plan: "16"
subsystem: core
tags: [csharp, camp-resources, plants, gathering, npc-duty, snapshot-validation, tier-1]

requires:
  - phase: 07-camp-economy-and-development
    provides: "07-01 resources section and camp tick order; 07-05 public Plants and People rows; 07-06 RunStash.PlaceNewCarried; 07-09 dawn refill-plants hook and Segments; 07-10 dispatcher, Permit, Deposit and the Gather stub; 07-12 partial RunCampResources, AuthoredMap and AdvanceWildlife"
provides:
  - "Six DT-09 plants at the opening dawn on authored camps, refilled to the DT-08 limit once per dawn through RefillPlants -> RefillToLimit (PlantDay guard)"
  - "Segment-exact gathering work in the resources slot: 3 s of the gatherer's own work per unit into its real carried storage, Harvest rows for uncollected progress"
  - "RunCampDuty.Gather.Decide: night rule, cargo first, nearest open permitted plant with spreading, Stage 1 working, delivery through RunCampPolicy.Deposit"
  - "Restore validation PLANT_DAY, PLANT_SET (once PlantDay is at least 1), PLANT_STOCK and PLANT_HARVEST"
  - "Phase07GatherTests: 13 Tier-1 methods including Phase07_E026 to Phase07_E032, plus the internal Stocks and Barren helpers"
affects: [07-18, 07-19, 07-25, 07-26, 07-27, 07-29]

actuals:
  tokens: 36000
  tasks: 3
  commits: 4
plan_head_before: e140e53eeb735025f35e282e2e93494bf3f3e3f1
plan_head_after: d03a7bf7407e019e65b586e49466d3e9366f4fe7

tech-stack:
  added: []
  patterns:
    - "Work progress lives beside the work target (Harvest rows in the resources section), the activity record stays the single per-survivor record"
    - "A per-pass Collection object writes plants, harvests, activities and inventory back once and returns the same bundle when nothing changed"
    - "Duty decisions through a small Trip object that caches capacity checks per food and refreshes them after a deposit"

key-files:
  created:
    - src/godot-game/core/RunCampResources.Plants.cs
    - src/godot-game/tests/verification/Phase07GatherTests.cs
  modified:
    - src/godot-game/core/RunCampResources.cs
    - src/godot-game/core/RunCampDuty.Gather.cs
    - src/godot-game/tests/verification/Phase07SafetyTests.cs
    - src/godot-game/tests/verification/Phase07RolesTests.cs
    - src/godot-game/tests/verification/Phase07ReservesTests.cs

key-decisions:
  - "Plants are created by SeedPlants in the resources slot on the tick after the opening dawn; RefillPlants only sets PlantDay when no plant exists yet"
  - "Uncollected progress is a Harvest row in the resources section; the activity Stage marks walking (0) or working (1)"
  - "Same-Step order is dawn refill (clock slot), then collection (resources slot), then decisions (people slot)"
  - "No new gathering trip starts at night; a trip in progress continues at interior plants"
  - "A new trip delivers existing cargo first; a trip in progress delivers when the carrier is full or no plant is open"
  - "A plant is open to a gatherer when its stock minus the other gatherers already targeting it is above 0"
  - "The PlantDay 0 half of PLANT_SET is not enforced because the 07-01 and 07-05 seam seeds hold plants at PlantDay 0 on a seeded portal territory (07-26 hand-off)"

requirements-completed: [ECON-03]

coverage:
  - id: D1
    description: "Opening-dawn plants, one gatherer walks, works 3 s, receives a real berry and delivers it; plant state round-trips"
    requirement: "ECON-03"
    verification:
      - kind: unit
        ref: "Phase07GatherTests#GatherTracer_OneGatherer_CollectsAndDeliversOneBerry, PlantState_CaptureRestore_KeepsPlantDayAndHarvests"
        status: pass
    human_judgment: false
  - id: D2
    description: "Refill once per dawn, exact work accounting, forged plant data rejects (E026, E030, E031)"
    requirement: "ECON-03"
    verification:
      - kind: unit
        ref: "Phase07GatherTests#PlantSeeding_RestoreBeforeFirstStep_SeedsOnce, PlantSnapshot_ForgedPlants_RejectAtomically, Phase07_E026_CollectionStockAndRefillBoundaries, Phase07_E030_WorkAccruesExactly, Phase07_E031_RefillAndCollectionApplyOnce"
        status: pass
    human_judgment: false
  - id: D3
    description: "Several gatherers, night and danger rules, races and ownership (E027, E028, E029, E032, AC-04)"
    requirement: "ECON-03"
    verification:
      - kind: unit
        ref: "Phase07GatherTests#Phase07_E027_NeighbouringPlantsAndReachStayDistinct, Phase07_E028_EmptyStockAndStorageYieldNothing, Phase07_E029_RefillPrecedesCollectionAndTiesUseIds, Phase07_E032_ConcurrentGatherersCollectOnce, GatherPermit_RealGathering_FollowsNightAndDanger, GatherOwnership_ForeignActivities_StayWithTheirOwners"
        status: pass
      - kind: command
        ref: "Task 3 partial edge census (edge-check.cjs 7, own E026 to E032)"
        status: pass
    human_judgment: false

duration: 29min
completed: 2026-12-01
status: complete
---

# Phase 7 Plan 16: Finite Plants and Gathering Summary

**Authored camps now grow the six DT-09 plants at the opening dawn (berries 8, fruit 6), and each later dawn refills every plant to that limit exactly once. A gatherer walks to the nearest open, permitted plant, spends 3 s of its own work per unit and receives a real item in its carried storage, which lowers the public stock. It delivers its cargo to the stash through 07-10's Deposit primitive. Exterior work counts only in daylight, a hostile near the route or plant stops the work and discards the progress, and simultaneous completions or control races never duplicate food. E026 to E032 pass as Tier-1 methods.**

## Performance

- **Duration:** about 29 min (17:43Z to 18:12Z, 2026-12-01)
- **Tasks:** 3 of 3
- **Files:** 2 created, 5 modified (1 773 insertions, 25 deletions)
- **PLAN_START:** e140e53eeb735025f35e282e2e93494bf3f3e3f1

## Accomplishments

- **Task 1, tracer (a979988):**
  - Harvest rows, PlantDay and their Data members in the resources section.
  - `RefillPlants` now delegates to `RefillToLimit`, and the resources slot runs SeedPlants, then AdvanceGathering, then AdvanceWildlife.
  - The new plants partial and the Gather duty.
  - The tracer and the plant-state round trip.
  - Tracer gate: the automated verify passed again before expansion (strict build; Gather 2/2, CampSeam 21/21, Wildlife 19/19, Clock 12/12, Safety 22/22).
- **Test isolation (8f9f4b7):** seven earlier-plan methods were isolated from real gathering under the standing orchestrator authorization. See Deviations.
- **Task 2 (53d8ea0):** the PLANT_DAY, PLANT_SET, PLANT_STOCK and PLANT_HARVEST rules; PlantSeeding, PlantSnapshot, E026, E030 and E031.
- **Task 3 (d03a7bf):** open-stock spreading; E027, E028, E029, E032, GatherPermit and GatherOwnership.

## Task 1 Step 0 watch list

Other plans' methods that seed the gatherer role or a Gathering activity in an authored session (from `grep -rln "Gathering\|gatherer" Phase07*.cs`):

- **Phase07SafetyTests:**
  - `Nightfall_ExteriorCivilian_RetreatsWhileInteriorTaskContinues`.
  - The `Gatherer(...)` helper users: E082, E083, E084, E085 and E088.
  - `SeedWorker(kind: Gathering, role: "gatherer")` users, including E088's lease races.
- **Phase07MovementTests:** the Apply witness (SeedWorker Gathering at −8 000; synthetic outcomes).
- **Phase07RolesTests:**
  - RolesTracer_NothingToDeposit, Guard_OtherDutyOrCivilian, E063 (with VanishedCargoIsDropped) and E064.
  - The `Gatherer(...)` and `Seed(... Gathering ...)` users near lines 1287 to 1314.
- **Phase07ReservesTests:** the gatherer meal and restock methods (E077, Restock_*, AtStash users).
- **Phase07PopulationTests, Phase07RecruitTests, Phase07RoleChangeTests:** they assign gatherer roles, but their assertions concern counts and commands.
- **Phase07CampDefinitionsTests:** content checks only.

Only the seven methods listed under Deviations changed outcome.

## Delivered names

There are no renames against the plan's "Artifacts this phase produces". Additions are marked.

- **RunCampResources.cs:**
  - `Harvest(survivorId, plantId, workMilliseconds)`.
  - State `PlantDay` and `Harvests`, with `WithPlantDay` and `WithHarvests` and a private `Copy`.
  - Data `PlantDay` and `Harvests`, with the nested `HarvestData`.
  - `Validate` calls the **added** internal `ValidatePlants` (PLANT_DAY, PLANT_SET, PLANT_STOCK) and `ValidateHarvests` (PLANT_HARVEST). They raise `RUN_SNAPSHOT_CAMP_PLANT_*`.
  - `RefillPlants` returns `RefillToLimit(...)`.
  - `Advance` = `AdvanceWildlife(AdvanceGathering(SeedPlants(...)))`.
- **RunCampResources.Plants.cs:**
  - `Site`, `SeedPlants`, `RefillToLimit` and `AdvanceGathering`.
  - **Added:** `Limit(definitions, plantId)` (the dawn stock of a site's kind) and `Grows(definitions, plant, site)`.
  - The private `Collection` pass.
- **RunCampDuty.Gather:**
  - `Decide` with the kind filter (Idle, Gathering and Delivering only) and the night rule.
  - Cargo first on a new trip, then the nearest open permitted plant that fits (ties by ordinal ID), then delivery.
  - Gathering is Stage 1 within the 3 u radius. Delivering has TargetId `foundation.stash` and Reach `RunCampSupplies.TripReach` (3 000).
  - Delivery goes through `RunCampPolicy.Deposit`.
  - `Act` stays the identity.

## Planning decisions (from the objective, verbatim intent)

1. Plants are created in the resources slot on the first tick that follows the opening dawn, not inside RefillPlants, so 07-09's E165 stays true.
2. Uncollected progress is a Harvest row in the resources section; the activity record stays the single record (C-14), and its Stage marks walking (0) or working (1).
3. Same-Step order: dawn refill (clock slot), then collection (resources slot), then decisions (people slot). E029 proves it.
4. Night: no new trip starts; a trip in progress continues at interior plants.
5. Delivery: a new trip delivers existing cargo first; a trip in progress delivers when the carrier is full or no plant is open.
6. Spreading: a plant is open when its stock minus the other gatherers already targeting it is above 0.

**Task 2 seed check:**

- PLANT_DAY, PLANT_STOCK and PLANT_HARVEST are kept in full.
- PLANT_SET is kept for PlantDay of at least 1.
- Its PlantDay 0 half ("no plant before the opening dawn") is left out:
  - The 07-01 `Phase07CampSeamTests` seed and the 07-05 `Phase07CampWireTests.SeededCamp` seed put `plant.berry.1` (IT-10, −25 000, 3) and `plant.wire.NNNN` rows at PlantDay 0.
  - They do this on a SeedSites territory that has portals, so `AuthoredMap` holds. The plan assumed these were plain sessions.
  - With the rule, seven seam/wire methods failed with `RUN_SNAPSHOT_CAMP_PLANT_SET`.
- PLANT_STOCK applies to every plant that names a DT-09 site, which after PLANT_SET is every plant once PlantDay is at least 1.
- PlantSnapshot therefore does not claim the "PlantDay 0 with the plants kept" edit. It is handed to 07-26 (WINDOWS deviation entry).

## Hand-offs to later plans (verbatim from the plan)

- **07-18 (People tab; convention confirmed, no mismatch).** 07-18's `FoundationCampRoster.Activity` resolves a Gathering target as a plant ID, and this plan always writes one.
  - "Gathering {food}" resolves {food} from the Plants row whose Id is the People row TargetId. Plants are never removed, so the row exists even at stock 0, and `CAMP_ROSTER_TARGET` cannot fire for a Gathering record from this plan.
  - "Delivering food" is Activity Delivering with TargetId `foundation.stash`. 07-18 formats Delivering without its target.
- **07-19 (hunting and hauling).**
  - Delivering is shared with hunters.
  - Gather.Decide returns null for an Idle gatherer with nothing to gather, so the dispatcher reaches optional hauling. It never takes over a Hauling record, so a hauling gatherer finishes its haul first.
  - When a dawn makes gathering possible again, a hauling gatherer resumes gathering only after Haul returns it to Idle.
- **07-15 (same wave, note).**
  - Gathered food may top up a carried stack of the same food through `PlaceNewCarried`; that stack then joins the cargo and is delivered whole.
  - The reserve logic may restock afterwards. Tests here give gatherers a reserve of IT-10, which no plant yields.
- **07-25 (presenters).** Plant stock layers come from the Plants rows. A gatherer is working when its People row is Gathering and its contact lies within the plant's 3 u interaction radius; Stage is not public. Gathering work cues are AU-12/AU-13 world work.
- **07-26 (hardening, fix-only).**
  - Reconcile `PLANT_STOCK` and the `PLANT_HARVEST` bound with configuration changed between capture and restore (AC-44).
  - Require PlantDay to equal the clock Day when `dawn.{Day}.refill-plants` is processed.
  - Re-verify the declared same-Step order (dawn refill, then collection, then decisions).
  - Prove whole-camp coherence with plants, Harvest rows and gatherer cargo, and guest convergence of Plants and People rows (B-18).
  - Take over any gatherer-only failure in another plan's class recorded under the objective's stop rule.
- **07-27 (headless scenarios).** The R05 headless gathering row assigns the gatherer job through `camp-role` (07-07) and steps at most 1 s around arrival, collection and delivery. It reads Plants rows, People activity and stash stock through the private camp scope.

Additional notes for later plans:

- **07-26:**
  - Enforce the PlantDay 0 half of PLANT_SET (no plant before the opening dawn on an authored map). To do that, either move the 07-01 and 07-05 seam seeds to valid DT-09 plants at PlantDay 1, or derive the authored-map test from the DT-09 territory rather than from "any portal".
  - Review the seven isolated methods below (move rules applied, claims unchanged).
- **07-27:** a gatherer delivering from right.berry.1 deposits at +4 000. The stash reach is an inclusive 4 u, so it deposits one Step earlier than the plan's tracer text said (see Deviations).
- **07-19:** an NPC whose only Gathering record has no valid plant (for example a test seed with TargetId null) is re-targeted by Gather.Decide. Seeded gatherers are no longer inert; isolate them with `Phase07GatherTests.Barren` or a role without gather-food work.

## Gatherer-only failures in other plans' classes (resolved under the standing authorization)

Real gathering changed the outcome of seven earlier-plan methods. Each failure came only from a seeded gatherer now really gathering. Under the standing orchestrator authorization (2026-12-01, 07-26 move rules), each method was isolated from that behavior; no claim, name or assertion was removed or weakened. Commit 8f9f4b7.

| Class.method | Failing assertion (before) | Isolation |
|---|---|---|
| `Phase07SafetyTests.Phase07_E082_TwelveUnitsNightfallAndFacesAreInclusive` | `Root(far).Camp.People.ShouldBeSameAs(kept)`: the 12.001 u worker re-targeted right.fruit.1 | `Gatherer(threat: 42_001, role: Inert)`. The new `Inert` role is "unassigned", a civilian without gather-food work, so the seeded Gathering record stays put. |
| `Phase07SafetyTests.Phase07_E084_EmptyThreatsCargoAndPortalsStayValid` | `Root(quiet).Camp.People.ShouldBeSameAs(...)` | `Gatherer(threat: null, role: Inert)` |
| `Phase07SafetyTests.Phase07_E085_EscapeBeforeFightAndDangerBeforeNightfall` | `Activity(dusk).Kind` was Retreating, expected Fleeing (the worker had walked to an exterior plant) | `Gatherer(threat: null, role: Inert)` |
| `Phase07RolesTests.RolesTracer_NothingToDeposit_ClearsTheMarker` | `Activity(Fourth).Kind` was Gathering, expected Idle | `Phase07GatherTests.Barren(session)` empties the plants until the next dawn |
| `Phase07RolesTests.Guard_OtherDutyOrCivilian_IsLeftAlone` | `Activity(changed, Third).Kind` was Gathering, expected Idle | `Barren(changed)` |
| `Phase07RolesTests.Phase07_E063_EmptyCargoGearStashAndWallsStayValid` (and its `VanishedCargoIsDropped` helper) | `ActivityOf(Fourth).ShouldBeNull()` | `Barren(session)` in both |
| `Phase07ReservesTests.Phase07_E077_EmptyFoodArrowsAndStorageStayValid` | the hungry gatherer ate a gathered berry (Eating) | `Barren(session)` after Start |

`Phase07SafetyTests.Gatherer` gained an optional `role` parameter (default "gatherer"). Every other caller is unchanged.

## Deviations from Plan

### Auto-fixed and design clarifications

1. **[Rule 1 - Plan text vs delivered reach] The tracer deposits at +4 000, one Step earlier.**
   - Found in Task 1. The stash reach is an inclusive 4 u (`RunWorldGeometry.Within`).
   - The Delivering gatherer therefore deposits in the first Step(1000) after collection, at +4 000. The plan's text has it walking on to +1 000 and depositing in the second Step.
   - The tracer asserts the true behavior: +4 000 with the stash raised by 1 after the first Step, then Idle with no intent at +4 000 after the second.
   - Commit a979988.
2. **[Rule 3 - Seed check] The PlantDay 0 half of PLANT_SET is left out**, as the plan's seed-check rule directs (see Task 2 seed check). Commit 53d8ea0.
3. **[Standing authorization] Seven earlier-plan methods isolated** (table above). The plan's stop rule predates the 2026-12-01 standing authorization; the authorization's move rules were applied instead of stopping. Commit 8f9f4b7.
4. **[Test shape]**
   - The test helper `Gatherer` calls `Phase07RolesTests.NoUpgrades`, so a gatherer at the stash is never claimed by a 07-15 storage upgrade.
   - `Barren` and `Stocks` are internal so that the isolated earlier classes can call them.
   - E029's delivery-order witness uses two 1-unit berry stacks and a stash stack with room for one: whole-only merging shows that the lower ID merges first.
   - The across and split dawn shapes are compared by plants, harvest rows and items rather than capture bytes, because their Step counts (and so their revisions) differ.
5. **[TDD note]** All tasks with `tdd="true"` committed their tests with the implementation, because the hooked strict build rejects test code that does not compile (as in 07-01 to 07-15). This is recorded in `.planning/WINDOWS.md`.

**Plan scope check:**

- `git log --format= --name-only --grep="07-16" e140e53..HEAD -- src/` lists the plan's four files plus Phase07SafetyTests.cs, Phase07RolesTests.cs and Phase07ReservesTests.cs. All three come from the authorized isolation commit 8f9f4b7.
- No hub, wire, session, codec or content file changed, and the snapshot version stays 1.

**Total deviations:** 3 (1 plan-text boundary, 1 seed-check omission, 1 authorized test isolation), plus test shapes. **Impact:** none on the planned contract. T-07-76 is mitigated except for the PlantDay 0 plant-set half, which is handed to 07-26.

## Known Stubs

None. The 07-10 Gather stub is filled. `Gather.Act` stays the identity by design (outline deviation 3).

## Threat surface

The plan's threat model covers every new surface:

- **T-07-76:** the restore rules above.
- **T-07-77:** PlantDay guard, zero-length Steps credit nothing, and collection happens inside one validated candidate (E031, E032).
- **T-07-78:** only Ordinary, unleased survivors are credited (E032 lease race).
- **T-07-79:** no throw inside Step (OverflowException caught, null placement stops).
- **T-07-80:** Harvest progress and cargo never enter the public world.

No endpoint, protocol member, action kind, catalog row, content file or public type was added.

## Plan-close verification

Tested revision: d03a7bf7407e019e65b586e49466d3e9366f4fe7 (clean).

| Command | Invocation | Result |
|---|---|---|
| `node src/godot-game/tools/workspace-cleanup.cjs` | n/a | 119.2 GiB free on the checkout drive, 12.6 GiB on the profile drive |
| `node src/godot-game/tools/game-tests/check.cjs --pr` | `9c876fdd-8629-4277-b289-9e34459c7595` | Exit 0, PASS 4/4 (basic.strict-build, basic.repository, basic.pure, basic.headless). basic.pure: 549 tests, 549 passed, 0 failed, 0 skipped. `failures` empty, `clean: true`, 86 192 ms |
| `node src/godot-game/tools/game-tests/check.cjs --group phase06.headless` | `929f55e4-0eac-4328-8ea4-be980825338a` | Exit 0, PASS 6/6 |
| Task 3 partial edge census (`node -e ... edge-check.cjs 7`, own E026 to E032) | n/a | Exit 0. E026 to E032 are discovered |

Per-task cadence (test DLL with `PHASE1_ROOT` set; every run Failed 0, Skipped 0):

- **Task 1:**
  - Strict build `67d32e65-b0fc-46fc-9339-16ce1fb9afbb` PASS.
  - Gather 2/2, CampSeam 21/21, Wildlife 19/19, Clock 12/12, Safety 22/22, Roles 26/26, Reserves 17/17 (after the isolation commit).
  - Full Tier 1: 538/538.
- **Task 2:**
  - Strict build `3357f575-8e82-4530-bc4b-e11ca9695e66` PASS.
  - Gather 7/7, CampSeam 21/21, CampWire 22/22, World 16/16, Snapshot 8/8, Clock 12/12, Wildlife 19/19.
- **Task 3:**
  - Gather 13/13, Safety 22/22, Movement 12/12.
  - `check.cjs --case basic.strict-build,basic.pure` `a4bfa3fc-71a1-4d91-90c1-5e891a580000` PASS 2/2.
  - Full Tier 1: 549/549.
  - Partial census exit 0.

All acceptance greps pass:

- RunCampResources.Plants.cs: 1 partial-class declaration; 1 each for SeedPlants, RefillToLimit and AdvanceGathering; PlaceNewCarried at least 1.
- RunCampResources.cs:
  - The RefillPlants signature appears once.
  - RefillToLimit, AdvanceGathering and AdvanceWildlife each appear at least once.
  - PlantDay appears 7 times and `internal sealed record Harvest` once.
  - PLANT_DAY, PLANT_SET, PLANT_STOCK and PLANT_HARVEST appear once each.
- RunCampDuty.Gather.cs: `RunCampPolicy.Deposit(` 1 and `RunCampSafety.Permit(` 1.
- The publishing-method and role-literal greps print 0 for both files.
- There are 3 `Phase07_E0(26|30|31)` methods, and the `Phase07_E[0-9]{3}` set is exactly E026 to E032.
- `private const int Version = 1;` is still 1.

Known and not a `--pr` failure: R-67.positive (`SuppressionTests.Scan_ActualRepository_AcceptsExactPermissions`) is outside Tier 1 and was not run. 07-30 rebinds it.

No game window opened. No rendered group, rule suite, full census or binding chain ran.

## Cleanup

The results above were recorded first. Then `node src/godot-game/tools/workspace-cleanup.cjs --apply --path <entry>` deleted only the two `imported-game` payloads:

- `.local/runs/game-tests/9c876fdd-8629-4277-b289-9e34459c7595/basic.headless/a583c2a0-d05f-4fc0-9b47-0a1e9de5d2a9/imported-game`
- `.local/runs/game-tests/929f55e4-0eac-4328-8ea4-be980825338a/18dda724-d9e2-4a1c-bf9b-650e10477cee/imported-game`

All reports stay until the phase ends.

## How to reproduce

From the worktree root at d03a7bf, with `PHASE1_ROOT` set to that root for the DLL runs:

```
node src/godot-game/tools/game-tests/check.cjs --case basic.strict-build
dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class *Phase07GatherTests
dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class *Phase07SafetyTests
dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-trait "Tier=1"
node src/godot-game/tools/game-tests/check.cjs --pr
node src/godot-game/tools/game-tests/check.cjs --group phase06.headless
node src/godot-game/tools/game-tests/edge-check.cjs 7
```

## Self-Check: PASSED

Both created files exist. Commits a979988, 8f9f4b7, 53d8ea0 and d03a7bf are ancestors of HEAD.
