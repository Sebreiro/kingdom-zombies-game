---
phase: 08-zombie-campaign-and-outcomes
plan: "15"
subsystem: campaign-core
status: complete
tags: [waves, release-queue, spawning, portals, campaign]
requires: ["08-04", "08-06", "08-07", "08-10"]
provides: [RegularWaves, ReleaseQueue, ZombieSpawner.Spawn, DueSpawn, NearestPortals.Of, NearestPortals.On, ProgressionReader.MaximumWaveCount, RunCombatDefinitions.MaximumDamage]
affects: ["08-16", "08-17", "08-18", "08-23", "08-31", "08-33", "08-42"]
tech-stack:
  added: []
  patterns: [one lane for each portal, exact spawn time from the captured inputs, one batch of items for each release call]
key-files:
  created:
    - src/godot-game/core/campaign/waves/DueSpawn.cs
    - src/godot-game/core/campaign/waves/NearestPortals.cs
    - src/godot-game/core/campaign/waves/ZombieSpawner.cs
    - src/godot-game/tests/verification/RegularWaveTests.cs
    - src/godot-game/tests/verification/ReleaseQueueTests.cs
  modified:
    - src/godot-game/core/campaign/waves/RegularWaves.cs
    - src/godot-game/core/campaign/waves/ReleaseQueue.cs
    - src/godot-game/core/campaign/CampaignChecks.cs
    - src/godot-game/core/campaign/definitions/ProgressionReader.cs
    - src/godot-game/core/campaign/definitions/PortalReader.cs
    - src/godot-game/core/campaign/definitions/ZombieReader.cs
    - src/godot-game/core/combat/RunCombatDefinitions.cs
    - src/godot-game/core/content/CombatDefinitionsReader.cs
    - src/godot-game/core/content/RunDefinitions.cs
    - src/godot-game/core/snapshot/SnapshotHistoryValidation.cs
    - src/godot-game/tests/verification/CampaignDefinitionsTests.cs
    - src/godot-game/tests/verification/ZombieLoadoutTests.cs
decisions: []
requirements-completed: [ZOMB-04, ZOMB-07]
metrics:
  completed: 2026-12-23
actuals:
  tokens: 27900
  tasks: 3
  commits: 3
plan_head_before: 53b27f8f68513d2172cbc29925e068a516c4d414
plan_head_after: 9c5074467ce71addbf2b0604a6f864c4229578b7
---

# Phase 8 Plan 15: Regular night waves and the release queue Summary

**From the second night on, the closest living portal of each side sends a wave of real zombies with their own belongings. One queue for each portal releases all three kinds of waves at exact times, and the result does not depend on the length of a step.**

| Commit | Content |
| --- | --- |
| `b44f4690` | Waves, queue, spawner, closest portals; E058 to E064, E080 to E086, the dawn tests, the first played night |
| `aed7783b` | The loader limits U-36 and U-38 with their tests |
| `9c507446` | E054, the changed stage rows (AC-17), E036, the first twelve zombies as fixed values |

## Signatures

All in `KingdomZombies.Core.Campaign.Waves`.

| Member | Meaning |
| --- | --- |
| `NearestPortals.Of(RunCampaign campaign, CampTerritoryState territory, long mainX)` | `ImmutableArray<string>`: no, one or two IDs, the closest first, equal distances by ID |
| `NearestPortals.On(RunCampaign campaign, CampTerritoryState territory, SiteSide side, decimal x)` | `string?`: the closest living portal of a side to a world `x` |
| `DueSpawn(CampaignWave Wave, int Index, long At)` | One zombie that is due. `Index` starts at 0 |
| `ZombieSpawner.Spawn(CampaignFrame frame, IReadOnlyList<DueSpawn> due)` | Makes all due zombies in the given order. An empty list gives the same frame |
| `ReleaseQueue.Release(CampaignFrame frame, long until, bool inclusive)` | As in 08-06. Gives the same frame when nothing is due |
| `RegularWaves.Nightfall` and `Dawn(CampaignFrame frame, int day, long at)` | As in 08-06 |

