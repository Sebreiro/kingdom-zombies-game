---
phase: 09-persistence-and-complete-player-experience
plan: "07"
subsystem: saves-client
status: complete
tags: [autosave, notices, run-menu, scenario-rows, frame-record]
requires: ["09-05: SaveService, SaveReport and RunMenuFacts", "09-06: the Load screen, fixture-hold and persistence-session.cjs", "09-04: SaveStore with the rule of three autosaves", "09-26: the texts save.*"]
provides: [the dawn rule in SaveService.Step, NoticeLedger, NoticeBand, NoticeFrame, NoticePanel, NoticePress, SaveNotices, RootScene.Notices, RootScene.MenuPage, RunMenuCopy.Failure, persistence.Notices, runMenu.SaveLine, persistence.headless.saves]
affects: ["plan 08 adds the exit save and the leave page", "plan 21 looks at the notices over each panel in a window", "plan 24 feeds the ledger with players and the host"]
tech-stack:
  added: []
  patterns: [one ledger without engine and clock decides what shows, the panel reads the edges of the drawn nodes so no other view moves, the line of the menu and the notice come from one object]
key-files:
  created:
    - src/godot-game/game/foundation/automation/NoticeObservation.cs
    - src/godot-game/game/foundation/notices/NoticeBand.cs
    - src/godot-game/game/foundation/notices/NoticeEntry.cs
    - src/godot-game/game/foundation/notices/NoticeFrame.cs
    - src/godot-game/game/foundation/notices/NoticeKind.cs
    - src/godot-game/game/foundation/notices/NoticeLedger.cs
    - src/godot-game/game/foundation/notices/NoticePanel.cs
    - src/godot-game/game/foundation/notices/NoticePlace.cs
    - src/godot-game/game/foundation/notices/NoticePress.cs
    - src/godot-game/game/foundation/notices/NoticeRow.cs
    - src/godot-game/game/foundation/notices/SaveNotices.cs
    - src/godot-game/tests/scenarios/persistence/saves.cjs
    - src/godot-game/tests/verification/DawnOnceTests.cs
    - src/godot-game/tests/verification/NoticeFrameTests.cs
    - src/godot-game/tests/verification/NoticeLedgerTests.cs
    - src/godot-game/tests/verification/SaveJobTests.cs
    - src/godot-game/tests/verification/SaveNoticesTests.cs
  modified:
    - src/godot-game/game/foundation/RootCampaign.cs
    - src/godot-game/game/foundation/RootScene.cs
    - src/godot-game/game/foundation/automation/PersistenceObservation.cs
    - src/godot-game/game/foundation/campaign/surfaces/OutcomeCard.cs
    - src/godot-game/game/foundation/campaign/surfaces/SurfaceContext.cs
    - src/godot-game/game/foundation/menu/FoundationRunMenu.cs
    - src/godot-game/game/foundation/menu/RunMenuCopy.cs
    - src/godot-game/game/foundation/menu/RunMenuObservation.cs
    - src/godot-game/game/foundation/menu/RunMenuPanel.cs
    - src/godot-game/game/foundation/saves/SaveService.cs
    - src/godot-game/game/foundation/setup/RunFlow.cs
    - src/godot-game/game/foundation/style/StyleDecor.cs
    - src/godot-game/tests/scenarios/persistence-drivers.test.cjs
    - src/godot-game/tests/scenarios/persistence-headless.cjs
    - src/godot-game/tests/verification/CampaignClockTests.cs
    - src/godot-game/tests/verification/RunMenuModelTests.cs
    - src/godot-game/tests/verification/SaveFileTests.cs
    - src/godot-game/tests/verification/SaveServiceBench.cs
    - src/godot-game/tests/verification/SaveServiceTests.cs
    - src/godot-game/tools/game-tests/catalog.json
    - .planning/phases/09-persistence-and-complete-player-experience/09-DECISIONS.md
    - .planning/phases/09-persistence-and-complete-player-experience/09-SCENARIOS.md
decisions:
  - "U-35: a notice takes room by its importance, a smaller one may use what a waiting one leaves free, and lost connections take turns"
  - "U-36: a failed save goes away with the run menu only when the main page of that menu was shown"
