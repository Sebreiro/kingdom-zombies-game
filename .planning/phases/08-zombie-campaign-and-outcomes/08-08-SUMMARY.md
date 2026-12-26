---
phase: 08-zombie-campaign-and-outcomes
plan: "08"
subsystem: campaign-wire
status: complete
tags: [network, projection, zombies, performance]
requires: ["08-01", "08-04", "08-06", "08-43"]
provides: [HostileProjections, HostileRows, HostileEntry, FoundationPublicWorld.EncodeState, FoundationPublicWorld.Check, EquipmentProjectionSubject.Archetype, EquipmentProjectionSubject.SurvivorId, SharedParts, InstalledParts, InstalledAt, HostileRowsTests.Crowd]
affects: ["08-09", "08-13", "08-24", "08-30", "08-32", "08-41"]
tech-stack:
  added: []
  patterns: [columns instead of one object for each zombie, one cached document for each publication, one encoding for all guests]
key-files:
  created:
    - src/godot-game/core/projections/HostileProjections.cs
    - src/godot-game/game/foundation/network/HostileRows.cs
    - src/godot-game/game/foundation/network/HostileEntry.cs
    - src/godot-game/tests/verification/HostileRowsTests.cs
  modified:
    - src/godot-game/core/projections/RunProjections.cs
    - src/godot-game/core/session/SessionAuthority.cs
    - src/godot-game/game/foundation/inventory/EquipmentProjectionSubject.cs
    - src/godot-game/game/foundation/inventory/FoundationEquipmentProjection.cs
    - src/godot-game/game/foundation/inventory/InventoryPaneTarget.cs
    - src/godot-game/game/foundation/network/FoundationProtocol.cs
    - src/godot-game/game/foundation/network/LanDiscoveryService.cs
    - src/godot-game/game/foundation/session/FoundationGuestReplica.cs
    - src/godot-game/game/foundation/session/FoundationPublicWorld.cs
    - src/godot-game/game/foundation/session/FoundationRunPublisher.cs
decisions:
  - "08-08: the protocol number is 5, because the branch of pull request #36 already uses 4 for another format"
  - "08-08: a worn item without a letter is left out of the look of a zombie and does not stop the world"
requirements-completed: []
metrics:
  completed: 2026-12-23
actuals:
  tokens: 30148
  tasks: 3
  commits: 4
plan_head_before: 2b554fe2ade8fd8354b4378797e306fcc1d57be0
plan_head_after: 9e152abf1ba1557946a91e1737d015de1eb09521
---

# Phase 8 Plan 08: Wire format for many zombies Summary

**Living zombies and their corpses travel in chunks of up to 128. The host builds and encodes the public world once for each revision, and every guest gets the same bytes. 600 zombies arrive complete in three parts.**

| Commit | Content |
| --- | --- |
| `8a5bd019` | Chunks from the core to the picture of a guest |
| `a93888fd` | One build, one encoding, one check, protocol number 5 |
| `e39c8518` | Checks of a chunk, tests of size and cost |
| `9e152abf` | Fewer methods in `HostileRows`, so that 08-32 has room |

## Format

Order of the collections: `Actors`, `Hostiles`, `Corpses`, `Bodies`, `Defenses`, `Loot`, `Arrows`, then the camp collections.

A zombie is a hostile row whose role is one of the seven archetypes. Survivors, corpses of survivors and hostile stand-ins without an archetype keep their old rows. A zombie corpse has no row in `Corpses` and none in `Loot`.

| Column | `Hostiles` | `Bodies` | Content |
| --- | --- | --- | --- |
| `Id` | `h.0`, `h.1` | `b.0`, `b.1` | Name of the chunk |
| `Ids` | Yes | Yes | Zombie IDs in ordinal order |
| `Targets` | No | Yes | Corpse IDs, which are also the loot targets |
| `X` | Yes | Yes | Contact X / 10, rounded half away from zero |
| `Bits` | Yes | Yes | Bit 0 faces right; bits 1–2 idle, walk, faster, jump; bits 3–5 archetype; bit 6 arrow ready |
| `Looks` | Yes | Yes | Letters of the worn and held items, `!` after a broken one |
| `Strikes` | Yes | No | `[index, since, until, aimX, aimY]` |
| `Flinches` | Yes | No | `[index, since]`, only for 250 ms |
| `Heights` | Yes | Yes | `[index, contact Y / 10]`, only off the ground |
| `Died` | No | Yes | Time of death in ms |

