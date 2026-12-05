---
phase: 07-camp-economy-and-development
plan: "10"
subsystem: core
tags: [csharp, camp-policy, npc-safety, portals, locomotion, action-phase, tier-1]

requires:
  - phase: 07-camp-economy-and-development
    provides: "07-01 people slot, RunCamp.WithEvent and the camp tick helper; 07-05 People and CampEvents wire; 07-07 RunPopulation.Ordinary and the 07-07 RunCampPeople members; 07-08 SurvivorBarriers, TravelLimitSubunits and authored seeding; 07-09 camp clock, Night and Segments"
provides:
  - "Active portal barriers stop every living non-hostile survivor at the near face while walking, sprinting and airborne (RunLocomotion.BarrierFace); Trace takes an optional world"
  - "RunCampTerritory.Passable and Authored; RunCampSafety civilian, threat, clearance, flight and Permit rules (Night, Route, Danger)"
  - "RunCampPolicy: DT-07 dispatcher over OverridePriority, flee/defend/retreat transitions with one committed InterruptedDanger or InterruptedNightfall per civilian interruption, Walk, Deposit, Apply, Act, Frame and Of"
  - "Six RunCampDuty hook files for the later owner plans"
  - "Post-tick action phase in FinishStep's camp tick helper, with deaths applied for its new fatal hits"
  - "RunCampPeople: people slot calls the policy; lease, death and reference reconcile; PEOPLE_HOSTILE"
affects: [07-11, 07-12, 07-14, 07-15, 07-16, 07-17, 07-18, 07-19, 07-22, 07-25, 07-26, 07-27, 07-29, 07-31]

actuals:
  tokens: 38000
  tasks: 4
  commits: 4
plan_head_before: fd89423583a791a25cb6f5688e90f1018d2c6664
plan_head_after: 3d11066d542324888b6c216d3fd77fc2ec7eda97

tech-stack:
  added: []
  patterns:
    - "Per-survivor decision as a Turn (bundle, activity, original kind, done) passed through ordered slots; the first slot that commits ends the decision"
    - "One transition helper owns reservation release and the single interruption event, keyed on the activity kind at the start of the decision"
    - "Post-tick action phase: pure Prepare calls on a never-published frame root, deaths applied once from the fatal hits it adds"

key-files:
  created:
    - src/godot-game/core/RunCampSafety.cs
    - src/godot-game/core/RunCampPolicy.cs
    - src/godot-game/core/RunCampDuty.Build.cs
    - src/godot-game/core/RunCampDuty.Roles.cs
    - src/godot-game/core/RunCampDuty.Upkeep.cs
    - src/godot-game/core/RunCampDuty.Gather.cs
    - src/godot-game/core/RunCampDuty.Hunt.cs
    - src/godot-game/core/RunCampDuty.Haul.cs
    - src/godot-game/tests/verification/Phase07SafetyTests.cs
    - src/godot-game/tests/verification/Phase07MovementTests.cs
  modified:
    - src/godot-game/core/RunCampPeople.cs
    - src/godot-game/core/RunLocomotion.cs
    - src/godot-game/core/RunCampTerritory.cs
    - src/godot-game/core/FoundationSession.cs

key-decisions:
  - "Camp NPC autonomy runs only when RunCampTerritory.Authored holds (the territory has portals); plain sessions and Phase 6 fixture modes keep stationary NPCs"
  - "A civilian interruption releases reservations and commits its one event only when the decision starts from a non-safety kind; moving between Fleeing, Defending and Retreating commits nothing"
  - "Barrier collision uses one per-call bound computed from the start position and direction; height is ignored because every survivor barrier spans all jump heights"
  - "The action phase strike takes any Accepted RunCombat.Prepare result, so a defender out of reach still swings and pays stamina, as a player would"

requirements-completed: [NPC-06]

