---
phase: 07-camp-economy-and-development
plan: "02"
subsystem: core
tags: [csharp, run-definitions, camp, configuration, ac-42, tier-1]

requires:
  - phase: 06-survivors-inventory-and-combat
    provides: "RunDefinitions loader (Read<T>, field readers, Core embedding, FoundationSession.RequiredRunResources) and the six delivered documents"
provides:
  - "RunDefinitions.Camp (RunCampDefinitions): typed DT-01 camp fields, DT-02 time, DT-07 jobs, all of DT-08, DT-09 camp map, DT-10 structures and DT-11 guards"
  - "RunDefinitions.DocumentPaths with eleven documents in read order; the five new documents embedded in Core"
  - "Startup equality checks for every value authored twice, and relationship checks for fees, valuations, prerequisites, chains, sites, clearings and zones"
  - "Shared field readers (Field, Array, Flag, Text, NullableText, ReadText, Integer, ReadInteger, Number, Milliseconds, Require, Invalid, IndexById, FieldFrom, ReadOutfit) widened to internal"
affects: [07-03, 07-05, 07-06, 07-07, 07-08, 07-09, 07-10, 07-12, 07-14, 07-15, 07-16, 07-17, 07-19, 07-20, 07-21, 07-22, 07-23, 07-26]

actuals:
  tokens: 32000
  tasks: 4
  commits: 4
plan_head_before: c4f5697649582049d1c531fd4ece1eb2f22f158b
plan_head_after: e6d8da653d622ca14a8fc03adcbc481e0b000023

tech-stack:
  added: []
  patterns:
    - "Camp document parsers are static members of the partial RunCampDefinitions, called from RunDefinitions.Load through the private Read<T> wrapper"
    - "Duplicate authored values: RequireSame(condition, field, authority) throws '<field> != <path> <authority field>'; the duplicate is never exposed"
    - "Literal policy fields are checked one by one with RequireText and RequireFlag so a diagnostic names the exact field"

key-files:
  created:
    - src/godot-game/core/RunCampDefinitions.cs
    - src/godot-game/core/RunCampDefinitions.Jobs.cs
    - src/godot-game/core/RunCampDefinitions.World.cs
    - src/godot-game/core/RunCampDefinitions.Structures.cs
    - src/godot-game/tests/verification/Phase07CampDefinitionsTests.cs
  modified:
    - src/godot-game/core/RunDefinitions.cs
    - src/godot-game/core/KingdomZombies.Core.csproj

key-decisions:
  - "The DT-01 opening record is RunCampDefinitions.OpeningSettings (property Opening): C# forbids a nested type with the same name as a member of its class"
  - "DT-08 is still read once: one parse returns the delivered nutrition rows plus FoodSettings and WildlifeSettings"
  - "Structure-tier row errors carry the tier ID as a prefix (for example 'main-1.repairFee'), like the delivered item rows"
  - "Tree.OffsetSubunits holds the authored x offset; the y offset is range-checked and left untyped as presentation"

patterns-established:
  - "Camp tunables are read only from RunDefinitions.Camp; consumers never parse content documents"

requirements-completed: []

coverage:
  - id: D1
    description: "DT-02 time and the DT-01 camp fields load through the delivered loader, natively and from Core embedding"
    verification:
      - kind: unit
        ref: "Phase07CampDefinitionsTests#CampDefinitions_PackagedRun_ExposeTimeAndOpening, CampDefinitions_RequiredResources_ListCampDocumentsAfterDeliveredSix, CampDefinitions_InvalidTimeOrOpening_RejectBeforeSession"
        status: pass
      - kind: integration
        ref: "check.cjs --case basic.headless (b3dc13fe, ead2e209)"
        status: pass
    human_judgment: false
  - id: D2
    description: "DT-07 jobs typed, with single authorities for caps, role, outfit, ranges, loads and empty delay"
    requirement: "NPC-02"
    verification:
      - kind: unit
        ref: "Phase07CampDefinitionsTests#CampDefinitions_PackagedJobs_ExposeTypedValues, CampDefinitions_DuplicatedJobValues_RequireEquality, CampDefinitions_InvalidJobValues_Reject"
        status: pass
    human_judgment: false
  - id: D3
    description: "All of DT-08 and the DT-09 camp map typed, with plant stock, batch, wildlife cap and refuge checks and placement rules"
    requirement: "ECON-05"
    verification:
      - kind: unit
        ref: "Phase07CampDefinitionsTests#CampDefinitions_PackagedFoodAndWildlife_ExposeTypedValues, CampDefinitions_PackagedSites_ExposeTypedValues, CampDefinitions_DuplicatedWorldValues_RequireEquality, CampDefinitions_InvalidWorldValues_Reject"
        status: pass
    human_judgment: false
  - id: D4
    description: "DT-10 and DT-11 typed with fee, valuation, prerequisite, rebuild, fireside, worker and socket relationships; delivered diagnostics stay first"
    verification:
      - kind: unit
        ref: "Phase07CampDefinitionsTests#CampDefinitions_PackagedStructures_ExposeTypedValues, CampDefinitions_PackagedGuards_ExposeTypedValues, CampDefinitions_DuplicatedStructureValues_RequireEquality, CampDefinitions_InvalidStructureValues_Reject, CampDefinitions_DeliveredDiagnostics_StayFirst"
        status: pass
      - kind: unit
        ref: "check.cjs --tier 1 (2dcce668): 249 passed, 0 failed, 0 skipped"
        status: pass
    human_judgment: false

