---
phase: 08-zombie-campaign-and-outcomes
plan: "07"
subsystem: campaign-core
status: complete
tags: [loot, random, inventory, zombies]
requires: ["08-01", "08-04", "08-43"]
provides: [SpawnRandom.For, SpawnRandom.Below, ZombieBelongings.Generate, ZombieBelongings.Build, LoadoutRolls, RollKind, WeightedPool, InventoryBatch.Insert]
affects: ["08-15", "08-18", "08-33"]
tech-stack:
  added: []
  patterns: [one short random stream per zombie, all rolls before all items, one inventory check per batch]
key-files:
  created:
    - src/godot-game/core/campaign/loadout/SpawnRandom.cs
    - src/godot-game/core/campaign/loadout/RollKind.cs
    - src/godot-game/core/campaign/loadout/LoadoutRolls.cs
    - src/godot-game/core/campaign/loadout/WeightedPool.cs
    - src/godot-game/core/campaign/loadout/ZombieBelongings.cs
    - src/godot-game/core/inventory/InventoryBatch.cs
    - src/godot-game/tests/verification/ZombieLoadoutTests.cs
  modified: []
decisions:
  - "08-07: the FNV-1a hash of a zombie's key is mixed before it becomes the seed, because neighbours in a wave drew alike without it"
  - "08-07: a quality that the table no longer has falls back to the closest earlier quality in ID order, or to the first one"
requirements-completed: []
metrics:
  completed: 2026-12-22
actuals:
  tokens: 18155
  tasks: 3
  commits: 3
plan_head_before: f3ce74a986d03e2e69d6cbccc7993dddc2413282
plan_head_after: 7a5697b9f0eb810cc873707a4264404eaf076700
---

# Phase 8 Plan 07: Belongings of zombies Summary

**A seed, a wave ID and an index give a zombie its real belongings from the DT-13 table, always the same ones. One call adds the belongings of a whole release with one check over the new items.**

Nothing in the game calls this yet. 08-15 does.

| Commit | Content |
| --- | --- |
| `ad7500ec` | Stream, all 34 rolls, mandatory items, batch insert |
| `86ff0e8a` | Optional items |
| `7a5697b9` | Tests of repeatability, death and restore |

## Signatures

| Name | Signature |
| --- | --- |
| `SpawnRandom.For` | `(int seed, string contract, string waveId, int index)`, returns a `ReplayRandom` at position 0. An empty wave ID or another contract throws |
| `SpawnRandom.Below` | `(ReplayRandom random, int limit)`, returns `int` from 0 to `limit` - 1. A limit below 1 throws |
| `ZombieBelongings.Generate` | `(RunDefinitions definitions, string archetypeId, string quality, ReplayRandom random, string zombieId)`, returns `ImmutableArray<InventoryItem>` |
| `InventoryBatch.Insert` | `(RunInventory inventory, IReadOnlyList<ImmutableArray<InventoryItem>> lots, RunDefinitions definitions, RunPopulation population)`, returns `RunInventory` |

- Namespaces: `KingdomZombies.Core.Campaign.Loadout` and `KingdomZombies.Core.Inventory`.
- For tests there is also `ZombieBelongings.Build(definitions, archetypeId, QualitySettings quality, LoadoutRolls rolls, zombieId)`. It makes the items from given rolls. `LoadoutRolls.Draw(definitions, quality, random)` reads the rolls.
- **Local numbers:** the items of a lot have the IDs 1, 2, 3 and so on. A cell names the local ID of its container. `Insert` turns local ID n of a lot into `NextItemId` + (items of the earlier lots) + n - 1.
- `Generate` draws 34 numbers. When the caller draws the archetype first, the stream stands at 35.
- Only the IDs `archer` and `armored` change something. Any other archetype ID gives an ordinary zombie, without an error.

## Refusals

`Insert` throws `InvalidDataException` with `RUN_INVENTORY_BATCH` when

- a lot is empty, or its items are not numbered 1, 2, 3 in order;
- a lot has worn items of no survivor or of two, or two lots have the same owner;
- a cell names a container outside its own lot, or an item lies anywhere else than on the owner or in a cell;
- the owner already has an item in the inventory, or does not live in the given population;
- the ID counter would pass its end, or the new items break any inventory rule.

An empty list returns the same inventory. `Generate` throws `InvalidDataException` with `RUN_LOADOUT_GUARANTEE <archetype> <item>` when a mandatory item has no place. A loaded table cannot cause that.

## Rolls

The members of `RollKind` are the rolls in their order. A roll holds the final number, not an offset. Chances and shares are 0 to 99, and p percent holds below p. A condition is a whole percent from the minimum of the quality to 100.