coverage:
  - id: D1
    description: "Threatened civilians flee home with cargo, release reservations and commit one InterruptedDanger; leased, hostile and plain cases untouched"
    requirement: "NPC-06"
    verification:
      - kind: unit
        ref: "Phase07SafetyTests#SafetyTracer_ThreatenedExteriorWorker_FleesHomeWithCargo, SafetyTracer_DistantThreat_LeavesTheWorkerAlone, SafetyTracer_PlainSession_RunsNoPolicy, SafetyLease_LeasedSurvivor_IsNeverDecided, SafetyReconcile_StaleReferences_ArePruned, SafetyHostiles_StandInRows_AreRejected, SafetyEscape_BlockedEitherWay_Defends"
        status: pass
    human_judgment: false
  - id: D2
    description: "Portal barriers at every jump height, passable and clear routes, the exterior permit, flights, Walk, Deposit and Apply"
    requirement: "NPC-06"
    verification:
      - kind: unit
        ref: "Phase07MovementTests (12 methods)"
        status: pass
    human_judgment: false
  - id: D3
    description: "Post-tick action phase, self-defense only while blocked, nightfall retreat and warrior combat duty"
    requirement: "NPC-06"
    verification:
      - kind: unit
        ref: "Phase07SafetyTests#SelfDefense_EscapeBlocked_StrikesUntilTheEscapeOpens, SelfDefense_EscapeOpen_NeverStrikes, SelfDefense_FleeingCivilian_StaysDamageable, Nightfall_ExteriorCivilian_RetreatsWhileInteriorTaskContinues, Nightfall_Breach_InteriorCivilianStillFlees, Warriors_DangerAndNightfall_KeepCombatDuty, ActionPhase_NoDefender_KeepsStepShape"
        status: pass
    human_judgment: false
  - id: D4
    description: "DT-07 dispatcher with every duty hook in order and edges E082 to E088"
    requirement: "NPC-06"
    verification:
      - kind: unit
        ref: "Phase07SafetyTests#Phase07_E082_TwelveUnitsNightfallAndFacesAreInclusive ... Phase07_E088_ControlRacesAndSimultaneousThreatsConverge, Dispatcher_PlainAndHostile_RunNothing"
        status: pass
      - kind: command
        ref: "Task 4 hook-order node check and partial edge census (edge-check.cjs 7)"
        status: pass
    human_judgment: false

duration: 35min
completed: 2026-12-01
status: complete
---

# Phase 7 Plan 10: Camp NPC Movement and Safety Summary

**Camp NPCs now move and stay safe on their own in authored camps. Active portals stop every living non-hostile survivor at the near face (±99 000 for the first portals) while walking, sprinting and at every jump height. A DT-07 dispatcher in the people slot makes threatened civilians flee home with their cargo, fight only while every escape is blocked, and retreat at the nightfall instant. Each interruption commits exactly one InterruptedDanger or InterruptedNightfall event. A post-tick action phase in FinishStep lets NPC strikes, and later eating and bow shots, commit inside the Step frame without publishing. Six duty hook files are ready for 07-14, 07-15, 07-16, 07-19 and 07-22.**

## Performance

- **Duration:** about 35 min (14:07Z to 14:42Z, 2026-12-01)
- **Tasks:** 4 of 4
- **Files:** 10 created, 4 modified (2571 insertions, 35 deletions)

## Accomplishments

- **Task 1, tracer (ae53a47):**
  - `RunCampSafety`: civilian test, threat, clearance, interior check, route clearance and Home/Escape flights.
  - `RunCampPolicy`: Decide, transitions, Context, Outcome and Of.
  - `RunCampPeople`: the people slot calls the policy. Added State helpers, the lease, death and reference reconcile, and the PEOPLE_HOSTILE check.
  - Added the `RunCampDuty.Build` stub and seven tracer methods.
  - Tracer gate: the automated verify passed again before expansion (strict build; Phase07SafetyTests 7/7, Phase07CampSeamTests 21/21, Phase07PopulationTests 8/8, Phase07CampWireTests 22/22).
- **Task 2 (df77e17):**
  - `RunLocomotion.BarrierFace`, plus one bound shared by walk, sprint, air and `Trace(world)`.
  - `RunCampTerritory.Passable` and `Authored`.
  - Flights now require passable routes, and `Permit` was added.
  - Added `Walk`, `Deposit` and `Apply`.
  - Phase07MovementTests passes 12/12.
- **Task 3 (862b18b):**
  - `FoundationSession.ActCamp` runs the action phase in the camp tick helper.
  - Added the self-defense and nightfall slots, the upkeep, roles and build hooks, and `Act`, `Strike` and `Frame`.
  - Added the Roles and Upkeep stubs and seven behavior methods.
