---
phase: 08-zombie-campaign-and-outcomes
plan: "38"
subsystem: campaign-scenarios
status: complete
tags: [scenarios, window, judges, pictures, dry-run]
requires: ["08-37"]
provides: [campaign.solo, campaign.solo.expanded, campaign-window, uncovered, textFits, markersOf, cardAbove, reachable, promptState, frameTimes, legPace]
affects: ["08-39", "08-40", "08-42"]
tech-stack:
  added: []
  patterns:
    - a judge of a picture is tested with draws that the real game recorded, good and damaged
    - a window row is tried in a game without a window before it takes the desktop
key-files:
  created:
    - src/godot-game/tests/scenarios/campaign-solo.cjs
    - src/godot-game/tests/scenarios/campaign-window.cjs
    - src/godot-game/tests/scenarios/campaign-window.test.cjs
    - src/godot-game/tests/scenarios/campaign-window/draws.json
    - src/godot-game/tests/scenarios/campaign-window/rows.json
    - src/godot-game/game/foundation/inventory/InventoryLayers.cs
  modified:
    - src/godot-game/tests/scenarios/survivors-rendered.cjs
    - src/godot-game/tools/game-tests/catalog.json
    - src/godot-game/tools/game-tests/catalog.test.cjs
    - src/godot-game/game/foundation/automation/FoundationDrawObserver.cs
    - src/godot-game/game/foundation/campaign/OutcomeLayout.cs
    - src/godot-game/game/foundation/campaign/surfaces/OutcomeCard.cs
    - src/godot-game/game/foundation/inventory/FoundationInventoryWorkspace.cs
    - src/godot-game/game/foundation/inventory/InventoryPaneBags.cs
    - src/godot-game/game/foundation/inventory/InventoryPanePopup.cs
    - src/godot-game/tests/verification/OutcomeCardTests.cs
    - .planning/phases/08-zombie-campaign-and-outcomes/08-SCENARIOS.md
decisions: []
requirements-completed: []
metrics:
  completed: 2026-12-24
actuals:
  tokens: 90300
  tasks: 4
  commits: 6
plan_head_before: d769a3aef61e25d1db76b187ef3c2e84a08e7a8a
plan_head_after: 4311db45e9c85f93157923dced0e3bd029c06df1
---

# Phase 8 Plan 38: Seven window rows for one player Summary

**The seven rows of the group `campaign.solo` are written, with procedures, limits and tested judges. No window row has run yet, and this plan opened no window. Each row went through three times or more in a real game without a window. The rows run in a window for the first time in 08-42.**

| Commit | Content |
| --- | --- |
| `1aad4238` | Draw records say what lies above what, and hold the rally notice |
| `8937d93b` | Task 1: `campaign.solo.map` and the first judges |
| `e04d0e93` | Fault of the game: the item menu lay over the victory card |
| `f5707e03` | Draw records hold the surface of the defeat screen |
| `f73d0c5d` | Tasks 2 to 4: the other six rows and their judges |
| `4311db45` | Task 4: the check table and its self-test |

The requirements WORLD-03, ARMY-02, RUN-05 and RUN-06 are not marked complete here, because their window rows have not run.

## The seven rows

The time is that of a run without a window. A window will need more, because pictures are saved and the input is physical.

| Row | Dry run | Limit | Pictures |
| --- | ---: | ---: | --- |
| `campaign.solo.map` | 12 s | 240 s | 6: rest, strip, open map, sun at 60, 300 and 560 s |
| `campaign.solo.night` | 114 to 127 s | 420 s | 7: blocked, warning, crowd, spit, splash, burst, stain |
| `campaign.solo.portal` | 32 to 43 s | 240 s | 37 to 43, most of them the fall of the portal |
| `campaign.solo.rally` | 19 to 23 s | 420 s | 8: seven states of the prompt, and the camp window |
| `campaign.solo.victory` | 27 to 38 s | 240 s | 9: card, four panels, menu, question, both map ends |
| `campaign.solo.defeat` | 55 s | 240 s | 3: tint, defeat screen, new run |
| `campaign.solo.expanded` | 56 s | 240 s | 7: play, map, note, prompt, card, inventory, defeat |

Each group adds 120 s for the session and 20 s for each reset. The plan expected about 300 s for the night, 210 s for the rally and 180 s for the victory. The page [08-SCENARIOS.md](08-SCENARIOS.md) has the steps, and says what must be seen in each picture.

