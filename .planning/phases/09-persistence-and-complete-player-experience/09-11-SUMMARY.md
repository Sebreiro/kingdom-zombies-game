---
phase: 09-persistence-and-complete-player-experience
plan: "11"
subsystem: run-settings
status: complete
tags: [run-settings, start-screen, locked-form, configuration-errors, scenario-rows, U-04, E-23, E-24, E-25]
requires: ["09-01: startRun, addresses and paths", "09-03: RunDocuments and SavedRun", "09-05: RunFlow", "09-06: the Load screen and loadRun's selectSave", "09-08: RunExit and the row exit", "09-10: DefinitionFault", "09-26: the texts run-settings.*, config.error.* and config.reason.*"]
provides: [RunSetting, RunSettings.Check, RunSettings.Apply, RunSettings.Counts, HostSettings.Of, StartScreen, SetupOpener, SetupVisit, SetupModel, SetupForm, SetupFiles, SetupScreen, FaultText, persistence.Setup, openStart, openLocked, loadRun, expectedErrors, persistence.headless.settings]
affects: ["plan 12 has more room in RunFlow and uses FaultText.Line", "plan 16 opens the form with SetupOpener.Recovery", "plans 21 to 23 run the changed window and package drivers"]
tech-stack:
  added: []
  patterns: [the rules of a screen stand in a model without the engine, one owner for all screens before a run, the edited files go through the same reader as the files on the disk, a case names the engine errors that it causes]
key-files:
  created:
    - src/godot-game/core/content/RunSetting.cs
    - src/godot-game/game/foundation/setup/FaultText.cs
    - src/godot-game/game/foundation/setup/SetupErrorReport.cs
    - src/godot-game/game/foundation/setup/SetupFiles.cs
    - src/godot-game/game/foundation/setup/SetupFocus.cs
    - src/godot-game/game/foundation/setup/SetupForm.cs
    - src/godot-game/game/foundation/setup/SetupHold.cs
    - src/godot-game/game/foundation/setup/SetupModel.cs
    - src/godot-game/game/foundation/setup/SetupOpener.cs
    - src/godot-game/game/foundation/setup/SetupReport.cs
    - src/godot-game/game/foundation/setup/SetupRow.cs
    - src/godot-game/game/foundation/setup/SetupRowPane.cs
    - src/godot-game/game/foundation/setup/SetupScreen.cs
    - src/godot-game/game/foundation/setup/SetupSide.cs
    - src/godot-game/game/foundation/setup/SetupSidePane.cs
    - src/godot-game/game/foundation/setup/SetupVisit.cs
    - src/godot-game/game/foundation/setup/StartScreen.cs
    - src/godot-game/tests/scenarios/persistence/settings.cjs
    - src/godot-game/tests/verification/RunSettingsTests.cs
    - src/godot-game/tests/verification/SetupModelTests.cs
    - src/godot-game/tests/verification/SetupVisitTests.cs
  modified:
    - src/godot-game/core/content/HostSettings.cs
    - src/godot-game/core/content/RunSettings.cs
    - src/godot-game/game/foundation/FoundationRoot.cs
    - src/godot-game/game/foundation/RootObservation.cs
    - src/godot-game/game/foundation/RootResources.cs
    - src/godot-game/game/foundation/automation/PersistenceObservation.cs
    - src/godot-game/game/foundation/setup/LoadModel.cs
    - src/godot-game/game/foundation/setup/LoadVisit.cs
    - src/godot-game/game/foundation/setup/RunFlow.cs
    - src/godot-game/game/foundation/style/StartLook.cs
    - src/godot-game/tests/scenarios/campaign-solo.cjs
    - src/godot-game/tests/scenarios/persistence-drivers.test.cjs
    - src/godot-game/tests/scenarios/persistence-headless.cjs
    - src/godot-game/tests/scenarios/persistence-session.cjs
    - src/godot-game/tests/scenarios/persistence/battle.cjs
    - src/godot-game/tests/scenarios/persistence/exit.cjs
    - src/godot-game/tests/scenarios/persistence/list.cjs
    - src/godot-game/tests/scenarios/persistence/saves.cjs
    - src/godot-game/tests/scenarios/survivors-drivers.test.cjs
    - src/godot-game/tests/scenarios/survivors-headless.cjs
    - src/godot-game/tests/scenarios/survivors-packaged.cjs
    - src/godot-game/tests/verification/LoadModelTests.cs
    - src/godot-game/tools/game-tests/catalog.json
    - src/godot-game/tools/gameplay-checks/rendered.cjs
    - src/godot-game/tools/lan-checks/run-start.cjs
    - src/godot-game/tools/lan-checks/run-start.test.cjs
    - .planning/phases/09-persistence-and-complete-player-experience/09-DECISIONS.md
    - .planning/phases/09-persistence-and-complete-player-experience/09-SCENARIOS.md
