---
phase: 07-camp-economy-and-development
plan: "07"
subsystem: core
tags: [csharp, camp, recruitment, population, jobs, eligibility, tier-1]

requires:
  - phase: 07-camp-economy-and-development
    provides: "07-01 receipt-fenced ApplyCampAction and camp people section; 07-02 Recruitment, Opening and Roles definitions; 07-05 SurvivorOrdinal and the camp header; 07-06 RunCampPayment.Charge, RunStash.EquipNew and AtMainBuilding"
provides:
  - "RunPopulation.SurvivorId, Ordinary and Admit"
  - "RunCampPeople.NextRecruit, CompletedMainTier, Counts and a live Capacity reader"
  - "camp-recruit and camp-role handlers with strict terms, RoleTarget and the recruit and role eligibility rows"
affects: [07-14, 07-17, 07-18, 07-20, 07-26, 07-27, 07-29]

actuals:
  tokens: 25000
  tasks: 3
  commits: 3
plan_head_before: 303b18b9f51213472c80d099de95c00c2fb65403
plan_head_after: 490132afe5977928f98743f395517b32a4762060

tech-stack:
  added: []
  patterns:
    - "Handler check helpers (RecruitBlock/Admission, TargetStatus/Unassignment) are shared by the handler and its eligibility rows, so each row's status is what the handler returns"
    - "Capacity is derived from population, roles, leases and the Main structure on every read and is never stored"

key-files:
  created:
    - src/godot-game/tests/verification/Phase07RecruitTests.cs
    - src/godot-game/tests/verification/Phase07RoleChangeTests.cs
    - src/godot-game/tests/verification/Phase07PopulationTests.cs
  modified:
    - src/godot-game/core/RunPopulation.cs
    - src/godot-game/core/RunCampPeople.cs
    - src/godot-game/core/RunCampActions.Economy.cs
    - src/godot-game/tests/verification/Phase07CampSeamTests.cs
    - src/godot-game/tests/verification/Phase07SaleTests.cs
    - src/godot-game/tests/verification/Phase07CampWireTests.cs

key-decisions:
  - "The fireside counts unleased ordinary survivors whose Role equals InitialRole; population counts every ordinary survivor (living, non-hostile), controlled ones included"
  - "FiresideLimit comes from the lowest-ID Main structure's CompletedTier, or Opening.InitialMainTier while no Main structure exists; a pending upgrade never raises it"
  - "Recruit checks run OutOfReach, StaleQuote, PopulationLimit, FiresideFull, then InsufficientMoney through Charge; job changes run OutOfReach, unknown role, SurvivorGone, hostile, Controlled, NotAtMainBuilding, same role, StaleQuote, FiresideFull, then InsufficientMoney"

requirements-completed: [NPC-01, NPC-02]

duration: 25min
completed: 2026-12-01
status: complete
---

# Phase 7 Plan 07: Recruitment, Population Limits and Paid Job Change Summary

**A player at the main building buys one basic unassigned recruit for 12 carried money. The recruit gets the next canonical ID from the persisted counter and only a shirt, trousers and boots, and a queued Respawn can take it on the same publish. Purchases respect the completed-tier fireside limit (8/12/16) and the total cap of 100. Survivors at the main building can change jobs for the destination role's price, and the current job is free. The People header now gets live counts, plus a recruit row and per-survivor job rows with their live reasons.**

## Performance

- **Duration:** about 25 min (12:37Z to 13:02Z, 2026-12-01)
- **Tasks:** 3 of 3
- **Files:** 3 created, 6 modified (1537 insertions, 27 deletions)

## Accomplishments

- **Task 1, tracer (1474c81):**
  - `RunPopulation.SurvivorId`, `Ordinary` and `Admit`.
  - `RunCampPeople.NextRecruit`, `CompletedMainTier` and `Counts`; `Rows` now reads through `Ordinary`.
  - The `Recruit` handler, with `RecruitData`, `RecruitBlock`, `Admission`, `RecruitCandidate` and `NewRecruit`.
  - camp-recruit leaves `StubKinds`.
  - The recruit tracer and E047, E048, E049, E051 and E052.
  - Tracer gate: the automated verify was re-run and passed before expansion.
