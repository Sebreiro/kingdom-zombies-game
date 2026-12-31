---
phase: 09-persistence-and-complete-player-experience
plan: "19"
subsystem: player-texts-and-hud
status: complete
tags: [localization, inventory, hud, warnings, tooltips, issue-53, R24, R25, E-53]
requires: ["09-17: notices", "09-18: player-text scan, catalog rows of the inventory, content-chain.cjs", "dev: living fights (pull request 64)"]
provides: [InventoryTexts, InventoryFact, InventoryFactKind, InventoryFactTables, HudLayers, HudDamageFlash, HudPaneCover.PlateLayer, FoundationHudState.Points, WarningTests]
affects: ["plan 21 runs the changed window drivers", "plan 22 looks at the open menu with a warning clock, at a disabled price and at the inventory", "plan 23 comments on issue 53"]
tech-stack:
  added: []
  patterns: [a fact of an item is a kind with a value and no text, a row is parted where its placeholder stands, a tooltip stands only where it says more or where the text can be cut]
key-files:
  created:
    - src/godot-game/game/foundation/inventory/InventoryTexts.cs
    - src/godot-game/game/foundation/inventory/InventoryFact.cs
    - src/godot-game/game/foundation/inventory/InventoryFactKind.cs
    - src/godot-game/game/foundation/inventory/InventoryFactTables.cs
    - src/godot-game/game/foundation/hud/HudLayers.cs
    - src/godot-game/game/foundation/hud/HudDamageFlash.cs
    - src/godot-game/tests/verification/InventoryTextsTests.cs
    - src/godot-game/tests/verification/WarningTests.cs
  modified:
    - src/godot-game/game/foundation/inventory/ (all panes with a text)
    - src/godot-game/game/foundation/hud/HudPaneCover.cs
    - src/godot-game/game/foundation/hud/HudPaneAlarm.cs
    - src/godot-game/game/foundation/hud/HudPaneVitals.cs
    - src/godot-game/game/foundation/hud/FoundationHudState.cs
    - src/godot-game/game/foundation/camp/FoundationCampLayout.cs
    - src/godot-game/game/foundation/camp/tabs/ (six files with tooltips)
    - src/godot-game/tools/player-text/allow.json
    - src/godot-game/tests/scenarios/survivors-solo.cjs
decisions:
  - "U-115: item names come from the text catalog only"
  - "U-116: \"Holds nothing\" is a value and not a row of its own"
  - "U-117: the list of players stays below the run menu"
  - "U-118: health and stamina are cut down to whole points"
  - "U-119: the buttons of the camp window lose the tooltip that repeats them"
  - "U-120: issue 53 stays open with point 4 only"
requirements-completed: []
metrics:
  duration: about 1 h 10 min from the start of the plan to the last checks
  completed: 2026-12-31
actuals:
  tokens: 196115
  tasks: 3
  commits: 10
plan_head_before: 2b64dea5152dce3d28ca6d4a5cecec072c1a708e
plan_head_after: 89adf639f469d22822d51f1aca90c091e229da03
---

# Phase 9 Plan 19: Inventory texts, warnings and small faults of the screens Summary

**The inventory reads every text from the catalog and the list of exceptions is empty; the clock and the alarm stay in front of the open run menu; health and stamina are whole numbers, and no button repeats itself in a tooltip.**

`requirements-completed` is empty on purpose. Plans 21 to 23 still prove UX-06 and UX-07 in the window.

## What works now

- **Texts (task 1).** No literal text is left in `game/foundation/inventory/`. `InventoryTexts` gives all of them. The final English texts are the same as before.
- **Facts (task 1).** An item has facts, each a kind with a value. Rows, the bold red "Broken" and the colour of the durability follow the kind and the numbers. A catalog with two words for each fact keeps them right.
- **Menu (task 2).** With the run menu open, the clock and the sign of the alarm are drawn at 58, above the menu (57). A player without a survivor sees the clock there too. Without the menu nothing changed: 15, and 51 over a full screen.
- **Warnings (task 2, E-53).** A hit, the coming night and a lost player show with master volume 0 and also with the sound muted. A destroyed portal gives no message.
- **Numbers (task 3).** Health and stamina are cut down. Somebody who lives reads at least 1. The bar keeps the exact share.
- **Tooltips (task 3).** A tooltip stands only where it says more or where the text can be cut.

## Commits