- **Task 4 (3d11066):**
  - Override slots now iterate `Jobs.Work.OverridePriority` (`RUN_CAMP_OVERRIDE`).
  - The work duty is chosen from each role's DT-07 work list; hauling is decided for every NPC.
  - Added the Gather, Hunt and Haul stubs.
  - Added `Phase07_E082` to `Phase07_E088` and `Dispatcher_PlainAndHostile_RunNothing`.
  - Phase07SafetyTests passes 22/22.

## Final names and signatures

There are no renames against "Artifacts this phase produces". The delivered signatures:

- **RunCampSafety:**
  - `IsCivilian(RunDefinitions, string role)`, `Threatened(RunWorld, RunPopulation.Survivor)`, `ContactX(RunWorld, RunPopulation.Survivor)` (added helper), `Clear(RunWorld, decimal x)`, `Interior(RunWorld, decimal x)` and `RouteClear(RunWorld, decimal from, decimal to, int ahead = 0)`.
  - `Flight(int Direction, decimal Destination)`, `Flight? Home(RunWorld, decimal x)` and `Flight? Escape(RunWorld, decimal x)`.
  - `RunCampSites.Waiting? Permit(RunCamp camp, RunWorld world, decimal fromX, decimal toX)`.
- **RunCampPolicy:**
  - `Context(RunCamp.Bundle Candidate, RunCamp.Interval Interval, bool Night, long? NightfallAt)`. Candidate has `init`, so duties can use `context with { Candidate = ... }`.
  - `Outcome(RunCamp.Bundle Candidate, RunCampPeople.Activity Activity, long? TargetX, long ReachSubunits)`.
  - `RunCamp.Bundle Of(FoundationSession.RunPublication root)`.
  - `RunCamp.Bundle Decide(RunCamp.Bundle candidate, RunCamp.Interval interval)`.
  - `RunCamp.Bundle Act(FoundationSession.RunPublication root, RunCamp.Interval interval)`.
  - `int Walk(Context context, RunPopulation.Survivor survivor, long targetX, long reachSubunits)`.
  - `(RunCamp.Bundle candidate, RunCampPeople.Activity activity) Deposit(RunCamp.Bundle candidate, RunDefinitions definitions, RunCampPeople.Activity activity)`. The caller writes the returned activity.
  - `RunCamp.Bundle Apply(Context context, RunPopulation.Survivor survivor, Outcome outcome)`.
  - `FoundationSession.RunPublication Frame(FoundationSession.RunPublication root, RunCamp.Bundle bundle)`. It returns `root` itself when every bundle instance matches.
  - Diagnostic: `RUN_CAMP_OVERRIDE`.
- **Duty hooks:** each is nested in `internal static partial class RunCampDuty`.
  - `Roles.Decide(Context, Survivor, Activity) → Outcome?` and `Roles.Act(RunPublication root, RunCamp.Interval) → RunCamp.Bundle`.
  - `Upkeep.NecessaryFood`, `Upkeep.EssentialRestocking` and `Upkeep.Equipment`, each with the Decide signature, plus `Upkeep.Act`.
  - `Gather`, `Hunt`, `Haul` and `Build`, each with `Decide` and `Act`.
- **RunCampPeople:**
  - `Advance` returns `RunCampPolicy.Decide(...)`.
  - State helpers: `ActivityOf(survivorId)`, `WithActivity(activity)` (kept in ordinal order), `WithIntent(survivorId, direction)` (0 removes the row) and `Release(survivorId)`.
  - `Reconcile` handles leases, deaths and references, and returns the same instance when nothing changes.
  - `Validate` reports problem `PEOPLE_HOSTILE`, raised as `RUN_SNAPSHOT_CAMP_PEOPLE_HOSTILE`.
- **RunLocomotion:**
  - `decimal? BarrierFace(ImmutableArray<RunWorld.SurvivorBarrier>, decimal contactX, int direction)`.
  - `Trace(..., decimal until, RunWorld? world = null)`.