- **Task 2 (6ed6add):**
  - The `ChangeRole` handler, with `RoleData`, `RoleTerms`, `TargetStatus` and `Unassignment`.
  - `RoleTarget`, plus the `RoleEligibility` and `RoleRow` rows.
  - camp-role leaves `StubKinds`, and the sale eligibility test now checks only camp-sell rows.
  - `Phase07RoleChangeTests`: 8 tests, no edge methods.
- **Task 3 (490132a):**
  - `Capacity(root)` returns `Counts(root)`.
  - The `RecruitEligibility` row.
  - The CampWire and CampSeam stub assertions were retired (see below).
  - `Phase07PopulationTests`: the header proof and E054 to E060.
  - E050 and E053, with the `Small`, `Capped` and `MainTier` helpers.

## Final names and signatures

- **RunPopulation:**
  - `internal static string SurvivorId(long ordinal)`: the invariant `survivor-{ordinal:D2}`. `Create` uses it.
  - `internal ImmutableArray<Survivor> Ordinary()`: `EligibleForControl` rows in StringComparer.Ordinal ID order.
  - `internal RunPopulation? Admit(Survivor survivor)`: null on a duplicate ID. Otherwise all rows are re-sorted in ordinal ID order, the same order snapshot restore uses, and leases, bindings and the generation are unchanged.
  - `Add`, `Candidates` and the other delivered members are unchanged.
- **RunCampPeople:**
  - `(string id, State state) NextRecruit(State state)`: checked increment.
  - `int CompletedMainTier(RunPublication root)`.
  - `Limits Counts(RunPublication root)`: never null.
  - `Limits? Capacity(RunPublication root)`: now returns `Counts(root)`. The signature is unchanged, so the 07-05 header compiles as is.
  - **Capacity record name:** `RunCampPeople.Limits(Fireside, FiresideLimit, Population, PopulationCap)`. This is the 07-01 name; the plan calls it the "capacity record".
- **RunCampActions (Economy partial):**
  - `internal static string RoleTarget(string survivorId, string roleId)` returns `survivorId + "/" + roleId`.
  - Private members: `Recruit`, `RecruitBlock`, `Admission`, `RecruitCandidate`, `NewRecruit`, `ChangeRole`, `RoleTerms`, `TargetStatus`, `Unassignment`, `RecruitEligibility`, `RoleEligibility`, `RoleRow`, `RecruitData` (`Price`) and `RoleData` (`Survivor`, `Role`, `Price`).
  - `EconomyEligibility` order: one camp-recruit row, then the camp-role rows, then the camp-sell rows.

## Wire requests and rows (for 07-14, 07-18 and 07-27)

- **`camp-recruit`:** exactly `{"Price": integer}`.
  - Outcomes, in check order: InvalidAction (any missing, extra, duplicate or mistyped member), OutOfReach, StaleQuote, PopulationLimit, FiresideFull, InsufficientMoney (from Charge), and Rejected (Admit or EquipNew null).
  - On Accepted:
    - The recruit stands at the stash anchor's X minus `World.Origin.X`, facing 1.
    - It has full health and stamina, the role `InitialRole` and no lease.
    - It owns `StartingOutfit` minted by `RunStash.EquipNew` into each item's own slot (IT-11 torso-clothing, IT-12 legs, IT-17 boots).
    - The camp appends `Recruited` (subject: the recruit) and then `Payment` (subject: the buyer).