decisions:
  - "U-53: a loaded host whose network fails stays on the locked form with the network sentence"
  - "U-54: a case names the engine errors that it causes on purpose, each for exactly one line"
requirements-completed: []
coverage:
  - id: D1
    description: "A new run has exactly the six values and the name of the host, and its first wave comes in the chosen night (E023)"
    verification:
      - kind: integration
        ref: "persistence.headless.settings, start night 4 with waves of 10 percent"
        status: pass
      - kind: unit
        ref: "RunSettingsTests, SetupVisitTests"
        status: pass
    human_judgment: false
  - id: D2
    description: "A wrong value, an empty field and a broken file are named with file, field, value and reason, and the host corrects them on the screen (E024, E025)"
    verification:
      - kind: integration
        ref: "persistence.headless.settings, start night 31, an empty name and a text as day length"
        status: pass
      - kind: unit
        ref: "SetupModelTests"
        status: pass
    human_judgment: false
  - id: D3
    description: "A loaded run keeps its values after a file was edited, and a new run takes the edited ones"
    verification:
      - kind: integration
        ref: "persistence.headless.settings, the locked form and the clock of the loaded run"
        status: pass
    human_judgment: false
  - id: D4
    description: "A host whose port is taken stays on the form, and nobody hears of a session"
    verification:
      - kind: integration
        ref: "persistence.headless.settings, the held port"
        status: pass
    human_judgment: false
  - id: D5
    description: "The window and package drivers go through the screen"
    verification:
      - kind: other
        ref: "rendered.menu, survivors.packaged, campaign.solo.defeat: changed and not run"
        status: unknown
    human_judgment: false
  - id: D6
    description: "The screen looks right and works with a real mouse and keyboard"
    verification: []
    human_judgment: true
    rationale: "Texts, values, focus and errors are tested without a window. Nobody has seen a picture; 09-21 looks at it."
metrics:
  duration: 86 min
  completed: 2026-12-29
actuals:
  tokens: 63366
  tasks: 4
  commits: 6
plan_head_before: f56c45d97c11d4b5a9c94a187b85090fa185c782
plan_head_after: 4581691478a660a30e492338a31a098fb120529b
---

# Phase 9 Plan 11: Run settings screen Summary

**New solo run, New hosted run and New run after a defeat open a screen with the run name and six values, and the run gets exactly these. A load shows the values of its save in a locked form. A wrong value or a broken file is named with file, field, value and reason, and the host corrects it on the screen.**

`requirements-completed` is empty on purpose. DATA-01, DATA-03, SAVE-06, SESSION-04 and UX-01 also stand in later plans, at the latest in 09-23, and nobody has seen this screen in a window yet.

## Commits

| Task | Commit | Subject |
| --- | --- | --- |
| 1 | `722c134f` | refactor(09-11): give the screens before a run their own owner |
| 1 | `31fb2576` | feat(09-11): start a run through the settings screen |
| 2 | `b0c2ff5f` | feat(09-11): ranges, joint edits and rounding of the host values |
| 3 | `25b2a318` | feat(09-11): complete run settings screen and locked form |
| 4 | `efbb1743` | test(09-11): settings row and one start step for all drivers |
| 4 | `45816914` | test(09-11): new run after a defeat opens the settings |

Test first: in task 2, 11 of 16 `RunSettingsTests` failed against a stub before the code was there. The tests of tasks 1 and 3 were written together with the code, so they have no failing run of their own. The history has no separate test commits, because the plan names one commit for each task.

## How it works