| No. | `RollKind` | Range |
| ---: | --- | --- |
| 1 | `Money` | Range of the quality |
| 2, 3 | `Weapon`, `WeaponCondition` | 0 to 99, condition |
| 4 | `ArcherArrows` | 24 to 48 |
| 5 | `BowArrows` | 15 to 30 |
| 6, 7, 8 | `BodyArmor`, `BodyArmorPlated`, `BodyArmorCondition` | 0 to 99 twice, condition |
| 9, 10 | `Helmet`, `HelmetCondition` | 0 to 99, condition |
| 11, 12 | `Torso`, `TorsoCoat` | 0 to 99 |
| 13 to 17 | `Boots`, `Cap`, `Gloves`, `Face`, `Belt` | 0 to 99 |
| 18, 19 | `Backpack`, `BackpackField` | 0 to 99 |
| 20 | `Pouch` | 0 to 99 |
| 21, 22, 23 | `SecondWeapon`, `SecondWeaponPick`, `SecondWeaponCondition` | 0 to 99, below the weight sum of the melee weapons, condition |
| 24, 25 | `ExtraArrows`, `ExtraArrowsAmount` | 0 to 99, 8 to 20 |
| 26, 27, 28 | `Food`, `FoodPick`, `FoodAmount` | 0 to 99, 0 to 2, 1 to 2 |
| 29, 30, 31 | `SpareWeapon`, `SpareWeaponPick`, `SpareWeaponCondition` | 0 to 99, below the weight sum of all weapons without fists, condition |
| 32, 33, 34 | `SpareArmor`, `SpareArmorPlated`, `SpareArmorCondition` | 0 to 99 twice, condition |

Every roll is one draw. `Below` repeats a draw only in the incomplete last block, with a chance below 1 in 10^16.

## When an optional item is left out

| Item | Left out when |
| --- | --- |
| Body armor of the general roll | The armored type already wears its guaranteed one |
| Cap | A helmet is worn |
| Second weapon | The first weapon is a bow or fists, or no melee weapon has a weight |
| Pouch, extra arrows, food, spare weapon, spare armor | No free cell in the trousers, shirt or coat, belt, backpack, and last the pouch |
| Pouch | Also when the nesting limit of the inventory table allows no container in a container |

Nothing is merged: extra arrows are always an own stack, also beside the reserve of an archer.

## Tests

`ZombieLoadoutTests` has 18 methods with 23 cases. E030 to E035 have their named methods.

| Check on `7a5697b9` | Result |
| --- | --- |
| `basic.strict-build` | PASS, 1 of 1 |
| `basic.repository` | PASS, 1 of 1 |
| `ZombieLoadoutTests` and `CampaignDefinitionsTests` | 44 passed, 0 failed, 3.3 s |
| `git diff --stat` over `src` | Seven new files, no existing file |

The test over all seven archetypes and five qualities, with 100 zombies each, takes 1.1 s.

47 rules were broken one at a time, and in the end at least one test failed each time. Among them are all 16 comparisons of a chance with its percent, nine rules of the batch and, in older code, the guard against a second death and the move to the corpse. The code was restored each time. The first tests of the batch did not see four broken rules, so `InventoryBatch_LotsThatTouchEachOther_AreRefused` was added.

## Deviations from Plan

1. **[Rule 1 - Bug] The FNV-1a hash is mixed once more before it is the seed.** The hashes of neighbours in a wave have equal distances, and the runtime's generator keeps that pattern. For ten zombies of a wave in five equal parts, the mean chi-square value was between 2.2 and 10.5 instead of 4, depending on the roll. So for some rolls a whole wave got nearly the same number. With the extra step all rolls are between 3.9 and 4.1. `SpawnRandom_NeighboursInAWave_DrawIndependently` proves it.
2. **[Rule 2] An unknown quality has a fallback.** 08-06 accepts a stored wave whose quality the table no longer has. The closest earlier quality in ID order counts, or the first one.
3. **Three added files:** `RollKind.cs`, `LoadoutRolls.cs` and `WeightedPool.cs`. The tests need single rolls, and the second weapon, the spare weapon and the food share one weighted pick. The file list of the outline names them now.
4. `ZombieBelongings` stays in one file with 298 lines. The placement is a private nested class.
5. Tests and code of tasks 1 and 2 are in one commit each. There is no separate commit with failing tests.

## Open points

- **The time of `Generate` and `Insert` for 100 zombies was not measured.** No speed measurement may run while another session uses this PC. The plan asks for it as information only.
- An inventory from a snapshot keeps its own nesting limit. If a later version of the table raised the limit, a pouch in a container could break the older limit, and `Insert` would refuse the batch. Both limits are 3 today.
- ZOMB-02 is not complete yet: 08-15 calls the generator, and 08-18 proves spending and wear.

## Known Stubs

None. There is no new security surface outside the plan's threat model.

## Self-Check: PASSED

All seven files exist, and the three commits are in the branch.