A portal lives when its campaign row has no `DestroyedAt`. `TerritoryPortal.Active` is not read.

## How the queue works

- Each portal has its own lane. A started wave holds its portal for its whole window, also after its last zombie, so it stays in the list until then.
- A free portal starts a wave at the first instant with a ready wave. Of the ready waves the first by kind (defense, retaliation, regular) and then by trigger wins. A wave that is not ready yet holds back no other.
- Zombie `i` comes at `start + i * WindowMs / Count`, rounded down. All spawns of one call are sorted by time and then by portal ID, and then get their numbers.
- Waves of a portal that does not live are dropped. No count of living zombies is read.
- **Bounds in `CampaignClock.Cross`:** for each dusk or dawn first `Release(until: at, inclusive: false)`, then the rules of the boundary. After the loop `RunCampaign.Settle` calls `Release(until: Now, inclusive: true)`. So a spawn that is due exactly at the dawn does not happen, and a wave of the dusk sends its first zombie at the dusk itself.
- At the dawn a regular wave with unspawned zombies ends. When it held its portal, the waiting waves there get the dawn as `ReadyAt`. Without this the next wave would start before the dawn.

## Order of the draws

`SpawnRandom.For(seed, contract, waveId, index)` starts one stream for each zombie. The first draw is `Below(100)` and picks the type from the captured weights. Then `ZombieBelongings.Generate` makes its 34 draws with the captured quality.

## Hand check of three golden zombies

Rolls of the packaged seed with quality Q0. Type: below 75 shambler, below 95 runner, from 95 archer. Weapon: below 55 fists, below 80 club `IT-04`, below 95 knife `IT-03`, from 95 bow `IT-07`. Trousers `IT-12` and money `IT-01` always come first. Q0 has no plated armor, helmet, coat, field backpack or second weapon.

| Zombie | Rolls that count | Result by hand |
| --- | --- | --- |
| 1, left, index 0 | type 12; weapon 4; torso 23 < 70; backpack 4 < 10; arrows 29 < 35. Misses: body armor 64, boots 97, cap 32, gloves 63, face 97, belt 46, pouch 91, food 81, spare weapon 98, spare armor 28 | shambler, fists: `IT-12 IT-01 IT-11 IT-23 IT-02` |
| 3, left, index 1 | type 67; weapon 68; body armor 3 < 5; torso 30; boots 26 < 30; backpack 1; arrows 10; spare weapon 5 < 10 with pick 36 of 45 (club 0 to 24, knife 25 to 39, bow 40 to 44) | shambler: `IT-12 IT-01 IT-04 IT-19 IT-11 IT-17 IT-23 IT-02 IT-03` |
| 10, right, index 4 | type 98; 38 arrows, so 30 in the hand and 8 in the pocket; torso 39; boots 1; face 5 < 10; food 15 < 25 with pick 1. Misses: backpack 46, extra arrows 89 | archer: `IT-12 IT-01 IT-07 IT-02 IT-02 IT-11 IT-17 IT-15 IT-09` |

All three equal the output of the program, which the test holds as fixed values.

## Loader limits

- **U-36:** `ProgressionReader.MaximumWaveCount` is 1000. The loader uses it for `regularPerPortal`, `retaliationPerPortal` and `defenders`, and `CampaignChecks` uses the same constant.
- **U-38:** `RunCombatDefinitions.MaximumDamage` is 10000. The loader uses it for a hit, for spit, and for the strongest weapon times the factor of an archetype. The snapshot reader uses the same constant.
- `docs/content/fields.md` and the schemas name only a general range, so they did not change.

## Cost

Release build with the DEBUG symbol, one process, temporary test that is not committed. The PC had 1 to 5 % load before each run. Medians and worst values in ms.

