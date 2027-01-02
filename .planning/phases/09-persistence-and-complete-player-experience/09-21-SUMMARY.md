---
phase: 09-persistence-and-complete-player-experience
plan: "21"
subsystem: window-tests-and-screens
status: complete
tags: [draw-observer, window-size, rendered-rows, lan, catalog, long-texts]
requires: ["09-19: the screens of the phase are finished", "09-20: every test needs a row"]
provides: [persistence.solo, persistence.lan, DrawLayers, windowSize, persistence-window.cjs, quietPeer]
affects: ["plan 22: pictures of the screens and the review of the game repairs", "plan 23: seven new required window rows in four run groups"]
tech-stack:
  added: []
  patterns: [a player without a window beside two windows, a walk over a table of all screens, a judge with a bad sample for each fault]
key-files:
  created:
    - src/godot-game/tests/scenarios/persistence-window.cjs
    - src/godot-game/tests/scenarios/persistence-window.test.cjs
    - src/godot-game/tests/scenarios/persistence-window/draws.json
    - src/godot-game/tests/scenarios/persistence-steps.cjs
    - src/godot-game/tests/scenarios/persistence-surfaces.cjs
    - src/godot-game/tests/scenarios/persistence-solo.cjs
    - src/godot-game/tests/scenarios/persistence-guests.cjs (the old persistence-lan.cjs)
    - src/godot-game/game/foundation/menu/ProfileRowPlace.cs
    - src/godot-game/game/foundation/automation/DrawLayers.cs
    - src/godot-game/game/foundation/automation/DrawTexts.cs
    - src/godot-game/game/foundation/menu/MenuLongText.cs
    - src/godot-game/game/foundation/style/LongText.cs
    - src/godot-game/game/foundation/style/LongTextPlan.cs
    - src/godot-game/game/foundation/style/RowLimit.cs
  modified:
    - src/godot-game/tests/scenarios/persistence-lan.cjs (now the driver of the LAN window rows)
    - src/godot-game/tests/scenarios/survivors-rendered.cjs
    - src/godot-game/tests/scenarios/campaign-window.cjs
    - src/godot-game/tests/scenarios/campaign-lan.cjs
    - src/godot-game/tools/lan-checks/ (network, png, png-worker, rendered, terminal, windows-input.ps1)
    - src/godot-game/tools/game-tests/ (catalog.json, catalog.test.cjs, basic.cjs)
    - src/godot-game/game/foundation/ (menu, setup, camp, inventory, hud, campaign)
    - .planning/phases/09-persistence-and-complete-player-experience/09-SCENARIOS.md
decisions:
  - "U-126: a long profile name widens its list in the main menu"
  - "U-127: the window row dismisses a failed save, not a good one"
  - "U-128: the screens make room for longer words"
  - "U-129: the walk has its own files, and its own rule for an ellipsis"
  - "U-130: one window row runs at 1920x1080"
  - "U-131: Cancel is pressed on a join that nobody answers"
  - "U-132: names and small steps of the LAN window rows"
requirements-completed: []
metrics:
  duration: about 2 h
  completed: 2026-12-31
actuals:
  tokens: 115556
  tasks: 4
  commits: 6
plan_head_before: 11215b34a10b5a6a97cbafb5c6dcc11ccac0bb14
plan_head_after: 238f670359f15aa6a162e5555e7cf6227ae0556a
---

# Phase 9 Plan 21: Window rows for screens, play behind them and the LAN Summary

**The observer names every screen, a window can have 1280x720 or 1920x1080, and seven required window rows with three planned forms walk through all screens, play on behind them and lose players on the LAN. No row has run in a window yet.**

`requirements-completed` is empty on purpose. Each requirement of this plan needs the window runs of plan 23.

## Commits

