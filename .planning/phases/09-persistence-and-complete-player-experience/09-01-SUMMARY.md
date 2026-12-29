---
phase: 09-persistence-and-complete-player-experience
plan: "01"
subsystem: test-foundation
status: complete
tags: [scenarios, start-step, private-folders, fixture-step, restart, catalog, prohibitions]
requires: []
provides: [startRun, privateFolders, network.startGame, again, restart, lose, fill, savesOf, FoundationAutomation.WriteText, persistence.headless, persistence.headless.lan, addresses, paths, 09-SCENARIOS.md]
affects: ["every later plan of this phase that starts a run, turns a row on, or writes a save"]
tech-stack:
  added: []
  patterns: [one start step for all drivers, one file per row behind a thin driver, a judge with a good and a bad sample]
key-files:
  created:
    - src/godot-game/tools/lan-checks/run-start.cjs
    - src/godot-game/tools/lan-checks/run-start.test.cjs
    - src/godot-game/tests/scenarios/persistence-session.cjs
    - src/godot-game/tests/scenarios/persistence-headless.cjs
    - src/godot-game/tests/scenarios/persistence-headless-lan.cjs
    - src/godot-game/tests/scenarios/persistence-drivers.test.cjs
    - src/godot-game/tests/scenarios/persistence-prohibitions.cjs
    - src/godot-game/tests/scenarios/persistence-prohibitions.test.cjs
    - src/godot-game/tests/scenarios/persistence-prohibitions/addresses.good.json
    - src/godot-game/tests/scenarios/persistence-prohibitions/addresses.bad.json
    - src/godot-game/tests/scenarios/persistence-prohibitions/paths.good.json
    - src/godot-game/tests/scenarios/persistence-prohibitions/paths.bad.json
    - .planning/phases/09-persistence-and-complete-player-experience/09-SCENARIOS.md
  modified:
    - src/godot-game/game/foundation/session/FoundationFixtureEntry.cs
    - src/godot-game/game/foundation/automation/FoundationAutomation.cs
    - src/godot-game/tests/verification/CampaignFixtureTests.cs
    - src/godot-game/tools/lan-checks/network.cjs
    - src/godot-game/tools/lan-checks/scenarios.cjs
    - src/godot-game/tools/game-tests/headless.cjs
    - src/godot-game/tools/game-tests/basic.cjs
    - src/godot-game/tools/game-tests/catalog.json
    - src/godot-game/tools/game-tests/catalog.test.cjs
    - src/godot-game/tools/gameplay-checks/rendered.cjs
    - src/godot-game/tools/gameplay-checks/runner-fixture.cjs
    - src/godot-game/tests/scenarios/camp-headless.cjs
    - src/godot-game/tests/scenarios/survivors-headless.cjs
    - src/godot-game/tests/scenarios/survivors-rendered.cjs
    - src/godot-game/tests/scenarios/survivors-packaged.cjs
    - src/godot-game/tests/scenarios/survivors-drivers.test.cjs
decisions:
  - "09-01: every driver starts a run through startRun, which presses Setup/Start only when the settings are open and never tries twice"
  - "09-01: fixture-step works in each owned host or solo run without a fixture name; all other fixture actions still need the name"
  - "09-01: each row of the saves is a file of its own in tests/scenarios/persistence/, and its driver only lists the finished names"
requirements-completed: []
coverage:
  - id: D1
    description: "Every driver starts a run through one step, and each launcher gives the game private folders"
    verification:
      - kind: e2e
        ref: "check.cjs --case survivors.headless.start"
        status: pass
      - kind: unit
        ref: "src/godot-game/tools/lan-checks/run-start.test.cjs"
        status: pass
    human_judgment: false
  - id: D2
    description: "fixture-step moves an ordinary host or solo run, and a guest is still refused"
    verification:
      - kind: integration
        ref: "src/godot-game/tests/verification/CampaignFixtureTests.cs"
        status: pass
    human_judgment: false
  - id: D3
    description: "A row can restart a process on the same profile folder and write into a field; the kill step is proven by unit tests only"
    verification:
      - kind: unit
        ref: "src/godot-game/tests/scenarios/persistence-drivers.test.cjs"
        status: pass
      - kind: other
        ref: "probe of task 3 in a real headless process: PROBE start=2 step=1 text=1 restart=1"
        status: pass
    human_judgment: false
  - id: D4
    description: "11 planned rows with their drivers and procedures"
    verification:
      - kind: unit
        ref: "src/godot-game/tools/game-tests/catalog.test.cjs#PersistenceCatalog_HeadlessRows_MatchDriversAndContract"
        status: pass
    human_judgment: false
  - id: D5
    description: "Two judges find a network address in a save and a host path in a text for a guest"
    verification:
      - kind: unit
        ref: "src/godot-game/tests/scenarios/persistence-prohibitions.test.cjs"
        status: pass
    human_judgment: false