| Commit | What |
| --- | --- |
| `21ad027a` | Task 1: the page row of the stash |
| `5da259ca`, `2b97766f` | Task 1: all other panes, then the bindings alone |
| `4c90e9ba` | Task 2: the flash of a hit is a class without the engine |
| `7f51e8b6`, `d82e2799` | Task 2: RED, then GREEN |
| `451d9f86`, `38dcd077` | Task 3: RED, then GREEN |
| `b5a9f770`, `89adf639` | One name in the list of words; the long texts leave the test names |

## Numbers of the scan

| Moment | Texts in allowed places | Single words that are open |
| --- | --- | --- |
| Before the plan | 150 | 0, and 4 with an empty list |
| After the page row | 143 | 0 |
| Now | 0, and the list is empty | 0 |

The scan ends with `texts=0 allowed=0 keys=857`, `--words` with `words=623 open=0`. No word of 09-18 was judged wrongly. `RunMenu` and six names of columns (`attacks`, `damage`, `health`, `reductionFraction`, `stamina`, `staminaCost`) are new in the list of names. The columns now stand in `InventoryFactTables`, where the scan has no strict rule. No rule became looser. The catalog has one row less: 839 required rows instead of 840, 496 new rows instead of 497 (U-116).

## Issue 53

| Point | State |
| --- | --- |
| 1. LAN page says "below" | Done in 09-18 with the row of the empty list |
| 2. The notice of a transfer shows an ID | Done in 09-13. The notice comes from the rows `entry.*` and reads "You now control Survivor 4."; `spectator.transferred` does not exist |
| 3. Decimals of health and stamina | Done here (U-118) |
| 4. The deer is partly transparent | **Open.** It is the picture `deer_look_0` (U-120) |
| 5. "1/4 player" | Done in 09-18 |
| 6. The tooltip of a price covers its reason | Done here, also for the order buttons that the plan did not name (U-119) |

## Changed tests, old and new check

| Test | Old check | New check | Reason |
| --- | --- | --- | --- |
| `InventoryItemFactsTests` | Lines from `InventoryItemFacts` | The same lines through the shipped catalog. New: kinds and values of an item that has everything | The facts have no words any more |
| `InventoryItemFactsTests`, one line of the exact numbers | "Damage 7900…", "Stamina 1 per strike" | The values alone | The case is about the number |
| `InventoryItemLabelsTests` | Short names from `InventoryItemLabels` | The same names, the same limit of 7 letters, from the catalog | The names moved |
| `InventoryItemLabelsTests.Held_Count_HasItsWords` | "nothing", "1 item", "2 items", "30 items" from a method | Gone. `InventoryTextsTests.Row_EachKind_PartsWordsAndValue` has 0, 1 and 3 items | The method is gone |
| `InventoryTargetLabelsTests`, `CampSiteSampleTests` | Constructor without texts | Same expected texts, with the shipped catalog | New constructor |
| `RuleSourceTests` | "Damage 18" and "Damage 40"; a name of the club from changed files | "18" and "40" of the kind Damage; the name is no longer in the table | The reader of the names (`InventoryRules.Names`) is gone, so no cache has names (U-115) |
| `CampCopyTests`, `PersistenceCopyTests` | 840 and 497 rows | 839 and 496 | One unused row less |
| `PlayerCopyTable` | "Holds nothing", "12.5 kg" as rows | "nothing" as a row | U-116 |
| `scan.test.cjs` | The scan passes with the list | Also: the list is empty | R24 |
| `campaign-window.test.cjs`, two places | Height 15 in `HudPaneCover.cs` | Height 15 in `HudLayers.cs`, and `HudPaneCover` takes it from there | The numbers moved |
| `SoloScreen_InventoryOpen_KeepsVitals` | `84.2 / 100` within 0.0051 | `84 / 100` as exact text; `84.2 / 100` and `85 / 100` are refused; 12 new samples | U-118 |

The check of the driver is stricter than before: it accepts one text and no range.

## Checks

On `38dcd077`, unless the row says something else. The two commits after it change one list below `.planning/` and one test.

