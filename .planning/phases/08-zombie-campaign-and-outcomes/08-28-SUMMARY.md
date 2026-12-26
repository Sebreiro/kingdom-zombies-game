---
phase: 08-zombie-campaign-and-outcomes
plan: "28"
subsystem: maps
status: complete
tags: [map, minimap, hud, exploration, client]
requires: ["08-05", "08-09", "08-24"]
provides: [MapModel, MapContent, MapMarker, MapToken, MapState, MapSizes, MapLayout, MapPainter, MapBody, "filled MapStrip", "filled MapWindow"]
affects: ["08-29", "08-32", "08-38", "08-39", "08-42"]
tech-stack:
  added: []
  patterns: [one pure content for both maps and the report, one picture that draws everything that is not text]
key-files:
  created:
    - src/godot-game/game/foundation/campaign/MapContent.cs
    - src/godot-game/game/foundation/campaign/MapLayout.cs
    - src/godot-game/game/foundation/campaign/MapMarker.cs
    - src/godot-game/game/foundation/campaign/MapModel.cs
    - src/godot-game/game/foundation/campaign/MapSizes.cs
    - src/godot-game/game/foundation/campaign/MapState.cs
    - src/godot-game/game/foundation/campaign/MapToken.cs
    - src/godot-game/game/foundation/campaign/surfaces/MapBody.cs
    - src/godot-game/game/foundation/campaign/surfaces/MapPainter.cs
    - src/godot-game/tests/verification/MapViewTests.cs
  modified:
    - src/godot-game/game/foundation/campaign/surfaces/MapStrip.cs
    - src/godot-game/game/foundation/campaign/surfaces/MapWindow.cs
decisions: []
requirements-completed: []
metrics:
  completed: 2026-12-23
actuals:
  tokens: 23400
  tasks: 4
  commits: 4
plan_head_before: 92b5dc009d3125b09cda9472da789a5bfe421903
plan_head_after: 2393e21f18b445e6f3bef598bc40df73ff213c16
---

# Phase 8 Plan 28: Minimap strip and expanded map Summary

**A strip at the bottom edge and the map behind M show the same explored ground, camp, defenses, known portals and players. Nothing on them, in their texts or in the report says that an unknown portal exists.**

| Commit | Content |
| --- | --- |
| `2eb84a6e` | Task 1: the content, the scale, the tokens and the strip |
| `e26fd229` | Task 2: the expanded map with its layout and texts |
| `2970a61c` | Task 3: tests of the states without data |
| `2393e21f` | Task 4: tests of the report and of what stays hidden |

WORLD-01 is helped, not completed by this plan. 08-12 has its rules.

The focus rules and the report are part of `e26fd229`, because the window needs both to work. So the commits of tasks 3 and 4 hold only tests.

## Names for later plans

| Name | Meaning |
| --- | --- |
| `MapModel.Read(frame)` | The content of both maps: `State`, `Spans`, `Markers` |
| `MapModel.Strip(units)`, `Window(units)` | X on the screen, and X inside the strip or the frame of the map. The two differ by 24 px |
| `MapModel.PortalName(copy, id)` | "Portal 2 (left)" from a portal ID. 08-29 can use it for "Next" and "Target" |
| `MapModel.Tokens(players, left, right)` | `Slot`, `Own`, `Center` and `Tick` on the screen, the own token last |
| `MapModel.Lanes`, `LaneName`, `NameLeft`, `Legend`, `Note`, `Rows`, `Report`, `ShowsStrip` | The rest of the rules |
| `MapSizes.Strip`, `MapSizes.Band` | Sizes of the fixed markers |
| `MapLayout.Of(names, lanes, legend, note)` | Places of the rows inside the frame, and `Scrolls` |
| `campaign.Map` in the frame record | `Open`, `Explored`, `Markers`, also while the map is closed. Kinds: `border`, `camp`, `tower`, `wall`, `portal`, `ruin`, `player`. Fixed IDs: `border-left`, `border-right`, `camp`, `player-1` to `player-4` |

## Nodes, for 08-38 and 08-39

| Path | What |
| --- | --- |
| `MapStrip` | (24, 700, 1232, 16), z 15. It has no child |
| `CampaignMap/Title`, `CampaignMap/Close` | The header. `Close` is the only stop |
| `CampaignMap/Body` | The scroll area, (0, 46, 1232, 466) inside the frame |
| `CampaignMap/Body/Picture` | Draws the ground, the markers, the lanes, the tokens and the pictures of the legend |
| `…/Picture/Portal_left_portal_1` and so on | Name of a known portal |
| `…/Picture/Player_1` to `Player_4` | Name of a player |
| `…/Picture/Legend_you`, `_teammate`, `_camp`, `_portal`, `_ruin`, `_wall`, `_tower`, `_border`, `_unexplored`, and `…/Picture/Note` | The other texts |

