---
phase: 07-camp-economy-and-development
plan: "12"
subsystem: core
tags: [csharp, camp, wildlife, inventory, snapshot, projectiles, tier-1]

requires:
  - phase: 07-camp-economy-and-development
    provides: "07-01 camp resources section and dawn hooks; 07-02 DT-08 wildlife and DT-09 zones; 07-05 public Wildlife and Loot rows; 07-08 authored territory and TravelLimitSubunits; 07-09 opening dawn, DawnEventId and Segments"
provides:
  - "RunInventory.AnimalBody location with MintStacks and MoveAnimalRemains; LocationKind.AnimalBody and the ANIMAL_OWNERSHIP restore check"
  - "Dawn wildlife admission (AdmitWildlife behind IntroduceWildlife) for authored-map camps only, within the living cap, with owned IT-10 meat, a persisted stream and the WildlifeDay guard"
  - "RunProjectiles Kind.Wildlife contacts for non-hostile arrows (HitsWildlife), carcass.{id} piles and flight from camp characters in the resources slot"
affects: [07-16, 07-19, 07-23, 07-25, 07-26, 07-27]

actuals:
  tokens: 23000
  tasks: 3
  commits: 3
plan_head_before: f3f23cbaf850b40bd484248fadb93f6470e08a41
plan_head_after: 3c271717aa132d75eeda51bcfff303682c8b6502

tech-stack:
  added: []
  patterns:
    - "Animal-owned items: a non-carried, non-loot inventory location that only the host tick moves, at death, to a ground pile"
    - "Section partials: RunCampResources.Wildlife.cs keeps wildlife apart from 07-16's plant work in the base file"
    - "Frame-local target health inside the projectile pass, so one Step applies only first contacts"

key-files:
  created:
    - src/godot-game/core/RunCampResources.Wildlife.cs
    - src/godot-game/tests/verification/Phase07WildlifeTests.cs
  modified:
    - src/godot-game/core/RunInventory.cs
    - src/godot-game/core/RunInventoryRules.cs
    - src/godot-game/core/RunSnapshotDocument.cs
    - src/godot-game/core/RunSnapshotCodec.cs
    - src/godot-game/core/RunCampResources.cs
    - src/godot-game/core/RunCampClock.cs
    - src/godot-game/core/RunProjectiles.cs

key-decisions:
  - "Only a camp with the authored DT-09 map (non-empty territory portals) admits wildlife; plain sessions and DEBUG Phase 6 fixtures never mint meat or draw (narrows 07-09's opening-dawn note)"
  - "Meat is minted before X is drawn, so a skipped (overflowing) addition consumes no wildlife draw"
  - "The animal arrow box is 500 x 1 000 subunits from the ground line, assumed from the character contact box because DT-08 authors no animal size"
  - "Same-Step order: contacts use Step-start animals, the clock slot admits against animals alive at the start of the camp tick, then the resources slot applies hits and flight"

requirements-completed: [ECON-05]

duration: 31min
completed: 2026-12-01
status: complete
---

# Phase 7 Plan 12: Persistent Daily Wildlife Summary

**Authored camps now admit 2 rabbits and 1 deer per DT-09 zone at every dawn, within the living cap of 24, in stable zone and species order from a persisted wildlife stream. Each animal owns its real IT-10 meat in a hidden `AnimalBody` location from admission. Friendly arrows hit animals through the shared contact sweep, and a dead animal's own meat moves once to a lootable `carcass.{id}` pile. Animals flee camp characters within 8 u at 4 and 4.5 u/s. All seven R07 edges (E040 to E046) pass as Tier-1 methods.**

## Performance

- **Duration:** about 31 min (15:08Z to 15:39Z, 2026-12-01)
- **Tasks:** 3 of 3
- **Files:** 2 created, 7 modified (1404 insertions, 21 deletions)
- **Start revision (PLAN_START):** `f3f23cbaf850b40bd484248fadb93f6470e08a41`

## Accomplishments

- **Task 1, tracer (5f6958d):** `RunInventory.AnimalBody(animalId)`, `MintStacks(definition, quantity, location)` and `MoveAnimalRemains(animalId, pileId)`. The `IsValid` arm accepts AnimalBody only for the DT-08 meat item with a stable owner ID. `LocationKind.AnimalBody` is appended last. The codec captures and restores it and rejects orphaned meat with `RUN_SNAPSHOT_ANIMAL_OWNERSHIP`.
  - The tracer test proves a minted meat item is in no `CarriedBy`, no public world byte (the world text is identical before and after minting) and no own, nearby or external (stash selected) view ID. HUD money is unchanged. Capture, restore and capture are byte-identical, and after `MoveAnimalRemains` the same item is lootable ground loot in `tracer.remains`.
  - Tracer gate: the automated verify passed end to end before expansion. Strict build `eb5d128f`, then `cab0aac7` after one added assertion. The DLL run of Phase07WildlifeTests, Phase06SnapshotTests and Phase07CampSeamTests passed 32/32.