| Check | Result |
| --- | --- |
| Strict build and `basic.repository` on `89adf639` | PASS 2/2, 103 s |
| `basic.strict-build`, `basic.repository`, `basic.headless`, `persistence.headless.*` (11), `survivors.headless.*` (12), `camp.headless.` `sales`, `hauling`, `walls`, `main-tiers`, `bell`, `workshop`, `lan.orders`, `campaign.headless.lan.outcomes` | PASS 34/34, 978 s |
| `asset-pipeline.text.*` (4), `data.foundation`, `data.items-combat` | PASS 6/6, 250 s |
| `asset-pipeline.layouts.camp` | PASS 1/1, 98 s |
| 23 test classes | 470 of 470, 71 s |
| `InventoryTextsTests`, `WarningTests` on `89adf639` | 20 of 20, 2 s |
| Driver self-tests in `tests/scenarios` | 1184 of 1184, 16 s |
| Self-test of the scan | 12 of 12 |
| Scan, and single words on `b5a9f770` | `texts=0 allowed=0 keys=857`, `words=623 open=0` |
| `asset-bindings.cjs --check` | `valid=180` |
| `edge-check.cjs 09` on `89adf639` | Red as expected at this point: only E027 to E031 and E049 have no test. E053 has one |

Failed on the way and repaired:

- The single words had one open word on `38dcd077`, the name of the node `RunMenu`. `b5a9f770` names it.
- `edge-check.cjs` refused a long text in a test name (`TEST_DISCOVERY_ASCII`). `89adf639` moves the 19 texts into a table; the texts are the same.

RED was seen as failing assertions: `Plate_MenuOpen_LiesAboveIt` (15 instead of 58), six of nine cases of `HudPoints_AnyValue_IsAWholeNumber`, three parts of the driver test. The three cases of E-53 and the case of the portal passed at once, because the game did that already.

**Time of the new tests.** The new cases take about 2 s together; 1 s of that is the real run with the destroyed portal. The slowest tests of the touched classes are eight in `DocumentationProjectTests` with 3 to 6 s each. They evaluate the projects again for each case, and one shared evaluation could save up to 30 s of `basic.pure` (not tried). No test of the inventory or the HUD takes more than 2 s. `basic.pure` did not run as a whole.

## Sizes

`RootScene` has 343 lines, 17 methods and 15 fields as before; it passes one more argument of a type that it already knew. `RunFlow` is unchanged. `InventoryPanePointer` 497, `FoundationCampWindow` 498 and `FoundationInventoryWorkspace` 485 lines are near the limit of 500. `HudPaneCover` has 318, `FoundationHudState` 344, `HudRunScene` 375.

## Deviations from the plan

- `InventoryFact` names its number `Amount`, not `Condition`, because the quantity and the contents use it too. There are twelve kinds instead of seven, because the living fights and the food brought more lines.
- `InventoryFactTables` is a class more. It takes the names of the columns out of a file with the strict rule of the scan.
- `HudDamageFlash` is a class more, so that E-53 reads what the HUD draws and not a copy of it.
- [Rule 1 - Bug] The order buttons, the bell, Recruit, Sell, the tabs and the food rows lost their repeated tooltip too (U-119). Without them point 6 of the issue would stay.
- Two readers of names, `RootResources.Names` and `InventoryRules.Names`, are gone.
- The field page of `items.json` changed, so this plan did change content files. The bindings are renewed.

## Not proven

- No row with a game window ran, and no picture was made. Nobody saw the clock in front of the open menu, the details of an item or a disabled price.
- The heights 57 and 58 of the menu, the red edges and the notices are read from the source, not from a running game.
- `told` in the driver works with the number of the record in JavaScript. A stamina that differs from a whole number only after the sixteenth digit would read one point higher there.
- Nothing ran on Linux.

## For the next plans

- **20:** None of its files changed.
- **21:** Changed window drivers: `survivors-solo.cjs` (exact text of health and stamina), `survivors-rendered.cjs` and `campaign-window.cjs` (comments only). A control `RunHud/ClockBackplate/*` or `AlarmSign/*` has the height 58 while `RunMenu` is open.
- **22:** Look at the open menu with a warning clock and the sign of the alarm, at the page Controls with the clock above it (the plate ends at 32 and the card begins at 40), at a disabled price in the camp window and at the details of an item. `content-chain.cjs` and the bindings are up to date.
- **23:** The comment on issue 53 names only point 4.
- **All:** A new text in the inventory needs a catalog row. `allow.json` must stay empty. A new fact of an item needs a kind, a row `inventory.fact.*` and a case in `InventoryTextsTests`.

## Self-Check: PASSED

The eight created files exist, the ten named commits are in the branch, and no file of plan 20 changed. The checks above come from the reports of their runs. Those reports are deleted, their numbers stand here.
