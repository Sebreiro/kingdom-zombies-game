---
quick_id: 261223-m4l
row: H
title: A guard with goods flees, own weapons are no goods, and a ruin has no bell
status: complete
requires: [rows 1 to 37, review H]
provides: [flight for every job with goods in a hand, a stage of its own for the walk that makes room, the bell status Destroyed]
key-files:
  created:
    - src/godot-game/core/camp/duty/RoomWalk.cs
    - src/godot-game/tests/verification/CampRoomWalkTests.cs
  modified:
    - src/godot-game/core/camp (policy, duty, people, actions; 9 files)
    - src/godot-game/game/foundation/camp (CampBellLines, FoundationCampCopy)
    - src/godot-game/game/content (one text, pins)
    - src/godot-game/tests/verification (11 files)
    - src/godot-game/tools/asset-pipeline/cases/text-data.cjs
    - specs/0.1/initial-spec.md (section 17.9, Making room and Bell)
actuals:
  tokens: 23200
  tasks: 4
  commits: 6
plan_head_before: e46c3238ba2695991d085055dde26b651fe2f800
plan_head_after: bf8f2337040e1f74e2598edba467f7bd970c8a67
completed: 2026-12-25
---

# Quick task 261223-m4l, row H: summary

H-01 and H-02 are fixed in the game, and both weak tests are closed. All required checks pass on the last commit
`bf8f2337`. H-03 is not part of this row. No case with a game window was run.

## Commits

| Commit | Content |
| --- | --- |
| `cf17e235` | H-01: a new guard with goods in its hand flees |
| `354fedd9` | H-02: a survivor fights with its own weapon while it makes room |
| `f132dbde` | weak test 1: the bell of a destroyed main building does not ring |
| `751b292e` | the pack index for the new text; `asset-bindings.cjs --write` wants a clean tree, so it is a commit of its own |
| `5cb22fa3` | weak test 2: a sleeper that stays hungry the whole night |
| `bf8f2337` | the new text is on the list of texts that the game loads |

`f132dbde`, `751b292e` and `5cb22fa3` do not pass the pure tests alone: the text was missing from the list until
`bf8f2337`. At `f132dbde` the pack index is stale too.

## H-01: a guard with goods in its hand stood still in front of a zombie

**What a player would have seen.** A workshop master carries a new bow and gets a guard job. A zombie comes. The new
guard neither fights nor runs. It stands there and is hit until it dies or the zombie is gone.

**The review's trace is correct.** All four cases (melee-warrior and warrior-archer, bell off and on) gave the record
Idle on the old code.

**Fix.** `HandGoods.Flees` is true for a civilian and for everybody who cannot fight because of the goods in the hand.
`EscapeSlot`, `DefenseSlot` and `RecordOwner` ask it in place of the job. The flight ends when the goods are in the
stash. Then the survivor takes its weapon and guards.

**A second fault, found on the way and fixed.** A survivor that fled with goods and whose way out closed kept walking
toward the zombie. It now stops and waits, as U-38 says.

**Tests** (`CampHandGoodsTests`): `Guard_WithTheBowOfItsOldJob_FleesBringsItHomeAndGuards` (4 cases: the distance grows
in every step, the bow reaches the stash, the guard stands at its post with a weapon), `Guard_NoWayOut_WaitsWithTheBow`,
`Flight_WayOutCloses_StopsAndWaits` (2 cases). On the old code 7 of the 13 cases of the class failed.

## H-02: own weapons counted as goods on the walk that makes room

**What a player would have seen.** A master with two clubs brings them to the stash to free its hands for a bow. With
zombies on both sides it did not strike, although it held two clubs. At the bell it first put its clubs into the stash
and only then took a weapon.

**Fix.** The walk that only makes room has a stage of its own in the record (`RoomWalk.Stage`, Hauling stage 2). It ends
at nightfall, at the bell, with a hostile near and at a job change. When it ends in any way before the stash, the things
leave the cargo list and are own things again. Afterwards `PackRoom` finds the same load, so the bow still gets home
(U-40 stays true). No item moves and nothing stays reserved.

**Saved run and wire.** The stage is part of the saved record already, so there is no new field and no new version.
Old saves load. The people row on the wire has no stage, so a guest gets nothing new.

**Tests** (`CampRoomWalkTests`, 7): the bell on the walk, zombies on both sides, a zombie near with a way out, nightfall,
a guard job, a meal, a saved run. Hands, stash counts and strikes are exact. All 7 failed with the old behaviour.