Archetype codes 0 to 6: shambler, runner, brute, armored, spitter, archer, bloater.

| Slot | Letters |
| --- | --- |
| Headwear | A IT-14, B IT-18 |
| Face | C IT-15 |
| Torso | D IT-11, E IT-13 |
| Legs | F IT-12 |
| Armor | G IT-19, H IT-20 |
| Gloves, boots | I IT-16, J IT-17 |
| Backpack | K IT-23, L IT-24 |
| Belt | M IT-21 |
| Left hand | N to V: IT-02 to IT-10 |
| Right hand | W to Z and a to e: IT-02 to IT-10 |

The core and the client each hold this table. `HostileRows_Tables_CoverEveryAllowedPair` keeps them equal.

## Protocol number

It is **5**, and 4 is refused. The discovery text is `KZ5?`. `origin/dev` has 3. Pull request #36 had not landed, but its branch already uses 4 and keeps `KZ3?`. With 4 here, two builds with different messages would accept each other. The outline is corrected in 2.6 and in its merge table.

## Names for later plans

| Name | Meaning |
| --- | --- |
| `HostileRowsTests.Crowd(int zombies, int corpses, int survivors)` | Internal static, returns a `FoundationSession` at 1000 ms |
| `HostileRowsTests.Crowd(FoundationSession session, int zombies, int corpses, int survivors)` | Adds the same crowd to an open session. A camp keeps at least the survivors that it has |
| `HostileRows.Validate(string collection, JsonElement row)` | Checks a chunk, throws `WIRE_HOSTILES` or `WIRE_BODIES` |
| `HostileRows.Read(string collection, JsonElement row, double ground)` | Entries of a chunk. Only `FoundationEquipmentProjection` calls it |
| `HostileRows.Place(JsonElement world, string corpse)` | Place of a zombie corpse or null |
| `HostileProjections.Alive(root, worn)`, `Dead(root, fallen, worn)`, `Fallen(root)` | Chunks and the list of zombie corpses |
| `FoundationPublicWorld.EncodeState(roster, world)` | One `state`, or null when the world is too large |
| `FoundationRunPublisher.SharedParts` | Payloads of the last encoded world, 0 before the first one |
| `FoundationGuestReplica.InstalledParts`, `InstalledAt` | Payloads and link time of the last installed world |

`HostileRows` has 18 methods of 20 allowed. 08-32 can add at most two.

## Size

300 corpses and 100 survivors, Release build.

| Living zombies | Parts | Bytes | Compressed bytes |
| --- | --- | --- | --- |
| 300 | 3 | 81,210 | 9,277 |
| 600 | 3 | 91,050 | 9,933 |

## Build time (U-14)

300 zombies, 100 survivors, 500 corpses, 60 builds after 8 warm-ups, 4 parts, 98,568 bytes, one process. The PC has 16 logical cores and was not idle: a virtual machine and other programs ran. The load is five samples of one second before the run. "Check" is all the work of a guest: decode every part, check it and join the world.

| Median / worst in ms | Run 1 | Run 2 | Earlier run |
| --- | --- | --- | --- |
| PC load before the run | 16, 18, 70, 91, 84 % | 15, 14, 13, 27, 27 % | 19, 44, 73, 93, 36 % |
| Build | **6.41** / 9.79 | 5.74 / 11.91 | 8.66 / 29.44 |
| Encode | 2.39 / 5.85 | 2.21 / 3.54 | 4.16 / 11.41 |
| Check | 8.88 / 15.96 | 8.01 / 19.25 | 14.33 / 56.78 |

The two runs of the plan meet the target of 8 ms. **The earlier run missed it with 8.66 ms.** Its game code was the same; only one wrong line of test data changed afterwards. A fourth run with extra timers in the test gave 5.00 ms. So the target is met with little load, and there is not much room when other programs use the PC.

