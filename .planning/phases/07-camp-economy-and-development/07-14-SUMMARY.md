---
phase: 07-camp-economy-and-development
plan: "14"
subsystem: core
tags: [csharp, camp-policy, roles, job-change, stash-deposit, guarding, tier-1]

requires:
  - phase: 07-camp-economy-and-development
    provides: "07-07 camp-role transaction (ChangeRole, JobAssigned, RunPopulation.Ordinary); 07-10 Roles hook stubs, RunCampPolicy Context/Outcome/Apply/Walk/Deposit/Act strike loop, RunCampSafety.IsCivilian, RunCampTerritory.Passable, people State helpers and Reconcile"
provides:
  - "RunCampPeople JobChanges marker (State and Data), Changing, WithJobChange, WithoutJobChange, PEOPLE_JOB_CHANGE validation and dead-marker reconcile"
  - "ChangeRole's accepted candidate marks the job change in the same commit as the role write and JobAssigned"
  - "Roles.Decide: cargo-first (Returning/Depositing), WaitingForEquipment, yield to Equipment, warrior Guarding; Roles.Act: deposits, marker clearing, warrior approach intents"
  - "Roles.Essentials, Missing, Supplies, Obsolete, Owes, AtStash, Post, GuardPost, StrikeReach"
  - "Phase07RolesTests (26 Tier-1 methods) with edges E061 to E067"
affects: [07-15, 07-17, 07-18, 07-19, 07-22, 07-26, 07-27, 07-29]

actuals:
  tokens: 28000
  tasks: 4
  commits: 4
plan_head_before: dea3df5471144f6cbb6ee124257239e11508e426
plan_head_after: 7a22c75946dc1d239f5ef6da7de933475117f1cf

tech-stack:
  added: []
  patterns:
    - "A pending job change is a separate ordinal marker list in the people state, never a role copy; only the ChangeRole commit writes it and only Roles.Act clears it"
    - "Role essentials are derived from DT-07 required items and combat weapon reach (melee group, ranged group, single items), with no role or item literal"
    - "Guard posts come only from RunWorld.Defense rows that pass the Borders predicate and name a camp wall site"

key-files:
  created:
    - src/godot-game/tests/verification/Phase07RolesTests.cs
  modified:
    - src/godot-game/core/RunCampDuty.Roles.cs
    - src/godot-game/core/RunCampPeople.cs
    - src/godot-game/core/RunCampActions.Economy.cs

key-decisions:
  - "A pending job change is the people-state marker JobChanges (ordinal survivor IDs); Survivor.Role stays the single role authority (B-10)"
  - "Depositing is a within-Step activity when the deposit completes: Roles.Act deposits and turns the record Idle in the same Step, so Depositing is published only while a deposit cannot complete"
  - "A Guarding warrior at its post returns no outcome only when it also holds no camp intent; a stale approach intent is cleared through Apply, so it never overshoots its post"
  - "Roles claims only Idle, WaitingForEquipment and Guarding records outside a pending change; when the stash can supply every missing essential group it yields to 07-15's Equipment hook"

requirements-completed: [NPC-03]

coverage:
  - id: D1
    description: "Paid job change marks the survivor; cargo and obsolete role gear reach the stash before any new duty, keeping IDs, conditions, nesting, personal equipment and reserves (AC-14, AC-15)"
    requirement: "NPC-03"
    verification:
      - kind: unit
        ref: "Phase07RolesTests#RolesTracer_JobChange_DepositsCargoAndClubFirst, RolesTracer_AwayAfterChange_ReturnsThenDeposits, RolesTracer_NothingToDeposit_ClearsTheMarker, RolesMarker_SnapshotEdits_RoundTripOrReject, RolesMarker_DeadSurvivor_IsPruned, RolesTracer_PlainSession_ChangesRoleOnly"
        status: pass
    human_judgment: false
  - id: D2
    description: "Waiting for equipment from data-derived essentials; yield when the stash can supply (AC-15, D-06)"
    requirement: "NPC-03"
    verification:
      - kind: unit
        ref: "Phase07RolesTests#Essentials_RoleGroups_FollowRequiredItems, Waiting_EmptyStash_KeepsRoleAndWaits, Waiting_StashSupplies_YieldsTheDecision, Waiting_AwayFromStash_WalksBackToWait, Waiting_CivilianRoles_NeverWait, Waiting_OtherDuty_IsNotClaimed"
        status: pass
    human_judgment: false
  - id: D3
    description: "Warrior guarding of the nearest completed living camp wall or the refuge, re-targeting on destruction, engagement with real equipment (AC-16)"
    requirement: "NPC-03"
    verification:
      - kind: unit
        ref: "Phase07RolesTests#Guard_NearestCompletedWall_IsTheDestination, Guard_NoWall_UsesTheRefuge, Guard_WallDestroyed_WalksToTheNextPost, Guard_OtherDutyOrCivilian_IsLeftAlone, Engage_MeleeWarrior_ClosesStrikesAndReturns, Engage_Archer_ShootsWithoutClosing, Engage_BlockedOrCivilian_NeverCloses"
        status: pass
    human_judgment: false
  - id: D4
    description: "Edges E061 to E067"
    requirement: "NPC-03"
    verification:
      - kind: unit
        ref: "Phase07RolesTests#Phase07_E061_PresenceDepositAndPostLimitsAreInclusive ... Phase07_E067_RacingChangesAndControlConverge"
        status: pass
      - kind: command
        ref: "Task 4 partial edge census (edge-check.cjs 7)"
        status: pass
    human_judgment: false