## The two weak tests

1. **Bell of a destroyed main building.** The rules were silent, and the run goes on after the building falls until
   phase 8 brings the defeat. The bell of the ruin still rang. Now the row has the status `Destroyed`, a ring is refused,
   no alarm starts, and the line says "The main building is destroyed. Its bell cannot ring."
   `CampRepairTests.MainDestruction_UpgradingMain_EndsWorkWithoutRevival` asserts the status, the refusal and no alarm.
   `CampBellPanelTests` asserts the line and the button that is off.
2. **Hungry sleeper.** A true state exists: rest heals nobody near a hostile. With a zombie at the building all night, a
   sleeper with 40 of 100 health stays hungry until dawn.
   `CampNightRestTests.Night_ZombieAtTheBuilding_HungrySleeperEatsOnlyInTheMorning` checks place, food and health in
   every second of the night. The game was right here; no game code changed.

## Changed expected results

| Test | Old | New | Why |
| --- | --- | --- | --- |
| `CampHandGoodsTests`, guard with a bow | keeps the bow until the stash | flees, brings it home, guards | the old test could not see that the guard stood still |
| `CampRoomTests` (2 places), `CampSawmillCarryTests`, `CampForagingTests`, `CampWorkshopTests` | Hauling stage 1 | `RoomWalk.Stage` (2) | the walk that makes room has its own stage |
| `CampHaulTests` | saved Hauling stage 2 is refused | stage 3 is refused | stage 2 is a true state now; `CampReviewTests` got two new lines: 2 accepted, 3 refused |
| `CampBellPanelTests.Ring_IsAnswered`, result Destroyed | "Camp unavailable" | the new line | the host gives this answer now; NotEligible covers the old line |
| `CampCopyTests` | 270 texts, 252 of the camp | 271 and 253 | one new text |

## Specification (17.9)

- **Bell:** the flight holds for every job, also for a new guard. With no way out the survivor stops and waits. Own
  things on the way to the stash only to make room are no goods. The bell of a destroyed main building cannot ring and
  its line says so; an alarm that is on goes on until it ends.
- **Making room:** what ends the walk, and that the things stay the survivor's own.

`asset-bindings.cjs --check`: `PASS asset-bindings valid=180`.

## Run record

Reports are in `.local/runs/game-tests/`.

| Commit | Command | Result | Report |
| --- | --- | --- | --- |
| `5cb22fa3` | `check.cjs --pr` | FAIL 3/4; 2066 of 2067 pure tests | `fb64fdfb-967b-4aa3-945d-570d8c1edf05` |
| `bf8f2337` | `check.cjs --pr` | PASS 4/4; 2067 of 2067 pure tests | `07c03d62-c6eb-450e-8d46-0f805c13caa5` |
| `bf8f2337` | `node --test camp-drivers.test.cjs` | 463 of 463 pass | none |
| `bf8f2337` | `check.cjs --group camp.headless` | PASS 23/23 | `26cc2ae3-0e6c-415f-bbf1-ff5fde886799` |
| `bf8f2337` | `check.cjs --group camp.headless.lan` | PASS 3/3 | `6e60020a-d6b8-4f5e-a9f9-c589ef0e6a2a` |

The failure on `5cb22fa3` was a real fault of this row: the new text was not on the list `FoundationCampCopy.RequiredIds`,
so the panel could not have shown it. `bf8f2337` fixes it. No driver and no time limit was changed.

## Decisions for the orchestrator

1. **The bell of a destroyed main building cannot be rung, and its line says why.** Taken by the rule of the brief,
   because the rules were silent.
2. **An alarm that is on when the main building falls goes on until it ends by itself.** This is the behaviour of
   today; the specification now says it.

## Checked and left as it is

- A hungry survivor that already carries goods of its job and also has spare own things in the load makes one walk
  without the mark. In danger it treats the own things as goods, as before, and brings them to the stash first. Nothing
  is lost.
- A guard that flees gives no `InterruptedDanger` event. That event is only for civilians.
- Loot never travels in a hand, so only a job change can give a guard goods in its hand.
- A player that takes control of a survivor on the walk: the record waits with its mark and is decided when the player
  leaves.
- The window cases of the bell and the workshop were not run. The new line of the bell has not been seen on a screen.
- The inspection hub has no sample of a destroyed main building.

## Self-Check: PASSED

Both new files exist and all six commits are on the branch. Nothing under `.planning` is committed and nothing is pushed.