**Why `campaign.solo.expanded` has its own process.** The game reads its texts only once, at start. So this row has its own run group. A selection that mixes it with the other rows is refused, unless the run groups are separate.

## The dry run

A small patch, kept outside the repository, let the game write draw records without a window and take the mouse points of the driver. Steps, waits, orders, control paths and the checks of the state were real. All seven rows passed from the first step to the last. The first six passed three times in one process, one after the other, as the catalog runs them. The last of these passes, and one of `campaign.solo.expanded`, ran on the committed code of `4311db45`: 292 s and 67 s with the start of the game.

Only a window can prove:

- everything about pixels: colours, the night, the damage tint, the effects, the clip, the background at the map ends;
- the markers in the real picture. In the dry run they were painted into an empty picture;
- the physical keyboard and mouse, the focus of the window and the shape of the pointer;
- real frame times. In the fullest 10 s of the night the median was 17, 42 and 20 ms in three passes, so the numbers of a dry run mean nothing for speed;
- the wheel on the map. The row uses a click on the scroll bar.

**One thin margin.** The night needs three zombies in the view. In the fullest 10 s the most at one moment were six, three and ten in three passes. If it is ever fewer, the row stops with `CAMPAIGN_VIEW_EMPTY`.

## From rendered check to row

All 13 checks and the 3 backstops have a named row or test. The full table is on the page, and the self-test `CampaignChecks_EachRenderedCheck_HasARow` keeps it complete.

| Check | Row |
| --- | --- |
| 1 strip, damage tint | `map`, tint in `defeat` |
| 2 height of the roster | `campaign.lan.night` (08-39) |
| 3 prompt on the ground | `rally` |
| 4 night readable | `night` |
| 5 sun and moon | `map`, `night` |
| 6 both map ends | `victory` |
| 7 real text widths | `map`, `victory`, `defeat` |
| 8 card over panels | `victory`; name labels, spectator card and transfer notice in `campaign.lan.outcomes` (08-39) |
| 9 pointer and clicks on the card | `victory` |
| 10 damage looks and fall of a portal | `portal` |
| 11 longest normal texts | `rally`, `night`; rejection in `campaign.lan.rally` (08-39) |
| 12 wall and tower side by side | `map` |
| 13 expanded texts | `expanded` |
| Backstop: nothing is covered | every campaign window row |
| Backstop: four tokens | two in `campaign.lan.night` (08-39), four in `MapViewTests`, four windows in Phase 11 (U-22) |
| Backstop: expanded catalog | `expanded` |

## Control names and their views

A self-test looks up each name in the source of its view, also for paths that a driver builds at run time.

| View source | Names |
| --- | --- |
| `MapStrip.cs` | `MapStrip` |
| `MapWindow.cs` | `CampaignMap`, `Title`, `Close` |
| `MapBody.cs` | `Body`, `Picture`, `Portal_<n>`, `Player_<n>`, `Legend_<n>`, `Note` |
| `RallyPanel.cs` | `RallyPanel`, `RallyName`, `RallyPortal`, `RallyCounts`, `RallySquad`, `RallyMessage`, `RallyOffer`, `RallyReason`, `RallyNotice` |
| `OutcomeCard.cs`, `DefeatScreen.cs`, `OutcomeButton.cs` | `OutcomeCard`, `DefeatScreen`, `Surface`, their texts, `Continue`, `NewRun`, `MainMenu` |
| `HudRunScene.cs`, `HudPaneVitals.cs` | `RunHud`, `DamageTint`, `ClockBackplate`, `Clock` |
| `Foundation.tscn` | `Hint` |

## Samples of the judges

Each judge has good and damaged samples, and fails on each damaged one.

**Recorded** by the real game without a window: the draws of the HUD, map, inventory, camp window, prompt, victory card, item menu and defeat screen; five looks of a portal; four effects at night; the rows around a destruction; 130 draws of a night for `frameTimes` and `legPace`. The damaged samples are recorded ones with one changed value.

**Invented:** the painted pictures of the markers, the rows of the sky, the facts for `clickedOnly` and `defeatTakesInput`, the entries of the settled view, the 120 pictures with a doubled step for `legPace`, the rows for the busiest span, one early bloater and runner for `arrivesAtNight`, and the stub surfaces for the reset.

## Fault of the game, repaired

The menu of an item (right click in the inventory) was drawn over the victory card, on the buttons of the card. The contract puts the card above every panel. The menu had layer 50 + 20, the card has 56. It now has 50 + 4. The layers stand in `InventoryLayers.cs`, and `OutcomeCardTests.Card_OpenItemMenu_LiesOverIt` was red before (70 is not below 56).

