---
phase: 09-persistence-and-complete-player-experience
plan: "08"
subsystem: saves-client
status: complete
tags: [exit-save, run-menu, window-close, lan-goodbye, scenario-rows, frame-record]
requires: ["09-05: SaveService, RunFlow and RunMenuFacts", "09-06: the Load screen and persistence-session.cjs", "09-07: SaveNotices, the held save and RunMenuCopy.ReasonId", "09-26: the texts exit.*, menu.leave.*, menu.quit.*"]
provides: [RunExit, ExitState, RunMenuExitPane, "pages Saving and ExitFailed", "OutcomeChoice.Target", CampaignWorkspace.Held, RootScene.Held, LoadScreen.Text, persistence.Exit, "driver request close-window", persistence.headless.exit]
affects: ["plan 11 opens the run settings and the Load screen from RunFlow.Arrive", "plans 15 and 16 use close-window and persistence.Exit", "plan 21 looks at the two new pages in a window", "plan 22 runs survivors.packaged"]
tech-stack:
  added: []
  patterns: [one engine-free state decides when a run may close, the way out learns the end of its own save from a callback and never from the report, the page of the menu follows that state]
key-files:
  created:
    - src/godot-game/game/foundation/automation/ExitObservation.cs
    - src/godot-game/game/foundation/menu/RunMenuExitPane.cs
    - src/godot-game/game/foundation/setup/ExitState.cs
    - src/godot-game/game/foundation/setup/RunExit.cs
    - src/godot-game/tests/scenarios/persistence/exit.cjs
    - src/godot-game/tests/verification/RunExitBench.cs
    - src/godot-game/tests/verification/RunExitRoom.cs
    - src/godot-game/tests/verification/RunExitTests.cs
  modified:
    - src/godot-game/game/foundation/FoundationRoot.cs
    - src/godot-game/game/foundation/RootScene.cs
    - src/godot-game/game/foundation/automation/FoundationAutomation.cs
    - src/godot-game/game/foundation/automation/PersistenceObservation.cs
    - src/godot-game/game/foundation/campaign/CampaignWorkspace.cs
    - src/godot-game/game/foundation/campaign/OutcomeChoice.cs
    - src/godot-game/game/foundation/campaign/OutcomeState.cs
    - src/godot-game/game/foundation/campaign/surfaces/DefeatScreen.cs
    - src/godot-game/game/foundation/menu/FoundationRunMenu.cs
    - src/godot-game/game/foundation/menu/RunMenuAction.cs
    - src/godot-game/game/foundation/menu/RunMenuCopy.cs
    - src/godot-game/game/foundation/menu/RunMenuEntry.cs
    - src/godot-game/game/foundation/menu/RunMenuFacts.cs
    - src/godot-game/game/foundation/menu/RunMenuModel.cs
    - src/godot-game/game/foundation/menu/RunMenuObservation.cs
    - src/godot-game/game/foundation/menu/RunMenuPage.cs
    - src/godot-game/game/foundation/menu/RunMenuPanel.cs
    - src/godot-game/game/foundation/saves/SaveService.cs
    - src/godot-game/game/foundation/session/FoundationRuntimeState.cs
    - src/godot-game/game/foundation/setup/LoadScreen.cs
    - src/godot-game/game/foundation/setup/RunFlow.cs
    - src/godot-game/tests/scenarios/persistence-drivers.test.cjs
    - src/godot-game/tests/scenarios/persistence-headless.cjs
    - src/godot-game/tests/scenarios/persistence-session.cjs
    - src/godot-game/tests/scenarios/persistence/battle.cjs
    - src/godot-game/tests/scenarios/persistence/list.cjs
    - src/godot-game/tests/scenarios/survivors-drivers.test.cjs
    - src/godot-game/tests/scenarios/survivors-headless.cjs
    - src/godot-game/tests/scenarios/survivors-packaged.cjs
    - src/godot-game/tests/verification/FoundationLanLifecycleTests.cs
    - src/godot-game/tests/verification/OutcomeCardTests.cs
    - src/godot-game/tests/verification/RunMenuModelTests.cs
    - src/godot-game/tests/verification/SaveJobTests.cs
    - src/godot-game/tests/verification/SaveServiceTests.cs
    - src/godot-game/tools/game-tests/catalog.json
    - src/godot-game/tools/game-tests/catalog.test.cjs
    - src/godot-game/tools/gameplay-checks/rendered.cjs
    - src/godot-game/tools/gameplay-checks/run-menu.cjs
    - .planning/phases/09-persistence-and-complete-player-experience/09-DECISIONS.md
    - .planning/phases/09-persistence-and-complete-player-experience/09-SCENARIOS.md
