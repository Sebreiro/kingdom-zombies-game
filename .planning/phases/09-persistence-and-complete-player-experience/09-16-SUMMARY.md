---
phase: 09-persistence-and-complete-player-experience
plan: "16"
subsystem: profile-settings-and-recovery
status: complete
tags: [profile-settings, recovery-line, open-run-record, kill-test, U-86, U-87, U-88, U-89]
requires: ["09-06: the main menu and the notes of the settings page", "09-08: RunExit and the held saves", "09-11: the locked form and SetupOpener.Recovery", "09-15: terminal.cjs for a named row"]
provides: [LocalSettingsFile with a shared source, LocalProfileService.Folder, OpenRunRecord, RunRecovery, RecoveryOffer, MenuRecoveryPane, StartScreen.Recovery, persistence.Recovery, persistence.headless.killed, "menu-navigation.cjs with the option recovery"]
affects: ["plan 17 finds verifyNearby ready for campaign.Targets", "plan 18 has room for 4 more coupled types in RunFlow", "plan 21 drives and captures the recovery line in a window", "plan 23 looks at the recovery line"]
tech-stack:
  added: []
  patterns: [a held file tells that a process still lives, a record that only an orderly end deletes, a late answer is dropped by its number]
key-files:
  created:
    - src/godot-game/game/foundation/automation/RecoveryObservation.cs
    - src/godot-game/game/foundation/menu/MenuRecoveryPane.cs
    - src/godot-game/game/foundation/saves/OpenRunRecord.cs
    - src/godot-game/game/foundation/saves/RecoveryOffer.cs
    - src/godot-game/game/foundation/saves/RunRecovery.cs
    - src/godot-game/tests/scenarios/persistence/killed.cjs
    - src/godot-game/tests/verification/OpenRunRecordTests.cs
    - src/godot-game/tests/verification/ProfileSettingsTests.cs
  modified:
    - .planning/phases/09-persistence-and-complete-player-experience/09-DECISIONS.md
    - .planning/phases/09-persistence-and-complete-player-experience/09-SCENARIOS.md
    - src/godot-game/game/foundation/Foundation.tscn
    - src/godot-game/game/foundation/FoundationInput.cs
    - src/godot-game/game/foundation/LocalSettingsFile.cs
    - src/godot-game/game/foundation/RootScene.cs
    - src/godot-game/game/foundation/automation/PersistenceObservation.cs
    - src/godot-game/game/foundation/controls/ControlBindingFile.cs
    - src/godot-game/game/foundation/controls/ControlSettings.cs
    - src/godot-game/game/foundation/menu/LocalProfileService.cs
    - src/godot-game/game/foundation/menu/MenuHomePane.cs
    - src/godot-game/game/foundation/menu/RunMenuCopy.cs
    - src/godot-game/game/foundation/menu/RunMenuObservation.cs
    - src/godot-game/game/foundation/setup/RunFlow.cs
    - src/godot-game/game/foundation/setup/RunTurn.cs
    - src/godot-game/game/foundation/setup/SetupVisit.cs
    - src/godot-game/game/foundation/setup/StartScreen.cs
    - src/godot-game/game/foundation/sound/SoundPreferenceFile.cs
    - src/godot-game/game/foundation/sound/SoundSettings.cs
    - src/godot-game/tests/scenarios/persistence-drivers.test.cjs
    - src/godot-game/tests/scenarios/persistence-headless.cjs
    - src/godot-game/tests/scenarios/persistence/list.cjs
    - src/godot-game/tests/scenarios/persistence/saves.cjs
    - src/godot-game/tests/verification/RunExitRoom.cs
    - src/godot-game/tests/verification/RunMenuModelTests.cs
    - src/godot-game/tests/verification/SetupVisitTests.cs
    - src/godot-game/tools/game-tests/catalog.json
    - src/godot-game/tools/game-tests/headless.cjs
    - src/godot-game/tools/gameplay-checks/menu-navigation.cjs
    - src/godot-game/tools/lan-checks/terminal.cjs
requirements: [DATA-04, UX-04, SAVE-04, SESSION-06]
requirements-completed: []
estimate:
  tokens: 110000
actuals:
  tokens: 34868
  tasks: 4
  commits: 4
plan_head_before: eabceb1bcbeee64555bbe76277b71993bf366d21
plan_head_after: 4b3314205e6380d7ea277b7902925da961c17ec1
metrics:
  duration: about 86 min
  completed: 2026-12-30
---

# Phase 9 Plan 16: Settings of each profile and the recovery line Summary

