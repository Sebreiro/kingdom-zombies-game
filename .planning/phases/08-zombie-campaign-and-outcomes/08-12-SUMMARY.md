---
phase: 08-zombie-campaign-and-outcomes
plan: "12"
subsystem: campaign-core
status: partial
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

The status is `partial` only because some final checks are still open. See "Open checks". The code and the tests of all three tasks are finished.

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

Main rules were broken once, a test failed, and the code was restored: the join of neighbouring spans (E137), dead survivors (E143, spectator), rounding (E141, E142), the way inside a step (long walk), the nearest portal (E136, E138, next portal), the order of clearings and of wildlife zones (E004). The prerequisites of E002 and the fraction rule of E005 were not broken, because they are older code.

## Open checks

Not run, because another session had the PC for timed tests until 04:15:

- `basic.strict-build` and `basic.repository` on the final commit.
- `CampTerritoryTests`, `CampDefinitionsTests`, `CampClearingTests`, `CampCoherenceTests` (named by task 3).
- Other camp classes. Every authored run now has explored spans in its snapshot, so a test that compares whole campaigns can notice it.
- `CampaignCostTests`. All 20 digests should change, because the section `Campaign` now has spans. The new list and the cost of the rule are not measured.
- The time of each single test. No class took longer than 8 s, and the acceptance limit is 1 s for a test of `ExplorationTests`.

## Known Stubs

None.