decisions:
  - "U-37: the row exit loads the save of the closed window alone, and two new runs with the setup camp come to the defeat, because a loaded run takes no hit of a test"
requirements-completed: [SAVE-01, SAVE-05]
coverage:
  - id: D1
    description: "A run closes only after its exit save is complete, also behind another save"
    verification:
      - kind: integration
        ref: "persistence.headless.exit, the held save with a guest"
        status: pass
      - kind: unit
        ref: "RunExitTests"
        status: pass
    human_judgment: false
  - id: D2
    description: "A failed exit save gives three choices, and the run goes on behind them (E007, E008)"
    verification:
      - kind: integration
        ref: "persistence.headless.exit, three failures"
        status: pass
      - kind: unit
        ref: "RunExitTests, RunMenuModelTests"
        status: pass
    human_judgment: false
  - id: D3
    description: "Quit and the closed window save first, and the game ends after every goodbye"
    verification:
      - kind: integration
        ref: "persistence.headless.exit, the closed window"
        status: pass
      - kind: unit
        ref: "FoundationLanLifecycleTests, RunExitTests"
        status: pass
    human_judgment: false
  - id: D4
    description: "Guests read that the host ended the session and never why a save failed"
    verification:
      - kind: integration
        ref: "lan-checks.network.lifecycle, two guests"
        status: pass
      - kind: unit
        ref: "FoundationLanLifecycleTests.FailedExitSave_KeepsTheGuest"
        status: pass
    human_judgment: false
  - id: D5
    description: "The packaged game saves on the way out and loads that save"
    verification:
      - kind: other
        ref: "survivors.packaged, changed and not run"
        status: unknown
    human_judgment: false
  - id: D6
    description: "The two new pages look right in the run menu"
    verification: []
    human_judgment: true
    rationale: "The texts, entries and focus are tested. Nobody has seen a picture; 09-21 looks at them."
metrics:
  duration: 70 min
  completed: 2026-12-29
actuals:
  tokens: 31300
  tasks: 4
  commits: 4
plan_head_before: 1a337c6109a05693da2202957cf839f0606400d3
plan_head_after: e03990df34e366a80d9f4ef8c59bee751cf8712e
---

# Phase 9 Plan 08: The exit save Summary

**A run closes only after its exit save is complete. When that save fails, the player can try again, play on or leave without it. Quit and the cross of the window take the same way, and guests stay until the host has decided.**

`SESSION-06` is still open: the loss of a host belongs to a later plan. `SAVE-01` works in full, but its rows with guests (`lan.host`, `lan.loss`) are still planned.

## Commits

| Task | Commit | Subject |
| --- | --- | --- |
| 1 | `80f83e47` | feat(09-08): save the run before leaving it |
| 2 | `ed355ba2` | feat(09-08): offer three choices when the exit save fails |
| 3 | `cc49c556` | feat(09-08): save before quit and before the window closes |
| 4 | `e03990df` | test(09-08): prove every way out in the running game |

The tests ran before the code in the first three tasks: 15 of 15, 7 of 104 and 5 of 61 failed. The plan names one commit for each task, so the history has no commit of its own for them. Two honest limits:

- Task 1 already built the whole of `RunExit`. So the `RunExitTests` that task 2 added passed at once and never failed first.
- Of the 5 failures in task 3, one was a wrong field name in the test itself. Two were older tests: I had taken the check of the ask number out of `RunExit` before that run and put it back after it, so these two show only that the tests notice it. The other two are the new rule for Quit on the way. The new LAN tests passed without new code, because the goodbye already worked. They keep it that way.

## How the way out works