metrics:
  duration: 29min
  completed: 2026-12-29
actuals:
  tokens: 35300
  tasks: 4
  commits: 4
plan_head_before: b795ecb25ecd01c54166d0a877d8fd7710723bbf
plan_head_after: ba3990b45b0ea1a700ffe45d50f1d549b949d435
---

# Phase 9 Plan 01: Test foundation for saves and sessions Summary

**All drivers start a run through one step that is ready for the settings screen, a row can restart, kill and step an ordinary run, and 11 planned rows with two proven judges wait for the plans that build the saves.**

No player sees a change. SAVE-01 and SESSION-01 stand in the plan, but nothing is saved and no guest is refused yet, so `requirements-completed` is empty.

## Commits

| Task | Commit | Subject |
| --- | --- | --- |
| 1 | `e3d2b0f4` | test(09-01): start every run through one step |
| 2 | `aeaff201` | test(09-01): use the start step everywhere and keep test folders private |
| 3 | `9461d5bd` | feat(09-01): step a run without a fixture and restart a game in a row |
| 4 | `ba3990b4` | test(09-01): add the planned rows, the scenario page and two judges |

## The one real row before and after

`survivors.headless.start`, whole command measured from outside:

| When | Case | Group | Command | Result |
| --- | --- | --- | --- | --- |
| Before any change | 4.804 s | 20.7 s | 80.5 s | pass |
| After task 1 | 4.770 s | 20.5 s | 79.8 s | pass |
| After task 4, on `ba3990b4` | 4.842 s | 21.0 s | 82 s | pass |

The last run was needed because `run-start.cjs`, `network.cjs` and `survivors-headless.cjs` changed after task 1.

## The probe of task 3

`PROBE start=2 step=1 text=1 restart=1` (exit code 0, 22 s, no window). A real solo process started, `fixture-step` moved the host time by 1,125 ms in 263 ms of real time, `text` filled a field, and `restart` ended the process and started a second one on the same profile folder.

The probe passed on its third run. In the first run I had added a request for a missing field. The game refused it with `DRIVER_CONTROL Menu/NoSuchField`, and `restart` then failed because of that error in the log. So `restart` does not lose errors of an ended process. In the second run my own bound for the time was too tight. The probe was changed both times, the product code was not. The probe is deleted.

## Launchers and their kinds

`RunStart_EveryLauncher_HasPrivateFolders` holds this list. A new file that starts the game fails until it is classified.

| Kind | Files |
| --- | --- |
| debug, folders from `privateFolders` | `tools/lan-checks/network.cjs`, `tools/gameplay-checks/rendered.cjs` |
| release | `tools/asset-pipeline/export.cjs`, `tests/scenarios/survivors-packaged.cjs` |
| hub | `tools/asset-pipeline/scenarios.cjs` |
| no launch of its own | `tools/asset-pipeline/cases/export-portability.cjs`, `tools/asset-pipeline/check.cjs`, `tools/workspace-cleanup.cjs` |

`export-portability.cjs` starts the package only through `portable` of `export.cjs`. `check.cjs` reads the project folder of an import command. `workspace-cleanup.cjs` has an option `--path` of its own.

## First real run of each changed driver

A driver that never ran is not proven. Only the first two lines ran in this plan.

| Driver | First real run with the new step |
| --- | --- |
| `survivors-headless.cjs`, `network.startGame` | done, `survivors.headless.start` |
| `persistence-session.cjs`, `fixture-step` without a name, `text` without a window | done, the probe. `lose` has run only with stand-ins in its unit tests, it has not killed a real process yet. Its first real run is plan 15 or 16, `lan.loss` or `killed` |
| `text` with a window | plan 22, the picture script |
| `Setup/Start` in `startRun`, `before` | plan 11, `persistence.headless.settings` |
| `camp-headless.cjs` | plan 06 if `persistence.headless.battle` enters through it, else plan 17, `camp.headless.walls` |
| `headless.cjs` | plan 05, `basic.headless`, and again with the settings in plan 11 |
| Rows of `network.cjs`, `survivors-packaged.cjs` | plan 22, `lan-checks.network` and `survivors.packaged` |
| `scenarios.cjs`, `survivors-rendered.cjs`, `gameplay-checks/rendered.cjs` | plan 23, they need a window |
| `persistence-headless.cjs`, `persistence-headless-lan.cjs` | plan 06 and plan 12, with their first rows. Both have no case yet |

