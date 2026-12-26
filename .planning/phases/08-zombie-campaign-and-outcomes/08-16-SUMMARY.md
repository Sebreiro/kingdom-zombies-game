---
phase: 08-zombie-campaign-and-outcomes
plan: "16"
subsystem: campaign-core
status: complete
tags: [zombies, movement, targets, walls]
requires: ["08-04", "08-06", "08-10", "08-15"]
provides: [ZombieTargets.Choose, ZombieTargets.MainHalfWidth, ZombieMovement.Control, ZombieMovement.WallAhead, ZombieMovement.WallFace, NearThreats, ZombieGoal]
affects: ["08-18", "08-21", "08-23", "08-42"]
tech-stack:
  added: []
  patterns: [one choice per zombie at the end of a moment, one place for blocking]
key-files:
  created:
    - src/godot-game/core/campaign/zombies/NearThreats.cs
    - src/godot-game/core/campaign/zombies/ZombieGoal.cs
    - src/godot-game/tests/verification/ZombieTargetTests.cs
  modified:
    - src/godot-game/core/campaign/zombies/ZombieTargets.cs
    - src/godot-game/core/campaign/zombies/ZombieMovement.cs
    - src/godot-game/core/world/RunLocomotion.cs
    - src/godot-game/core/world/RunWorld.cs
    - src/godot-game/core/camp/sites/RunCampSites.cs
    - src/godot-game/tests/verification/SurvivorsWorldTests.cs
decisions: []
requirements-completed: []
metrics:
  completed: 2026-12-23
actuals:
  tokens: 16000
  tasks: 3
  commits: 4
plan_head_before: 7c69adeb81313d580a9c33c9d5aefd6eff27bda2
plan_head_after: 08412a57192c140f882643e13d3dd921b4567c58
---

# Phase 8 Plan 16: Targets and movement of zombies Summary

**Every zombie walks to the main building, turns to the nearest person or exposed tower within 12 u, and stops at the reach of its hands before its target or before the first completed wall in its way.**

**Three older tests of this phase were red because of this plan. They follow the walking zombies now (U-41).** See "Red tests".

| Commit | Content |
| --- | --- |
| `e6914bdf` | Walk to the main building, stop at the reach |
| `bea2aabf` | Completed walls stop zombies |
| `d311e1f3` | A cheaper check of safe ground |
| `08412a57` | People and exposed towers within 12 u |
| `23da1d6c` | Three tests follow walking zombies |

## Rules

- **`StopX`** is world X minus `World.Origin.X`, as in 08-06. It has a value only while the zombie walks. A zombie at its reach or nearer has direction 0 and `StopX` null, and it keeps its `TargetId`.
- **Main building:** `ZombieTargets.MainHalfWidth` is 250 subunits to each side. DT-09 has no rectangle for the main building, and arrows already use this box (U-21). With fists a zombie stops at 1,350.
- **Distance:** to a person the exact square between the two contacts, with height; to a tower the way on the ground to the near side of its rectangle. The range is `ThreatRange` of DT-12, inclusive.
- **Ties:** distance, then person before tower, then the lower ID.
- **"Between":** a wall is between when its near face comes before the near side of the goal. A person exactly on the face is in front of the wall and is a target.
- **Blocking wall:** completed, living, a wall, and `factionBlocker` of its site in DT-09 is `zombie`. The rectangle is the one of DT-09 at the contact of the defense. A wall without a site in DT-09 blocks nobody. Only `ZombieMovement.WallAhead` knows this rule.
- `RunLocomotion.Bound` asks `WallFace` for every hostile body, also for a stand-in with a camp intent.
- A dead zombie gets no target. A record in the mode `Retreat` is not touched.
- The main building stays the goal when it is destroyed. 08-20 ends the run then.

**A zombie whose hands cannot strike** (bow without arrows, broken bow, two broken weapons) walks to the reach of its fists, 1,100, and stops there. It never stands still far away. The same is true for a bow with arrows until 08-21 gives it a shooting distance.

## For later plans

- **08-18:** a zombie with an empty bow must strike with its fists. `RunCombat.Prepare` answers `EmptyAmmo` for it, because the bow counts first. So `StrikeAt` must take the strikes of the hands (`Strikes`) and must not go through `Prepare`. A standing zombie does not turn to a target behind it. Use `RunLocomotion.Turn`.
- **08-18, 08-21, 08-23** find their places in `ZombieTargets.Decide` (defender priority, shooting distance) and in the line that skips `Retreat`. `NearThreats.WallBefore(goal, x)` works for any goal, also for a portal.
- `NearThreats` has the people sorted by x for one moment. `ZombieGoal` is a goal with two sides.
- `ZombieTargetTests` has `Field`, `Marching`, `Seen`, `Build`, `Built`, `Defense`, `Place`, `Choice`, `Standing` and `Crowd`. All places there are world places. A zombie of the helper `Zombie` has its first choice only after one moment, so the tests call `Step(0)`.

## Red tests

Three tests of this phase pinned that a zombie stays at its portal, or that its record does not depend on its weapon. Decision U-41 lets them follow the rule. Commit `23da1d6c` changes only these tests and no code of the game. All three pass.