| Commit | What |
| --- | --- |
| `14a5195e` | Task 1: the observer sees the start screens; the size of the window |
| `631fd210` | Repair of the game: a long profile name shows whole (U-126) |
| `7e4fba74` | Task 2: `persistence.solo.screens` and `persistence.solo.play-on` |
| `51265299` | Repair of the game: room for longer words (U-128) |
| `5f00250b` | Task 3: the walk over all screens at both sizes |
| `238f6703` | Task 4: the LAN rows, the catalog, the page and the table of rendered checks |

## The rows

| Row | Run group | Allowance in s | Dry run in s |
| --- | --- | --- | --- |
| `persistence.solo.screens` | `persistence.solo` | 360 | 14.8 |
| `persistence.solo.play-on` | `persistence.solo` | 360 | 44.1 |
| `persistence.solo.surfaces` | `persistence.solo.expanded` | 600 | 71.2 |
| `persistence.solo.surfaces-large` | `persistence.solo.large` | 600 | 72.2 |
| `persistence.lan.join` | `persistence.lan` | 360 | 17.2 |
| `persistence.lan.return` | `persistence.lan` | 360 | 11.1 |
| `persistence.lan.loss` | `persistence.lan` | 360 | 46.8 |

The three `.four-player` forms are planned for owner 11, with 480 s each. A session has 120 s (solo) or 180 s (LAN), a reset 20 s or 30 s.

## Dry run without a window

All seven rows passed once more with the committed code, in games without a window and with injected input. **This is no evidence for a row.** The pictures were empty files, no real key and no real click was sent, and no focus of the desktop changed. It proves only that names, order and judges fit the real game. The three four-player forms passed their bodies in the same way before the last commit (22, 15 and 48 s). In that run the end of the group failed in my own harness, which waited for an answer of a process that had quit. I repaired the harness and did not run these three again.

The scripts are outside the repository, in `C:/Users/User/AppData/Local/Temp/claude/s/682745122966/scratchpad/dry21/`: `build.sh` makes and builds the copy, `run.sh <driver> <rows>` runs rows, `sample.cjs` writes samples, `last.cjs` prints values of the draws. Plan 22 can run the older window drivers with them too.

## Repairs of the game

- **[Rule 1 - Bug] A long profile name was cut in the main menu** (`631fd210`, U-126).
- **[Rule 1 - Bug] Longer texts broke the screens** (`51265299`, U-128). Setup crashed when the default name of a run was longer than 40 characters. Buttons of the menu, Load, run settings and the LAN list were cut or lay over each other, the world hint was cut, the victory card left the view, and Close lay under the load meter. Tests: `LongTextPlanTests`, `PersistenceCopyTests.DefaultName_OfEachCatalog_IsShortEnough`, `OutcomeCardTests`, `ProfileRowPlaceTests`.

With the delivered texts only the heading of the Load screen changes: with a long run name its list starts 37 px lower instead of 28 px (corrected in 09-22). In the walk no control was shortened with them. Rows of the camp and the inventory end a text without room with an ellipsis and a tooltip; they do not grow.

## Deviations from the plan

- Cancel is pressed on a join that never answers, because the real join takes about 0.4 s on one computer (U-131). The driver repeats the message of the host on the multicast group of the game with the port of a silent place.
- `persistence-lan.cjs` was the helper file of the headless rows. It is now `persistence-guests.cjs` (U-132).
- The table of screens and the steps of a player have files of their own (U-129).
- The record of a drawn actor has the new value `nameText`, and a drawn text the new value `shortened`.
- The in-run menu has seven entries, not six: Picture came later.
- In `persistence.lan.loss` the hits on host and guest come one after the other, each behind the open inventory of the player who is hit.
- The 1920x1080 entry that the plan leaves to the orchestrator is U-130.
- `survivors-drivers.test.cjs` looked for one line of the observer that was split into two. It checks both lines now. `basic.repository` had failed there once.
- The catalog test that deletes a source deletes `A-03` and not `A-46`, because a row names `A-46` now.

## Checks