| Part, median in ms | Run 1 | Run 2 | Earlier run |
| --- | --- | --- | --- |
| worn | 0.11 | 0.09 | 0.10 |
| buried | 0.15 | 0.12 | 0.12 |
| fallen | 0.16 | 0.15 | 0.10 |
| hostiles | 0.62 | 0.18 | 0.44 |
| bodies | 1.19 | 0.40 | 0.92 |
| sites | 0.11 | 0.04 | 0.12 |
| portals | 0.01 | 0.00 | 0.01 |
| plants | 0.01 | 0.00 | 0.01 |
| wildlife | 0.04 | 0.01 | 0.04 |
| people | 0.39 | 0.15 | 0.41 |
| guards | 0.00 | 0.00 | 0.00 |
| camp events | 0.00 | 0.00 | 0.00 |
| rest | 3.63 | 4.57 | 6.38 |

The parts are timed by repeated calls on one publication, so they are warm. A repeated whole build took 2.35 ms in the fourth run. "Rest" therefore also holds the cost of a cold build after a step.

## Existing tests that changed

| Test | Change | Decision |
| --- | --- | --- |
| `CampWireTests` | Number 5 and refused 4; no `attempt` in three `Encode` calls | U-19, U-24 |
| `CampCoherenceTests` | No `attempt` in one `Encode` call | U-24 |
| `SurvivorsPublicationTests` | Number 5 | U-24 |
| `FoundationLanProtocolTests` | Number 5 and refused 4 in `InvalidDocuments` | U-24 |

`CampConvergenceTests` got one new test. `FoundationWireFrameTests` got one helper.

`survivors-headless.cjs` is unchanged. Its `publicWorld` removes only `Health` from `Sites`, copies the rest and names no list of collections. Its privacy search reads the whole document, so it covers the chunks.

## Deviations from the plan

1. **Number 5 instead of 4.** See above.
2. **Gear as a lookup by owner.** `Alive` and `Dead` take a lookup and not an array, so nobody searches all items for each zombie. `ViewProjections.cs` is unchanged, which keeps the merge with #36 small.
3. **One more file, `HostileEntry.cs`.** The code rules ask for one type in each file.
4. **`Discard` before the last check.** A refused world is dropped at once. Before, a repeated part made the guest check the same bad world again.
5. **The test of four players is in `HostileRowsTests`.** `FoundationWireFrameTests` is no xUnit class, so a filter for it finds no test. It holds the helper `CheckPayload`.
6. **The letter table is tested through the picture.** `Allowed` and `FitSlot` stay private; the test asks for each pair of slot and item.
7. **An additional test, `HostileRows_ChunkSize_IsBounded`,** covers 0, 1, 128 and 129 entries and a repeated column.

## For the merge with pull request #36

- Its number 4 becomes 5, with `KZ5?` and the three pins.
- It shows a flinch for 300 ms. Raise `FlinchMilliseconds` in `HostileProjections` from 250 to 300.
- It adds `EquipmentProjectionSubject.Survivor` with the meaning of `SurvivorId`. Keep one of them. Its `Moved` must copy `Archetype` too.
- It adds the collection `Impacts` to the same lists of names.
- It adds values to an `Actor` row, such as the strike count, the draw of a bow, eating and reaching. The chunks do not have them. Add a sparse column for each value that a zombie needs.

## Checks

| Check | Result |
| --- | --- |
| `basic.strict-build` | Passed |
| `basic.repository` | Passed |
| 24 test classes, Debug | 359 passed, 0 failed, 0 skipped |
| `HostileRowsTests`, Release, two runs | 63 passed each. Afterwards two pairs of small helpers in `HostileRows` were merged, and the Debug run above was done again |
| Longest test of `HostileRowsTests` in Debug | Below 0.5 s |

Each main rule was broken once, and its tests failed: zombies also in `Actors` (11 tests), a build for each read and an empty attempt for every message (2 tests), repeated index and two items in one slot (3 cases).

Not run: the headless scenarios with real processes, the full suite, and a game on a real network.

## Self-Check: PASSED