duration: 25min
completed: 2026-12-01
status: complete
---

# Phase 7 Plan 02: Camp Configuration Seam Summary

**`RunDefinitions.Load` now reads eleven documents and exposes every Phase 7 tunable as the typed, immutable `RunDefinitions.Camp`. The tunables are the DT-01 camp fields, DT-02 time, DT-07 jobs, all of DT-08, the DT-09 camp map, DT-10 structures and DT-11 guards. Out-of-range or contradictory values reject at startup with `RUN_DEFINITION_INVALID <path>: <field>`. Each value authored twice has one read point and an equality check.**

## Performance

- Duration: about 25 min (first task commit 10:53Z, last 11:10Z)
- Tasks: 4 of 4
- Files: 5 created, 2 modified

## Accomplishments

- **Loader extension (Task 1).** Added `RunCampDefinitions` with `Opening` and `Time`. `time.json` is appended to `DocumentPaths` and the Core embedded resources. The DT-01 read now returns both `Start` and `OpeningSettings`. The shared field readers are widened to `internal`. `Read<T>`, `ReadEmbedded` and `CheckUniqueProperties` stay private.
- **DT-07 jobs (Task 2).** Typed money, recruitment, roles, equipment, work and hauling. Population cap, initial role, outfit, enemy clearance, refuge, restock clearance, soft load and loot empty delay are checked against run.json, survivors.json and inventory.json. `Hauling.ReturnKilograms` is derived from the DT-03 soft load (20 × 0.8 = 16).
- **DT-08 and DT-09 (Task 3).** The single DT-08 read now types sale prices, NPC consumption, plants, gathering and wildlife. The DT-09 portals, walls, towers, clearings, plants and wildlife zones are typed in subunits, with ordinals derived from distance. Load rejects any of these:
  - a position outside the edges or on the wrong side
  - a duplicate ID
  - a first-pair or intervening-portal rule violation
  - clearing unlocks that do not match the sites
  - a zone that covers a portal
  - a plant stock or wildlife batch that differs from DT-08
- **DT-10 and DT-11 (Task 4).** Typed the nine tiers, clearing prices, construction and repair rules, guard profiles, pixel sockets and main attachments. Load enforces:
  - the fee formula, cumulative valuations and rebuild terms
  - the prerequisites and the previous-tier chain
  - fireside capacity against DT-07 and the worker limit
  - the profile ID, socket count and socket IDs
  - the main-attachment attack profile

  `DocumentPaths` now holds all eleven documents.

## Final typed API (for downstream plans)

Names match "Artifacts this phase produces" except where noted.

- `RunDefinitions.Camp` (`RunCampDefinitions`) has the properties `Opening`, `Time`, `Jobs`, `Food`, `Wildlife`, `Sites`, `Structures` and `Guards`. `RunDefinitions(..., RunCampDefinitions? camp = null)` sets `Camp = camp ?? Default.Camp`.
- **Renamed:** the opening record type is `RunCampDefinitions.OpeningSettings`, not `Opening`. The property is still `Opening`. A nested type cannot share the name of a member of its class.
- `OpeningSettings` has `InitialDay`, `InitialPhase`, `InitialMainTier`, `InitialSiteState`, `PopulationCap` and `LivingWildlifeCap`.
- `TimeSettings` has `DaylightMilliseconds`, `NightMilliseconds` and `DawnEvents`. There is also a static `KnownDawnEvents`.
- `JobSettings` has these members:
  - `MoneyItemId`
  - `Recruitment` with `Price`, `FiresideCapByMainTier` and `FiresideCapacity(int)`
  - `Roles` and `TryGetRole(string, out Role?)`
  - `Equipment` with `DecisionIntervalMilliseconds`, `MeleePreference`, `BowPreference`, `HunterArrowReserve`, `ArcherArrowReserve` and `RestockCalmMilliseconds`
  - `Work` with `OverridePriority`, `UnassignedPriority`, `MaximumWorkers` and `WorkerRole`
  - `Hauling` with `ReturnKilograms` and `Priority`

  Static sets: `RoleIds`, `OverridePriorities`, `UnassignedPriorities`, `HaulingCategories` and `ExteriorRequirements`.