Each profile has its own volumes and keys, copied once from the files that all profiles shared. When the game was killed, the main menu names the run and offers its newest good save.

## What works now

- **Settings of a profile.** `preferences.json` and `controls.json` stand in the folder of the profile. The first use copies the two shared files byte for byte. After that the shared files are only read, so a player who updates finds the old volumes and keys in every profile.
- **Choosing a profile.** The next frame uses its volumes and keys. A volume that still waits for its half second goes to the old profile first. The Settings page and the Sound page name the profile.
- **Recovery line.** The game holds `open-run.json` in the folder of the profile while a run is open. Leave, Quit, a closed window, leaving without saving and a defeat delete it. After any other end the main menu says which run did not end normally, with the day of its newest good save. **Load last save** opens the locked form in the mode the run had. **Dismiss** takes the line away for good.
- **No line** after a run without a save (E-36), after an ordinary end, and after the start of any run.
- No protocol number, no save format and no `compatibility` value changed (D-06). `open-run.json` is a new local file with its own schema 1, and no save depends on it.

## Commits

| Task | Commit | Message |
| --- | --- | --- |
| 1 | `3a683f3f` | feat(09-16): volumes and keys for each profile |
| 2 | `21509e95` | fix(09-16): write a waiting volume before the profile changes |
| 3 | `3c0e4190` | feat(09-16): offer the last save after an abnormal end |
| 4 | `4b331420` | test(09-16): kill the game during a save |

## Checks

All of them ran on `4b331420`, the last commit with code.

| Check | Result | Time in s |
| --- | --- | --- |
| `basic.strict-build` | pass | not measured |
| `basic.repository` | pass | 34.8 |
| `basic.headless` | pass | 31.2 |
| `persistence.headless` in one call: battle, list, saves, exit, settings, killed | 6 of 6 pass | 68.4, 34.1, 32.0, 39.9, 34.7, 37.4 |
| `persistence.headless.lan.host` | pass | 17.3 |
| `persistence.headless.lan.loss` | pass | 50.0 |
| `campaign.headless.lan.outcomes` | pass | 39.9 |
| 18 unit test classes, with every touched one | 336 passed, 0 failed, 0 skipped | not measured |
| Node: `persistence-drivers`, `runner`, `catalog`, `navigation` | 144 passed, 0 failed, 0 skipped | not measured |

The node tests ran on the same files just before the commit.

The row `killed` took 35.7, 36.8 and 36.0 s alone and 37.4 s in the group. Its limit is 60 s: 1.4 times the slowest pass is 52.4 s.

**The tests can fail.** The tests of Task 3 ran first with an empty record, and 25 of them failed. The two switch tests, `Switch_ChangeStillWaits_GoesToTheOldProfile` and `Switch_OldFileRefuses_NewProfileIsRight`, both failed when the first `Save` in `SoundSettings.Restore` was taken out. It is back.

## Proof of the behaviors

| Behavior | Proof |
| --- | --- |
| Two profiles keep separate files (E-50) | `Phase09_E050_TwoProfiles_KeepSeparateFiles`, step 1 of the row `killed` |
| The shared files are copied once and only read | five `FirstUse_` tests, `SharedFolder_AChange_IsNotWritten`, `SHARED_PREFERENCES_ARE_ONLY_READ` in `basic.headless` |
| The buses get the new values exactly once | in `Switch_ChangeStillWaits_GoesToTheOldProfile`. There is no separate test with the name `Switch_Volumes_ReachTheBuses` |
| Every orderly end deletes the record | `Ends_AreAllOrderly` with 7 ways, `Ends_GuestOrFailedStart_TouchNoRecord`, steps 5 and 6 of the row |
| A kill during a save leaves the earlier saves equal | row `killed`, after half of the bytes and before the last move |
| A run without a save shows nothing (E-36) | `Phase09_E036_RunWithoutASave_ShowsNothing`, step 5 of the row |
| N-01 and N-02 | the judges `addresses` and `paths` in the row `killed` |

## Sizes

Lines, methods with constructors, instance fields, and coupled types from a temporary copy with a low limit, as in 09-05. The copy is deleted. The limits are 500 lines, 20 methods, 15 fields and 95 coupled types.

