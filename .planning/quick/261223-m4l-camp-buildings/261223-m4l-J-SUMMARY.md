---
quick_id: 261223-m4l
row: J
title: Fix row J, the game is slow with 40 people
status: complete
completed: 2026-12-25
tested_commit: 5fe5ce2f
plan_head_before: 97630a8d
plan_head_after: 5fe5ce2f
commits: 4
---

# Quick task 261223-m4l, fix row J: The game is slow with 40 people. Summary

**A frame of the 40-people camp by day now takes 12.0 ms instead of 19.4 ms (median, Debug build, quiet PC).** The target was 16.7 ms. Four costs that grew faster than the people are removed. No expected result of a test changed, and all checks of the row pass on `5fe5ce2f`. The cases with a game window have not run on these commits.

## Commits

| Commit | Finding | Subject |
| --- | --- | --- |
| `8bf348b9` | J-01 | perf: find the items of an inventory without a walk over all of them |
| `4ca30d6a` | J-02 | perf: read the rows of the work poses once for all actors |
| `ab6da2ab` | J-03 | perf: build the public world only when somebody needs it, and once |
| `5fe5ce2f` | J-04 | perf: remember whether the food of a plant fits a gatherer |

## Findings

**J-01, inventory.**
- Slow: `RunInventory.Find`, `Equipped` and `CarriedBy` walked all items of the run on every call.
- Fix: a small new class, `core/inventory/RunInventoryIndex.cs`, sorts the items once. Each part is built only when it is asked for the first time.
- Why the same: the items of an instance never change, and every new instance makes its own index in its constructor. The first item still wins, the order is still that of the inventory, and two items with one id still raise the same error in `CarriedBy`. A part becomes visible to other threads only when it is complete.
- Proof: `RunInventoryIndexTests` (4 tests) compares 2 000 generated inventories with a plain walk, and also tests changed inventories, 8 readers at once and a double id. The same tests pass on the old `RunInventory.cs`.

**J-02, work poses.**
- Slow: for each actor, `WorkAction` searched all people and built the list of all actors again.
- Fix: `CampWorkRows` reads these rows once per frame for all actors.
- Why the same: it reads rows only when an actor needs them and in the old order, so a malformed row counts at the same actor as before.
- Proof: `CampWorkRowsTests` (2 tests). `CampWorldCueTests` and `CampReviewTests` only pass the new argument; their expected results are unchanged.

**J-03, public world.**
- Slow: a host without guests built the whole message for guests in each step. A host with guests built the public world twice, once to send and once to draw.
- Fix: `BroadcastState` returns at once when nobody is connected. `SessionAuthority.ReadRunPublic` keeps the reading of the current publication.
- Why the same: a guest starts with its own full state, so it needs none of the earlier messages. A publication never changes, so its reading stays right until the next one. The wire form is unchanged.
- Proof: `RunPublicReadTests` (2 tests) covers guests that join a host that was alone, a new reading after each step, change and restore, and none after the end. The LAN checks without a window pass too.

**J-04, gatherers.**
- Slow: every gatherer tried again in each step whether the food of a plant fits.
- Fix: `GatherDuty.Fits` asks `CampTrials`, the memory that the other jobs already use.
- Why the same: the answer depends on the gatherer, its things, its cargo and the food. The one other input is whether the run can still give out a new item id; that is part of the question.
- Proof: `CampGatherTrialTests` (1 test) compares remembered with fresh decisions over 120 steps of the 40-people camp, also with a full pack and with room for one unit.

**J-05, measured again.** No further change. The target is met, and no measured part of the step grows clearly faster than the people any more (numbers below).

## Measurement

Debug build, window without focus, no frame limit, at least 900 frames for each sample. Times in ms as median / 95th percentile / maximum. "Process" is the median time of the game code in a frame. As in the first report, only the measuring copies had 36 instead of 13 people at work in the `camp-jobs` fixture.

| State | Before `97630a8d` | After `5fe5ce2f` | Process | PC load |
| --- | --- | --- | --- | --- |
| A: 6 people, day | 4.45 / 6.32 / 8.57 | 4.60 / 6.27 / 8.84 | 2.83 -> 2.73 | 19 %, 22 % |
| B: 40 people, day | 19.40 / 24.73 / 35.10 | **11.97 / 16.04 / 22.92** | 15.09 -> 7.33 | 20 %, 19 % |
| B with the People tab open | 20.51 / 23.27 / 26.50 | 13.89 / 17.07 / 22.77 | 15.60 -> 8.55 | 22 %, 15 % |
| C: 40 people, night, inside | 9.93 / 11.52 / 16.31 | 4.50 / 5.81 / 7.02 | 8.14 -> 3.21 | 23 %, 14 % |
| D: 40 people, alarm at night | 23.50 / 25.87 / 34.76 | 15.59 / 17.64 / 25.02 | 15.55 -> 7.35 | 21 %, 15 % |