- **RunCampTerritory:** `bool Passable(RunWorld world, decimal fromX, decimal toX)` and `bool Authored(State state)`. Authored is true when the territory has portals.
- **FoundationSession:**
  - `AdvanceCamp` now takes the step's snapshot and returns `(RunCamp.Bundle tick, RunDeathAndLoot.State loot)`.
  - The new private static `ActCamp` builds the candidate root, calls `RunCampPolicy.Act` and applies `RunDeathAndLoot.ApplyDeaths` to the fatal hits beyond the tick's count.
  - `FinishStep` reconciles loot with the acted loot. It is still `private static`.

## Hand-offs to later plans (verbatim)

- **07-14 (Roles).** Fill `RunCampDuty.Roles.Decide` and `Act`:
  - cargo-first after a job change, with `RunCampPolicy.Walk` to the main building and `Deposit`;
  - Waiting for equipment;
  - warrior guarding and engagement beyond the self-defense this plan gives.
  Threatened warriors are already Defending through the immediate-self-defense slot; 07-14 may set the warrior engagement activity kind.
- **07-15 (Upkeep).** Fill `NecessaryFood`, `EssentialRestocking`, `Equipment` and `Act`. Eating goes through `RunFood.Prepare` on the frame root in `Act`, and arrow refill and fallback sit beside `RunCombat`. Every exterior target goes through `Apply` and `Permit`.
- **07-16 (Gather).** Fill `Gather.Decide` and `Act`. Call `RunCampSafety.Permit` before collecting at a spot, and accrue exterior work only until `Context.NightfallAt`. AC-04 for real gathering is re-verified there (B-15 style: this plan's gate witnesses use synthetic outcomes).
- **07-19 (Hunt and Haul).** Bow shots go in `Hunt.Act` through `RunCombat.Prepare` on the frame root; arrows resolve in the next Step's sweep. Hauling reserves through `RunCampPeople`, and interruption and lease release them automatically. Delivery uses `Deposit`.
- **07-22 (Build).** Fill `Build.Decide` and `Act`. Map `Permit` reasons to the site Waiting values (Danger, Night, Route; D-18). Count only working activity records as contributors; the policy never edits orders.
- **07-17 (next RunProjectiles.cs writer, wave 5).** Pass `world: current.World` to `RunLocomotion.Trace` in `RunProjectiles.Contacts`, so arrow-contact slices stop at survivor barriers exactly as movement does. Until then, only those slices ignore barriers; movement itself already stops.
- **07-25 (cues).** Key the D-17 2 s cue on CampEvents rows of Kind InterruptedDanger or InterruptedNightfall; Subject is the survivor ID.
- **07-26 (hardening).** Prove the authored-camp coherence of people activities, intents and reservations across a whole-camp round trip, plus guest projection convergence (B-18), and four-participant concurrency.
- **07-27 (headless drivers).** Step at most 1 s around danger, nightfall and arrival transitions (Pitfall 4). An NPC can pass its target by at most walk speed × step length before it re-decides.
- **07-31 (phase end).** rendered.world's ±99 000 stop now comes from this plan's collision.

Additional notes:

- The amended `SafetyTracer_DistantThreat_LeavesTheWorkerAlone` puts survivor-02 at +50 000, inside right.clearing.1's 6 u extent. It is a contributor to a seeded Clearing order (WorkDone 2.5), and the stand-in is at +62 001, 12.001 u from both the worker and the clearing. This is the 07-22 / 07-29 K-07 seed, so 07-22's dispatcher keeps the assertion true.
- `Phase06InventoryTests.Seed` cannot run after a snapshot restore in the same session: `SavedLayout.AllowsContinuation` rejects the layout-less inventory it builds. Seed any inventory before restoring. The Phase07SafetyTests helpers already do this.

## Outline deviation 4 (same-wave test failures)

None. 07-11 and 07-12 had no committed same-wave test classes on the branch at this revision. Every Phase 6 Tier-1 class that starts through `CreateFromResources` passed under the barrier collision: Phase06Load, Inventory, Melee, Movement, Population and Recovery, plus Phase06Bow and FoundationMovementTests. None walks a survivor past ±99 u in an authored camp.

## Plan-close verification

| Command | Revision | Invocation | Result |
|---|---|---|---|
| `node src/godot-game/tools/workspace-cleanup.cjs` | 3d11066 | n/a | 120.5 GiB free on the checkout drive, 12.9 GiB on the profile drive |
| `node src/godot-game/tools/game-tests/check.cjs --pr` | 3d11066d542324888b6c216d3fd77fc2ec7eda97 (clean) | `feb39154-1418-42e4-9ef2-ca06389d423f` | Exit 0, PASS 4/4 (basic.strict-build, basic.repository, basic.pure, basic.headless). basic.pure ran 397 tests: 397 passed, 0 failed, 0 skipped. `failures` empty, `clean: true`, 80 621 ms |
| `node src/godot-game/tools/game-tests/check.cjs --group phase06.headless` | 3d11066 | `29832d31-a371-43b9-a089-ac61085ab3e5` | Exit 0, PASS 6/6 (world, start, inventory, combat, lifecycle, lan-privacy) |
| Task 4 partial edge census (`node -e ... edge-check.cjs 7`) | 3d11066 | n/a | Exit 0. E082 to E088 are discovered; only later plans' edges remain EDGE_TEST_MISSING |
| Task 4 hook-order check (`node -e ... RunCampPolicy.cs`) | 3d11066 | n/a | Exit 0 |

Per-task cadence (test DLL with `PHASE1_ROOT` set; every run Failed 0, Skipped 0):

- **Task 1:**
  - strict build `e867dc5a-fb9c-470c-8b0d-8624d0ad2d90` PASS.
  - Phase07SafetyTests 7/7, Phase07CampSeamTests 21/21, Phase07PopulationTests 8/8, Phase07CampWireTests 22/22.
- **Task 2:**
  - strict build `d3de91cd-ad5d-47d5-a2ac-82f1f423017a` PASS.
  - Phase07MovementTests 12/12, FoundationMovementTests 2/2, Phase07WorldTests 16/16, Phase06BowTests 12/12, Phase07SafetyTests 7/7.
  - Also run: Phase06 Movement 4/4, Load 7/7, Inventory 21/21, Melee 14/14, Population 9/9, Recovery 4/4.
- **Task 3:**
  - strict build `92a23dcb-0a69-4039-9588-6f622b9d4efc` PASS.
  - Phase07SafetyTests 14/14, Phase07CampSeamTests 21/21, Phase06SnapshotTests 8/8, Phase06MeleeTests 14/14.
  - Also run: Phase06Succession 7/7 and Death 7/7.
- **Task 4:**
  - strict build `0c628de8-b72c-4a51-a924-70da9286b8a9` PASS.
  - Phase07SafetyTests 22/22, Phase07MovementTests 12/12, the order check (exit 0) and the partial census (exit 0).

All acceptance greps pass:

- `RunCampPolicy.Decide(` 1 and `PEOPLE_HOSTILE` 1 in RunCampPeople.
- Escape, Home and `Safety(` 1 each in RunCampSafety.
- BarrierFace 1 and SurvivorBarriers 1 in RunLocomotion.
- `Passable(` 1 in RunCampTerritory, and `RunCampTerritory.Passable(` 2 in RunCampSafety.
- `Permit(` 1.
- 4 matches for the Walk, Deposit and Apply pattern.
- In FoundationSession: `RunCampPolicy.Act(` 1, `RunDeathAndLoot.ApplyDeaths(` 2, and the line `private static RunPublication FinishStep` is unchanged.
- In RunCampPolicy: `RunCombat.Prepare(` 1, `Frame(` 1, `RUN_CAMP_OVERRIDE` 1 and `OverridePriority` 1.
- 7 `Phase07_E08N_` methods.
- Exactly six `RunCampDuty.*.cs` files.
- The publishing-method and role-ID greps print 0 for every policy, safety and duty file.

Known and not a `--pr` failure: R-67.positive (`SuppressionTests.Scan_ActualRepository_AcceptsExactPermissions`) is outside Tier 1 and was not run here. 07-30 rebinds it.

No game window opened. No rendered group, rule suite, full census or binding chain ran.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] The DistantThreat seed follows the orchestrator amendment**
- **Found during:** Task 1.
- **Issue:** The plan's base seed has the worker at +30 000 and the stand-in at +42 001. The amendment requires the worker to stand within right.clearing.1's 6 u extent (the clearing is at +50 000), and the stand-in to be more than 12 000 subunits from both the worker and the clearing.
- **Fix:** The worker is at +50 000 with a seeded Clearing order on right.clearing.1, and the stand-in is at +62 001. The test still asserts that the activity, reservation and position are unchanged and that CampEvents stays empty across five Steps. It also asserts the order's contributors.
- **Commit:** ae53a47.

