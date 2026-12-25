---
quick_id: 261223-m4l
row: G
title: Every finding of the final reviews G1, G2 and G3 is closed
status: complete
requires: [rows 1 to 34b, reviews G1, G2 and G3]
provides: [goods stay in the hand in danger, a queue counter, held hub loads, tests for the open rules]
key-files:
  created:
    - src/godot-game/core/camp/duty/HandGoods.cs
    - src/godot-game/tests/verification/CampHandGoodsTests.cs
  modified:
    - src/godot-game/core (camp, duty, works, actions, combat; 18 files with the new one)
    - src/godot-game/game (foundation/camp, foundation/inventory, inspection/camp; 12 files)
    - src/godot-game/tests (scenarios and verification; 30 files)
    - specs/0.1/initial-spec.md (section 17.9, Bell)
    - docs/workflow/engine-defects.md
actuals:
  tokens: 43300
  tasks: 4
  commits: 5
plan_head_before: bd3acccb7fcc3c60f44628ccfb22eb8122f75d81
plan_head_after: d905f0e4e89add5c0492fe0b1fd335132f0e0ec7
completed: 2026-12-25
---

# Quick task 261223-m4l, row G: summary

The three reviews name 31 points. 22 are fixed, 6 are no fault, and 3 need a run of the game and go to rows 35 to 38.

**No C# test and no scenario case was run in this row.** Each new test was written and followed through the code by
reading. The strict build and the Node self-tests did run. Row 35 must show that the new tests are green.

## Commits

| Commit | Content |
| --- | --- |
| `012e498e` | goods in a hand stay there in every danger (G1 M1) |
| `8b785603` | a click takes back only the queue entry that the player saw (G1 m1) |
| `3348b527` | the hub holds what it loads, and the buildings are read once (G2 m1 to m3) |
| `32c4c771` | the tests and judges of review G3 |
| `d905f0e4` | two comments wrapped again (found in my own review of the row) |

## All findings

| Id | Class | Result |
| --- | --- | --- |
| G1 M1 | Major | **Fixed**, `012e498e`. A survivor with goods in a hand keeps them in every danger, draws and borrows no weapon, and never strikes or shoots with them. It fights only with a melee weapon that its other hand holds already. Else it flees or brings the goods to the stash, and then it answers the bell. The specification (17.9, Bell) says so. |
| G1 m1 | Minor | **Fixed**, `8b785603`. A counter of the queue grows each time products leave it. A click sends the number that the player saw, and an old number is refused. |
| G1 S1 | Suspicion | **No fault.** The lumberjack is inside for the whole step and leaves at the decision at its end. 17.9 counts wood by the time spent inside. `CampSawmillTests.StepOverNightfall_CountsOnlyTheDaylight` states it. |
| G2 m1 | Minor | **Fixed**, `3348b527`. All four loads of game classes that the hub reaches go through `HubResources.Keep`: three in `FoundationInventoryArt` and one more in `InventoryPaneFigure`. A new test follows every class that the hub can reach. |
| G2 m2 | Minor | First half **no fault**: `validateNumbers` in `tools/asset-pipeline/camp-buildings.cjs` already compares health, price, repair, work, wood, queue and recipes with `buildings.json`. Second half **fixed**, `3348b527`: the hub reads the wood store from the document, and `WoodPerWorker` is gone. |
| G2 m3 | Minor | **Fixed**, `3348b527`. The people list uses the Works rows that the board has read already. |
| G2 s1 | Suspicion | **Handed on**, see below. The class comment says that a late stroke stays silent on purpose. |
| G3 M-1 | Major | **Fixed**, `32c4c771`. The limit in `judgeInside` is only for the other buildings, not for the main building. |
| G3 M-2 | Major | **Fixed**, `32c4c771`. The test asks for the alarm in each step after nightfall, and for its end at exactly 20 seconds after the ring. |
| G3 M-3 | Major | **Fixed**, `32c4c771`: three new tests with a second player. `camp.lan.buildings` of row 34b has a real guest at the bell and at the bench; it must still run. |
| G3 N-1 | Minor | **Handed on**, see below. |
| G3 N-2 | Minor | **Fixed**, `32c4c771`. Each named rule has a failing sample. The trip rule counts only the lumberjacks that begin to carry. The foraging band is narrower, and a comment gives the reason for what is left. |
| G3 N-3 | Minor | **Fixed**, `32c4c771`. The body of the dead borrower holds one club. |
| G3 N-4 | Minor | **Fixed**, `32c4c771`. The new guard takes a weapon and guards in the same night. |
| G3 N-5 | Minor | **Fixed**, `32c4c771`. New test for the bench during an alarm. |
| G3 N-6 | Minor | **Fixed**, `32c4c771`. The sawmill is built again in the test, and the job is given when there is a place. |
| G3 N-7 | Minor | **Fixed**, `32c4c771`. A purchase and a leaving guest at the same time lose nobody. |
| G3 N-8 | Minor | **Fixed**, `32c4c771`. One test asks the hauling for all eight jobs. |
| G3 N-9 | Minor | **Fixed**, `32c4c771`. The wrong sentence is gone. |
| G3 N-10 | Minor | **Fixed**, `32c4c771`. The helper refuses a level that needs a higher main building. All callers raise the main building first. |
| G3 N-11 | Minor | **Fixed**, `32c4c771`. A cap of 9 is refused with the field `placesByMainTier`. |
| G3 N-12 | Minor | **No fault.** `CampPeopleTabTests.PeopleFixture_HandMadeRows_MatchTheHost` compares the rows of the fixture with the rows of a real host as raw text. All five answers occur in it, also a full job that is too expensive as well. A changed order in the host fails there. |
| G3 rule: foraging before a portal | Gap | **Fixed**, `32c4c771`. New test with a portal before the drawn place and before the least place. |
| G3 rule: what a whole day of foraging brings | Gap | **No fault.** U-23 leaves it out on purpose. |
| G3 rule: a guard, a dead or a hostile person inside | Gap | **Fixed**, `32c4c771`. New test for all three. |
| G3 rule: a lumberjack outside after a restore | Gap | **Fixed**, `32c4c771`. New test. |
| G3 rule: ninth row of the People tab | Gap | **No fault.** The list has nine rows today, eight jobs and the players. `CampPeopleFramesTests.Scroll_ShowsTheReachedRow` tests the ninth one. The reader of `jobs.json` refuses any other job. |
| G3 rule: the bell for a guest, how loud | Gap | **Handed on**, see below. |
| G3 suspicion: lower limit of `judgeForaging` | Suspicion | **Fixed**, `32c4c771`. The 3 units are one step of the walk: the gatherer stops up to one step before its place (`ForageDuty.Stride`). The judge computes them from the walking speed now. The extra unit above the band had no reason and is gone. |
| G3 suspicion: `CampNights.Refusing` | Suspicion | **No fault.** Its comment says that the game cannot reach the state now, and that it stands for every reason why a stash may refuse. |
| G3 suspicion: no building stands | Suspicion | **No fault.** Without a main building a run goes on today, because Phase 8 brings the defeat. The comment of the test says that now. |

