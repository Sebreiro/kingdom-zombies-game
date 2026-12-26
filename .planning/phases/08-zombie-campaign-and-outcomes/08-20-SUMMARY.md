---
phase: 08-zombie-campaign-and-outcomes
plan: "20"
subsystem: campaign-core
status: complete
tags: [victory, defeat, outcome, session, authority]
requires: ["08-06", "08-14", "08-17", "08-18", "08-19"]
provides: [OutcomeRules.Judge, VictoryDismissal.Submit, FoundationSession.DismissVictory, "refusal of every command after a defeat"]
affects: ["08-23", "08-24", "08-30", "08-31", "08-32", "08-33", "08-36"]
tech-stack:
  added: []
  patterns: [one private property Open in each session class that refuses after the end]
key-files:
  created:
    - src/godot-game/core/campaign/outcome/VictoryDismissal.cs
    - src/godot-game/tests/verification/CampDefeatTests.cs
    - src/godot-game/tests/verification/CampVictoryTests.cs
    - src/godot-game/tests/verification/OutcomePrecedenceTests.cs
  modified:
    - src/godot-game/core/campaign/outcome/OutcomeRules.cs
    - src/godot-game/core/session/FoundationSession.cs
    - src/godot-game/core/session/SessionAuthority.cs
    - src/godot-game/core/session/SessionCommands.cs
    - src/godot-game/core/session/SessionPostures.cs
decisions: []
requirements-completed: [RUN-05, RUN-06, RUN-07]
metrics:
  completed: 2026-12-23
actuals:
  tokens: 19900
  tasks: 3
  commits: 4
plan_head_before: d6d5fdd3dfe7d54b19f62a3580c3caff3a64c953
plan_head_after: e64cf0c5d6ceea821308d16fe634fbd25646a4a4
---

# Phase 8 Plan 20: Victory, continued play and defeat Summary

**The run ends once, when the main building falls or nobody is left. The sixth destroyed portal gives one victory and play goes on. If both happen in one moment, it is a defeat. Only the host can close the shared victory card.**

| Commit | Content |
| --- | --- |
| `b650dae1` | Task 1: defeat, all refusals after the end |
| `249455c0` | Task 2: victory, `DismissVictory` |
| `5c93823f` | Task 3: order of defeat and victory (tests only) |
| `e64cf0c5` | One more test: a saved run with a destroyed main building and no result |

## Rules

**`OutcomeRules.Judge(frame)`**, in this order:

1. A stored defeat returns the same frame.
2. `MainDestroyed`: the row `main` in `World.Defenses` exists and is not living. `NoSurvivors`: no survivor is `EligibleForControl`. One of them is enough, and only the true ones are stored. An earlier victory stays, with `Dismissed`.
3. Without a cause and without a stored victory: a victory when all portals have `DestroyedAt`.

Time and day are the end of the moment and the day of the candidate. Without a change the rule gives the same frame.

**`FoundationSession.DismissVictory(string bindingId)`** is true only when this call closed the card. It is false for every binding other than `local`, without a victory, for a repeat, after a defeat and after `Close`. False changes nothing. The host may be dead.

## Answers after the defeat

All are tested by `Phase08_E121_AfterDefeat_NothingChanges`. It compares the root instance and the whole saved run, for two calls each. The same entry must give another answer in a running run.

| Entry | Answer |
| --- | --- |
| Attack of host, guest and of a survivor without a player; bow draw; food; camp and rally actions | `AccessLost` of its own type |
| Motion, bag | not accepted, false |
| View of the bow | none |
| `StopHeldMovement` with a drawn bow or an open bag; `Postures.Reach` | no change |
| `DispatchRunAction`: move, attack, draw, bag, food, select, drop, recruit, build, assault, recall | `AccessLost` |
| `RequestRespawns`, `DispatchRunRespawns` | `Defeated`, no receipt |
| `TryEditInventory`, `TryAddHostile`, `TryUpdateVitals`, `TryReplaceRunWorld`, `AddParticipant` | false |
| `DismissVictory` | false (tested in E128) |
| `TryAccept` | may store the direction; `Step` keeps the root |
| `MarkReady`, `RemoveParticipant`, `Close`, all reads | work as before |

## Checks

Debug, on `e64cf0c5`, if nothing else is said.

| Check | Result |
| --- | --- |
| `basic.strict-build`, `basic.repository` | Passed, 2 of 2 |
| Class list of task 1 | 119 passed |
| Class list of task 3, 13 classes | 219 passed |
| `CampDefeatTests`, `CampVictoryTests`, `OutcomePrecedenceTests` | 46 in 6.4 s, 13 in 2.1 s, 19 in 2.2 s; slowest test 0.76 s (measured on `5c93823f`) |
| 95 classes that use a session, a root or tables, in one process, on `5c93823f` | 1,475 tests, 1,471 passed, **4 failed: exactly the four of U-40** |
| `CampaignCostTests`, short form of Tier 1, on `5c93823f` | 36 passed |
| Digests of `CampaignCostTests`, full worlds, on `5c93823f` | All 20 equal the list in `08-12-SUMMARY.md` |
| `ArchitectureRuleTests`, `NamespaceRuleTests`, on `5c93823f` | 18 passed, 5 min 11 s |

- **No existing test was changed**, so there is no new decision entry.
- **24 changes that break a rule, one at a time, then restored.** Each time a test failed. They cover both causes, the border at 0, the single record, the refusals of each class, the join, five portals, time and day, the order, the place of `Judge` after the hits, and each condition of `DismissVictory`. The check for a closed session passed at first; E128 has a stronger check now. An extra call of `Judge` before the hits, beside the normal one, passes all tests: it gives the same records.
- **Not run:** `basic.pure`, `check.cjs --pr`, the headless cases, any window. The step cost was not measured.

## Deviations from Plan

1. Four commits instead of three. The last one covers the rule "Old snapshot", for which the plan names no test.
2. The tests of task 1 were written after its code. The tests of task 2 were red first: 13 of 13. Task 3 needed no change of the rule.
3. E125 compares the moment with the victory with the same moment in which a victory was already stored. A run with six destroyed portals and an empty outcome cannot be made by play.
4. `PlaceFixtureSuccessors` (Debug, fixture `far`) has no check for the end. It is not in the table of the plan and no player can call it.

## For later plans

- **08-23:** the retreat rule is empty now, so `Phase08_E123` cannot fail because of a retreat yet. It can after that plan.
- **08-24, 08-30:** a player who tries to join a lost run gets the text "Full: this session already has four participants or reservations.", because `FoundationHostAdmission` has one text for every refusal of `AddParticipant`.
- **08-24, 08-30, 08-31:** a run that starts with all six portals destroyed is won in its first publication. No fixture does this today.
- **08-30:** a respawn request that still waits when the main building falls stays in the queue. When a guest leaves then, the waiting player can get the free survivor. This comes from reading the code; it was not tested. All commands stay refused, so only the view changes.
- **08-31:** `FoundationSession` has 19 of 20 methods in Debug. One is free.
- **Test helpers, internal:** `CampDefeatTests` has `Away`, `Batter` (health of the main building), `WithMain`, `Dead`, `Slay` (real kills), `People`, `Lost`. `CampVictoryTests` has `Ready` (one living portal), `Destroy` (one real blow), `Shoot`, `Won`, `Five`, `Last`.

## Known Stubs

None. There is no new security surface outside the plan's threat model.

## Self-Check: PASSED

All files above exist, and the commits are in the branch.