**2. [Rule 2 - Correctness] Idle transitions create no empty record**
- **Issue:** When a survivor without a record ends a flee as Idle, writing an empty Idle record would change the People state every Step. That would break the "unchanged instance" truths in E084 and E087 and the 07-01 seam sameness.
- **Fix:** A transition to Idle writes a record only when one already exists or the survivor carries cargo.
- **Commit:** ae53a47.

**3. [Rule 3 - Analyzer shape]**
- Line length, named arguments, ordinal string comparison and member order adjustments.
- The self-defense and nightfall pair is a small `DefendThenRetreat` helper, so the override switch stays one arm per DT-07 entry.
- `RunCampSafety.ContactX` was added as the one contact-x helper.

### TDD note

All four tasks carry `tdd="true"` on an `execute` plan. As in 07-01 and 07-05 to 07-09, each task's tests were written with its implementation and committed in the same task commit, because the hooked strict build rejects test code that does not compile. This is recorded in `.planning/WINDOWS.md` (deviation entry for 07-10).

**Total deviations:** 2 auto-fixed (1 amendment seed, 1 correctness), plus analyzer shapes. **Impact:** none on the planned contract.

## Known Stubs

| File | Stub | Owner |
|---|---|---|
| src/godot-game/core/RunCampDuty.Roles.cs | `Decide` returns null; `Act` returns the frame | 07-14 |
| src/godot-game/core/RunCampDuty.Upkeep.cs | `NecessaryFood`, `EssentialRestocking` and `Equipment` return null; `Act` returns the frame | 07-15 |
| src/godot-game/core/RunCampDuty.Gather.cs | `Decide` returns null; `Act` returns the frame | 07-16 |
| src/godot-game/core/RunCampDuty.Hunt.cs, RunCampDuty.Haul.cs | `Decide` returns null; `Act` returns the frame | 07-19 |
| src/godot-game/core/RunCampDuty.Build.cs | `Decide` returns null; `Act` returns the frame | 07-22 |