duration: 50min
completed: 2026-12-01
status: complete
---

# Phase 7 Plan 14: Paid Jobs Take Effect in the Camp Summary

**An accepted camp-role change now marks the survivor in the same commit as the role write. In an authored camp the survivor walks back to the stash if needed and deposits its collected cargo and its obsolete role gear (cargo first, each in ascending item ID) before any new duty. It keeps its outfit, bags, reserves, item IDs, exact conditions and nested contents. A role whose data-derived essentials are missing and not in the stash shows Waiting for equipment at the main building and keeps the role; no item is created. Warriors guard the nearest completed living camp wall, or the main refuge when there is none, and re-target on foot when it is destroyed. A melee warrior closes on a local hostile stand-in to its weapon's reach and kills it; an archer shoots from where it stands.**

## Performance

- **Duration:** about 50 min (about 15:55Z to 16:47Z, 2026-12-01)
- **Tasks:** 4 of 4
- **Files:** 1 created, 3 modified (1910 insertions, 23 deletions)

## Accomplishments

- **Task 1, tracer (b7aa51f):**
  - `RunCampPeople`: the `JobChanges` marker, its helpers, `PEOPLE_JOB_CHANGE` and the reconcile pruning.
  - ChangeRole marks the target.
  - Roles cargo-first Decide and the deposit Act.
  - Six tracer and marker methods.
  - Tracer gate: the automated verify was re-run before expansion and passed (strict build; Roles 6/6, RoleChange 8/8, CampSeam 21/21, Population 8/8, Safety 22/22).
- **Task 2 (7272276):** `Essentials`, `Missing`, `Supplies`, WaitingForEquipment and the yield to Equipment, with six methods.
- **Task 3 (abdda4f):** `Post`, `GuardPost`, `StrikeReach`, Guarding, and the Defending approach in Act, with seven methods.
- **Task 4 (7a22c75):** `Phase07_E061` to `Phase07_E067`. No Roles fix was needed.

## Final names and signatures

There are no renames against "Artifacts this phase produces".

- **RunCampPeople:**
  - State member `ImmutableArray<string> JobChanges`. It is ordinal, has no duplicates and starts empty. The `State` constructor gains a `jobChanges` parameter.
  - `State.WithJobChanges(ImmutableArray<string>)`.
  - `Data.JobChanges` (`public required string[]`), captured in ordinal order.
  - `internal static bool Changing(State, string survivorId)`.
  - `internal static State WithJobChange(State, string survivorId)` and `WithoutJobChange(State, string survivorId)`. Each returns the same instance when nothing changes.
  - Validate:
    - `PEOPLE_HOSTILE` now also covers a marker that names a Hostile survivor.
    - `PEOPLE_JOB_CHANGE` (`RUN_SNAPSHOT_CAMP_PEOPLE_JOB_CHANGE`) rejects a default list, an invalid ID, an unknown or dead survivor, and duplicate or out-of-order entries.
  - Reconcile drops the markers of dead or vanished survivors. Leased survivors keep theirs.