- **`camp-role`:** exactly `{"Survivor": string, "Role": string, "Price": integer}`.
  - Outcomes, in check order:
    1. InvalidAction: JSON errors, or a Survivor or Role that fails `RunCamp.ValidId`.
    2. OutOfReach.
    3. NotEligible: unknown role.
    4. SurvivorGone: absent or dead target.
    5. NotEligible: hostile target.
    6. Controlled: any lease on the target, the actor's own survivor included.
    7. NotAtMainBuilding: the target is outside the 4 u reach.
    8. NotEligible: the current role, which costs nothing.
    9. StaleQuote: the price differs from the destination role's price.
    10. FiresideFull: a voluntary unassignment while the fireside is at or above its limit.
    11. InsufficientMoney.
  - On Accepted, only `Survivor.Role` changes; there is no item, position, activity or lease change. The camp appends `JobAssigned` (subject: the target) and then `Payment`.
- **Rows:**
  - One `camp-recruit` row: TargetId null, Price 12. Status order: OutOfReach, PopulationLimit, FiresideFull, InsufficientMoney (`RunCampPayment.Funds`), Accepted.
  - One `camp-role` row per `Ordinary()` survivor × configured role, in survivor ID order and then authored role order. TargetId is `survivor-03/gatherer`; Price is the destination price, or 0 for the current role. Status order: OutOfReach, Controlled, NotAtMainBuilding, NotEligible (current role), FiresideFull, InsufficientMoney, Accepted.
  - Hostile and dead survivors have no rows.

## Count rules (for 07-05, 07-17 and 07-18)

- **Population:** `Ordinary().Length`. It includes controlled survivors. It excludes hostile fixtures and dead survivors. Wildlife and guard slots are not population rows.
- **Fireside:** ordinary survivors whose Role equals `InitialRole` and that hold no lease. Away or working unassigned survivors count. Assigned survivors, including those waiting for equipment, do not.
- **FiresideLimit:** `Recruitment.FiresideCapacity(CompletedMainTier(root))`, or 0 for a tier below 1. With no Main structure, the tier is `Opening.InitialMainTier`. A pending Upgrade order leaves `CompletedTier`, and so the limit, unchanged.
- **PopulationCap:** `Opening.PopulationCap`.
- The counts are never stored and never clamped. An involuntary return reports, for example, 9 against 8.

## B-15 hand-off to 07-17

These fireside witnesses use a Main structure record seeded through a snapshot edit (`Phase07RecruitTests.MainTier`), not a real upgrade:

- E054: tiers 2 and 3 give limits 12 and 16.
- E056: a tier 1 Main with a pending Upgrade order to tier 2 keeps the limit at 8.

07-17 must re-verify them after a real main tier completion.

## Scoped edits to earlier Phase 7 test classes

- **Phase07CampSeamTests (07-01):**
  - `StubKinds` now excludes camp-sell, camp-recruit and camp-role. That leaves camp-build, camp-upgrade, camp-repair, camp-rebuild and camp-clear. The 07-06 camp-repair sample kind is kept.
  - Two 07-01 assertions that `RunCampPeople.Capacity(root)` is null now expect `Limits(7, 8, 8, 100)`: `CampSeam_FreshSession_HasEmptyPeopleAndResources` and `CampSeam_PeopleRows_ListLivingSurvivorsInOrdinalOrder`. See Deviations.
- **Phase07SaleTests (07-06):** `SaleEligibility_StockAndReach_ReportEachFood` no longer asserts single Unavailable camp-recruit and camp-role rows. It checks camp-sell rows only.
- **Phase07CampWireTests (07-05):**
  - Task 2 needed no edit.
  - In `CampView_StashReach_GatesStashValues`, the null assertions for the four counts now compare against `RunCampPeople.Capacity(root)`, for both the far and the near view. StashMoney and Foods stay null when far.
  - In `CampProtocol_BuilderOutput_ValidatesAndMutationsReject`, the mutation that set Fireside to 1 now sets it to null. See Deviations.

## Plan-close verification

