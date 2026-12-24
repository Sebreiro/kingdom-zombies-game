---
phase: 08-zombie-campaign-and-outcomes
plan: "33"
subsystem: campaign-core
status: complete
tags: [snapshot, restore, lock-step, convergence, identities, edge-census]
requires: ["08-23", "08-24", "08-29", "08-30", "08-31"]
provides: [CampaignCoherenceTests, CampaignConvergenceTests, CampaignChecks.MaximumIssued]
affects: ["08-34", "08-37", "08-40", "08-42", "09"]
tech-stack:
  added: []
  patterns: [each capture point is played and restored once and shared by its tests]
key-files:
  created:
    - src/godot-game/tests/verification/CampaignCoherenceTests.cs
    - src/godot-game/tests/verification/CampaignConvergenceTests.cs
  modified:
    - src/godot-game/core/campaign/CampaignChecks.cs
    - src/godot-game/tests/verification/CampaignRootTests.cs
    - src/godot-game/tests/verification/ReleaseQueueTests.cs
    - src/godot-game/tests/verification/RetaliationTests.cs
    - src/godot-game/tests/verification/CampaignCostTests.cs
decisions: []
requirements-completed: [WORLD-01, WORLD-02, WORLD-03, ZOMB-01, ZOMB-02, ZOMB-03, ZOMB-04, ZOMB-05, ZOMB-06, ZOMB-07, ZOMB-08, COMBAT-04, COMBAT-07, ARMY-01, ARMY-02, ARMY-03, RUN-05, RUN-06, RUN-07]
metrics:
  completed: 2026-12-24
actuals:
  tokens: 29500
  tasks: 3
  commits: 7
plan_head_before: 5082bfe36bb4afd3f19222155ebc139c1a03f568
plan_head_after: e57de2dd8205e015c48ee32327e0948130fa2dd3
---

# Phase 8 Plan 33: One coherent campaign Summary

**A run restores to equal bytes at all 33 capture times and then goes on like a run that was never stopped. A host and three guests agree after every kind of event. The checks of a restored campaign now refuse states that no rule can make.**

**One acceptance criterion is not met: `edge-check.cjs 08` stops with `EDGE_TEST_DUPLICATE E113`.** All 164 edges have a test, but eight have two test methods, and the tool allows one. See "Edge census".

| Commit | Content |
| --- | --- |
| `13be00e2` | Task 1: `CampaignCoherenceTests`, E152 to E157 |
| `26b98161` | Three older test setups of this phase (U-43) |
| `71d81cd7` | Task 2: new checks in `CampaignChecks` |
| `822444ea` | Task 2: malformed parts, reordered rows, changed tables |
| `fd0f9cb0` | Each capture point is played once, to save time |
| `e0385d0c` | Task 3: `CampaignConvergenceTests`, E158 to E164 |
| `e57de2dd` | One more older test setup of this phase (U-43) |

## Capture points

Each point restores to equal bytes. After it, the restored run and the control stay equal in steps of 1, 98, 250, 1,000, 5,000 and 60,000 ms. **No point showed a fault in a rule.**

| # | Point | Times | Result |
| ---: | --- | --- | --- |
| 1 | Dawn 2 | 899,999, 900,000, 900,001 | equal |
| 2 | Night 2, two regular waves | 1,499,999, 1,500,000, 1,500,001 | equal |
| 3 | Dawn 3 with living zombies | 1,799,999, 1,800,000, 1,800,001 | equal |
| 4 | After a portal hit | 0, 1,999, 2,000 ms | equal |
| 5 | Destruction with one free and one busy source | 0, 8,999, 9,000, 9,001 ms | equal |
| 6 | In the middle of a release | 7,000 ms | equal |
| 7 | A wave that waits across dawn 4 | 2,699,000, 2,700,000, 2,701,000 | equal, inputs of the old stage |
| 8 | Squad paid, out, on its way back | 0, 10,000, 11,000 ms | equal |
| 9 | A zombie leaves while a tower aims at it; a corpse is gone | 142, 158 ms; 0, 1 ms | equal |
| 10 | Victory, Continue, defeat, defeat after a victory | at the event | equal, no second award |
| 11 | Fractions, with arrows and spit in flight | 100, 1,700 ms | equal, exact decimals |

A wave of 100 zombies, captured in its release, also goes on the same.

## New checks (file of 08-06)

Each new row was seen red before the check existed.

| State in the snapshot | Error |
| --- | --- |
| `NextTrigger`, `LastZombie` or `LastOrder` above 1,000,000,000 | `COUNTERS` |
| `Defenses` of a portal not below `NextTrigger` | `PORTALS` |
| Two started waves of one source | `WAVES` |
| The number of a defense wave above `Defenses` of its portal | `WAVES` |
| Members of an order not in ordinal order | `ORDERS` |
| Two explored spans that touch | `EXPLORED` |

`Malformed_CampaignPart_IsRefusedWhole` has 41 rows: the 32 of the plan, some with several values, and two new ones. After each the running session has the same root, bytes and revision.

A changed save with a counter exactly at the limit can be played on. After the next number the run still saves, but that save is refused.

## Answer to U-32

**Refused now:** all states of the table above.

**Still accepted:** a night wave of a later day, a retaliation wave for a portal that lives, and `LastNightDay` of today in daylight. No rule makes them. They can only cost the run a wave; they never make one twice, and the run stays restorable (`Harmless_States_NeverMakeAWaveTwice`). Checks for them would refuse many test setups of this phase and protect nothing.