These are the plan's intended seams and are recorded as one stub entry in `.planning/WINDOWS.md`.

## Threat surface

All new surface is covered by the plan's threat model:

- **T-07-46:** PEOPLE_HOSTILE, collision for every living non-hostile survivor, and reconcile pruning.
- **T-07-47:** leased survivors are skipped by Decide and Act, and leasing releases their claims.
- **T-07-48:** Act is pure, deaths are applied once, and the final inventory passes ValidInventory.
- **T-07-49:** one face rule is shared by movement and Passable. The residual risk is arrow slices until 07-17.
- **T-07-50:** cost is bounded, and plain sessions skip the policy.

No endpoint, protocol member, snapshot member, action kind or public type was added.

## Cleanup

The results above were recorded first. Then `node src/godot-game/tools/workspace-cleanup.cjs --apply --path <entry>` deleted only the two `imported-game` payloads from this plan's runs:

- `.local/runs/game-tests/feb39154-1418-42e4-9ef2-ca06389d423f/basic.headless/76e63568-735e-4eb3-b2dd-73aa0799e3d7/imported-game`
- `.local/runs/game-tests/29832d31-a371-43b9-a089-ac61085ab3e5/e2055c60-e71d-4d29-a41e-6d19232118b7/imported-game`

All reports and the small strict-build runs stay until the phase ends.

## How to reproduce

From the worktree root at 3d11066, with `PHASE1_ROOT` set to that root for the DLL runs:

```
node src/godot-game/tools/game-tests/check.cjs --case basic.strict-build
dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class *Phase07SafetyTests
dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class *Phase07MovementTests
node src/godot-game/tools/game-tests/check.cjs --pr
node src/godot-game/tools/game-tests/check.cjs --group phase06.headless
node src/godot-game/tools/game-tests/edge-check.cjs 7
```

## Self-Check: PASSED

All ten created files exist. Commits ae53a47, df77e17, 862b18b and 3d11066 are ancestors of HEAD.