- **Task 2 (70ce432):**
  - `RunCampResources` is partial and holds `WildlifeDay` in State, Data, Capture, Restore and Validate.
  - Both dawn hooks take the tick definitions. `RunCampClock.cs` changed by 3 added and 2 deleted lines: the introduce-wildlife call wraps to stay within 120 columns.
  - The new wildlife partial holds `AuthoredMap`, `AnimalId`, `CarcassId` and `AdmitWildlife`, with a private `Admission` collector and a lazy stream.
  - Proofs: the opening dawn, exclusion, forged animals and E040, E041 (caps 4, 5 and 6), E042, E043 and E045.
- **Task 3 (3c27171):**
  - `RunProjectiles` gains `Kind.Wildlife`, `HitsWildlife`, wildlife contacts on `RunCampResources.Box`, and frame-local wildlife health in `CanApply` and `Apply`.
  - The codec's `ValidImpact` gains a Wildlife arm.
  - The resources `Advance` calls `AdvanceWildlife`, which applies hits only over a non-empty interval, then runs flight.
  - Proofs: hits and the carcass, repeat safety, mid-step flight, host and guest projection, E044 and E046.

## Delivered names

No rename against the plan:

- **Inventory:** `RunInventory.AnimalBody` (`AnimalId`), `RunInventory.MintStacks`, `RunInventory.MoveAnimalRemains`.
- **Snapshot:** `RunSnapshotDocument.LocationKind.AnimalBody` and the problem `ANIMAL_OWNERSHIP`. `RunCampResources.State.WildlifeDay` with `WithWildlifeDay(int)`, and `Data.WildlifeDay`.
- **Hooks:** `RefillPlants(RunCamp.Bundle candidate, int day, RunDefinitions definitions)` and `IntroduceWildlife(RunCamp.Bundle candidate, int day, RunDefinitions definitions)`.
- **Wildlife partial:**
  - Gate and identities: `AuthoredMap(camp)`, `AnimalId(zone, day, species, ordinal)` and `CarcassId(animalId)`.
  - Constants: `AnimalHalfWidthSubunits` = 250 and `AnimalHeightSubunits` = 1 000.
  - Methods: `Box(world, animal)`, `AdmitWildlife(candidate, day, definitions)` and `AdvanceWildlife(candidate, interval)`.
  - Private: `ApplyWildlifeHits`, `Carcass`, `MoveWildlife`, `Flee` and `Moved`.
- **Projectiles:** `RunProjectiles.Kind.Wildlife` and `RunProjectiles.HitsWildlife(arrow)`.
- **Validation problems:** `RUN_SNAPSHOT_CAMP_WILDLIFE_SPECIES`, `_HEALTH`, `_POSITION`, `_DAY` and `_CARCASS`.

## Task 2 seed check and assumption

- **Seed check:** the animal that Phase07CampSeamTests, Phase07CampWireTests and Phase07PopulationTests seed is `animal.1`, a deer with health 40 at X −45 000.5, with no carcass anchor. It passes every new rule, so all five validation rules are kept and none is handed to 07-26.
- **Animal box assumption:** DT-08 authors no animal size. The contact box therefore matches the delivered character box: ±250 subunits wide and 0 to 1 000 subunits above the ground line.

## Verification

| Command | Revision | Invocation | Result |
|---|---|---|---|
| `check.cjs --case basic.strict-build` (Task 1) | pre-5f6958d tree | `cab0aac7-d84a-44e6-9eb9-c5272f2d42e6` | PASS 1/1 |
| DLL `--filter-class` Phase07WildlifeTests, Phase06SnapshotTests, Phase07CampSeamTests (Task 1) | same | n/a | 32/32 passed, 0 skipped |
| `check.cjs --case basic.strict-build` (Task 2) | pre-70ce432 tree | `1540217c-b6a5-4786-95e6-32d45c0af28c` | PASS 1/1 |
| DLL Phase07WildlifeTests (Task 2) | same | n/a | 13/13 |
| DLL Phase07ClockTests, Phase07WorldTests, Phase07CampWireTests, Phase07CampSeamTests (Task 2) | same | n/a | 71/71 |
| `check.cjs --case basic.strict-build,basic.pure` (Task 2) | same | `85e7807a-66b8-4228-a0d6-34e0830a414b` | PASS 2/2 |
| `check.cjs --case basic.strict-build` (Task 3) | pre-3c27171 tree | `a77c133e-f0f1-4000-bea5-0c4db23ba53e` | PASS 1/1 |
| DLL Phase07WildlifeTests (Task 3) | same | n/a | 19/19 |
| DLL Phase06BowTests, Phase06SnapshotTests (Task 3) | same | n/a | 20/20 |
| `check.cjs --case basic.strict-build,basic.pure` (Task 3) | same | `3ff3654d-3cf5-4823-898e-9396c3c46266` | PASS 2/2 |
| `workspace-cleanup.cjs` (dry run) | 3c27171 | n/a | 120.2 GiB free on the checkout drive, 12.9 GiB on the profile drive |
| `check.cjs --pr` | 3c271717aa132d75eeda51bcfff303682c8b6502 (clean) | `554284d0-0b87-4fa0-b3ed-cab2a000c1f2` | exit 0. PASS 4/4: basic.strict-build, basic.repository, basic.pure (458 tests passed) and basic.headless. `failures` empty, 81 486 ms |
| `check.cjs --group phase06.headless` | 3c27171 | `afbebe41-e614-404a-b17d-be562d53cc83` | exit 0. PASS 6/6 |

