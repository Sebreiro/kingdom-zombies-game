---
phase: 08-zombie-campaign-and-outcomes
plan: "12"
subsystem: campaign-core
status: complete
tags: [exploration, map, portals, campaign]
requires: ["08-04", "08-06"]
provides: [ExploredGround.Reveal, ExploredGround.Contains, KnownPortals.Next, KnownPortal]
affects: ["08-19", "08-22", "08-24", "08-28", "08-33", "08-36"]
tech-stack:
  added: []
  patterns: [one test for explored ground]
key-files:
  created:
    - src/godot-game/core/campaign/discovery/KnownPortals.cs
    - src/godot-game/core/campaign/discovery/KnownPortal.cs
    - src/godot-game/tests/verification/ExplorationTests.cs
    - src/godot-game/tests/verification/CampaignMapTests.cs
  modified:
    - src/godot-game/core/campaign/discovery/ExploredGround.cs
decisions: []
requirements-completed: [WORLD-01]
metrics:
  completed: 2026-12-23
actuals:
  tokens: 12300
  tasks: 3
  commits: 4
plan_head_before: ba09e5d3314f8ea30319fc222ecf4608a38dca1e
plan_head_after: 22d96adef4bc05440fdb63a69e39f30e9e333d12
---

# Phase 8 Plan 12: Map proof and explored ground Summary

**Every living survivor explores the ground up to 24 u to each side, and the whole camp keeps it for good. The full map, the eight survivors and the one kit are proved for one and for four players.**

The code and the tests of all three tasks are finished. The final checks passed on the hosted runners; see "Open checks" for what did not run on this PC.

| Commit | Content |
| --- | --- |
| `0b4911ca` | The rule, the lookup of the next portal, E136 and E138 |
| `e929e30e` | E137, E139 to E143, the long walk, the spectator, the next portal |
| `6187543b` | E001 to E008 |
| `22d96ade` | E004 also compares the live order |

## Signatures

All in `KingdomZombies.Core.Campaign.Discovery`.

| Member | Meaning |
| --- | --- |
| `ExploredGround.Reveal(CampaignFrame frame)` | Returns the same frame when nothing new was seen |
| `ExploredGround.Contains(RunCampaign campaign, decimal x)` | The only test for "explored". `x` is a world position in subunits |
| `KnownPortals.Next(RunCampaign campaign, CampTerritoryState territory, SiteSide side)` | `KnownPortal?`, null only without a living portal on this side |
| `KnownPortal` | `string Id`, `long X`, `bool Explored` |

- `Next` also names an unexplored portal. The caller must check `Explored` before it shows or sends anything (U-04).
- The radius is `SiteMap.RevealSubunits`, the name 08-04 gave it. No contract of the outline changed.
- The place of a survivor is `RunCampSafety.ContactX`, not `RunWorld.ActorContact(...).X` as the plan says. `ActorContact` rounds to a whole subunit, and the rule needs the exact place to round inward.
- A survivor so far outside the map that it sees nothing of it adds no span. Only test worlds with a moved origin can reach this.

## Bugs found

None. The map and the opening are as specified, so no production file outside `discovery/` changed.

A snapshot sorts its rows. So equal bytes did not show an unsorted list in the running game. `Phase08_E004` therefore compares the live order too.

## Checks

Debug, one class for each process.

| Check | Code | Result |
| --- | --- | --- |
| `ExplorationTests` | `e929e30e` | 19 passed, 2.1 s |
| `CampaignMapTests` | `22d96ade` | 29 passed, 2.5 s |
| `CampaignRootTests` | `0b4911ca` | 39 passed, 7.8 s |
| `WarriorAllocationTests` | `0b4911ca` | 21 passed, 4.4 s |
| `basic.strict-build` | An early state of task 2 | Passed. Later only tests changed |
| Build of the test project alone | `22d96ade` | 0 warnings, 0 errors |
| `CampaignCostTests`, short form of Tier 1 | `135518ed` | 36 passed |
| `CampaignCostTests`, long form in Release, three runs | `135518ed` | 36 passed in each run |

Main rules were broken once, a test failed, and the code was restored: the join of neighbouring spans (E137), dead survivors (E143, spectator), rounding (E141, E142), the way inside a step (long walk), the nearest portal (E136, E138, next portal), the order of clearings and of wildlife zones (E004). The prerequisites of E002 and the fraction rule of E005 were not broken, because they are older code.

## Digests of CampaignCostTests

All 20 changed, because the section `Campaign` now has explored spans. Nothing else changed. Proof: in one run each capture was also hashed with an empty list `Explored`. All 20 of these digests equal the list in `08-11-SUMMARY.md`, compared with `diff`. **New list,** equal in one Debug run and three Release runs:

```text
dusk-small 1 dc667590d8ce833a2af9b0e2b3bc0b803f63a6fcb9ec10a463a66c7d1b3aa755
dusk-small 100 1b6309a5461614251d40b53fb69f6484bb5cc6b2e8f142dff05a26713be5d4d0
dusk-small 150 e039d49f505447e3fbf336ddcca477fd98875dec30e9e91552a64680ea10a58c
dusk-small 200 e0d536e4bd085a7293425ec1f2d2141e588ebb708e7a91f6bd771d1ae5c68bd9
dusk-small 50 b234241189037c27df84c793d02bf5f8d1fb224992113068baafffea67b5b54f
morning-small 1 869170fd50e76ef5ff829cfa4418ce71e672dc3879716a549cc4c858ca8d0c23
morning-small 100 b0d1a7e0221db319dd7cf1fab31cf74ba28fd3b7f5a9b43c32bd5f6a61271e4a
morning-small 150 0d2c06df3400930d0f8e9f98c3fc0add3e6dbc7ca3f7214a4da2b39d591b5736
morning-small 200 dccb4671c056c75a151572a2d49d7c27404398594f7b9297ec1f478aa915df0b
morning-small 50 1e82bcbda22358301f363ef9df640a94c2edbed0428397039ffc3be33779df07
night 1 27175afaf45c9657ac920486e0dbacbb81ea05fe2491c7f9bbd3a08386df7296
night 15 2cb5d03d2b89a147aa078f1ffc8836f1a05dfc3e83eb8739a8782a5d872197d4
night 30 8806651545bbc139b0c844cd5e1ecfbbbbfed37dd75be92a396cad5fc1f1b0ec
night 45 ea63b0aa281024fb604feabff433642ae7e2df908ad4da32f818f12b7a964b40
night 60 6bf84c9444cebe4adfb00a6e7fe53701ed763284316a0ae8bff86026e2d108bf
night-corpses 1 96b0dc336f6e0fb5349857ddcea070b854fd6fb93c1b2ff193c0106d09fb3b75
night-corpses 10 ea5343f323609e7d9e4098e023e9e5ec828fbacb8eb33695984d741f79590284
night-corpses 15 002174cc4edcc9a23105eb4784dda9ea2d8bc897c12509d19ce2f63f6b3af79f
night-corpses 20 ba614fd395f0521e496c66f2d5805d5a397b48042924a06d7158b9c3f147adba
night-corpses 5 41bdadb1757f7c40bd5d98e0966683a41f8b97caf2024e650d628fbdfbbf5faa
```

## Step cost

Release build with the DEBUG symbol, as in `08-01-SUMMARY.md`, but with normal process priority. No load of our own. Before each run the PC had 0 to 29 % load. In the last third of each run it rose to 56 to 97 %, while the test process itself used 4 to 10 % (measured in run 3). The cause is not known. So the times can be too high. All times are in ms.

| Scene | Run 1: median / worst / cpu | Run 2 | Run 3 | Median after the merge of #36 | Memory for each step |
| --- | --- | --- | --- | --- | --- |
| `night` | 6.24 / 7.43 / 9.90 | 7.03 / 9.91 / 12.24 | 6.51 / 8.14 / 11.46 | 4.54 | 1.10 MB |
| `night-corpses` | 7.71 / 10.48 / 15.10 | 8.15 / 9.63 / 15.10 | 7.89 / 10.72 / 16.15 | 5.25 | 1.21 to 1.24 MB |
| `morning` | 8.21 / 20.48 / 9.90 | 8.87 / 26.66 / 10.42 | 9.47 / 14.53 / 11.46 | 8.34 | 1.65 MB |

- All medians are below the target of 16 ms. In the morning the worst step is above it in two of three runs.
- The night scenes cost 1.7 to 2.9 ms more than after the merge. The plans 08-10, 08-11 and 08-12 lie between, and the priority and the load differ. The share of each plan is not measured, and neither is the cost of `Reveal` alone.

## Open checks

The hosted check of `135518ed` ran `basic.strict-build`, `basic.repository`, `basic.headless` and all 1,554 tests of Tier 1 on Windows and Linux. The first three passed. In Tier 1 only the four tests of U-40 failed. So the camp classes that task 3 names, and the other camp classes, passed with the explored spans.

Still open:

- `basic.strict-build` and `basic.repository` on this PC. They were not run, because another session has the PC for timed tests.
- The time of each single test. No class took longer than 8 s, and the acceptance limit is 1 s for a test of `ExplorationTests`.

## Known Stubs

None.
