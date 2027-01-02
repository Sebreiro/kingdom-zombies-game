---
phase: 09-persistence-and-complete-player-experience
plan: "20"
subsystem: inspection-hub-and-test-selection
status: complete
tags: [inspection-hub, asset-handoff, catalog, test-selection, ASSET-04]
requires: ["09-18: content-chain.cjs and the content of today", "survivors-inspection.cjs: close and reset of a hub session"]
provides: [persistence-inspection.cjs, persistence.inspection.data, persistence.inspection.audio, selected-tests.cjs, TEST_WITHOUT_ROW]
affects: ["plan 21 to 23: 29 new required window rows in two groups", "every later plan: a new test needs a row"]
tech-stack:
  added: []
  patterns: [the group of a handoff owner may be a function of the row ID, a guard names every test method without an active row]
key-files:
  created:
    - src/godot-game/tests/scenarios/persistence-inspection.cjs
    - src/godot-game/tests/scenarios/persistence-inspection.test.cjs
    - src/godot-game/tools/game-tests/selected-tests.cjs
    - src/godot-game/tools/game-tests/selected-tests.test.cjs
  modified:
    - src/godot-game/tools/asset-pipeline/native-observer.cjs
    - src/godot-game/tools/asset-pipeline/cases/hub.cjs
    - src/godot-game/tools/game-tests/catalog.cjs
    - src/godot-game/tools/game-tests/catalog.test.cjs
    - src/godot-game/tools/game-tests/basic.cjs
    - src/godot-game/tools/verification/check.cjs
    - src/godot-game/tests/verification/ (nine test classes)
    - docs/workflow/verification.md
decisions:
  - "U-121: the overflow rows check the end of the long line, not its text"
  - "U-122: the reader of the debugger packets takes a text up to the size of a packet"
  - "U-123: the step of H26 reads the status line of the sound page itself"
  - "U-124: every test method has a row, and a check says so"
  - "U-125: six runs of the map IDs instead of thirty-six"
requirements-completed: []
metrics:
  duration: about 55 min
  completed: 2026-12-31
actuals:
  tokens: 32438
  tasks: 4
  commits: 7
plan_head_before: a62ba6383c359d075643ecce84fce07e5634d86c
plan_head_after: 7720822c720b2e1edb89457b80c1861eafa2231a
---

# Phase 9 Plan 20: Hub rows of phase 9 and tests without a row Summary

**The 29 inspection hub rows of phase 9 have a driver and are required in two groups. 40 test methods that no run selected have a place now, and a check names every new one without a row.**

`requirements-completed` is empty on purpose. ASSET-04 needs the window runs of plan 23.

## Commits

| Commit | What |
| --- | --- |
| `ea0be85e` | Task 1: lifecycle and the first text row |
| `ae73c336` | Task 2: 7 text rows and 8 data rows |
| `6bc55415` | Task 3: the reader of the debugger packets takes long texts |
| `6e0f02ad` | Task 3: 7 sound rows and 7 mixed rows |
| `98bc49b0` | Task 4: owner 9 is active in two groups |
| `f327d981` | Extra task A: tests that no row selected, and the guard |
| `7720822c` | Extra task B: time of `basic.pure` |

## The 29 rows

Group `persistence.inspection.data`, 15 rows, budget 1,620,000 ms:

| Rows | Steps |
| --- | --- |
| `UIH.UI-TEXT-STATUS.` empty, loading, error, partial, zero-one-many | open `TXT-01`, choose the state |
| `UIH.UI-TEXT-STATUS.populated` | open `TXT-01`, another state, then this one |
| `UIH.UI-TEXT-STATUS.overflow` | open `TXT-01`, choose the state, go to the end of the line |
| `UIH.DATA-TEXT-INSPECTOR.` empty, loading, error, partial, zero-one-many, long-text | open `DT-01`, choose the state |
| `UIH.DATA-TEXT-INSPECTOR.` populated, overflow | as in the text rows |

Group `persistence.inspection.audio`, 14 rows, budget 2,570,000 ms:

| Row | Steps |
| --- | --- |
| `heldout.H19` | open `UI-25`, both ends of size and scale, then the two limits of `AU-01` |
| `heldout.H20` | open `UI-15`, show three targets with one name |
| `heldout.H22` | open `TXT-02`, English, longer texts, then the state `long-text` |
| `heldout.H23` | open `UI-20`, map, spectator, map again |
| `heldout.H24` | open `DT-01`, choose the first number with a limit, then open `AU-01` |
| `heldout.H25` | open `AU-21`, play a short sound, day, night, day, stop all; then `DT-24` with four changes of the sample |
| `heldout.H26` | open `AU-20`, mute, choose the retaliation warning, all four states at once, stop all |
| `UIH.AUDIO-AUDITION.empty` | search for a sound that does not exist |
| `UIH.AUDIO-AUDITION.loading` | open `AU-01`, press Recheck |
| `UIH.AUDIO-AUDITION.error` | open `AU-01` without its bank, then `AU-18` |
| `UIH.AUDIO-AUDITION.partial` | open `AU-16` without the second bank |
| `UIH.AUDIO-AUDITION.overflow` | open `AU-20`, scroll, choose the last route |
| `UIH.AUDIO-AUDITION.zero-one-many` | `AU-22`, `AU-18`, then no result |
| `UIH.AUDIO-AUDITION.long-text` | open `AU-01`, compare the details |

Both budgets are below the limit of 3,600,000 ms. No row says how something sounds. Every record of a row with a sound page holds `not judged here, phase 10`.

## Dry run without a window