## New tests

| Test | Fact |
| --- | --- |
| `CampHandGoodsTests` (6 tests, 7 cases) | A master with a bow in its hand flees with it, by day and in an alarm; it does not fight; it brings the bow to the stash, then it answers the bell. Its own club beside a new axe fights alone. A new guard keeps the bow until the stash. |
| `CampWorkshopQueueTests.TwoPlayers_ClickOnOneOfTwoAxes_TakesOneBack` | Two clicks on one axe take one axe. |
| `CampWorkshopQueueTests.TakeBack_QueueGrowsOrAProductIsFinished_CountsOnlyWhatLeft` | A new entry at the end keeps a click good. A finished product makes it old. |
| `CampWorkshopQueueTests.TwoPlayers_ClickForTheLastPlace_OneGetsIt` | One product joins, the other click gets QueueFull. |
| `CampBellTests.Ring_ByAGuest_BothPlayersGetTheAlarm` | The world that every player gets has the sign, one ring, and the end. |
| `CampBellTests.Ring_ByTwoPlayersAtOnce_StartsOneAlarm` | One ring is accepted, the other gets AlarmActive. |
| `CampWorkshopTests.Alarm_StopsTheWorkUntilItIsOver` | The begun product, the wood and the queue stay. The work goes on after the alarm. |
| `CampPopulationTests.Recruit_WhileAGuestLeaves_LosesNobody` | Both happen, and the money is taken once. |
| `CampRoomTests.Loot_EveryJob_OnlyTheUnemployedAndWorkersMakeRoom` | The hauling makes room for two of the eight jobs. |
| `CampForagingTests.Trip_PortalBeforeTheSpot_IsShorterOrOnTheOtherSide` | A shorter trip, or the other border. |
| `CampWorksRefusalTests.Restore_GuardDeadOrZombieInside_IsRefused` | The problem is `INSIDE` for each of them. |
| `CampWorksHealingTests.Inside_OutsideAtTheDoor_GoesInAtTheNextStep` | A saved lumberjack at the door goes in and saws. |
| `CampJobsFixtureTests.Crew_Building_NeedsTheMainBuildingOfItsLevel` | The helper refuses a camp that the game cannot have. |
| `HubResourceRetentionTests.Load_GameClassesThatTheHubUses_AreRetainedForTheSession` | Exactly four loads, all held. |

## Changed expected results

Each change has a rule. No line was changed to fit the code.