- **RunCampActions (Economy):** the accepted ChangeRole candidate is `current.Camp.WithPeople(WithJobChange(...)).WithEvent(JobAssigned, ...)`. It still charges last through `RunCampPayment.Charge`.
- **RunCampDuty.Roles:**
  - `Decide(Context, Survivor, Activity) → Outcome?` and `Act(RunPublication, Interval) → RunCamp.Bundle`.
  - `ImmutableArray<ImmutableArray<string>> Essentials(RunDefinitions, string role)`.
  - `ImmutableArray<ImmutableArray<string>> Missing(RunInventory, RunDefinitions, Survivor)`.
  - `bool Supplies(RunInventory, ImmutableArray<ImmutableArray<string>> missing)`.
  - `ImmutableArray<long> Obsolete(RunInventory, RunDefinitions, Survivor, Activity)`.
  - `bool Owes(RunInventory, RunDefinitions, Survivor, Activity)`.
  - `bool AtStash(RunWorld, Survivor)`.
  - `sealed record Post(string? Id, long X)`.
  - `Post GuardPost(RunCampSites.State, RunWorld, decimal x)`.
  - `decimal? StrikeReach(RunInventory, RunDefinitions, Survivor)`.

## People activity TargetId conventions (for 07-18)

- **Guarding:** TargetId is the guarded camp wall site ID, or null for "Guarding the main refuge". GuardPost guards only Defense rows whose ID names a `SiteKind.Wall` site, so the target always resolves.
- **Returning, Depositing, WaitingForEquipment and Idle:** TargetId is always null.
- **Depositing:** this activity is published only while a deposit cannot complete, for example an unfit item kept listed. A completed deposit turns the record Idle within the same Step. 07-18 should treat Depositing as a rare state.

## Hand-offs to later plans (verbatim from the plan)

- **07-15 (Upkeep, same wave).** Roles returns null when a survivor's missing essentials can all be supplied from direct stash cells. `Upkeep.Equipment` therefore receives those decisions and must acquire missing essentials, not only upgrades (R11 "acquire and upgrade"). While a survivor's job-change marker still owes the stash, Roles pre-empts Equipment; NecessaryFood and EssentialRestocking still run first in DT-07 order. A warrior Guarding at its post is non-busy, and Roles yields it. Replaced gear and obsolete role gear both go to the stash through `RunStash.Deposit`.
- **07-18 (People tab, same wave).**
  - Aligned with committed 07-18 (orchestrator note): Guarding carries a camp wall site ID, or null for "Guarding the main refuge". GuardPost guards only Defense rows whose ID names a `SiteKind.Wall` site, so the target always resolves.
  - Returning, Depositing and WaitingForEquipment carry TargetId null, so 07-18 never meets an unresolvable target for them.
  - Recorded mismatch: the UI-SPEC detail line "Waiting for equipment: {requirement} in the stash." needs a requirement. This plan does not put it on the wire. 07-18 renders it from the role's gear requirements, which it already shows (D-07). If the exact missing item must appear, the follow-up belongs to 07-26 or the orchestrator: a private People field or a TargetId kind that 07-18 resolves. `Roles.Missing` supplies it in Core.
  - Job buttons stay enabled for waiting survivors. Waiting is an activity, not a role.
- **07-17 (structures, same wave).** Roles reads only `Defense.Id`, `Contact`, `IsWall`, `Completed` and `Living`. Keep frames `Completed` false and upgrading structures `Completed` true, so guards follow completed walls only. If the constructor changes, `Phase07RolesTests`'s wall seeding adapts, recorded in whichever SUMMARY lands second.
- **07-19 (Hunt and Haul).** Roles claims a survivor only from Idle, WaitingForEquipment or Guarding outside a pending change, so it never interrupts Hunting, Hauling or Delivering. Hunt.Decide must check a usable bow and arrows itself, because Roles yields when the stash can supply them. A warrior at its post may haul (DT-07 `warriorPriority`).
- **07-22 (Build).** A marked unassigned survivor deposits before it can be dispatched; nothing else changes for unassigned workers.
- **07-26 (hardening).**
  - Include `JobChanges` and the Roles activity records in the whole-camp round trip.
  - Prove guest projection convergence of these People rows (B-18).
  - Give role-change races their four-participant form (AC-07, E164).
  - Take over any 07-10 test assertion recorded under outline deviation 3.
