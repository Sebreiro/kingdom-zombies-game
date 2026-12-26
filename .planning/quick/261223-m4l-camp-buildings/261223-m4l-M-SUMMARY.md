---
quick_id: 261223-m4l
row: M
title: Fix row M, repairs after the review of row L
status: complete
completed: 2026-12-26
plan_head_before: b8ab834d
plan_head_after: 2a90f1c9
---

# Fix row M: repairs after the review of row L

Quick task 261223-m4l. Work branch `feature/261223-m4l-fix-l`, merged into the task branch, start `b8ab834d`.

## Commits

| Commit | Title |
| --- | --- |
| `93da6b76` | fix: measure real distances between the workers of one site (M-02) |
| `1fa3c5f3` | fix: give every worker of a clearing a tree in front of it (M-01) |
| `f9800e12` | fix: turn the waiting lumberjack to its sawmill (M-03) |
| `b00bed4d` | test: cover the crew at work and the side of people on trips (M-04) |
| `2a90f1c9` | test: keep the name of the step test in ASCII (follow-up) |

## Items

### M-01 At a clearing every worker stands in front of a tree (`1fa3c5f3`)
- Cause: the places were 0.7 u apart from the edge of the clearing on. The third worker stood past the birch. A worker from the far side had no tree in front of it.
- Change: `WorkGround` (new) gives one ground for each trunk: from the axe reach (0.85 u) before the wood up to the middle of the trunk. `WorkPlaces` puts the workers on these grounds. From the camp: two at the birch, the third at the oak. The first place is still the edge of the clearing, and work still counts from there.
- From the far side only one place fits before the middle of the clearing (at the oak). The others share it. This is the sharing that the brief allows.
- A worker that is already past the last tree when the order comes does not walk back. It turns to that tree.
- Data: the `trees` rows have the new number `width` (oak 1.5 u, birch 1 u). It is twice the smaller distance from the middle of the trunk to the edge of the wood, at the height of the blow (4 rows of the picture over the ground). The reader checks it, and a test compares it with the picture.
- Axe reach: the axe head of the smallest body is 0.86 to 0.87 u away at the contact of the clip `chop`, the other bodies reach 0.97 to 1.18 u. The constant is 0.85 u. A test of the character rig checks it for every body.
- Section 17.9 has one more sentence: people at a clearing stand in front of a tree.
- Tests: `Workers_HaveATreeInFrontOfThem` (six clearings, one to three workers, both sides) replaces `Workers_StopAtATree`; `Workers_InTheClearingAlready_FindATree` (new).
- Pictures: see below.

### M-02 Real distances and a fair order (`93da6b76`)
- Cause: places were compared by their number in the row, not by distance. The lower id won against the one who already worked.
- Change: a place is free when nobody who stands is nearer than 0.5 u (about the width of a drawn body, and less than the 0.7 u of the row, because a worker stops up to one step behind its place). Whoever had this work before goes first, then the lower id.
- Longest step: Godot cuts a frame at 8 / 60 s = 133 ms. The project does not change these two values. In a small project a long pause gave at most 139 ms. The code counts with 150 ms (0.45 u) and keeps this distance from the middle of the target. In longer steps, which only a direct call can make, there are no places and everybody stops at the edge as before.
- Tests: `Newcomer_LeavesTheOneWhoHammers`, `EveryStepOfTheGame_GivesEverybodyRoom` (even and uneven steps from 4 to 150 ms), `NoFreePlace_StaysWhereItIs`.
- Changed expectation: `SameSpotInReach_TheOthersWalkOn` now expects 22.3 / 22.9 / 23.5 u, because the rule measures real distances.

### M-03 The waiting lumberjack looks at its sawmill (`f9800e12`)
- Cause: its decision has no target, so nothing turned it.
- Change: `SawDuty` turns it itself. It does **not** get the sawmill as target, which differs from the first choice of the brief. `RunCampSafety.Permit` would then ask for a safe way, and a hostile beyond the 12 u of the lumberjack but near the sawmill would end the waiting. The new test has this case: `Permit` answers `Danger` and the record stays.
- `Sawing` stays in `WorkFacing`; the comment is corrected.
- Test: `NoRoomAtAll_LooksToTheSawmill` (both sides, and with the hostile): same record, no walk.

### M-04 Tests (`b00bed4d`)
- New file `CampWorkCrewTests`: save and load on the way to the places, a worker that a player takes or that dies, a heavy load, and the side at the stash and at the carcass.
- `ClearingTrees_InvalidNumbers_Reject`: 6 bad offsets and 5 bad widths, each with the name of its field.
- The four tests of F6: the guard test also asks `WorkFacing.Turned` with the record of the guard and a target behind it. `Controlled_WithAWorkRecord_IsSkippedByTheCamp` (new name) has a second worker at the same place that does turn. `NoFreePlace_StaysWhereItIs` (new name). `Workers_StopAtATree` is replaced (M-01).
- A hauler takes the things of a pile in the step in which it arrives. There is no moment in which it could look at the pile, so the test checks its side at the stash.

## Do the tests fail without the rule?
I switched off one rule at a time and ran the tests that belong to it:

| Rule switched off | Failed tests |
| --- | --- |
| who had the work goes first | at first **none of 19**; after the repair of the test 3 of 22 |
| restocking counts as work | 4 of 13 |
| hunter at the carcass counts as work | 3 of 81 |
| hauling and delivering count as work | 4 of 81 |
| lumberjack turns to the sawmill, and worker past the last tree turns back (together) | 3 and 4 of 34 |