| Check | Result |
| --- | --- |
| `basic.strict-build` | PASS |
| `basic.repository` | first FAIL (the test above), then PASS |
| 16 C# test classes, `DrawObserverTests` and `FoundationRunnerTests` among them | 275 passed, 0 failed, 14.6 s |
| `tests/scenarios`, `lan-checks`, `game-tests`, `gameplay-checks`, all `*.test.cjs` | 1409 tests, 1407 passed, 2 failed because `KZ_GODOT` was not set; that file alone with it: 30 passed, 0 failed |
| `edge-check.cjs 09` | exit 0 |
| `--case persistence.lan.join.four-player` | `SELECTION_PLANNED` |
| 20 headless rows in one run | 20 of 20 PASS |

Times in s: `basic.headless` 31.4, `survivors.headless.start` 4.6, `inventory` 2.0, `lan-privacy` 23.0, `camp.headless.sales` 12.7, `jobs` 12.1, `campaign.headless.defeat` 64.3, `victory` 21.5, `lan.outcomes` 39.7; `persistence.headless.battle` 70.0, `list` 32.7, `saves` 32.0, `exit` 40.3, `settings` 34.5, `killed` 39.1, `lan.compatibility` 8.7, `lan.host` 13.3, `lan.return` 22.6, `lan.join` 14.3, `lan.loss` 45.9.

I did not run `basic.pure` or the whole suite, as the plan says.

## Not proven

- Every window row, the older ones included. A driver that never ran in a window is not proven.
- Assumption A3: that the picture has 1920x1080 pixels while the game counts in 1280x720, and that a scaled click hits its button.
- Whether the font has the letters of all names (issue 51). A judge reads the text, not its pixels.
- Whether the three looks of check 11 differ for the eye. The rectangles are in the evidence as `looks`.
- Whether the input driver goes on well after a window of its group was killed (`persistence.lan.loss`).
- The windows of the four-player forms.

## What the first window run must check

1. `persistence.solo.surfaces-large` needs a desktop with room for a window of 1920x1080 alone. The driver refuses a second window beside it.
2. The menus with the longer texts by eye, because the repair U-128 changed them. Then the same screens with the delivered texts.
3. The names with Chinese and Cyrillic letters: letters or boxes.
4. `persistence.lan.join`: the row of the silent run must come into the list within 20 s. A firewall that stops multicast would stop it, and the normal row of the host too.
5. `persistence.lan.loss`: the quit of the guest after the host was killed.
6. The time of each row. Then each allowance becomes at least 1.4 times the slowest pass.

## For the next plans

Order of the new groups: `persistence.solo`, `persistence.solo.expanded`, `persistence.solo.large`, `persistence.lan`.

These older window drivers changed in this phase and have not run in a window since. A good order, the small ones first:

1. `run-menu.cjs`, `menu-navigation.cjs`
2. `survivors-rendered.cjs` through `survivors-solo.cjs`, then `survivors-lan.cjs`
3. the loading screen drivers: `scenarios.cjs` (`menu`, `joining`), `rendered.entry` with Cancel, `rendered.join-errors`, `evidence.cjs` and the two `imageScreens` of `required-cases.json`
4. `camp-solo.cjs`, `camp-lan.cjs`
5. `campaign-window.cjs` through `campaign-solo.cjs`, then `campaign-lan.cjs`
6. `survivors-packaged.cjs`

This plan changed three of them. `survivors-rendered.cjs` takes a window size, and without one the start has the same arguments as before (a test proves it). `enter` of `campaign-window.cjs` can change the settings before a start. `campaign-lan.cjs` only exports more helpers. The repairs of the screens move controls only when a text needs more room.

- A driver that wants a third player uses `quietPeer`, and its `close` calls `dismissQuiet` first.
- A new screen needs its name in `DrawLayers.cs` and a view in `persistence-surfaces.cjs`.
- A changed line of the table "From rendered check to row" in `09-SCENARIOS.md` is checked by `PersistenceChecks_EachRenderedCheck_HasARow`.

## Known Stubs

None.

## Self-Check: PASSED

All six commits are in the branch. All files named above exist.
