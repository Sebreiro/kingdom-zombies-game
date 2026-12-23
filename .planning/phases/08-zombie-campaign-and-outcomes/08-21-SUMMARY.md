---
phase: 08-zombie-campaign-and-outcomes
plan: "21"
subsystem: campaign-core
status: complete
tags: [combat, zombies, spit, bows, arrows, acid]
requires: ["08-07", "08-10", "08-14", "08-16", "08-18"]
provides: [ProjectileType, "Type on projectiles, impacts and end rows", ZombieShots, RunCombat.PrepareSpit, RunProjectiles.LaunchSpit]
affects: ["08-23", "08-24", "08-25", "08-31", "08-33", "08-34"]
tech-stack:
  added: []
  patterns: [spit is a projectile of the shared arrow flight with a type of its own]
key-files:
  created:
    - src/godot-game/core/combat/ProjectileType.cs
    - src/godot-game/core/campaign/zombies/ZombieShots.cs
    - src/godot-game/tests/verification/SpitAndAcidTests.cs
    - src/godot-game/tests/verification/ZombieAmmunitionTests.cs
  modified:
    - src/godot-game/core/campaign/zombies/ZombieStrikes.cs
    - src/godot-game/core/campaign/zombies/ZombieTargets.cs
    - src/godot-game/core/combat/ProjectileArrow.cs
    - src/godot-game/core/combat/ProjectileImpact.cs
    - src/godot-game/core/combat/ProjectileMark.cs
    - src/godot-game/core/combat/RunCombat.cs
    - src/godot-game/core/combat/RunProjectiles.cs
    - src/godot-game/core/projections/RunProjections.cs
    - src/godot-game/core/snapshot/SnapshotArrowData.cs
    - src/godot-game/core/snapshot/SnapshotCombatRecords.cs
    - src/godot-game/core/snapshot/SnapshotHistoryValidation.cs
    - src/godot-game/core/snapshot/SnapshotImpactData.cs
decisions: []
requirements-completed: [COMBAT-04, COMBAT-07]
metrics:
  completed: 2026-12-23
actuals:
  tokens: 23300
  tasks: 3
  commits: 4
plan_head_before: a2bc3fd3ff7b776640fae89c11894fcb9e1e1fbc
plan_head_after: e7b5ce9b1722bcfc8bb25a520ba45688efbccb41
---

# Phase 8 Plan 21: Spit, harmless acid and zombie bows Summary

**Spitters spit from a distance, and one spit hurts one target or none. Every zombie with a bow shoots counted arrows, refills only from what it carries, and changes to a carried melee weapon or to its fists when bow or arrows are gone. The death of a bloater hurts nobody.**

| Commit | Content |
| --- | --- |
| `c594bf79` | Task 1: `ProjectileType`, spit, saved type, filter of the public world |
| `f06f4096` | Task 2: one end per spit, ranges, harmless burst (tests) |
| `87a8f85c` | Task 3: bows, refill, fallback, broken weapons |
| `e7b5ce9b` | More tests: gone targets, defense of a portal, stop place with a broken bow |

## Rules

**Order for one zombie in a step.** `ZombieStrikes.Act` goes through the zombie records in ID order.

1. A zombie with a contact from `ContactSlots.Grant`: when its weapon is broken or its bow is empty and it carries something better, it takes that and does not attack in this step. Otherwise it strikes.
2. Every other zombie goes to `ZombieShots.Act`: a bow with arrows in the hands shoots. Otherwise a bow without arrows or a broken weapon is refilled or put away, without an attack in that step. Otherwise a spitter spits.

**Ranges in use**

| Zombie | Person, exposed tower | Wall in the way, main building |
| --- | --- | --- |
| Usable bow, arrows in the other hand, or this hand free and arrows in reserve | 12 u | 12 u |
| Spitter without such a bow | 12 u | 16 u |
| All others | reach of the hands | reach of the hands |

- `ZombieShots.Range` is the only place for these ranges. `ZombieTargets.Decide` uses it for the stop position, `ZombieShots` for the shot. All limits are inclusive.
- The distance to a person is the straight one between the two contacts. The distance to a structure is the one on the ground to its near side.
- A spitter with a usable bow and arrows uses only the bow until the arrows are gone.
- Spit flies straight, does not fall, lives 3,000 ms and has no weapon factor. It costs stamina and time as in the tables, and no item.
- **A failed change of the hands** sets `AttackAvailableAt` to now + the unarmed interval of the archetype, so it repeats at most once in that time (1.6 s for a brute, 1.1 s for an archer). It happens only when there is no place for the bow and no pile can be made.
- A fired arrow is gone. No rule here reads the stash, food, towers or corpses.
- The burst of a bloater has no rule in the core.

**For 08-24: the place that leaves spit out** is `RunProjections.Public`, the two lines `Arrows = root.Combat.Arrows.Where(...)` and `Impacts = root.Combat.Marks.Where(...)`. The test is `SpitAndAcidTests.PublicWorld_Spit_IsNoArrow`. Until then players lose health to a spit that they do not see.