| Command | Revision | Invocation | Result |
|---|---|---|---|
| `node src/godot-game/tools/workspace-cleanup.cjs` | 490132a | n/a | 121.2 GiB free on the checkout drive, 12.9 GiB on the profile drive |
| `node src/godot-game/tools/game-tests/check.cjs --pr` | 490132afe5977928f98743f395517b32a4762060 | `d2c1b079-ef3e-4309-9dbe-f5cb57b5e6fe` | Exit 0, clean tree, PASS 4/4 (basic.strict-build, basic.repository, basic.pure, basic.headless), `failures` empty |
| Task 3 partial edge census (`node -e ... edge-check.cjs 7`) | 490132a | n/a | Exit 0. E047 to E060 are all discovered. Plain `edge-check.cjs 7` lists only later plans' edges as EDGE_TEST_MISSING, and reports no unexpected or duplicate Phase 7 edge |

Per-task cadence:

- `check.cjs --case basic.strict-build` exited 0 before every commit. The final pre-commit pass was invocation `a3013bf0-3cfe-44c5-a435-e2a8b81f434b`.
- Test DLL runs with `PHASE1_ROOT` set:
  - Task 1:
    - `*Phase07RecruitTests` 6/6
    - `*Phase07CampSeamTests` 21/21
    - `*Phase06PopulationTests` 9/9
    - `*Phase06SuccessionTests` 7/7
    - `*Phase06SnapshotTests` 8/8
  - Task 2:
    - `*Phase07RoleChangeTests` 8/8
    - `*Phase07CampSeamTests` 21/21
    - `*Phase07SaleTests` 9/9
    - `*Phase07CampWireTests` 22/22
  - Task 3:
    - `*Phase07PopulationTests` 8/8 and `*Phase07RecruitTests` 8/8, three repeat runs each (race tests stable)
    - `*Phase07*` 115/115
    - `*Phase06*` 189/189
- Nothing failed or was skipped. No game window opened. No rendered group, rule suite, full census or binding chain ran.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Type] `SurvivorId` takes a `long` ordinal**
- **Found during:** Task 1.
- **Issue:** The plan says `SurvivorId(int ordinal)`, but the persisted `NextRecruitOrdinal` is `long`. An int parameter would need a narrowing cast in `NextRecruit`.
- **Fix:** `SurvivorId(long ordinal)`. `Create` passes its int ordinals through implicit widening. The acceptance grep still matches.
- **Commit:** 1474c81.

**2. [Rule 3 - Blocking] Retired 07-01 Capacity stub assertions in Phase07CampSeamTests**
- **Found during:** Task 3.
- **Issue:** Two 07-01 seam tests asserted that `Capacity(root)` is null. That is the stub this plan replaces, but the plan named only the CampWire assertion.
- **Fix:** Both now assert `Limits(7, 8, 8, 100)` for the fresh eight-survivor session. Nothing else changed.
- **Commit:** 490132a.

**3. [Rule 3 - Blocking] CampWire header mutation case**
- **Found during:** Task 3.
- **Issue:** The 07-05 protocol test mutated a null-count header to Fireside 1 to show partial counts are rejected. `FoundationCampProtocol.ValidCounts` accepts all-null or all-non-negative counts. Once the counts are live, Fireside 1 is valid.
- **Fix:** The mutation now sets Fireside to null on a live header, which still proves the all-or-none rule.
- **Commit:** 490132a.

**4. Test helper shapes**
- `Kill(session, params victims)` places the armed enemy 500 subunits beside the first victim. This is the KillTwo shape.
- `KillAlone(session, victim)` first moves the victim six units beyond the starting position. The enemy's sweep hits the starting survivors in a fixed order, so survivor-06 could not be targeted among them.
- `Grow` clones the last non-hostile survivor row.
- `Stash(session, offset)` moves the stash anchor for the 4000/4001 subunit reach edge.