## Faults of the scripts, found by the dry runs

| Fault | Repair |
| --- | --- |
| The portal row read records of an older run in the same process | It starts at the newest record |
| People stopped in front of the main building after one large step and caught the arrows | They come in steps of 250 ms (`gather`) |
| The player died in front of the wall while he waited for the tint | The tint moved to the defeat row |
| A click hit the place where a button had been before | The row waits for five equal draws |
| The archers killed the bloater 19 u before the wall, out of the view | The player stands 5 u in front of the wall for this picture |
| The clip loop of the draw observer was written in another way, and an older self-test pins its text | The loop has its old text again |

No judge and no tolerance was loosened for a fault of the game.

## Older files that changed

`survivors-rendered.cjs` is the only older driver that changed (6 lines added, 4 removed). Its self-tests are unchanged and pass. It is used by every older window row of the camp and the survivors, so 08-42 should run them too:

- `open` takes an optional third argument, a preparation before the first launch. Without it nothing changes.
- The settled view now also judges the texts of the map strip, map, prompt, victory card and defeat screen. An older picture with a cut text on the map strip would now fail.

The draw records have the new values `z` and `layer`, and the new controls `RallyNotice` and `Surface`.

## Deviations from the plan

1. **Judges and self-tests have their own files**, `campaign-window.cjs` and `campaign-window.test.cjs`. The plan named `campaign-drivers.test.cjs`, which would have grown too long. 08-39 can use the judges from there.
2. **Tasks 2 to 4 share one commit for the six rows.** They were written in the same files, and the dry runs changed them together.
3. **Game files changed**: the draw observer (test builds only) and the layers of the inventory. The plan listed neither.
4. **Night.** The row builds third-tier walls and the right tower and buys 30 warriors, because the camp of the plan fell. The hits begin at 1,310,000. Zombies are counted from the host records, not from `actors`.
5. **Portal.** The arrow comes first and the club later, and the player buys eight warriors. Alone he died from the six defenders. The row ends at about 155,000 and not 45 s after the hit.
6. **Tint.** `camp-siege` has no ranged stand-in, so the picture is in `campaign.solo.defeat`.
7. **Blocked action.** The picture of the night row shows a blocked Send at the rally.
8. **Map note.** The row reaches it with a click on the scroll bar.
9. **Player names.** The contract lets a player name end in an ellipsis. The settled view skips these names, and `uncovered` checks that a cut name is 240 px wide.

## Checks

All on the committed code `4311db45`:

| Check | Result |
| --- | --- |
| Self-tests of the window, campaign, camp and survivors drivers, the prohibitions and the catalog | 848 of 848 |
| `basic.strict-build` | passed |
| `basic.repository` | passed |
| `OutcomeCardTests`, `CampaignFixtureTests`, `CampWorldCueTests` | 99 of 99 |
| `ArchitectureRuleTests` and `NamespaceRuleTests`, alone | 18 of 18 |
| `check.cjs --list` | seven rows, two run groups |
| `git diff --numstat` of `survivors-rendered.cjs` | 6 added, 4 removed, limit 10 |

A first call of `basic.repository` failed, because it started while the rule tests still held the test DLL. It was not a fault of the code.

## Points for later plans

- **08-39:** take the judges and helpers from `campaign-window.cjs`. Three planned rows are named in the check table: `campaign.lan.night`, `campaign.lan.rally`, `campaign.lan.outcomes`.
- **08-40:** `campaign-window.test.cjs` does not run in the hosted check, like the tests of the camp and campaign drivers. `repositoryControls` in `basic.cjs` is the list.
- **08-42:** the night writes 0.8 to 1 GB of records, so look at the free space first. With `KZ_CAMPAIGN_FAST_FRAMES=1` the game draws faster; without a window the time between pictures fell from 16.7 to 9.7 ms.
- With the test texts the longest rejection can need up to 8 lines in the notice slot, and the contract allows three with these texts. The number is an upper bound from the widths of the prompt; the real notice was not seen. The row records it and does not fail. This is for the review.
- The focus frame and the drag preview of the inventory are still drawn over the victory card. They take no mouse. This was not changed.

## Not checked

- No row has run in a window. See the list above for what is open.
- No headless row was run again, because no headless driver changed. The layers of the inventory change only drawing.

## Self-Check: PASSED

The files above exist, and the commits are on the branch.