**Saved runs:** `Type` is required in the rows of arrows and impacts. A spit needs a hostile survivor as its source, or the file is refused with `RUN_SNAPSHOT_ARROW` or `RUN_SNAPSHOT_ARROW_IMPACT`.

**End rows:** the largest number in one of the new tests is 2 of the 24 allowed, taken from reading the tests.

## Checks

Debug, on `e7b5ce9b`, if nothing else is said.

| Check | Result |
| --- | --- |
| `basic.strict-build` | Passed after task 1, after task 3 and on the final code |
| `basic.repository` | Passed on `87a8f85c` and on the final code with this summary in the index |
| `SpitAndAcidTests`, `ZombieAmmunitionTests` | 36 passed in 2.2 s together, so no test takes 3 s |
| Both, with `ZombieTargetTests`, `PortalBarrierTests`, `CampGuardTests`, `CampAttachmentTests`, `SurvivorsBowTests` | 203 passed |
| Class list of task 3, with `CampRefillTests`, on the code of `87a8f85c` | 163 tests, 162 passed, 1 failed: the one of U-40 in `CampRefillTests` |
| 94 classes that use a session, a root or tables, in one process, on `87a8f85c` | 1,475 tests, 1,471 passed, **4 failed: exactly the four of U-40** |
| `CampaignCostTests`, short form of Tier 1, on `87a8f85c` | 36 passed |
| `ArchitectureRuleTests`, `NamespaceRuleTests`, `EngineBoundaryTests`, on `87a8f85c` | 19 passed, 5 min 20 s |

- **No existing test was changed**, so there is no new decision entry.
- **32 changes that break a rule, one at a time, then restored.** In the end a test failed for each. Four passed at first: the range with a wall before an attacker of a portal, the stop place with a broken bow, a dead person and a fallen building as target. `e7b5ce9b` has the checks for them.
- **Not run:** `basic.pure`, `check.cjs --pr`, whole groups, the headless cases, any window. The step cost with real zombies was not measured.

## Digests of CampaignCostTests

18 of 20 equal the list in [08-12-SUMMARY.md](08-12-SUMMARY.md). Two changed, because arrows or their impacts are in these two captures and each row now has `Type`. Proof: with `"Type":0,` taken out of the captures before the hash, in a temporary edit, all 20 equal the old list. New values:

```text
dusk-small 150 bd83075749b953d11f34dc7c30741d70dcf52361b05e720042b62bd6a731b97b
dusk-small 200 0db8ecae6591df5317306abb5688f48e265b9a6ac900b817c466cb7b6b1fe218
```

## Deviations from Plan

1. **A zombie in contact changes a broken weapon or an empty bow too.** The plan lets only zombies without a strike do that. Then a zombie whose weapon breaks in contact would use its fists and never its spare weapon, against E039. It changes only for a real gain; `ZombieTargetTests.Strike_EmptyBow_UsesFists` holds unedited.
2. **`ZombieTargets.cs` changed in task 1 already**, because the first test needs a spitter that stops at its range.
3. **Four commits instead of three.** The last one has only tests.
4. **`CombatState.cs` needed no change.** `RunCombat.CoolingDown` is now internal, and `RunProjectiles` has the constant `DefenseHeightSubunits`.
5. `ZombieTargetTests.Strike_NoHandOrNoRecord_DoesNothing` has the text "Hands that hold two broken weapons do not strike". This is now true only for its one step: the zombie frees a hand in it and strikes with its fist later. I did not edit the text.

## For later plans

- **08-23:** `ZombieShots` and `ContactSlots.Grant` do not look at the mode. A zombie in `Retreat` would still shoot and strike. `ZombieShots.Range` looks at the hands, and with a bow and a free hand also at the carried items, of each zombie in `Decide`. Look there when the step with 300 zombies is too slow. The scenes of `CampaignCostTests` have no zombie records and do not show this cost.
- **08-24:** `ProjectileArrow.Type`, `ProjectileImpact.Type` and `ProjectileMark.Type` are ready. `RunProjections.Public` must keep spit out of the arrow rows, because clients draw and play each of these rows as an arrow.
- **08-25:** the stain and the splash come from the role of the corpse and the time of death. The core gives no event for the burst.
- **08-31, 08-34:** a test that wants quiet zombies needs more than 12 u to an archer and more than 16 u from a spitter to a wall or the main building.
- **Test helpers, internal:** `SpitAndAcidTests` has `Field`, `Add`, `Place`, `Standing`, `Wall`, `Face`, `Build`, `Raise` (a completed tower), `Choice`, `Acted`, `Shots`, `Aim`.

## Known Stubs

None. There is no new security surface outside the plan's threat model.

## Self-Check: PASSED

All files above exist, and the commits are in the branch.