- **07-27 (headless drivers).**
  - Scenario rows for AC-14/15/16: a job change at the main building with cargo and obsolete gear, and waiting for equipment after stash bows are withdrawn.
  - Warrior guarding with a real wall built by 07-17. In camp-breach, a melee-warrior at the refuge engages the stand-in pair; in camp, the pair lies beyond left.wall.1 (07-11 hand-off).
  - `fixture-structure-attack` destroying the guarded wall shows re-targeting without teleport.
  - Step at most 300 ms during a melee approach (1 s steps can carry a warrior back and forth across a reach window narrower than one Step's walk), and at most 1 s around other transitions.

Additional hand-off notes:

- **07-18:** a completed deposit is never published as Depositing (see the conventions above).
- **07-15:** a new authored-camp Step on a fresh session mints items during the opening. Like the 07-10 helpers, `Phase07RolesTests.Camp()` steps once before seeding.

## Outline deviation 3 (07-10 warrior assertions)

None. `Phase07SafetyTests` passed 22/22 after every task, so no 07-10 assertion conflicted with guarding or approach. `Warriors_DangerAndNightfall_KeepCombatDuty` still holds: its warriors carry no melee weapon while the stash holds clubs, so Roles yields to Equipment and gives them no Guarding.

## Wall seeding and 07-17

07-17 has not landed on the branch, so the `RunWorld.Defense` constructor is unchanged. Walls are seeded with `TryReplaceRunWorld` and `Defense(id, contact, completed, living, isWall, health)` rows. The IDs are the authored site IDs `left.wall.1` and `right.wall.1`, at the authored X from `RunCampSites`, or at test-chosen contact X for the edge geometry. No adaptation was needed.

## Plan-close verification

| Command | Revision | Invocation | Result |
|---|---|---|---|
| `node src/godot-game/tools/workspace-cleanup.cjs` | 7a22c75 | n/a | 119.4 GiB free on the checkout drive, 12.9 GiB on the profile drive |
| `node src/godot-game/tools/game-tests/check.cjs --pr` | 7a22c75946dc1d239f5ef6da7de933475117f1cf (clean) | `c6317484-cefe-455c-b89a-f3f4f333aaab` | Exit 0, PASS 4/4 (basic.strict-build, basic.repository, basic.pure, basic.headless). basic.pure ran 496 tests: 496 passed, 0 failed, 0 skipped. `failures` empty, `clean: true` |
| Task 4 partial edge census (the plan's `node -e ... edge-check.cjs 7` logic) | 7a22c75 | n/a | Exit 0. E061 to E067 are discovered; only later plans' edges remain EDGE_TEST_MISSING (104 IDs) |

Per-task cadence (test DLL with `PHASE1_ROOT` set; every run Failed 0, Skipped 0):

- **Task 1:** strict build `92b7c37b-2d12-4110-b8d4-e984aad92711` PASS. Roles 6/6, RoleChange 8/8, CampSeam 21/21, Population 8/8, Safety 22/22, Movement 12/12, CampWire 22/22 and Recruit 8/8.
- **Task 2:** strict build `8397774f-ccac-4e89-acd5-d03ca709eea3` PASS. Roles 12/12 and Safety 22/22.
- **Task 3:** strict build `3d413ee3-a945-44e3-ac8f-5933f4106350` PASS. Roles 19/19, Safety 22/22 and Movement 12/12.
- **Task 4:** strict build `6595f53f-3bb1-4308-9da2-24ff1c11ee37` PASS. Roles 26/26, run twice (race stable), plus RoleChange 8/8, Safety 22/22 and CampSeam 21/21.

All acceptance greps pass:

- RunCampActions.Economy: `WithJobChange(` 1.
- RunCampPeople: `JobChanges` 22 and `PEOPLE_JOB_CHANGE` 3.
- RunCampDuty.Roles:
  - `RunCampPolicy.Deposit(` 1 and `RunStash.Deposit(` 1.
  - `RequiredItems` 3, `ActivityKind.WaitingForEquipment` 4 and `StashCell` 1.
  - `IsWall` 2, `ActivityKind.Guarding` 5, `RunCampSafety.IsCivilian(` 2, `RunCampTerritory.Passable(` 1, `SiteKind.Wall` 2 and `Fists` 1.
  - The publishing-call, role or item literal, and minting greps each print 0.
- Phase07RolesTests: 7 `Phase07_E06N_` methods, and 0 matches for other plans' edges.

Known and not a `--pr` failure: R-67.positive (`SuppressionTests.Scan_ActualRepository_AcceptsExactPermissions`) is outside Tier 1 and was not run here. 07-30 rebinds it.

No game window opened. No rendered group, rule suite, full census or binding chain ran.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] A guard at its post clears a stale approach intent before going quiet**
- **Found during:** Task 3.
- **Issue:** Returning null as soon as a Guarding warrior is within 3 u of its spot would keep the walking intent from the previous decision. The warrior would then walk past its post on the next Step.
- **Fix:** Decide returns null only when the warrior is at its post and also holds no camp intent. Otherwise it returns the same Guarding outcome, and Apply's Walk gives direction 0.
- **Files modified:** src/godot-game/core/RunCampDuty.Roles.cs.
- **Commit:** abdda4f.

**2. [Rule 3 - Test shape] `Camp()` steps once before seeding**
- **Issue:** The first Step of a fresh authored camp mints its opening items, 18 in the default content. Without a first Step, "the inventory is unchanged after one Step" assertions fail for reasons unrelated to Roles.
- **Fix:** `Phase07RolesTests.Camp()` constructs the authored "combat" session, steps 1 000 ms (as 07-10's `Gatherer` and `Warriors` do), then calls `AtCamp`.
- **Commit:** b7aa51f.

**3. [Design clarification] Depositing within one Step; E064 ordering proof**
- **Issue:** The tracer requires the deposit to complete in the first Step after the change, so a completed deposit is never published as Depositing.
- **Proof:** E064 proves "Returning, then Depositing, then Guarding" in two parts:
  - Direct `Roles.Decide` calls give Depositing (TargetX null) at the anchor and Returning (TargetX = anchor) away from it.
  - The published sequence is Returning, Returning, Idle (deposited, marker cleared), Guarding. No published state is Guarding while the marker is set.

**4. [Note] A null marker list rejects at the codec**
- The snapshot codec deserializes with `RespectNullableAnnotations`, so a null `JobChanges` is rejected before Validate runs. The rejection still keeps the previous publication. `Restore` maps null to a default array, and Validate rejects that with `PEOPLE_JOB_CHANGE` as defense in depth.

**5. [Note] Hand slot literals**
- `StrikeReach` reads the `left-hand` and `right-hand` slot names from a private static readonly array, the same literals `RunCombat` uses. These are slot names, not role or item IDs, so the literal grep stays at 0.

**6. [Note] E067 order record**
- The same-target race asserts the invariants that hold in either host order: exactly one Accepted, the other NotEligible, one charge, one JobAssigned and one marker. The loser's money is checked as unchanged. Which order occurred is not written to test output.
- The lease race runs both orders deterministically, lease-before and change-before, on survivor-02.

### TDD note

All four tasks carry `tdd="true"` on an `execute` plan. As in 07-01 and 07-05 to 07-13, each task's tests were written with its implementation and committed in the same task commit, because the hooked strict build rejects test code that does not compile. This is recorded in `.planning/WINDOWS.md` as a deviation entry for 07-14.

**Total deviations:** 1 bug fix (Rule 1), 1 test shape (Rule 3) and 4 notes. **Impact:** none on the planned contract.

## Known Stubs

None added. The 07-10 Roles stub is resolved. The Upkeep, Gather, Hunt, Haul and Build hooks stay with their owner plans.

## Threat surface

The plan's threat model covers every new surface:

- **T-07-66:** marker validation and pruning.
- **T-07-67:** leased, dead and Hostile survivors are skipped. Only the survivor's own cargo and obsolete gear move.
- **T-07-68:** only `RunCampPolicy.Deposit` and `RunStash.Deposit` move items. Nothing is minted, quick references are invalidated, and FinishStep validates.
- **T-07-69:** cost is bounded.
- **T-07-70:** approach intents go only to non-civilian Defending survivors, toward living Hostile survivors, on passable routes.

No endpoint, protocol member, action kind or public type was added. One internal snapshot member (`People.JobChanges`) was added, and the document version is unchanged.

## Cleanup

The results above were recorded first. Then `node src/godot-game/tools/workspace-cleanup.cjs --apply --path <entry>` deleted only the `imported-game` payload of this plan's `--pr` run: `.local/runs/game-tests/c6317484-cefe-455c-b89a-f3f4f333aaab/basic.headless/2cd5a076-238e-4da7-b82d-3e82f073e84b/imported-game`. All reports and the small strict-build runs stay until the phase ends.

## How to reproduce

From the worktree root at 7a22c75, with `PHASE1_ROOT` set to that root for the DLL runs:

```
node src/godot-game/tools/game-tests/check.cjs --case basic.strict-build
dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class *Phase07RolesTests
dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class *Phase07SafetyTests
node src/godot-game/tools/game-tests/check.cjs --pr
node src/godot-game/tools/game-tests/edge-check.cjs 7
```

## Self-Check: PASSED

Phase07RolesTests.cs exists. Commits b7aa51f, 7272276, abdda4f and 7a22c75 are ancestors of HEAD.