All 29 recipes ran once against the real hub with Godot in headless mode. The input came from a small script inside a temporary copy of the project and not from Windows, and no picture was taken. This is no evidence for the rows. It shows that the paths, the texts and the order of the steps are right.

| | Data group | Audio group |
| --- | --- | --- |
| Result | 15 of 15 | 14 of 14 |
| Time | about 4 min | about 7 min |
| Traffic of the debugger (limit 256 MiB) | 62.7 MiB | 97.3 MiB |
| Largest packet (limit 1,048,576 bytes) | 903,792 | 990,192 |

The driver did not change after this run. The scripts of the dry run are not part of the repository, and its output is deleted.

## Extra task A: tests without a row

- 40 methods of eight classes were run by no active row. 36 run in `basic.pure` now: `DiscoveryAdaptersTests`, `DocumentPartsTests`, `LocalClockTests`, `RuleSourceTests` and ten methods of `FoundationLanServicesTests`. They open no socket and start no process.
- The four methods of `ComplexityRuleBuildTests`, `NamespaceRuleTests` and `StructureRuleBuildTests` build a copied project. They are cases of the verification group `rules`, whose floor is 369 now.
- All 40 passed in their first run. No game code changed.
- The other classes without a tier already have a row that names them. Nothing runs twice because of this change.
- `ContentInspectorTests` had two newer methods that the rows `hub.source` and `hub.lifecycle` did not list. These rows compare the whole list, so they could not pass. They came with pull request 64. The list is right now, and both rows passed.
- `basic.repository` fails with `TEST_WITHOUT_ROW` and the names. On the listing from before the change it named exactly the 40 methods.

## Extra task B: time of `basic.pure`

| | Tests | Seconds |
| --- | --- | --- |
| Noted after the merge (09-18) | | 326.8 |
| A run of 2026-12-30 on this PC that failed for other reasons | 5,769 | 257.2 |
| Last run of this plan | 5,896 | 250.7 |

The load of the PC changes these numbers by more than this task does. The same classes took about 6 % longer in one run of this plan than on the day before. What the task itself saves is 16 to 19 s: `MapIdTests` went from 23.8 s to between 4.9 and 7.4 s.

- **The task named the wrong class.** The eight tests of `DocumentationProjectTests` have no tier, so `basic.pure` never ran them. Seven are cases of the verification runner, which starts a process for each. One also runs in `basic.repository`. A shared evaluation saves nothing in `basic.pure`, so I did not change them.
- `MapIdTests` played 36 runs, one for each pair of place and name. Six runs play the same 36 pairs now. Two changes proved that the test can fail: a forbidden name turned all six cases red, and a turned check of the load turned them red too.
- The other nine slowest classes stay as they are. Preparing a run takes 4 to 30 ms. They spend their time on the play or on the measurement itself.

## Deviations from the plan

1. **[Rule 1] The reader of the debugger packets** refused every text above 64 KiB, so no row of `TXT-01` or `TXT-02` could run. It takes a text up to the packet limit of 1 MiB now (U-122, `6bc55415`). The file is outside the list of the plan.
2. **Overflow rows** check the end of the long line, because its text is larger than a packet (U-121).
3. **H26** reads the line `Status` in the step and not in a checkpoint, because the line holds the running time (U-123).
4. **Loading row:** the plan compares no more than the texts that stay the same. The name of the file that is read changes in each frame.
5. **H24** opens the menu of the fields with the keyboard. The menu has 3,514 entries, and reading it goes over the packet limit.

## Checks

| Check | Result |
| --- | --- |
| `node --test` of `catalog.test.cjs` and `persistence-inspection.test.cjs` | 125 pass, 0 fail |
| `selected-tests.test.cjs` | 3 pass |
| `basic.strict-build`, `basic.repository`, `basic.pure` in one run, report `144720ab` | pass; 64.8 s, 36.3 s, 250.7 s |
| `edge-check.cjs 09` | pass, 53 edges; it was red for six |
| The four new cases of the group `rules` | 4 of 4 |
| `asset-pipeline.hub.source`, `asset-pipeline.hub.lifecycle` | 2 of 2 |
| Wrong values put into the driver of the sound and mixed rows | red each time, then taken back |

Nothing below `src/godot-game/game/` or `core/` changed, so no headless row had to run again.

## Not proven

- No row ran in a window. The 29 rows are required and have no evidence yet.
- The whole verification group `rules` did not run, only its four new cases.

## What the first window run must check

The three assumptions of the plan held in the dry run and still need real keys and a real window:

1. Ctrl and End move a text that cannot be edited to its end.
2. `AU-21` offers a short sound beside its loop.
3. Both groups stay below 256 MiB of traffic.

Three more come from this plan:

4. Tab, Space, Down and Enter reach the menu of the fields in H24.
5. The long texts settle within the time of a step.
6. A click hits the page after it scrolled to a control, also at the scaling of the desktop.

## For the next plans

- **21 to 23:** run `--group persistence.inspection.data` and `--group persistence.inspection.audio`. The end of phase 9 selects 271 rows for the changes of the branch, 29 of them are these. The changed `native-observer.cjs` adds none, because the older hub rows were selected already.
- **Text catalog:** `TXT-02` has about 58 KB left until the packet limit. `LongTexts_OfTheTextPages_FitOnePacketOfTheDebugger` turns red first.
- **New tests:** a test without a tier, a group or a row fails `basic.repository`.
- The 15 release rows `A-nn` of phase 9 are still planned.

## Known Stubs

None.

## Self-Check: PASSED

The four new files exist, all seven commits are in the branch, and the tree has no other change.
