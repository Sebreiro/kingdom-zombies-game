---
quick_id: 261223-m4l
row: I
title: A guard puts goods down at the stash, the hand weapon is no goods, and a failed taskkill is tried again
status: complete
requires: [rows 1 to 37, fix row H, review I]
provides: [deposit of a guard at the stash in danger, goods walks without the things in the hands, a taskkill that checks its exit code]
key-files:
  created:
    - src/godot-game/tests/verification/CampMixedWalkTests.cs
  modified:
    - src/godot-game/core/camp/RunCampPolicy.cs
    - src/godot-game/core/camp/duty (HandGoods, PackRoom, RoomWalk)
    - src/godot-game/tests/verification (CampHandGoodsTests, CampRoomWalkTests, CampBellTests)
    - src/godot-game/tools/verification (check.cjs, check.test.cjs)
    - src/godot-game/game/content (pins only, 6 files)
    - specs/0.1/initial-spec.md (section 17.9, Making room and Bell)
actuals:
  tokens: 16100
  tasks: 5
  commits: 5
plan_head_before: 2721d9fa
plan_head_after: ce31a1b48163379db2764130cfbeda9348d8ecfc
completed: 2026-12-25
---

# Quick task 261223-m4l, row I: summary

I-01, I-02 and the taskkill suspicion are fixed. I-03 and all four missing cases have tests, and none of these showed
another fault. All end checks pass on the last commit `ce31a1b4`. No case with a game window was run.

## Commits

| Commit | Content |
| --- | --- |
| `31cc3b7b` | I-01: a new guard puts its goods down at the stash and fights |
| `93aab3af` | I-02: the own hand weapon stays off a walk with goods |
| `386491de` | I-03: test for an alarm that is on when the main building falls |
| `6135b336` | tests for the four missing cases |
| `ce31a1b4` | a taskkill with an error code counts as a failed try |

## I-01: a new guard ran past the stash with the goods

**What a player would have seen.** A guard is hired beside the stash while a zombie attacks. It runs away with a bow
that it could have put down at once, and it is missing in the fight.

**The review's trace is correct.** All 8 new cases failed on the old code: the bow was still in the hand.

**Fix.** `HandGoods.PutDown` runs before the survivor decides. A guard job, within reach of the stash, with a hostile
near and goods in the hand that keep it out of the fight: its goods go into the stash. Then it defends in the same step.

**Not the fix that the review proposed.** With only `Flees` false at the stash, the meal rule would come before the
deposit. By reading, a hungry guard with food would then eat with the bow in its hand while the zombie hits it. Two of
the new cases have such a hungry guard. I did not run the proposed fix. If the stash ever refuses the goods, the guard
still flees and does not stand still.

A civilian flees with the goods as before.

**Tests** (`CampHandGoodsTests`): `Guard_AtTheStash_PutsTheBowDownAndFights` (4 cases: bell off and on, fed and hungry)
and `Guard_FlightReachesTheStash_PutsTheBowDownAndFights` (4 cases: both guard jobs, bell off and on). Each expects the
bow in the stash, Defending in the same step, and a strike within ten seconds.

## I-02: the own hand weapon counted as goods on a mixed walk

**What a player would have seen.** A hungry hauler brings money home with a knife in its hand and a club in its pack.
Between two zombies it stands still and does not strike. At the bell it goes to the stash first. Without any danger it
put its knife into the stash.

**The review's trace is correct.** On the old code the knife was on the list. With that one check loosened for a trial,
the three tests showed the three effects: empty hands, Idle between the zombies, and Hauling at the bell.

**Fix.** When the record lists goods already, `PackRoom` leaves things in the hands out of the load. The walk that only
makes room (U-40) has no goods on its record and keeps its rule, also for goods that need a free hand. Only the workshop
asks for a free hand, and only for a master without goods, so no case lost its help.

**Tests** (`CampMixedWalkTests`, 3): the walk still gives room and the hauler eats; it strikes between two zombies for 10
damage; at the bell it takes its club beside the knife and keeps the goods until after the alarm.

## I-03: alarm on when the main building falls

`CampBellTests.Alarm_MainBuildingFalls_GoesOnUntilItEnds`: the row says Destroyed, a ring is refused, the alarm goes on
while a zombie is near, and it ends after exactly 20 quiet seconds. The game was right. The test fails when the alarm is
made to end with the building (tried and taken back).

## The taskkill suspicion

`taskkill` in `tools/verification/check.cjs` counts only exit code 0 and 128 as done. Everything else is tried again,
three tries in all, and then `killTree` calls `child.kill()` as before. No time limit changed. The self-test has four
more lines (1 then 0; 1 then 128; 1 three times; no code, late, 1) and failed on the old code. No player sees this.

## The missing cases (no fault found)