- `StartScreen` owns the screens before a run: the Load screen and the settings. `RunFlow` calls it and is smaller than before.
- `SetupModel`, `SetupForm` and `SetupVisit` hold every rule and know no engine. `SetupVisit` knows who opened the form (`SetupOpener`: `Menu`, `Load` or `Recovery`), and so where Back and a failure lead.
- Start draws one picture with "Starting…", reads the files again, writes the changed values into them with `RunSettings.Apply` and opens the run. The edited files go through `RunDocuments.Read`, so there is no second way to a run.
- Only a value that the host changed is written. A file value outside the range of the screen stays as it is (U-04).
- A failed start stays on the form with its values. Only a loaded run whose save cannot be opened leads back to its opener.

**Record.** `persistence.Screen` is `Setup`, and `persistence.Setup` has `Values`, `Name`, `Focused`, `Starting`, `Locked`, `CanStart`, `Errors` (`Row`, `File`, `Field`, `Value`, `Reason`) and `Side`, the lines of the shown error. The plan added no code inside `#if DEBUG`, so no Release build was made.

**Drivers.** `startRun` starts a new run. `openStart` only opens its settings. `loadRun` in `persistence-session.cjs` takes a named save through the locked settings, and `openLocked` only opens them. No scenario or tool presses New run or Load in another way, apart from checks of a disabled button.

## The row `persistence.headless.settings`

It passed in 22.3, 21.8 and 21.9 s. Then it got a step for New run after a defeat, and it passed in 31.2, 31.1 and 31.0 s. 1.4 times the slowest pass is 43.7 s, so the limit is the lowest allowed one, 60 s.

What the running game showed:

- Start night 4 and night waves of 10 percent: no regular wave in nights 1 to 3. In night 4 one wave came at each side with one zombie.
- With `daylightSeconds` 300 in the file, the locked form still showed a day of 10 minutes, and the loaded run stood in night 4 at 3,395 s. A day of 300 s would have made it day 6. A new form showed 5 minutes.
- A text as day length gave the four parts, an empty row, and five filled rows. The corrected file opened a run from the same form.
- With the port held, this computer heard of no session with that port for 2.5 s. After the port was free, it heard of one with the run name.

## Size and coupling

The limits are 500 lines, 20 methods, 15 fields and 95 coupled types. Methods count constructors but not `Dispose`. The coupled types come from a temporary copy with a low limit, as in 09-05. The copy is deleted.

| Type | Lines | Methods | Fields | Coupled types |
| --- | --- | --- | --- | --- |
| `RunFlow` | 413 (451 before) | 18 | 9 | 72 (81 before) |
| `StartScreen` | 115 | 10 | 4 | 34 |
| `SetupModel` | 345 | 18 | 5 | 29 |
| `SetupScreen` | 319 | 16 | 14 | 61 |
| `LoadModel` | 344 | 17 | 8 | 22 |
| `SetupVisit` | 201 | 11 | 10 | 27 |
| `SetupForm` | 218 | 17 | 2 | 37 |
| `SetupFiles` | 176 | 11 | 1 | 30 |
| `RootScene` | not changed | | | 80 |
| `FoundationRoot` | not counted | | | 85 |

Plan 12 has 2 methods, 6 fields, 87 lines and 23 coupled types left in `RunFlow`.

## Deviations from Plan

- **More types than the plan names:** `SetupFocus`, `SetupForm`, `SetupFiles`, `SetupHold`, `SetupVisit`, `SetupErrorReport` and the test class `SetupVisitTests`. They keep the model and the screen below the limits.
- **The start logic stands in `SetupVisit`** and not in `RunFlow`, which had no room. `RunFlow.Begin` only opens the run.
- **`RootResources.Files`** gives the files with their values and errors. The plan calls it `Documents`.
- **`RunAdvert` did not change.** It already takes the name of the run, and the row proves it.
- **The path of a row is `Setup/Rows/List/<RunSetting>`,** because the rows stand in a list inside the area that scrolls.
- **One line in the log for every failed start:** `Recoverable scene entry: `. The old `Recoverable load: ` is gone.
- **A save with a wrong rule file opens the locked form** and shows the four parts there. Start is off.
- **`errorVisible`** in the record of the window runner now also means the error of the form.
- **`openStart` and `openLocked`** are new. The case looks at a form without a start, and the plan wants no press outside the shared steps.
- **`nativeError` in `survivors-headless.cjs`** (U-54). The row causes an engine error on purpose, and the end of a group refuses every error.
- **The window runner waits for the end of a start.** The run opens a frame after the press now, so a picture right after the press could still show the form.
- **The locked form has no field and no button,** as the UI page says. The old text of the row said that every control is disabled. The row now presses arrows, a digit and Tab and proves that no value changes.
- **One old check changed in task 3:** after a refused load the focus is on the list of the saves. `LoadModelTests` checks exactly that.