The first row was a real gap in my test of M-02: all its newcomers still had a walk, and a walking one makes way in any case. The three new cases have a newcomer that stands.

## Checks

On the last commit `2a90f1c9`:

| Check | Result | Report | Time |
| --- | --- | --- | --- |
| `check.cjs --pr` | 4/4; `basic.pure` 2226 of 2226, `basic.repository` 2 of 2 | `9a21cb5b-7b38-4484-9e56-cf6925fdc101` | 3 min 44 s |
| 18 `asset-pipeline` cases | 18/18 | `471533d3-ee6b-4dfa-9e00-4b97fa232422` | 16 min 56 s |
| `verification.pins`, `verification.docs` | 2/2 | `0c11a669-bacc-4a7b-8272-171f578f1c19` | 4 min 14 s |
| `--group camp.headless` (20 cases and the 3 of `camp.headless.lan`) | 23/23 | `12b3ef51-7916-4ac4-a5d7-5ae298d43478` | 11 min 47 s |
| `asset-bindings.cjs --check` | PASS valid=180 | - | - |
| `character-rig`, `character-audio`, `interface-art`, `building-art` `--check` | 37, 7, 2, 3 files current | - | - |
| tests of `tools/character-rig` | 19 of 19 | - | - |
| field table, field reference and checksums made again | no change in the tree | - | - |

Before that:

| Check | On | Result | Report |
| --- | --- | --- | --- |
| `basic.strict-build` | tree of `93da6b76`, before the commit | 1/1 | `b6d7fb3b-bf7d-409c-a113-b1dbc89b1361` |
| `basic.strict-build` | `1fa3c5f3` | 1/1 | `a40dc9e0-5541-4794-9782-857363a085fc` |
| `basic.strict-build` | tree of `f9800e12`, before the commit | 1/1 | `7d0f58ac-1107-4813-b089-e279465e698c` |
| `basic.strict-build` | tree of `b00bed4d`, before the commit | 1/1 | `9042b1f9-c42d-4ae7-b21a-3746a569be6d` |
| `check.cjs --pr` | `b00bed4d` | **3/4**, see below | `3df36101-1e2b-4149-aae8-fda0cdced765` |
| `--group camp.headless` | `b00bed4d` | 23/23 | `1ae76ae9-1f04-4878-af24-b005cecdffcd` |

Not run, as the brief says: the other groups.

## Pictures

The pictures were looked at during the work and are not kept in the repository. The game ran from an own copy of `2a90f1c9` on a separate hidden desktop, without focus and without sound. The copy is deleted.

- `sheet-M01-right1.png`, `M01-right1-chopping-00..15.png`: workers at 44.01, 44.70 and 47.40 u, all look right. Two chop the birch, the third the oak. The axe heads lie on the wood.
- `sheet-M01-left1.png`, `M01-left1-chopping-00..15.png`: the mirror, at -44.03, -44.73 and -47.43 u. The blow of the outer worker at the birch is often hidden behind the one in front; in picture 12 both axe heads can be seen on the birch.
- `crop-M02-workshop.png`, `M02-workshop-building-00..05.png`: three builders at the frame of the workshop at 3.62, 4.32 and 5.02 u, side by side, all look at the frame.

There is no picture of the lumberjack (M-03) and none from the far side of a clearing; tests cover both.

## What did not go as planned
- The first `--pr` on `b00bed4d` gave 3/4: `TEST_DISCOVERY_ASCII`. xUnit shortens a list of more than five numbers in the name of a test with a character that is not ASCII. No test had failed. My own test of the uneven steps had seven numbers; it now has five.
- The first width of the birch (0.875 u) was measured at the wrong height of the picture. Tests found it before the commit.
- My first builds and tests (about 22:29 to 22:33) ran with normal priority, although the brief asks for BelowNormal until 22:45. From 22:34 on they had the low priority.
- The first pictures of the clearings were wrong and are deleted. My script moved the view just before the drawing, and this stretched the limbs of everybody. Without it the bodies are whole.
- In the first run at the right clearing one worker stood at the birch and two at the oak. The driver had pushed steps of 500 ms into the session (`fixture-step`, 13 to 30 ms of real time each). That is the long step that only a direct call makes. In real time the result was as planned in both later runs. The two real long frames of that run had 138 and 142 ms of game time.

## Changed files
- Specification and docs: `specs/0.1/initial-spec.md`, `docs/content/fields.md`
- `src/godot-game/core/camp/`: `definitions/CampWorldReader.cs`, `definitions/ClearingTree.cs`, `duty/BuildDuty.cs`, `duty/SawDuty.cs`, `duty/WorkFacing.cs`, `duty/WorkGround.cs` (new), `duty/WorkPlaces.cs`
- `src/godot-game/game/content/`: `config/map-sites.json`, `world/map.json`, `world/portal-assemblies.json`, `schema/fields-foundation.json`, `schema/fields-items-combat.json`, `schema/fields-world.json`, `pack-index.json`, `packs/` compatibility, delivery, text-data, ui-camp, ui-map-warnings
- `src/godot-game/tests/verification/`: `CampClearingTreesTests.cs`, `CampDefinitionsTests.cs`, `CampFacingTests.cs`, `CampSawmillCarryTests.cs`, `CampWorkCrewTests.cs` (new), `CampWorkPlacesTests.cs`
- `src/godot-game/tools/`: `asset-pipeline/cases/` data-campaign, text-data, ui-camp, world; `asset-pipeline/required-cases.json`; `character-rig/generate.test.cjs`