requirements-completed: []
coverage:
  - id: D1
    description: "Each dawn writes one autosave, three stay, and no manual save goes away"
    verification:
      - kind: integration
        ref: "persistence.headless.saves"
        status: pass
      - kind: unit
        ref: "DawnOnceTests, SaveServiceTests"
        status: pass
    human_judgment: false
  - id: D2
    description: "A load of a dawn save repeats nothing of that dawn"
    verification:
      - kind: unit
        ref: "DawnOnceTests, E040 and E041"
        status: pass
      - kind: integration
        ref: "persistence.headless.saves, the load at its end"
        status: pass
    human_judgment: false
  - id: D3
    description: "The clock goes on while a save is written, with an open menu and with a guest that fights"
    verification:
      - kind: integration
        ref: "persistence.headless.saves, the held save"
        status: pass
      - kind: unit
        ref: "DawnOnceTests, E045"
        status: pass
    human_judgment: false
  - id: D4
    description: "A failed save stays until it is dismissed, and the line of the run menu tells the same"
    verification:
      - kind: integration
        ref: "persistence.headless.saves, two failed autosaves"
        status: pass
      - kind: unit
        ref: "SaveNoticesTests"
        status: pass
    human_judgment: false
  - id: D5
    description: "The notices stand at the right place on each screen and cover nothing (UI 25)"
    verification:
      - kind: unit
        ref: "NoticeFrameTests, NoticeLedgerTests"
        status: pass
    human_judgment: true
    rationale: "The places are tested as numbers. Nobody has seen a picture; the rendered rows of 09-21 look at them."
metrics:
  duration: 62 min
  completed: 2026-12-29
actuals:
  tokens: 43700
  tasks: 4
  commits: 4
plan_head_before: c1b8ee3a15c2016c1e47f5912ab9ff0dae3022e6
plan_head_after: bef75336662e56c63a783650431700efb17d8de8
---

# Phase 9 Plan 07: Dawn autosaves and save notices Summary

**The run saves itself once at each dawn, keeps three of these saves and every manual one, and tells the player on each screen what happened. A failed save stays until the player dismisses it.**

`requirements-completed` is empty on purpose. The exit save, the run settings and the return of guests come in later plans.

## Commits

| Task | Commit | Subject |
| --- | --- | --- |
| 1 | `e3acb329` | feat(09-07): save the run at each dawn |
| 2 | `7efd8ad5` | feat(09-07): place notices on every screen |
| 3 | `f1c58b5c` | feat(09-07): keep a failed save on the screen |
| 4 | `bef75336` | test(09-07): prove one autosave for each dawn |

The tests of tasks 2 and 3 ran before the code: 40 of 42 and 11 of 15 failed. The plan names one commit for each task, so the history has no commit of its own for them. Task 4 tests what tasks 1 to 3 built, so its tests did not fail first. To see that they can fail, the dawn rule was broken once on purpose: a save in each frame. Then 15 of 29 tests failed. The rule was put back.

## What the row measured

The row changes `time.json` in its private copy: `daylightSeconds` 90, `nightSeconds` 30, `openingWaveFreeDays` 8, `firstScheduledNight` 9. It puts the old file back at its end, also after an error.

| Fact | Value |
| --- | --- |
| Time from Saving to the finished autosave | 37 to 54 ms, by the frame record |
| Time until the player reads Autosaved | 501 to 506 ms, because Saving stays for at least 500 ms |
| Run time between the start of the held save and its release | 21,781 ms |
| First frame after a dawn | 34 to 89 ms after it, and the file has exactly the time of that frame |
| Files after five dawns | autosaves 5, 6 and 7 and the manual saves 1 and 3, nothing else |
| Loaded autosave | day 6, 0 ms late, no new save in the next 1,000 ms |

These times come from a young run with few people. A save of a long run was not measured here.

## How the notices work

- `NoticeLedger` gets finished texts and the time of the call. It decides order, form, place and end. `NoticeFrame` gives the place and the area for a state of the screen. Both know no engine.
- `NoticePanel` reads the edges of the drawn nodes. `HudPaneCover` needed no change, and no other view moves or hides.
- The order of the children is run menu, notices, defeat screen. `SurfaceContext.KeepInFront` and `RunMenuPanel.Show` both keep it.
- A press that begins on Dismiss belongs to Dismiss until it ends. A drag that ends there still goes to the inventory, and the item returns to its place.

`brief` of `NoticeLedger.Add`, for 09-24:

| Kind | `brief` |
| --- | --- |
| `Lost`, `Joined`, `Left` | the name of the player, exactly as it stands in the text. Only this part is cut |
| `SaveFailed` | the short text without the reason. It shows in a row where the whole text does not fit |
| `HostSilent`, `Saving`, `Saved` | none. The text is never cut |