## Faults on the way

All of them were in new driver code, none in the game:

- The row `settings` failed four times: a range with the wrong lowest number, a press on a button that the locked form does not have, and two times the engine error of the held port.
- The row `list` failed once, because my wait gave back the record and not the answer of the shared step. So Start was never pressed.
- One self-test had a wrong sum in its own sample.

## Checks

| Check | Result |
| --- | --- |
| `persistence.headless.settings` | PASS, 31.0 s |
| `persistence.headless.battle` | PASS, 62.8 s |
| `persistence.headless.list`, `saves`, `exit` | PASS 3 of 3: 37.9, 32.6 and 60.1 s |
| `persistence.headless.exit` again | PASS, 42.6 s. In the run before I copied files on the same disk, so its limit of 60 s stays |
| `basic.strict-build`, `basic.repository`, `basic.headless` | `basic.strict-build` and `basic.headless` PASS. `basic.repository` passed, then failed once in an unstable self-test (below), and passed again on the last commit |
| Self-tests: `persistence-drivers`, `survivors-drivers`, `campaign-drivers`, `runner`, `catalog`, `run-start` | 502 passed, 0 failed, 0 skipped |
| Task 1: `RunSettingsTests`, `SetupModelTests`; `basic.headless` | 5 passed; PASS |
| Task 2: `RunSettingsTests`, `CampaignDefinitionsTests`; `basic.strict-build` | 42 passed; PASS |
| Task 3: SetupModel, SetupVisit, LoadModel, SaveService, RunExit, OutcomeCard and RunSettings tests; `basic.headless` | 157 passed; PASS |
| The script of the packaged probe, read by Godot with `--check-only` | no error |
| `git status` of `game/content/` after the rows | no change |

Two self-tests, `PreparedProject_InheritedRendered_LoadsImportedAtlases` and `PreparedProject_RenderedLanSuite_UsesOneCopy`, failed in a call without `KZ_GODOT` and pass with it.

**The unstable self-test.** `InspectionReset_AfterFailedStep_RestoresFixtureAndBaseline` failed once in `basic.repository`, with "condition not reached". It is older than this plan and tests the inspection scene with a limit of 150 ms on a real socket. It passed before on the same code and in the direct run right after. The draft for an issue is `.local/temp/issues/late-native-response-self-test.md`.

## Changed and not run

- `rendered.menu` and the other cases of `tools/gameplay-checks/rendered.cjs`: they need a window. The start step and the check of a failed start have self-tests.
- `survivors.packaged`: it needs an exported build. The probe goes through the form for a load and for a broken package.
- `campaign.solo.defeat`: it needs a window.

## What a later plan must know

- **Plan 12:** `FaultText.Line` gives a fault as one line.
- **Plan 16:** call `RunFlow.Load(entry, hosted, SetupOpener.Recovery)`. Back and a failed load then lead to the main menu. An answer of a load must be dropped when the player opened something else in the meantime.
- A driver that presses `Setup/Start` must wait for the run. It opens after one drawn picture.
- `persistence.Exit` stays `Done` into the next run, also while the form shows.
- A row that makes the network fail on purpose names both lines in `peer.expectedErrors` first.
- A failed row that stops on the form pulls the next ones down, because the reset cannot leave it.

## Not proven yet

- The look of the screen, long texts in the side panel, and a real mouse and keyboard in a window.
- The three cases above.
- That New run after the defeat of a hosted run opens the hosted form in the running game. `RunExitTests` proves the mode without the game, and the row proves the way for one player.

## Self-Check: PASSED

Every created file and every commit above exists. `basic.repository` passed with this page in place.