- `FoodSettings` has `SalePrices`, `NpcReserveItems`, `NpcHealthThreshold`, `NpcStaminaThreshold`, `NpcCooldownMilliseconds` (6000), `Plants` (map from plant ID to `Plant`) and `GatherMillisecondsPerItem`. The player `Vitals.FoodCooldown` stays 2000 and is unchanged.
- `WildlifeSettings` has `Batch` (`SpeciesCount` items in authored order), `Prey` (map from ID to `Prey`), `DangerDistanceSubunits`, `HunterBeyondBorderSubunits` and `MeatItemId`.
- `SiteMap` has `LeftEdgeSubunits`, `RightEdgeSubunits`, `Portals`, `Walls`, `Towers`, `Clearings`, `Plants` and `WildlifeZones`.
  - The records are `Portal`, `Site`, `Clearing`, `Tree`, `PlantSite` and `Zone`.
  - `Side` is an enum. `SubunitRect` is a readonly record struct.
  - `Tree.OffsetSubunits` is the x offset only.
- `StructureSettings` has `Tiers` (authored order), `Tier(StructureKind, int)`, `ClearingPrices`, `UnfinishedHealthFraction`, `RepairFraction`, `MinimumRepairFee`, `RepairHealthPerWorkerSecond` and `StartingMainValuation`.
  - `StructureTier` has all the planned members. `GuardProfileId` is null when the authored value is "none".
- `GuardSettings` has `Profiles`, `Profile(int)`, `Sockets` and `MainAttachments`.
  - `Sockets` is an `ImmutableDictionary<string, ImmutableArray<Socket>>` keyed by tower tier ID.
  - `MainAttachments` has `CompletedMainTier`, `ProfileTier` and `Attachments`.
  - `PixelPoint` holds raw authored pixels.
- The parsers are internal static methods: `ReadOpening`, `ReadTime`, `ReadJobs`, `ReadFood`, `ReadWildlife`, `ReadSites`, `ReadStructures` and `ReadGuards`.

## Read order (DocumentPaths)

1. inventory.json
2. survivors.json
3. items.json
4. run.json
5. combat.json
6. food-wildlife.json
7. time.json
8. jobs.json
9. map-sites.json
10. structures.json
11. towers.json

All paths are under `content/config/`. The first six keep their delivered order. A missing run.json still reports `content/config/run.json: bytes`, even when camp documents are also missing. Combat interval 600 loads, and 600.001 still reports `content/config/combat.json: intervalSeconds`.

## Equality checks and their authorities

| Duplicate field | Authority |
| --- | --- |
| jobs `recruitment.populationCap` | run.json `recruitedSurvivorCap` (`Opening.PopulationCap`) |
| jobs `recruitment.initialRole` | run.json `initialUncontrolledRole` (`RunDefinitions.InitialRole`) |
| jobs `recruitment.outfitRefs` | run.json `startingOutfit` (`RunDefinitions.StartingOutfit`) |
| jobs `safety.enemyClearanceUnits`, `equipment.restockEnemyClearanceUnits` | survivors.json `safeEnemyDistanceUnits` (`Ranges.DangerUnits`) |
| jobs `safety.noWallRefugeUnits`, map-sites `boundaries.refugeUnits` | survivors.json `refugeDistanceUnits` (`Ranges.RefugeUnits`) |
| jobs `hauling.softLoadKilograms`, `hauling.returnKilograms` | survivors.json `load.softKilograms` × `returnSoftLoadFraction` (`Jobs.Hauling.ReturnKilograms`) |
| jobs `hauling.emptyDelaySeconds` | inventory.json `cleanup.emptyDelaySeconds` (`LootEmptyDelay`) |
| food-wildlife `wildlife.livingCap` | run.json `livingWildlifeCap` (`Opening.LivingWildlifeCap`) |
| map-sites plant `dawnStock` | food-wildlife `plants.dawnStock` (`Food.Plants`) |
| map-sites zone `batch` | food-wildlife `wildlife.batchPerZone` (`Wildlife.Batch`) |
| structures `firesideCapacity` | jobs `recruitment.unassignedCapByMainTier` (`Jobs.Recruitment`) |
| structures `construction.maximumWorkers` / `workerRole` | jobs `work.maximumWorkers` / `workerRole` (`Jobs.Work`) |
| towers `profiles.profileId` | structures tower tier `guardProfileRef` |
| towers `resources.sockets` IDs | structures `socketRefs` |
| towers `mainAttachments` range/damage/interval/archers | towers profile at `attackProfileTier` (`Guards.Profile(ProfileTier)`) |