**5. Analyzer-driven shapes**
- Lines and summaries were kept within 120 columns.
- `var` is used where required.
- Members are ordered by accessibility.
- `elementPredicate` is used, or `Any`/`All` with a boolean assertion, because Shouldly expression trees reject `is` patterns.

### TDD note

The tasks carry `tdd="true"` on an `execute` plan. As in 07-01, 07-05 and 07-06, each task's tests were written with its implementation and committed in the same task commit. The hooked strict build rejects test code that does not compile, so there is no separate RED commit. This is recorded in `.planning/WINDOWS.md` as a deviation entry.

**Total deviations:** 3 auto-fixed (1 type, 2 blocking test-scope), plus helper and analyzer shapes. **Impact:** none on behavior. Every deviation keeps the planned contract.

## Known Stubs

None added. The camp-recruit and camp-role stubs from 07-01 are resolved. The build, upgrade, repair, rebuild and clear kinds stay stubs for their owning plans.

## Threat surface

The plan's threat model covers every new surface:

- **T-07-31:** presence comes from host state through `AtMainBuilding`, and a leased target returns Controlled.
- **T-07-32:** strict terms, `ValidId`, configured roles and configured prices.
- **T-07-33:** the receipt fence, checked by E052, E053, E059, E060 and the role replay test.
- **T-07-34:** limits are checked before any effect, the counter uses checked arithmetic, and an ID collision returns Rejected.
- **T-07-35:** OutOfReach is checked first for every row, and money is read only from the actor's carried items.

No other endpoint, file access or trust boundary was added.

## Hand-offs

- **07-14:** build cargo-first duties and waiting for equipment on top of the `camp-role` transaction. The transaction writes only `Survivor.Role` and appends `JobAssigned`.
- **07-17:** re-verify the B-15 witnesses above after a real main tier completion. `CompletedMainTier` reads the lowest-ID Main structure.
- **07-18:** the header reads `RunCampPeople.Capacity`; the recruit row's status is the blocking reason. Job buttons use the `camp-role` rows (TargetId `survivor/role`). A fireside above its limit is reported unclamped and should be shown in warning emphasis.
- **07-26 / 07-27:** use the wire shapes above. Role rows number ordinary survivors × 5 (500 at the cap of 100).

## Cleanup

The results above were recorded first. Then `node src/godot-game/tools/workspace-cleanup.cjs --apply --path .local/runs/game-tests/d2c1b079-ef3e-4309-9dbe-f5cb57b5e6fe/basic.headless/86edd841-5e65-43f1-942c-a924dcaeb045/imported-game` deleted the only bulky payload. All reports and the strict-build runs stay until the phase ends.

## How to reproduce

From the worktree root `D:/GitWorktrees/KingdomZombies/kz-07-camp-economy-and-development` at 490132a, with `PHASE1_ROOT` set to that root for the DLL runs:

```
node src/godot-game/tools/game-tests/check.cjs --case basic.strict-build
dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class *Phase07RecruitTests
dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class *Phase07RoleChangeTests
dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class *Phase07PopulationTests
dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class *Phase07CampSeamTests
dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class *Phase07SaleTests
dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class *Phase07CampWireTests
node src/godot-game/tools/game-tests/check.cjs --pr
node src/godot-game/tools/game-tests/edge-check.cjs 7
```

## Self-Check: PASSED

All three created test files exist. Commits 1474c81, 6ed6add and 490132a are on HEAD. Every task's acceptance greps were re-run and print the expected counts:

- SurvivorId, Ordinary, Admit, CompletedMainTier and Counts: 1 each.
- `EventKind.Recruited` 1, `EquipNew` 1, `Charge` 1, and `CreateInitialInventory` 0 in the Economy partial.
- `EventKind.JobAssigned` 1, `RoleTarget` 1, `RoleEligibility(` 2, the `RecruitData`/`RoleData` classes 2, and `RecruitEligibility(` 2.
- No edge methods in RoleChangeTests.
- 7 edge methods each in RecruitTests and PopulationTests.