| Test | Old | New | Rule |
| --- | --- | --- | --- |
| `camp-drivers.test.cjs`, `InsideJudge_...` | a main building with 1 place and 2 people is refused | it is accepted; a barracks with 1 place and 2 people is refused | 17.9 Night shelter: the main building takes the rest above its places |
| `camp-drivers.test.cjs`, `SawmillJudge_...` | wood that leaves while nobody carries: "nobody carries wood home" | "a trip of 2 for 0"; the old message has its own sample | 17.9 Sawmill: at most 5 for each trip |
| `CampBellTests.Alarm_Nightfall_...` | over before nightfall + 30 s | in each step on, over at nightfall + 15 s | 17.9 End of the alarm: 20 seconds after a quiet ring |
| `CampBellReturnTests.AlarmEnds_DeadBorrower_...` | 4 clubs in the stash | also 1 club on the body | 17.9: the weapon drops with the body |
| `CampNightRestTests.Night_JobChangeOfASleeper_...` | outside for ten steps | outside until it guards with a weapon, in the same night | 17.9 Night shelter: guards are never inside |
| `CampPlacesTests.SawmillJob_SawmillFalls_...` | no job while the sawmill lies in ruins | also: level 1 again has no place, level 2 has one | 17.9: the level gives the jobs |
| `CampJobsFixtureTests.Crew_Building_StandsAndCounts` | main building level 1 beside a sawmill of level 2 | main building level 2 | `buildings.json`: a level 2 needs main level 2 |
| `CampWorksStateTests.Rows_AllKinds_...` | main building with 6 places | 8 places, and the new member `QueueMoves` | the same; level 2 has 8 places |
| `CampWorksWireTests`, `CampWorksRefusalTests`, `CampWorksSnapshotTests`, `CampBenchPanelTests`, `CampSeamTests` | rows with 14 members, a saved section without the counter | 15 members, the saved counter, the new request member | G1 m1, see the next section |
| `CampDefinitionsTests.CampDefinitions_InvalidTimeOrOpening_...` | cap 5 refused | also cap 9 refused | the cap may not lie below the places |

`CampConvergenceTests` and `CampPeopleRowsTests` changed only in the arguments of a call (G2 m3).

## Wire and saved form

Protocol version 6 and snapshot version 2 are not released, so the numbers stay.

- **Works row:** fifteen members. `QueueMoves` stands after `Queue`. It is set for a workshop and null for the others.
  It is a whole number from 0 to 99,999,999 and begins at 0 again after that.
- **Request `camp-uncraft`:** the new member `Moves` is required. An old number gives NotEligible, a number below 0
  gives InvalidAction.
- **Saved section `Works`:** the new member `QueueMoves` is required. A number out of range is refused with
  `WORKSHOP_BENCH`. **A run that was saved earlier on this branch does not load any more.**

## For rows 35 to 38

1. Run the whole camp selection of the C# tests first. None of the new tests has been run.
2. **N-1, time budgets.** Measure the wall time of each case. Then write the number into `camp-headless.cjs` (lines 38
   to 46), and remove the comment "estimated ... not measured yet". The new cases and their estimates in seconds:
   `places` 90, `night-inside` 100, `bell` 150, `sawmill` 90, `workshop` 400, `workers` 90, `foraging` 200, `jobs` 150.
   Old cases that grew with the same budget: `roles`, `sales`, `safety` and `lan.races` 60, `repairs` 90, and also
   `camp.lan.purchase` and `camp.lan.sites`.
3. **G2 s1, saw strokes on a guest.** On two computers, count the saw cycles without a sound on the guest, and record
   the distances between the `Elapsed` of the worlds that arrive there. A stroke is missed when a world does not fall
   into the first 100 ms of an 800 ms cycle. If strokes are missing in a normal local network, widen `LatestShare`.
4. **Loudness of the bell for a guest.** Record the level of the bell on a guest at the main building and far from it.
   It must be heard at both places, and quieter far away.
5. `camp.lan.buildings` is the only case in which a real guest rings and uses the bench. It must run green for M-3.
6. In `camp.headless.foraging` and `camp.headless.sawmill` the judges are stricter now. If one fails, read the evidence
   first. The band is 4 to 14 units with 3 units below it. A trip is at most 5 wood for each lumberjack that begins to
   carry in that frame.
7. `camp.headless.workshop` also sends one late click with an old number and expects NotEligible (evidence `late`).

## Checks run, with result

| Check | Result |
| --- | --- |
| Strict build before each of the five commits | PASS, 0 errors and warnings |
| `camp-drivers.test.cjs` | 462 passed, 0 failed |
| `survivors-drivers.test.cjs` | 197 passed, 0 failed |
| `basic.test.cjs` | 7 passed, 0 failed |
| `catalog.test.cjs` | 45 passed, 0 failed |
| `check.cjs --list` (game-tests and verification) | exit 0 / list printed |
| `asset-bindings.cjs --check` | `PASS asset-bindings valid=180`; no bound file changed, so no new chain commit |
| `--check` of the four generators | all files current (7, 37, 2 and 3) |
| My own reading of the row diff from `bd3acccb` | two broken comment lines, fixed in `d905f0e4` |

Not run, as the row orders: `dotnet test`, scenario cases, the game, exports, `check.cjs --pr` and `--tier`.

## Deviations

- The commit trailer names Claude Opus 5.6, the model that did the work. The standing brief names another model.
- The plan and this summary are not committed. `STATE.md` and `ROADMAP.md` are not changed.

## Known stubs

None.

## Self-Check: PASSED

The five commits are on the branch, both new files exist, and only the plan and this summary are untracked.