## Commands and outcomes

All commands were run from the worktree root. Reports are under `.local/runs/game-tests/<id>/`.

| Command | Result |
| --- | --- |
| `check.cjs --case basic.strict-build` after each task | PASS. The final run is 6b18e202. Earlier FAIL runs were line-length, naming, MA0002 and IDE0007 findings, fixed in place. |
| `KingdomZombies.Phase1.Tests.dll --filter-class *Phase07CampDefinitionsTests` | 15 of 15 passed, 0 skipped |
| `--filter-class *Phase06PopulationTests` (Tasks 1 and 2) | 9 of 9 passed |
| `--filter-class *Phase06RecoveryTests` (Task 3) | 4 of 4 passed |
| `check.cjs --case basic.headless` (Tasks 1 and 4) | PASS (b3dc13fe, ead2e209) |
| `check.cjs --tier 1` (Task 4) | PASS (2dcce668). basic.pure ran 249 tests: 249 passed, 0 failed, 0 skipped. |

These were not run, as the plan directs: rendered groups, rule-suite groups, `--phase-end`, `edge-check.cjs 7` and every binding `--write` mode (07-30 owns those). No game window was opened.

Free space before each headless and Tier-1 run was 122.5 GiB on the checkout drive and 12.9 GiB on the profile drive.

Cleanup: the two `imported-game` folders under the headless runs b3dc13fe and ead2e209 were deleted with `workspace-cleanup.cjs --apply --path`. All reports are kept.

## Deviations from Plan

**1. [Rule 3 - Blocking] The opening record type is named `OpeningSettings`**
- Found during: Task 1.
- Issue: the plan names both a nested type and a property `Opening`, which does not compile.
- Fix: the type is `OpeningSettings` and the property is still `Opening`.
- Recorded in `.planning/WINDOWS.md`.

**2. [Rule 2 - Correctness] Additional checks beyond the plan text**
- DT-08 food rows are re-indexed by `itemRef`, so a duplicate row rejects instead of throwing from the dictionary builder.
- Tower socket IDs must be unique within a tier.
- Melee and bow preference entries must be distinct.
- Role required items must be distinct.
- Gatherer and unassigned roles must need no items.

**3. [TDD] No separate RED commit for Tasks 2–4**
- Tasks 2–4 carry `tdd="true"` on an execute plan.
- The tests were written with each task's implementation and committed in the same task commit. The hooked strict build rejects a test commit that does not compile.
- This follows the 07-01 precedent and is recorded in `.planning/WINDOWS.md`.

**Total deviations:** 3, none of them architectural. **Impact:** one public name differs (`OpeningSettings`). Everything else matches the plan.

## Threat model

- **T-07-06 and T-07-08:** mitigated by the rejection and `*_RequireEquality` tests.
- **T-07-07:** the delivered limits are reused, and camp documents are read after the delivered six (`CampDefinitions_DeliveredDiagnostics_StayFirst`).
- **T-07-10:** all types are immutable, and there is no reload or snapshot member.
- This plan adds no new network, file or auth surface.

## Hand-offs

- Requirements NPC-02 and ECON-05 contribute only. They are not marked complete here; their owners are 07-07 and 07-12.
- 07-23 owns the world conversion of the `PixelPoint` socket and attachment coordinates.
- 07-15 owns how an NPC meal writes `FoodAvailableAt`. This plan only types `NpcCooldownMilliseconds` separately.
- The packaged pck must contain the five new documents. `basic.headless` passed with the native `res://` reader, so the game project already ships them.

## Self-Check: PASSED

- All five created files exist.
- Commits b645cc5, c793e9a, eacb26a and e6d8da6 are ancestors of HEAD.
- `git diff --name-only c4f5697 HEAD` lists only the seven planned files. There is no content, FoundationSession, snapshot or codec edit.