- `RunExit` has the states `Idle`, `Saving`, `Failed`, `Leaving` and `Done`. It knows no engine. Only it closes a run, and only in `Leaving`.
- It learns the end of its own save from the callback of that save. The end of another save closes nothing.
- A second request changes nothing, with one exception: Quit while an old session still closes. Then nothing is left to save, so the game ends.
- Quit waits until the worker of the saves is free and every session has said goodbye, at most 1,500 ms for a host and 250 ms for a guest. The last picture stays until then.
- `FoundationRoot` takes the close request of the window, and `AutoAcceptQuit` is off from the end of `_Ready`. Nothing stands in `project.godot`.
- A camp that falls ends each open question. The buttons of the defeat screen wait while a file is written.
- After a load the loaded save counts as the last good one, so the page can name it.

`persistence.Exit` has `State`, `Target` and `Reason`. `Done` stays in the record until somebody asks again, also during the next run. A driver must look for the first change and not for the word `Done`.

## Measured

| Fact | Value |
| --- | --- |
| `SaveReason` with a file in the place of the folder | `Write` |
| Confirm to the main menu, alone, first save of the process | 284 to 293 ms |
| Confirm to the main menu, alone, later saves | 13 to 58 ms |
| Confirm to the main menu, with two guests | 293 and 304 ms, the first save of that process |
| Row `exit` | 41.2, 38.5 and 38.7 s, allowance 60 s |

The times come from the frame record of young runs. A long run was not measured.

## Moved tests

`OutcomeChoice` no longer waits for the close, so these tests moved. No check was dropped.

| Old test in `OutcomeCardTests` | Now |
| --- | --- |
| `Request_NewRun_StartsInTheSameModeAfterTheOldRunClosed` | `RunExitTests.Ask_AfterADefeat_ArrivesOnceAndInTheSameModeAfterTheClose` |
| `Request_LoadSave_OpensTheListAfterTheOldRunClosed` | the same test |
| `Request_NewRun_WaitsWithoutInput`, the wait | the same test, and `Ask_WhileOneIsOnItsWay_ChangesNothing` |
| `Request_NewRun_WaitsWithoutInput`, the place of the button | `OutcomeCardTests.Request_NewRun_LiesOverAButtonOfTheStartMenu` |
| `Request_MainMenu_LeavesOnceAndStartsNothing` | `RunExitTests.Ask_NothingToSave_ClosesAtOnce` |
| the mapping of a request to its place | `OutcomeCardTests.Target_EachRequest_HasItsPlace` |

The old rule "never after the player began something else" is now stronger: the input is held on the way, so the player cannot begin anything.

## Size and coupling

The limits are 500 lines, 20 methods, 15 fields and 95 coupled types. Methods count constructors but not `Dispose`. The coupled types come from a temporary copy with a low limit, as in 09-05. The copy is deleted.

| Type | Lines | Methods | Fields | Coupled types |
| --- | --- | --- | --- | --- |
| `RunFlow` | 451 | 18 | 9 | 81 |
| `RootScene` | 324 | 19 | 15 | 75 |
| `RunMenuModel` | 372 | 19 | 5 | 19 |
| `RunMenuPanel` | 462 | 19 | 15 | 76 |
| `FoundationRunMenu` | 372 | 19 | 15 | 48 |
| `FoundationRoot` | 274 | 12 | 10 | 83 |
| `SaveService` | 345 | 16 | 15 | 36 |
| `RunExit` | 203 | 11 | 7 | 14 |
| `RunMenuExitPane` | 90 | 5 | 5 | 24 |

- **Room in `RunFlow` for 11, 12, 15 and 16 together:** 2 methods, 6 fields, 49 lines and 14 coupled types. That is little. `Advertise` with `Finish` and `Describe` moves out first, before plan 12 adds anything.
- **`RootScene`** has no room for a field. `Report` moves out first.
- **`RunMenuPanel`, `FoundationRunMenu` and `SaveService`** have no room for a field. A new page needs its own pane.

## Text keys in use