## Older tests changed (U-43)

None of these files is on `origin/dev`. Every check in them stays.

| Test file (plan) | Change | Reason |
| --- | --- | --- |
| `CampaignRootTests` (08-06) | `Full` and `Many` set `Defenses` | A defense wave was put in by hand and not counted |
| `ReleaseQueueTests` (08-15) | `With` counts the defenses | The same |
| `CampaignCostTests` (08-01) | The morning scenes set `Defenses` to 1 | The same |
| `RetaliationTests` (08-17) | The running wave has number 1, not 9, so the next ones are 2 and 3 | The number was above the counter |

I found the case in `CampaignCostTests` only in the last checks: this class was not in my list of classes that restore snapshots.

**Digests:** the long form gives 23 digests. 21 equal the lists of [08-23-SUMMARY.md](08-23-SUMMARY.md) and, for `dusk-small` 150 and 200, [08-11-SUMMARY.md](08-11-SUMMARY.md). Two are new, because their setup changed:

```text
retreat-morning 68 62a3301d904e989f333aea55a963eeb8e06ae4edfccc92e174a777e329bbdebc
squad-morning 68 0ff02ffd0a85b7296bc5fa1a6b44c820cf3c6e1215a1cc4ff3252fd6fd72995c
```

## Four peers and names

- `FourPeers_WholeCampaign_Converge`: after a send, a night wave, a recall, a destruction, the victory, Continue and a defeat, the public world of each guest equals that of the host letter by letter. The day, ground, portals, zombies and the end are also compared with the state of the host.
- E161 was written from the text of the specification. Four players named "Zoë", then "Зоя", then "Zoë" in two forms of Unicode stay four players. Only the sender pays. No ID contains a name. The audit row and the world equal those of four plain names.
- E164: a guest gets no byte with the seed, the waves or a portal that nobody has seen.

**Rules broken once, to see a test fail:** archer memory kept after an exit; `LastDawnDay` capped; hidden ground shown to all; one more start mode; a changed label; an actor ID made from the label. All are restored.

## Edge census

| Phase | Tool | Edges |
| --- | --- | --- |
| 06 | passes | 132 |
| 07 | passes | 168 |
| 08 | **exit code 1, `EDGE_TEST_DUPLICATE E113`** | 164 of 164 have a test, none is missing or unknown |

The tool stops at the first double. I counted the rest from the source text. Nothing was changed to make the tool pass.

| Edges with two methods | File | Plan |
| --- | --- | --- |
| E001, E002 | `CampaignMapTests` | 08-12 |
| E109, E110, E112, E113, E114 | `AssaultReturnTests` | 08-22 |
| E151 | `OutcomeCardTests` | 08-30 |

The repair is small: the second method of each pair gets a name without `Phase08_E...`, or the two become one. 08-40 needs it, because its own check runs this census.

## Running times

The PC had other load (20 to 60 %).

| Run | Time |
| --- | --- |
| Both classes in one run | 11.7 to 13.0 s |
| `CampaignCoherenceTests` alone | 10.1 to 13.1 s |
| `CampaignConvergenceTests` alone | 5.6 to 7.2 s |
| Slowest test | about 1.5 s (limit 3 s) |

One run of both is below the limit of 15 s. Two separate runs add up to 15.8 to 20.3 s, with two starts of the process. E155 has fewer steps than planned, as the plan allows. No capture point was left out.

## Checks

| Check | Revision | Result |
| --- | --- | --- |
| `basic.strict-build,basic.repository` | `e57de2dd` | 2 of 2 pass |
| `CampaignConvergenceTests`, `CampaignCoherenceTests`, `CampConvergenceTests`, `CampaignWireTests`, `CampCoherenceTests`, `SurvivorsSnapshotTests` | `e0385d0c` | 188 tests, 0 failed |
| 73 classes that make or restore snapshots | `e0385d0c` | 1,510 tests, 0 failed, 48 s |
| `CampaignCostTests`, short and long form | `e57de2dd` | 43 tests, 0 failed |
| `ArchitectureRuleTests`, `NamespaceRuleTests` | `e57de2dd` | 18 tests, 0 failed, 6 min 10 s, alone |

`e57de2dd` changes only `CampaignCostTests.cs` after `e0385d0c`.

## Deviations from Plan

1. **Four test files outside the plan were changed** (U-43, table above).
2. **An own small `Table` instead of `Room`:** `Room` gives every guest the label "Guest", and E161 needs own labels. `Table` sends every packet through the same protocol.
3. **The squad is sent before the dusk.** One step later the warriors share themselves out between both sides, and the left squad is too small.
4. **E155 has 6 steps instead of 10,** for the time limit.

## For later plans

- **08-40:** the eight double edges. Rename `ZombieTargetTests.Strike_NoHandOrNoRecord_DoesNothing` as its plan says; I left it.
- **08-34 and every test with a wave put in by hand:** a defense wave needs `Defenses` of its portal at its number or higher, and `NextTrigger` above that.
- **Everybody:** the two new digests above replace those of 08-23.

## Not checked

- No full tier and no `basic.pure`: the orchestrator runs it.
- No game window and no real network: the four peers run in memory.
- Step costs in Release. The checks run only when a snapshot is restored.
- `BuildingPresentationTests.Work_InvalidState_IsRejected` (on `dev`) has the only test name with a character outside ASCII. It is not from this plan.

## Self-Check: PASSED

Both new files and all seven commits exist. The open census criterion is named at the top.