| Test | What it checks now |
| --- | --- |
| `ZombieArchetypeTests.Archetype_Partition_GivesTheSamePositionAndStamina` | The brute walks 1 u in a second (DT-12) with empty pockets. After 1,500 ms it is at 98,500 and its contact at 106,500, the same for one step, 15 steps and a restore. The setup makes one step of 0 ms, so that the brute has its first choice, as every released zombie has |
| `RegularWaveTests.NightTwo_Tracer_ReleasesOneWavePerSide` | The two zombies of the dusk step stand at 102,000. After 90 s all 12 are between their portal and the main building. All other checks are the same |
| `CampaignDefinitionsTests.Phase08_E054_QueuedWaveKeepsItsInputs` | With quality Q1 the records are equal except for `StopX`, and each `StopX` is the near side of the main building minus the reach of the zombie's own hands. Q0 is unchanged |

**Broken on purpose, then restored:** with nine tenths of the walking speed the first test failed (98,650 and not 98,500). With a reach that is 1 longer the third test failed. The second test was not broken on purpose.

The four red tests of U-40 are still red and not changed.

## Cost

Release build with the DEBUG symbol, one process at a time, temporary test that is not committed. The PC had 3 % load before the first run and 60 % before the second. 100 people, 300 zombies, steps of 16 ms, times in ms.

| Part of a night step | Time |
| --- | --- |
| `HostileContacts.Follow` with all contacts moved | 0.02 |
| `SideAllocation.Settle` | 0.01 |
| `ExploredGround.Reveal` | 0.02 |
| `ZombieTargets.Choose`, 300 zombies, nothing changed / all changed | 0.21 to 0.23 / 0.22 to 0.24 |
| The whole `RunCampaign.Settle` | 0.25 to 0.27 |
| Movement of all / of the 100 people, before the change | 2.35 / 2.1 |
| Movement of all / of the 100 people, after it | 1.0 / 0.75 |

**The rules of the campaign are cheap. The dear part was `RunWorld.SafeGroundRest`.** The contacts follow since 08-10, so the world changes in each step, and every person checks its rest again against all 300 hostiles with decimal products. Two whole-number comparisons now leave out the far ones. The result is the same.

| Scene, median / worst of 60 steps | Before the change | After it |
| --- | --- | --- |
| `night` | 6.69 / 8.17 | 3.90 / 5.79 |
| `night-corpses` | 7.50 / 9.37 | 5.00 / 7.06 |
| `morning` | 8.25 / 16.27 | 7.13 / 19.65 |
| `night` with 300 real zombies, two walls and two towers | 4.67 to 4.90 | 2.62 to 2.73 |

Each number is from one run, so compare the size and not the last digit. All 20 digests of `CampaignCostTests` equal the list in `08-12-SUMMARY.md` in both runs. The scenes have no walls and no zombie records.

## Checks

Debug, on `08412a57`, one class for each process.

| Check | Result |
| --- | --- |
| `ZombieTargetTests` | 37 passed |
| `CampMovementTests`, `SurvivorsMovementTests`, `SurvivorsFacingTests`, `SurvivorsBowTests` | 12, 4, 6 and 16 passed, not edited |
| `CampSafetyTests`, `CampCoherenceTests`, `CampaignRootTests`, `CampaignCostTests` (short form) | 22, 15, 39 and 36 passed |
| `SurvivorsWorldTests` | 14 passed, 8 of them new |
| `ZombieArchetypeTests` | 21 passed, 1 failed; 22 passed on `23da1d6c` |
| `RegularWaveTests`, `CampaignDefinitionsTests`, `ZombieTargetTests`, `ReleaseQueueTests` on `23da1d6c` | 13, 25, 37 and 9 passed |
| All 86 test classes that use a session, tables or a run root | 1,237 tests, 1,230 passed, **7 failed**: the four of U-40 and the three above, which pass since `23da1d6c` |
| `CampArcherTests`, `CharacterSoundTests`, `BowSoundTests`, `StuckArrowsTests`, `RigMotionTests` and 4 more | 134 passed |
| `basic.strict-build` | Passed |
| `basic.repository` | Passed, with this summary in the index |

**Broken on purpose, one at a time, then restored.** Each time a test failed: the stop position in `AdvancePopulation`; the call of `HostileContacts.Follow`; the origin in `StopX`; the dead and the retreating zombie; the stand-still inside the reach; the intent of a row without a record; each condition of a blocking wall; the inclusive face; the nearest wall; the wall in `Bound` for hostiles and only for them; "between" with and without the equal case; the exposed tower; all three ties; dead people; frames and dead towers; the height; the inclusive range; the order of the people; the unchanged frame; both edges in `SafeGroundRest`.

## Deviations from Plan

1. **A tower behind a wall is no candidate at all.** The plan picks the nearest candidate first and then looks for a wall. Then a tower behind the wall would hold a zombie at the wall while a person stands in the open a little farther away. AC-10 and U-06 speak of exposed towers only. The other cases give the same result.
2. **Two more files,** `NearThreats.cs` and `ZombieGoal.cs`, so that `ZombieTargets` has room for three later plans. The outline names them.
3. `RunCampSites.SiteOf` searches without LINQ now, because the movement asks it for every zombie in every step. The result is the same.
4. **[Carry-over] `RunWorld.SafeGroundRest`,** with a new test in `SurvivorsWorldTests`.
5. The measurement needed two runs, one before and one after the change.

## Open points

- The four red tests of U-40.
- `ArchitectureRuleTests` and `NamespaceRuleTests` did not run, because they start builds.
- ZOMB-01 is not complete: 08-18 owns it.

## Known Stubs

None. There is no new security surface outside the plan's threat model.