`terminal-fixture.cjs` and `camp-solo.cjs` are unchanged. They only look whether the main menu shows and press nothing, and `Menu/Start` keeps its name.

## Checks

| Check | Result |
| --- | --- |
| `basic.strict-build`, at the end | pass, 56 s |
| `basic.repository`, at the end | pass, 121 s |
| `CampaignFixtureTests`, at the end | 55 of 55, 7.4 s |
| The changed `*.test.cjs` files with those of the runner and the drivers, at the end | 1,167 of 1,167 |
| `runner-fixture.cjs scenario-diagnostics`, at the end | exit code 0 |
| Release build, task 3 | 0 warnings, 0 errors. `DRIVER_CONTROL`, `WriteText` and `fixture-step` are not in the release DLL |
| `check.cjs --case persistence.headless.battle` | refused with `SELECTION_PLANNED`, as wanted |
| Four samples through `GSD_PROHIB_SUBJECT` | both good ones pass, both bad ones fail with the answer in their note |
| `git diff` of `catalog.json` | only new lines, apart from the two lists of groups |

RED and GREEN of task 3: three new C# tests ran on the old code and failed on their own assertion (55 total, 3 failed), then passed. The classifier first answered `no_target_test_failure`, because the xunit report uses full names. I corrected only the test name in the record, not the report, and it then answered `RED_EVIDENCE_OK` for all three.

For `startRun` I broke the code in eight ways, one at a time, and each time the matching test failed. The launcher test failed as wanted for a launcher without private folders and for an unknown new launcher.

## Deviations from the plan

None changes what the plan asks for.

- `enter` of `survivors-headless.cjs` is now also exported in `helpers`, so that the row files of later plans can start a run through it. No committed file uses the export yet.
- `FixtureHits_RunWithoutAFixture_AreRefused` takes one accepted step first. Without it the test would pass on the old code and prove nothing.
- Two faults of my own tests in task 4 were corrected before the commit: `::` alone is a real IPv6 address, so it is no harmless text, and a budget of 58 minutes and its extras is still below the limit of an hour.

## Decisions taken without the creator

All are small, so `09-DECISIONS.md` has no new entry. The last one is still U-26.

- `restart` also fails on a native error in the output of the ended process.
- `export-portability.cjs` counts as a file without a launch of its own.
- Both persistence drivers share one small function `build`, so the budget and the case list follow one rule.
- `addresses` reads a document inside a save as text. It searches the text for addresses, but does not judge the field names in it.

## For later plans

- **Turning a row on** takes three changes: the file `tests/scenarios/persistence/<name>.cjs` with `run(state, context)` and `allowanceMs`, the name in `active` of its driver, and the removed `status` in the catalog. Write the measured seconds on the scenario page.
- **Documents in a save must stay text.** `session-save.json` has fields such as `addresses` and `gameplayDependsOnAddress`. As parsed objects in the save they would break the rule `addresses`.
- **IDs with two colons in a row** can look like an IPv6 address, for example `a::b`. One colon is fine.
- **After `lose`** start the role with `again`. `enter` and `launch` cannot use the old folder. `terminal.cjs` accepts a kill only from a case that it names.
- **A release build changes `src/godot-game/game/packages.lock.json`.** Put it back with `git checkout -- src/godot-game/game/packages.lock.json` before a commit.
- **`KZ_GODOT`** must be set for `runner.test.cjs`, else two of its tests fail.

## Not proven yet

- `Setup/Start` and `before` have run only against test records, because the settings screen does not exist.
- `lose` has not killed a real game process.
- The window drivers, the packaged driver and the network rows have not run with the new step.
- The judges have seen only samples written by hand. Plan 04 gives the first real save, plan 12 the first text of a guest.

## Self-Check: PASSED

All files of the front matter exist, and all four commits are ancestors of `HEAD`.