A full Tier-1 DLL run after each task's core change also passed: 442/442 after Task 2's core and 452/452 after Task 3's core. No pre-existing failure was needed under the baseline rule. R-67.positive is outside Tier 1 and was not run.

Acceptance greps:
- Task 1: AnimalBody 1, `MintStacks(` 1, `MoveAnimalRemains(` 1, the appended enum 1, `LocationKind.AnimalBody` 2, `ANIMAL_OWNERSHIP` 1, the rules arm 1, Version 1.
- Task 2: partial 1 and 1, `WildlifeDay` 9, `AuthoredMap(` 1, both hook signatures 2, `AdmitWildlife(` 1, five E04x void methods.
- Task 3: the Kind enum 1, `HitsWildlife(` 1, `RunCampResources.Box(` 1, `RunProjectiles.Kind.Wildlife` 1 in the codec, `RunCampClock.Segments(` 1, `MoveAnimalRemains(` 1, and E040 to E046 exactly.
- Plan scope: `git log --format= --name-only --grep="07-12" f3f23cb..HEAD -- FoundationSession.cs RunCamp.cs RunCombat.cs RunProjections.cs RunProjections.Camp.cs src/godot-game/game` prints nothing.

No game window opened. No rendered group, rule suite, edge census or binding chain ran.

## Hand-offs to later plans

- **07-16 (plants).** Use `RefillPlants(candidate, day, definitions)` and the `AuthoredMap(camp)` gate. Plant work goes into the resources `Advance` slot beside `AdvanceWildlife` in `RunCampResources.cs`; the wildlife partial is not touched.
- **07-19 (hunting and hauling).** Targets are `camp.Resources.Animals` (all living), aimed at `RunCampResources.Box(world, animal)`. The exterior range uses `Wildlife.HunterBeyondBorderSubunits`. A hunter is a camp character, so animals flee at 8 u.
  - Meat is recovered only from the pile `carcass.{animalId}` through common Ground transfers. It is never taken from an AnimalBody location.
  - Carcass piles are non-generated Pile loot targets that expire after LootEmptyDelay once empty. A hauler's reservations name their item IDs.
  - Wildlife hits arrive as `Kind.Wildlife` impacts. One arrow spends once.
- **07-23 (structural guards).** When the arrow source discriminator lands, `RunProjectiles.HitsWildlife` must also require a survivor source, so tower and main-attachment arrows pass through wildlife. Tower targeting reads hostile population only, never `Resources.Animals` (DT-11 `targeting.wildlife` false).
- **07-25 (presenters).** Living animals are the `Wildlife` rows (Id, Species, X, Facing); a change of X or Facing is the flee animation. A carcass is a public `Loot` row of Kind Pile whose Id is `carcass.{zone}.d{day}.{species}.{n}`. Its species is the segment after the `.d{day}.` segment. Art comes from `content/packs/corpses-wildlife.json`.
- **07-26 (hardening, fix-only).** Possible tightenings left out to keep 07-01 and 07-05 seeded snapshots valid:
  - zone IDs must name a DT-09 zone;
  - animal IDs must have the `AnimalId` form;
  - an animal with Day equal to the clock day requires its processed ID;
  - any rule the Task 2 seed check left out (none: all five rules are kept).
  Whole-camp coherence with wildlife (AC-43) and the declared same-Step dawn and hit order are also 07-26's to re-verify.
- **07-11 (same wave, note) and 07-27.** Camp fixture modes built with `authoredCamp: true` admit the day-1 batch on their first Step. Fixtures that must stay wildlife-free set both caps to 0. The `phase07.headless` dawn-wildlife row reads the Wildlife rows: 18 after the opening dawn, and the cap after the day-2 dawn.
- **Contract change for 07-09's opening-dawn note.** Wildlife arrives only in authored-map sessions. Plain sessions never get it.