| Case | Test |
| --- | --- |
| a run saved on the room walk with the alarm already on | `CampRoomWalkTests.SavedRun_AlarmIsAlreadyOn_MasterAnswersTheBell` |
| the bell in the step that reaches the stash | `CampRoomWalkTests.Bell_InTheStepThatReachesTheStash_NothingIsPutDown` |
| a guard with goods in one hand and its club in the other | `CampHandGoodsTests.Guard_OwnClubBesideTheAxe_FightsWithTheClubAndKeepsTheAxe` (2) |
| a player takes the master on the walk and drops things | `CampRoomWalkTests.Player_TakesTheMasterAndDropsClubs_NothingIsLost` (2) |

The first two fail when the bell does not end the room walk (tried and taken back). The helpers for taking control
(`SurvivorsDeathTests.Join`) and leaving (`RemoveParticipant`) existed already.

## Changed expected results

No expected result changed. One set-up changed: in `Guard_WithTheBowOfItsOldJob_FleesBringsItHomeAndGuards` the zombie
stands at 17 u (before 15 u). At 15 u the flight reached the stash while the zombie was near, and the test asked for the
bow in the hand there, which is the faulty behaviour of I-01. The new flight test uses the 15 u and covers that part.

## Specification (17.9)

- **Bell:** "A guard that is within reach of the stash when a hostile is near, or gets there on its flight, does not run
  on: it puts the goods down at once and fights."
- **Making room:** "A survivor that already carries goods and must make room for food brings the goods and its spare
  things to the stash on one walk. What it holds in its hands stays there, because that gives no room in the pack. So it
  can fight with its weapon on that walk too."

The pins were closed with `repin.cjs` in the same commits. `asset-bindings.cjs --check`: `PASS asset-bindings valid=180`.

## Run record

Reports are in `.local/runs/game-tests/`.

| Commit | Command | Result | Report |
| --- | --- | --- | --- |
| content of `31cc3b7b` | `check.cjs --pr` | PASS 4/4; 2075 pure tests | `b866eb34-b2e1-49b7-982d-7662d5bf41f0` |
| before `93aab3af` | `check.cjs --pr` | FAIL 0/4: a comment line of 122 characters in the new test | `faf85bb1-a401-4576-8f60-f9c091ab1708` |
| content of `93aab3af` | `check.cjs --pr` | PASS 4/4; 2078 pure tests | `ed2e9723-659d-4897-9c01-529e59f46b73` |
| content of `386491de` | `check.cjs --pr` | PASS 4/4; 2079 pure tests | `d506776d-88cf-481e-aac4-5d6f7b412d59` |
| `ce31a1b4` | `check.cjs --pr` | PASS 4/4; 2085 pure tests | `1df7af44-896c-44e4-8e6c-dfc145bd715c` |
| `ce31a1b4` | `node --test camp-drivers.test.cjs` | 463 of 463 pass | none |
| `ce31a1b4` | `node --test check.test.cjs` | 8 of 8 pass | none |
| `ce31a1b4` | `check.cjs --group camp.headless` | PASS 23/23 | `8a5c03cc-c050-44c6-af3f-07eb346f9904` |
| `ce31a1b4` | `check.cjs --group camp.headless.lan` | PASS 3/3 | `a659c691-f36e-4088-a033-d319400b6747` |
| `ce31a1b4` | `check.cjs --group verification.runner` | PASS 1/1 (32 of 32 obligations) | `7d03fbdc-4852-473b-aa91-6e1354428c18` |
| `ce31a1b4` | `check.cjs --case gameplay-checks.runner.integrity` | PASS 1/1 | `94b9225e-04e1-41c9-9e45-9bf23bfc3d23` |

- `6135b336` has no run of its own. Its game code and C# tests are the same as in `ce31a1b4`; only the two files of the
  taskkill fix differ.
- The run for `386491de` was made after the end checks: its four differing files were put into the worktree for the run
  and taken back. The worktree is clean at `ce31a1b4`.

## Decisions for the orchestrator

1. **The follow-up line of U-46 is wrong and needs a correction.** It says that the mixed walk is safe because the best
   weapon is never on the list. The best weapon could lie in the pack while a weaker one in the hand was on the list.
   Proposal: "One mixed walk keeps the old mark: a survivor that already carries goods and adds spare things from its
   pack. What it holds in its hands is never on that list (fix row I), so it can fight; nothing is lost."
2. **The guard defends in the same step in which it puts the goods down**, not in the next one. The brief allowed the
   next step.

## Checked and left as it is

- On a mixed walk the spare things from the pack still count as goods until they are in the stash. They are never the
  best weapon.
- A new warrior-archer that puts its bow down at the stash first fights with its fists or a weapon that it carries. It
  takes a bow from the stash when no zombie is near. That is the rule for all gear.
- `tools/verification/bootstrap.cjs` has its own `taskkill` call with one try and no look at the exit code. It was not
  part of this row and I did not change it. Other tools (`asset-pipeline`, `gameplay-checks`, `lan-checks`) call
  `taskkill` too; I did not read those calls.
- The window cases were not run.

## Self-Check: PASSED

The new file exists and all five commits are on the branch. Nothing under `.planning` is committed and nothing is pushed.