`HostSilent` ends only with `Remove`. `Lost` gets older only while it stands on the screen, so `Show` must run in each frame. `RootScene.Notices` is the ledger. A guest needs its own feeder, because `RunFlow` calls `SaveNotices.Follow` only with an `OpenRun`.

## Size and coupling

The limits are 500 lines, 20 methods, 15 fields and 95 coupled types. The coupled types come from a temporary copy with a low limit, as in 09-05. The copy is deleted.

| Type | Lines | Methods | Fields | Coupled types |
| --- | --- | --- | --- | --- |
| `RunFlow` | 392 | 16 | 9 | 76 |
| `RootScene` | 317 | 19 | 15 | 75 |
| `RootCampaign` | 184 | 8 | 11 | 51 |
| `SaveService` | 332 | 16 | 14 | 36 |
| `NoticePanel` | 329 | 16 | 8 | 60 |
| `FoundationRoot` | not changed | not changed | not changed | 82 |

- `RootScene` has no room for a field. `Report` moves out first.
- From `RunFlow`, `Advertise` with `Finish` and `Describe` moves out first.
- `SaveService` has room for one more field. The two values of the dawn rule could move out together.

## Deviations from Plan

- **Rule 1, E-40:** the plan wants no zombie that had to leave in the save of the dawn step. A step gives the order to go home at its end, and the walk begins in the next step. So the test wants no wave and every zombie on its way home in the save, and no zombie at all after ten more seconds of the loaded run.
- **`Follow` takes the page of the menu and not `menuOpen`** (U-36). `RootScene.MenuPage` gives it.
- **More types than the plan names:** `NoticeBand`, `NoticeEntry`, `NoticePress` and `NoticeObservation`. They keep `NoticeLedger` and `NoticePanel` small.
- **More test classes:** `SaveNoticesTests` and `NoticeFrameTests` hold what the plan puts into `NoticeLedgerTests` and `SaveServiceTests`. `SaveJobTests` took five old tests from `SaveServiceTests` without a change, because that class had reached its limits.
- **A renamed test:** `Save_SecondManual_IsBusy` is now `Phase09_E003_SaveWhileSaving_IsRefused`. Its checks are the same.
- **The frame record has `runMenu.SaveLine`,** the text under Save game. Without it no row could read this line.
- **The failure in the row is an autosave.** Two dawns fail, so one failure goes away with the menu and the other with a real click on Dismiss.

## Checks

| Check | Result |
| --- | --- |
| On `bef75336`: strict-build, repository | PASS 2 of 2, 84 s |
| On `bef75336`: DawnOnce, SaveService, SaveJob, SaveNotices, NoticeLedger, NoticeFrame, RunMenuModel, OutcomeCard, SaveFile and CampaignClock tests | 188 passed, 0 failed, 0 skipped, 8 s |
| On `bef75336`: `persistence-drivers.test.cjs` and `runner.test.cjs` | 51 passed, 0 failed, 23 s |
| On `bef75336`: `edge-check.cjs 09` | E003, E040, E041 and E045 are there. Edges of later plans are missing, so the tool itself still ends with an error |
| On `bef75336`: rows saves and battle | PASS 2 of 2, 164 s |
| Row `saves`, seconds | 31.9, 29.7, 32.1, 29.7; allowance 60 |
| Row `battle`, seconds | 65.2, 66.0; allowance 100 |
| Task 1: SaveService and SaveJob tests, row with one dawn | 30 passed; PASS, 71 s |
| Task 2: NoticeLedger and NoticeFrame tests | 42 passed |
| Task 3: the four classes of the plan with SaveNotices and NoticeFrame tests | 128 passed |

While the row was written it failed three times. The driver waited too long before a dawn, took a step that was too long for its own check, and took a turn of the survivor to the pointer for an action. No fault of the game was among them.

## What a later plan must know

- `SaveNotices` ignores exit saves. The page of 09-08 tells their result.
- `Scene.Reset()` clears the ledger at the end of a run. A notice that must live longer, for example about a lost host, needs another place.
- `ledger.Show` with the place `Hidden` drops every open notice. That is the defeat screen.
- A row that needs calm days can use the four values of `time.json` above.
- A driver that waits just before a dawn must wait first and step then, because the world goes on in real time.

## Not proven yet

- The look of the notices. Nobody has seen a picture (UI 25, rows of 09-21).
- A real click on Dismiss over the inventory, the map, the camp window and the run menu. The rule has a unit test. The row clicks it in play.
- The drag of an item that ends on Dismiss, in the running game.
- The row on Linux.

## Self-Check: PASSED

All 17 created files exist, and all four commits are in the history of the branch.