| Measurement | Run 1 | Run 2 | Run 3 |
| --- | --- | --- | --- |
| `Generate` for 100 zombies of Q4 (634 items), 50 samples | 1.77 / 2.76 | 1.82 / 3.14 | 2.02 / 3.41 |
| One `Insert` of them into 4,030 items | 0.64 / 3.48 | 0.67 / 2.69 | 0.92 / 3.56 |
| `Release` with 301 living zombies, two waiting waves, nothing due, 400 samples | 0.003 / 0.022 | 0.004 / 0.021 | 0.003 / 0.019 |
| The whole `RunCampaign.Settle` of the same moment | 0.020 / 0.068 | 0.021 / 0.059 | 0.022 / 1.593 |

`CampaignCostTests` in the long form: all 20 digests equal the list in `08-12-SUMMARY.md`. The step cost was compared with the commit before this plan, four runs each in turn. `night` is 6.6 to 8.1 ms now and 6.8 to 7.9 ms before. In both builds the scene that runs first in the process is slow, and the order of the scenes differs between the builds. So the times of `morning` and `night-corpses` cannot be compared directly.

## Checks

Debug, one class for each process.

| Check | Result |
| --- | --- |
| `RegularWaveTests` | 13 passed |
| `ReleaseQueueTests` | 9 passed. The slowest new test of the plan is E085 with 1.1 s |
| `CampaignDefinitionsTests`, `ZombieLoadoutTests` | 25 and 25 passed |
| `CampaignClockTests`, `CampClockTests`, `CampCoherenceTests`, `CampaignRootTests`, `ZombieArchetypeTests` | 13, 12, 15, 39 and 22 passed |
| `CampWildlifeTests`, which crosses night 2 with real waves now | 19 passed, not edited |
| `CampaignCostTests`, short form | 36 passed |
| 25 more classes of the camp, the survivors and the campaign | Passed, except the four known tests of U-40 |
| `basic.strict-build` | Passed |
| `basic.repository` | Passed, with this summary in the index |

No older test failed because zombies come now.

**Broken on purpose, one at a time, then restored.** Each time a test failed: the order inside `CampaignClock.Cross`; the release at the dawn itself; the later `ReadyAt` at the dawn; the check for an existing wave ID; the end of the window; the kind before the trigger; the index of the stream; the captured quality; the living portals; both loader limits. The swap in `Cross` fails only at the dawn. At the dusk both orders give the same result, because a new wave is ready at the dusk and the call before it excludes that instant.

## Deviations from Plan

1. **[Rule 2] Loader limits.** U-36 and U-38 from the carry-over list needed eight files that the plan does not name.
2. **One lane for each portal** instead of one search for the earliest event over all portals. The result is the same, because portals do not affect each other and the spawns are sorted afterwards.
3. **[Rule 2] Used numbers.** `Spawn` leaves out a zombie number that a body already has. A changed save could otherwise get two bodies with one ID.
4. **Commits.** The tests of task 2 are in the commit of task 1, because the first tests use the helpers of `ReleaseQueueTests`.
5. `08-PLAN-OUTLINE.md` has the final parameters of `NearestPortals` and `Spawn`.

## For later plans

- 08-17 and 08-18 only add waves to the list, in ID order, with `StartedAt` null and the inputs of their trigger. The queue does the rest. `ReadyAt` must not be before the settled time of the frame, or a portal that is free starts the wave in the past.
- The queue drops the waves of a destroyed portal at its next call. The rule that destroys a portal does not have to do it.
- After `Spawn` the inventory is valid (`RunInventoryRules.IsValid` in the played night and in E054). A wrong lot still throws `RUN_INVENTORY_BATCH`.
- `ReleaseQueueTests` has `Start`, `With`, `Wave`, `Settle`, `Publish`, `Bytes`, `Restored`, `Same` and `Times` for hand-driven runs.

## Open points

- The message for a missing or negative wave count still says "from 1 to 10000", because an existing test holds that text. Recommendation: change the text and that test together in a later plan.
- A changed save can hold two started waves for one portal. `CampaignChecks` accepts it, and the queue runs them one after the other without an error.
- `basic.headless`, the window cases and the complete Tier 1 did not run here.

## Known Stubs

None.