No wildlife-only failure appeared in another plan's class: every Phase 6 and earlier Phase 7 Tier-1 class passed unchanged with wildlife in authored stepped sessions.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Correctness] Mint before draw**
- **Found during:** Task 2.
- **Issue:** The plan orders the X draw before the meat mint. An addition skipped on a NextItemId overflow would then still consume a wildlife draw.
- **Fix:** `Admission.Admit` mints first and draws only for an admitted animal. In every legitimate run the result is the same.
- **Commit:** 70ce432.

**2. [Rule 2 - Robustness] Carcass anchor only for a free ID**
- **Found during:** Task 3.
- **Issue:** Adding a carcass anchor whose ID the world already occupies would make the tick world invalid, so the Step would throw.
- **Fix:** `Carcass` adds the anchor only when `OccupiesId` is false. Restore (`WILDLIFE_CARCASS`) and admission (skip) already keep living animals' carcass IDs free.
- **Commit:** 3c27171.

**3. [Rule 3 - Analyzer shape] Layout adjustments**
- The introduce-wildlife hook call wraps onto a second line (120 columns), giving 3 added and 2 deleted lines in `RunCampClock.cs` (limit 4 and 4).
- `WithWildlifeDay` was added next to `WithAnimals`.
- Projectile `Apply` returns into a local before the pattern test, because of IDE0055 formatting.
- Tests use ordinal `Contains` instead of `ShouldContain` on string collections (MA0002).

**4. Test shape choices**
- E041 is a three-row theory with integer arguments (ASCII, short).
- E042's plain-session check asserts that the resources section is the same instance after three dawns.
- E046 runs three private checks:
  - two bows on survivor-01 and the second participant's survivor;
  - a stand-in archer at −20 u firing through a rabbit at −14 u, whose arrow is shown to cross the rabbit and hit a survivor;
  - cap 18 with the kill at 900 010 ms inside the Step (899 900, 900 100].
- The projection test compares the guest's Wildlife rows with the host rows recorded at the guest's roster revision.

### TDD note

Tasks 2 and 3 carry `tdd="true"` on an `execute` plan. As in 07-01 to 07-11, each task's tests were written with its implementation and committed in the same task commit, because the hooked strict build rejects test code that does not compile. This is recorded in `.planning/WINDOWS.md` as a deviation entry.

**Total deviations:** 2 auto-fixed, plus analyzer and test shapes. **Impact:** none on the planned contract.

## Known Stubs

None. `RefillPlants` stays 07-01's identity stub, owned by 07-16 and already recorded.

## Threat surface

T-07-56 to T-07-60 are mitigated as planned:

- Restore rejects atomically: `ANIMAL_OWNERSHIP`, the five `WILDLIFE_*` rules, the IsValid AnimalBody arm and the Wildlife impact arm.
- AnimalBody has no view, request or action path, as the tracer proves.
- Admission never throws inside Step: an ID collision or an overflow skips the addition, the stream end places at the zone centre, and an unknown species stays still.
- The `WildlifeDay` guard and the non-empty-interval hit guard prevent any replay.
- The public rows carry no item data.

No other endpoint, file access or trust boundary was added.

## Cleanup

The results above were recorded first. Then `node src/godot-game/tools/workspace-cleanup.cjs --apply --path <entry>` deleted only the two `imported-game` payloads:

- `.local/runs/game-tests/554284d0-0b87-4fa0-b3ed-cab2a000c1f2/basic.headless/75c8be2f-d8e6-494c-a6c0-4a8061c570ec/imported-game`
- `.local/runs/game-tests/afbebe41-e614-404a-b17d-be562d53cc83/9b428bdd-2b3d-41d3-af17-e6537c4a2bf5/imported-game`

All reports stay until the phase ends.

## How to reproduce

From the worktree root at 3c27171, with `PHASE1_ROOT` set to that root for the DLL runs:

```
node src/godot-game/tools/game-tests/check.cjs --case basic.strict-build
dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class *Phase07WildlifeTests
dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class *Phase07ClockTests
dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class *Phase07WorldTests
dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class *Phase06BowTests
dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class *Phase06SnapshotTests
node src/godot-game/tools/game-tests/check.cjs --case basic.strict-build,basic.pure
node src/godot-game/tools/game-tests/check.cjs --pr
node src/godot-game/tools/game-tests/check.cjs --group phase06.headless
```

## Self-Check: PASSED

Both created files exist. Commits 5f6958d, 70ce432 and 3c27171 are ancestors of HEAD, and `git rev-list --count f3f23cb..HEAD` is 3.