- States B to D were taken from 15:22 to 15:26, one version right after the other.
- State A in the table is from 14:50 (before) and 15:13 (after). Two later pairs were disturbed: at 15:20 (10.15 against 6.46) the PC load was 98 % and 77 %; at 15:28 (5.33 against 4.74) it was 34 % and 31 % on average, with a peak of 99 %. With 6 people there is no clear difference.
- An earlier sample of B on the new version at 95 % load gave 21.30; its repeat at 28 % gave 12.16.

Growth from 6 to 40 people after the fixes, from stopwatches in a copy (6.7 times the people, about 7.8 times the people who decide for themselves):

| Part | 6 people | 40 people | Times |
| --- | --- | --- | --- |
| `Session.Step`, day | 0.27 to 0.48 | 1.3 to 2.1 | 4 to 5 (21 before) |
| `CampActionPhase.Act`, day | 0.037 to 0.05 | 0.27 to 0.43 | 7 to 8 (20 before) |
| `FoundationAppearance.Show` | 0.43 | 1.9 to 2.4 | about 5 |
| `RunProjections.Public` | 0.42 | 0.95 | 2.3 |
| `RunProjections.Private` | 0.39 | 0.75 | 1.9 |

The samples of 6 people with stopwatches had a high PC load in part, so the last column is rough. "Before" is from the first report.

## What is left

- **The slowest frames are still over 16.7 ms.** With the People tab open and in the alarm, the 95th percentile is 17.1 and 17.6 ms; the maximum by day is 22.9 ms. In the alarm about half of the frame (7.5 ms) is drawing, which this row did not touch.
- **Equipment of idle people.** `CampEquipmentTransfers.Planned` takes about 0.09 ms a call, 4 to 13 calls a frame: up to 0.4 ms by day and 1.1 to 1.3 ms in some moments near evening. It grows with the people who ask, not faster. In one or two measuring windows near evening the whole step took 3.6 to 3.7 ms, because the game then runs about 1.5 steps a frame.
- **The figures of the people** (`FoundationAppearance.Show`), 1.9 to 2.4 ms. It grows with the people in view; the brief excluded it.
- **Not measured:** a release build, a host with guests at 40 people, Linux.

## Run record

All on Windows, one at a time, no window. Reports are under `.local/runs/game-tests/`.

| Commit | Command | Result | Report |
| --- | --- | --- | --- |
| `8bf348b9` | strict build and pure tests | 2/2, 2095 tests | `e6d3baac-a4c3-4bb3-9397-dfdccd8ff5f5` |
| `4ca30d6a` | the same | 2/2, 2097 tests | `f26591f8-ddc9-4085-aebe-d9560f60409a` |
| `ab6da2ab` | the same | 2/2, 2099 tests | `eaae8904-0d9a-47b0-8e18-42983b9c2977` |
| `5fe5ce2f` | the same | 2/2, 2100 tests | `d9718e5c-b4b5-444f-8518-23031893da80` |
| `5fe5ce2f` | `check.cjs --pr` | 4/4, 2100 pure tests | `e86b4a6f-90ff-475c-a5f4-7342ec97a641` |
| `5fe5ce2f` | `node --test .../camp-drivers.test.cjs` | 464/464 | - |
| `5fe5ce2f` | `--group camp.headless` (it includes the 3 LAN cases) | 23/23 | `96a93b9a-516b-4d73-973e-c70aea3a4dbb` |
| `5fe5ce2f` | `--group camp.headless.lan` | 3/3 | `e004ac28-9766-4386-b043-0ef50b649cec` |
| `5fe5ce2f` | `--group survivors.headless` | 7/7 | `da97f61e-2848-4d5a-bcf3-662a0e72fefd` |
| `5fe5ce2f` | six `lan-checks`: `network.tracer`, `.four-peer`, `.lifecycle`, `.idle-poll`, `.discovery-profile`, `runner.tracer` | 6/6 | `048bb015-cd72-428d-a066-f11a8d4fd3ab` |
| `5fe5ce2f` | `asset-bindings.cjs --check` | `PASS asset-bindings valid=180` | - |

No case had to be repeated. The logs of the measurement are in `.local/temp/perf-40/logs/`; the copies are deleted.

## Decisions for the orchestrator

1. **Window cases.** The final pass should include the cases that show work poses (`camp.solo`, `camp.lan`) and those with guests (`camp.lan`, `survivors.lan`, `lan-checks.G2` to `G4`): J-02 and J-03 change code that they draw from.
2. **The rest of the frame time.** I recommend no further work in this row. The next steps would be `Planned`, which may fit `CampTrials` like J-04 (not examined), and the drawing in the alarm.
3. **Merge with the zombie campaign branch.** `RunInventory.cs` changed in 4 small places and `FoundationRunPublisher.cs` in one condition. A new way to make a `RunInventory` needs no extra care, because the constructor makes the index.