| Type | Lines | Methods | Fields | Coupled types | Before (lines / methods / coupled) |
| --- | --- | --- | --- | --- | --- |
| `RunFlow` | 448 | 18 | 10 | **91** | 434 / 18 / 87 |
| `RootScene` | 333 | 19 | 15 | 81 | 329 / 19 / 80 |
| `StartScreen` | 171 | 13 | 5 | 40 | 154 / 12 / 37 |
| `FoundationMenu` | 265 | 20 | 13 | 39 | 265 / 20 / 39 |
| `MenuHomePane` | 179 | 8 | 8 | 20 | not measured |
| `RunRecovery` | 130 | 9 | 4 | 16 | new |
| `MenuRecoveryPane` | 91 | 4 | 6 | 15 | new |

`RunFlow` got no field and no method. Its constructor is at the limit of 40 coupled types for a method, so `StartScreen` makes the recovery pane.

## Deviations from the plan

1. **The shared files are only read** (U-86). The plan leaves the old settings in use when a profile gives no folder. The next change would then go to the file of the profile that was left.
2. **`MenuHomePane` owns the new pane**, not `FoundationMenu`, which has 20 methods and stays untouched. The two buttons are entries like the others, so a press clears the message and ends what an earlier press waits for.
3. **Defeat goes through `RunTurn`.** It got an optional callback beside its call of `RunExit.Defeat`, because that call stands there and not in `RunFlow`.
4. **`SetupVisit.Back`** sends the focus to Load last save (U-88).
5. **`SavedDay`** instead of `Day` in the frame record (U-89).
6. **`killed.cjs` proves the focus with keys.** The record without a window has no name of the focused control. Enter opens the settings of a new run, and Down with Enter opens the Load screen. Only New solo run has both.
7. `list.cjs` exports `readRows` and `saves.cjs` exports `withShortDays` and `DayMs`, so the new row uses them.

`MenuProfilePane`, `RunMenuModel`, `RunMenuPanel` and `FoundationMenu` did not have to change. A chosen profile reaches `RunFlow` in the next frame.

**Changed older tests.** `SetupVisitTests.Back_ByOpener`: its last line now expects the button that was used, as the UI contract says. `RunMenuCopy_EveryPageAndRole_SaysWhatIsLost` got one more check. `RunExitRoom` can hold a `RunRecovery`. `headless.cjs` reads the files in the folder of the profile and keeps its expected values.

## Decisions

- **U-86:** the shared files are never written, and a profile without a folder uses them.
- **U-87:** only the way out and a defeat are normal ends. Everything else shows the line.
- **U-88:** Back leads to Load last save, a failed load to New solo run.
- **U-89:** the day is called `SavedDay` in the frame record.

No issue draft was written. No package was installed. Nothing in the code is a stub, and there is no new network surface.

## Who reads the two settings files

- In the game: `SoundPreferenceFile` and `ControlBindingFile`, both through `LocalSettingsFile`.
- In the tools: `headless.cjs` reads both files in the profile folder and writes the shared `preferences.json` before the start. `killed.cjs` writes the shared `preferences.json`.
- No window driver and no other scenario reads or writes them.

## What a later plan must know

- **Plan 17:** `verifyNearby` in `headless.cjs` waits for the inventory or for `campaign.Targets.Open`. In the second case it needs `Rows[0].Kind` to be `Camp` and `Focus` to be 0, and then presses Enter.
- **Plan 18:** `game/docs/README.md` still says that both files stand beside the profiles. Its check sum is stored elsewhere, so the text was left to plan 18, which owns it. `RunFlow` has room for 4 coupled types and 2 methods, and its constructor for none. Move a job out first.
- **Plan 21:** the nodes are `Menu/Recovery`, `/Text`, `/Load` and `/Dismiss`. `focusedControl` is only the last part of a name, so `Load` can be Load game or Load last save. `menu-navigation.cjs` takes `{recovery: true}` while the line shows.
- **Plan 22:** `open-run.json` and the two settings files stand in `<profiles>/<player ID>/`. A package test that keeps the profile folder keeps them.
- **Plan 23:** look at the line with a run name of 40 wide characters, which should take two lines.
- **Drivers:** `persistence.Recovery` is null or has `Run`, `SavedDay`, `Sequence` and `Hosted`. A process that a driver kills in an open run shows the line at its next start.

## Not proven yet

- Nobody has looked at the line in a window. Its place, its colors and a long name are only set in the scene. Plans 21 and 23 cover this.
- On Linux `FileShare.None` is only an advisory lock: it stops another copy of this game, but not another program. No Linux run was made here.
- A power cut was not tested. The record is flushed to the disk when the run opens, and the tests end the process.
- `requirements-completed` is empty, because plan 23 still judges DATA-04, UX-04, SAVE-04 and SESSION-06 as a whole.

## Self-Check: PASSED

All 8 created files are there, the 4 commits are in the branch, and every check of the table has a report with this result.