**A gap for 08-38 and 08-39.** Markers, tokens and ticks are drawn and are no controls. `FoundationDrawObserver` walks through `MapStrip` and `CampaignMap`, but it records only buttons, labels and a few names. So a draw record has neither the rectangle of the strip nor a marker. The judges `uncovered`, `markersOf` and `tokensSpread` of these plans expect them, and no open plan changes that. See the proposal at the end.

A name that is longer than 240 px ends in an ellipsis. The draw record calls such a label `clipped`, so a window row must use short player names or leave `Player_…` out.

## Checks

All on `2393e21f`, one after another.

| Check | Result |
| --- | --- |
| `basic.strict-build` | PASS |
| `MapViewTests` alone | 29 of 29, 2.8 s |
| `MapViewTests`, `CampaignHudTests`, `CampaignWireTests`, `CampCopyTests`, `EngineBoundaryTests`, `SurvivorsUiStateTests` | 106 of 106 |
| `ArchitectureRuleTests`, `NamespaceRuleTests` | 18 of 18 |
| `basic.headless`, which opens the map as a player and as a spectator | PASS, no engine error in the logs |
| `survivors.headless.inventory`, `survivors.headless.lifecycle`, `camp.headless.lan.spectator`, `camp.headless.walls` | 4 of 4, no engine error in the logs |
| `basic.repository`, with this file | PASS |
| The full suite and a game window | Not run. The plan leaves them to 08-42 |

Three of the runs end with "6 ObjectDB instances were leaked at exit". [08-26](08-26-SUMMARY.md) saw the same number and found sounds that still played at the exit. It was not looked at again here.

**Rules broken once.** Two builds with 21 changes. Each change made its own test fail: scale, own token last, ruin, finished defenses only, hidden strip, side of a name, text of a state, lowest band, name column, equal rows, spans in the report, place outside the axis, reversed span, ground filter, no world, edge of the strip, growing row, a mark for a squad, name of the own player, legend gap, tower width.

**The views without a window.** Throwaway probes wrote what the nodes had in headless runs. They are not in the code, and no test repeats them.

- With the usual text, six portals and four players, every row stood at the place of the UI contract, "Élodie" fitted, and a long name was 240 px wide.
- With the expanded catalog the portal names had 7 lines, the band shrank and the body scrolled. A scroll position of 37 px stayed when a player moved and when a portal name went away. `Close` kept the focus.
- The strip was hidden under the inventory and under the camp window, and came back after both. It showed with the open map and for a spectator. Leaving the run hid it, and a new run started with `Loading`.

## Deviations from Plan

1. **[Rule 1 - Bug] The first version counted every text as one line.** The engine keeps the width of an unwrapped label as its smallest width until it measures again, so longer texts overlapped. The probe with the expanded catalog found it before the commit. `MapBody.Text` asks for the new measure now.
2. **Four more files.** `MapState` and `MapSizes`, because each type needs its own file. `MapPainter`, so that both maps draw with the same code. `MapBody`, the part of the window below its header.
3. **An odd number of span ends is no case of `MapModel.Read`.** `CampaignWorld` gives pairs, and this plan may not change it. A guest already refuses such a row (`WIRE_CAMPAIGN_EXPLORED`), and the test proves this.
4. **The filter by explored ground also covers portals,** not only walls and towers. The host already leaves them out, so this is a second lock.
5. **Three tests more than planned:** a row of tokens that grows into its neighbour, the whole packaged map without an overlap, and equal rows without new labels.
6. **`MapViewTests.cs` has 760 lines.** The limit of 500 in the plan holds for every file of the game. The rule of the code does not cover test files, and the plan asks for one class.

## To look at in 08-42

Nobody has seen any of this drawn.

- The strip: digits of 16 px in a height of 16 px, the shapes beside them, the 3 px ticks over the tokens, and all of it under the damage tint.
- Wall and tower side by side on both maps. Their gaps are 2.6 and 1.6 px, and the engine rounds to whole pixels.
- Portals and camp in double size in the band; the lines from the tokens to the band, which pass through the rows of other players.
- The legend: "Teammate" shows the token of player 2, or of player 1 for player 2.
- The map with the expanded catalog and its scroll bar. The wheel was not tried, only the scroll position.
- The strip while a guest waits for a lost host. By the code it stays with the last known content, while health and the clock go away.

## Known Stubs

None in this plan.

## Proposal for a decision

**How do the window rows of 08-38 and 08-39 read the maps?** Proposal: `FoundationDrawObserver` also records the rectangle of `MapStrip` (one more name in its list), and the judges check the markers and tokens in the picture, at the X that `campaign.Map` gives. The other way is one control for each marker, only for the tests. Neither plan lists a file of the game today, so one of them must get it.

## Self-Check: PASSED

All files and commits named here exist.