`exit.saving.title`, `exit.saving.note`, `exit.failed.title`, `exit.failed.last`, `exit.failed.none`, `exit.leave-unsaved`, `menu.leave.solo|host|guest.title|note|confirm`, `menu.leave.waiting.note`, `menu.quit.title`, `menu.quit.confirm`, `menu.quit.confirm-save`, `save.retry`, `session.return` and the ten `save.reason.*`.

## Deviations from Plan

- **The defeat in the row `exit` (U-37).** A loaded run takes no hit of a test. The row loads the save alone, leaves it, and lets two new runs with the setup `camp` fall.
- **The row `list` had to change.** The plan says that nothing in it changes. But it wanted an empty folder after a defeat, and the four runs that its menu entries start now leave an exit save each. It checks now that exactly these four files are there before the defeat, and that every hash is equal after it. The check is as exact as before.
- **A failed row pulls the next ones down.** `list` stopped on the Load screen, and the reset cannot leave that screen. So `saves`, `exit` and the end of the group failed too in that run. After the repair of `list` they passed without a change for it.
- **More files than the plan names:** `ExitObservation.cs`, `RunExitBench.cs` and `RunExitRoom.cs`. The last one joins a real host, a guest and the real saves for the LAN tests.
- **Small things:** the page Saving shows no line of keys, because no key does anything. `RunMenuModel.Follow` tells whether the page changed. `ShowLeave` takes `saves`. The check of the port moved from `battle.cjs` to `persistence-session.cjs`.

## Checks

All of these ran on the clean commit `e03990df`.

| Check | Result |
| --- | --- |
| Rows exit, battle, list, saves and `lan-checks.network.lifecycle` | PASS 5 of 5, 289 s. In seconds: 38.7, 64.9, 32.5, 31.4, 37.5 |
| `basic.strict-build`, `basic.repository`, `basic.headless` | PASS 3 of 3, 116 s |
| RunExit, RunMenuModel, OutcomeCard, SaveService, FoundationLanLifecycle and HubResourceRetention tests | 125 passed, 0 failed, 0 skipped |
| `persistence-drivers`, `survivors-drivers`, `runner` and `catalog` self-tests | 327 passed, 0 failed |

These ran before that commit:

| Check | Result |
| --- | --- |
| `edge-check.cjs 09`, just before the commit of task 4 | E007 and E008 are there. Edges of later plans are missing, so the tool itself still ends with an error |
| Task 1: six classes; `basic.headless` | 107 passed; PASS |
| Task 2: nine classes | 173 passed |
| Task 3: RunExit, RunMenuModel, FoundationLanLifecycle, HubResourceRetention tests; `basic.headless` | 71 passed; PASS |
| Task 3: `close-window` in an ExportRelease build | not in `KingdomZombies.dll`; it is in the debug one |
| The script of the packaged probe, read by Godot with `--check-only` | no error |

On the way the row `exit` failed five times. Four times the fault was in the driver: a helper that was not exported, a look into a file that the game still wrote, a judge that took the `Done` of the way out before, and a judge that counted the exit saves of other rows. Once it fell with `list`. No fault of the game was among them.

## What a later plan must know

- **`survivors.packaged` was changed and not run.** Its probe now waits for the menu, wants exactly one exit save, loads it with Load solo and leaves again. It needs an exported build, so 09-22 runs it for the first time.
- `T/gameplay-checks/rendered.cjs` waits up to 5 s until a picture shows no actor. That runner needs a window and was not run here.
- Plan 11 changes `RunFlow.Arrive` for New run and Load. It runs only after the old session is closed.
- A new way to leave a run must call `RunFlow.Leave`. Nothing else may close a session with a run in it.
- Two holds in a row: write the second `save.hold` while the first one still holds, and the second `save.go` only after the new `save.held`.
- While a save is held, read only the names in the folder. The game keeps the unfinished file open.
- `origin/dev` got one new commit during this plan (`e5131cc3`, ground textures and step sounds). It is not merged here.

## Not proven yet

- The packaged game (see above) and the two new pages as a picture.
- A real click on the cross of a window. The row sends the same notification and signal as the engine, without a window.
- A shutdown of the operating system while a run is open.
- The rows on Linux.

## Self-Check: PASSED

All 8 created files exist, the lists of files are those of the commits, all four commits are in the history of the branch, and every test in the table exists.
