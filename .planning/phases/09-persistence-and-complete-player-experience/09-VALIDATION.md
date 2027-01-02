---
phase: "09"
slug: "persistence-and-complete-player-experience"
# status lifecycle: draft (seeded by plan-phase) → validated (set by validate-phase §6)
status: approved
nyquist_compliant: true
wave_0_complete: true
created: "2026-12-29"
---

# Phase 09: Validation Strategy

This page says how the phase is tested while it is built. It follows [09-RESEARCH.md](09-RESEARCH.md#validation-architecture) and the plan list of [09-PLAN-OUTLINE.md](09-PLAN-OUTLINE.md). The rules for local tests are in the [local testing strategy](../../../docs/workflow/local-testing.md).

The creator's pace: a build after every plan, only the plan's own and directly affected tests, and one full run at the end. After a repair only the failed and the affected cases run again (U-07).

---

## Test Infrastructure

| Property | Value |
| --- | --- |
| **Framework** | xUnit v3 with Shouldly (Tier 1); Node drivers on the shared runner (Tier 2 without a window, Tier 3 with one) |
| **Config file** | `src/godot-game/tools/game-tests/catalog.json`, read by `catalog.cjs` in the same folder |
| **Quick run command** | Strict build, then the changed test classes, see "Commands" |
| **Full suite command** | `node src/godot-game/tools/game-tests/check.cjs --phase-end --phase 9 --review <review file>` |
| **Estimated runtime** | Strict build about 55 s; one class 3 to 10 s; all pure tests about 280 s; the one full pass 4 h 37 min |

### Commands

Every command that builds, tests or runs the game needs `KZ_GODOT=<path of the Godot console executable>` in front of it.

| Purpose | Command |
| --- | --- |
| Strict build | `node src/godot-game/tools/game-tests/check.cjs --case basic.strict-build` |
| Repository and links | `node src/godot-game/tools/game-tests/check.cjs --case basic.repository` |
| One test class | `eval "$(node src/godot-game/tools/workspace-paths.cjs --print-env sh)" && KZ_PROOF_ROOT="$PWD" dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Verification.Tests.dll --filter-class KingdomZombies.Verification.Tests.<Class> --no-ansi --progress off` |
| All pure tests | `node src/godot-game/tools/game-tests/check.cjs --case basic.pure` |
| Driver self-tests | `node --test <changed>.test.cjs` |
| One scenario | `node src/godot-game/tools/game-tests/check.cjs --case persistence.headless.<name>` |
| Bindings | `node src/godot-game/tools/verification/asset-bindings.cjs --check` |
| Edge census | `node src/godot-game/tools/game-tests/edge-check.cjs 09` |

---

## Sampling Rate

- **After every task:** strict build and the test classes of the task, at most 30 s of tests.
- **After every plan:** strict build, `basic.repository`, the plan's new and directly affected classes, and `node --test` for changed drivers. At most one headless row, when the plan completes that behavior.
- **After plans 02, 26, 25 and 18:** the bindings check too. The slow content rows run once, in plan 22.
- **In plan 22:** `--pr`, the edge census, the content rows, all headless groups, and pictures of every new screen.
- **In plan 23:** one full pass. Then only failed and affected rows, each with the commit it ran on.
- **During a run** nobody changes a file of the tree. The runner compares the tree before and after and refuses the run.
- **Max feedback latency:** about 90 s, strict build and one test class.

`basic.pure` used 257 of 360 s before the phase. Phase 9 may add about 30 s. Before the repair of the hosted checks it used 310.2 s, and in its last run 266.3 s. The limit stays. Tests share one saved run where they can.

---

## Requirement to Test Map

Every new class belongs to the plan that builds the behavior. The full map of the 37 criteria is in [09-RESEARCH-TESTS.md](09-RESEARCH-TESTS.md), section 2.2.

| Requirement | Unit tests | Game rows, with `persistence.` in front |
| --- | --- | --- |
| R1, R2 | `SaveStoreTests`, `SaveServiceTests` | `headless.saves`, `headless.lan.host` |
| R3 | `RunExitTests` | `headless.exit` |
| R4 | `LoadModelTests` | `headless.list`, `solo.screens` |
| R5, R7 | `SavedRunTests`, `FrozenConfigurationTests` | `headless.battle`, `headless.settings` |
| R6, R8 | `SaveFileTests`, `SaveConversionTests` | `headless.killed`, `headless.list` |
| R9, R10 | `RunSettingsTests`, `ConfigurationErrorTests` | `headless.settings` |
| R11 | `ConfigurationFieldTests`, `SessionSettingsTests` | none |
| R12, R15, R17 | LAN unit tests | `headless.lan.compatibility`, `headless.lan.host`, `lan.join` |
| R13, R14 | roster and succession tests | `headless.lan.join`, `headless.lan.return`, `lan.return` |
| R16 | `OpenRunRecordTests` | `headless.lan.loss`, `lan.loss` |
| R18, R19 | `DawnOnceTests`, map tests | `headless.lan.join` |
| R20 to R22 | model tests of each screen | `solo.play-on`, `solo.surfaces`, `solo.surfaces-large` |
| R23 | sound and control settings tests | `headless.list` |
| R24 | scan script, `CampCopyTests` | both surface rows |
| R25 | notice model tests | `lan.loss` |
| R26 | none | 29 hub rows |
| R27 | document checks | none |

N-01 is judged on 16 saves of eight rows without a window and one row in a window, N-02 on every text a guest shows. The counts stand in [09-RENDERED-EVIDENCE](09-RENDERED-EVIDENCE.md#edges-and-prohibitions).

## Per-Task Verification Map

Made from the plan files. The commands stand in the `<automated>` parts of each task; the number says how many there are. "plan" in the threat column means that the threats of the task stand only in the threat table of its plan.

"pass" in the last column has two parts. The summary of the plan is complete and its self-check passed. And the test classes and rows of the plan have their newest pass in [09-RENDERED-EVIDENCE](09-RENDERED-EVIDENCE.md). The commands of the older plans were not started again for this table.

| Task | Wave | What it does | Requirements of the plan | Threats | Kind of check | Commands | Status |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 09-01-1 | 1 | One present row starts its run through the new step | SAVE-01, SESSION-01 | plan | self-test, game rows | 2 | pass |
| 09-01-2 | 1 | All other places start the same way, and no launcher uses a real player's folder | SAVE-01, SESSION-01 | plan | self-test, script | 2 | pass |
| 09-01-3 | 1 | A run without a fixture can be stepped, a field can be filled, a process can be restarted | SAVE-01, SESSION-01 | plan | game rows, script, self-test | 4 | pass |
| 09-01-4 | 1 | The rows, the scenario page, the thin drivers and the two judges | SAVE-01, SESSION-01 | plan | self-test, game rows | 3 | pass |
| 09-02-1 | 1 | The session file from the specification to the field page | SAVE-06, DATA-01, DATA-02 | plan | data check, script | 4 | pass |
| 09-02-2 | 1 | Correct the sentences that would be false | SAVE-06, DATA-01, DATA-02 | plan | script, data check | 3 | pass |
| 09-02-3 | 1 | One release number, then the hash chain | SAVE-06, DATA-01, DATA-02 | plan | data check, game rows, script | 5 | pass |
| 09-03-1 | 2 | One moment of a run becomes bytes and opens again | SAVE-03, SAVE-06, WORLD-04 | plan | game rows, script | 2 | pass |
| 09-03-2 | 2 | All 17 files, typed session values and player links | SAVE-03, SAVE-06, WORLD-04 | plan | game rows, script | 2 | pass |
| 09-03-3 | 2 | A loaded host can act at once, also with another profile | SAVE-03, SAVE-06, WORLD-04 | plan | game rows, script | 2 | pass |
| 09-03-4 | 2 | The long proof | SAVE-03, SAVE-06, WORLD-04 | plan | game rows, script | 4 | pass |
| 09-26-1 | 2 | The texts of saving, from the script to the game | UX-07 | plan | script, game rows | 3 | pass |
| 09-26-2 | 2 | All other tables, forms for one and value kinds | UX-07 | plan | script, game rows, self-test | 4 | pass |
| 09-26-3 | 2 | Required keys, then the hash chain | UX-07 | plan | data check, game rows, script | 5 | pass |
| 09-04-1 | 3 | One save is written to a folder and read back as an equal run | SAVE-02, SAVE-04 | plan | game rows, script | 2 | pass |
| 09-04-2 | 3 | Every bad file has its reason, and no file can hurt the game | SAVE-02, SAVE-04 | plan | game rows, script | 2 | pass |
| 09-04-3 | 3 | The folder never loses a save | SAVE-02, SAVE-04 | plan | game rows, script | 2 | pass |
| 09-04-4 | 3 | Places of the game and the two stops for the kill test | SAVE-02, SAVE-04 | plan | game rows, script, build | 5 | pass |
| 09-05-1 | 4 | RunFlow takes over start, play and end, without a change of behavior | SAVE-01, WORLD-07, SESSION-04 | plan | game rows, script | 3 | pass |
| 09-05-2 | 4 | Save game writes a file while the world goes on | SAVE-01, WORLD-07, SESSION-04 | plan | game rows, script | 2 | pass |
| 09-05-3 | 4 | The state line, the refusal, the address of the host and the 640 px card | SAVE-01, WORLD-07, SESSION-04 | plan | game rows, script | 2 | pass |
| 09-05-4 | 4 | The persistence record, the shared menu path and the proof in the running game | SAVE-01, WORLD-07, SESSION-04 | plan | game rows, self-test, build | 4 | pass |
| 09-06-1 | 5 | Load game lists a save and Load solo goes on from it | SAVE-02, SAVE-03, UX-01 | plan | game rows, script | 3 | pass |
| 09-06-2 | 5 | The complete Load screen | SAVE-02, SAVE-03, UX-01 | plan | game rows, script | 2 | pass |
| 09-06-3 | 5 | Six menu entries, the Settings page, Load hosted and Load save after a defeat | SAVE-02, SAVE-03, UX-01 | plan | game rows, script, self-test | 3 | pass |
| 09-06-4 | 5 | The rows battle and list | SAVE-02, SAVE-03, UX-01 | plan | self-test, game rows | 4 | pass |
| 09-07-1 | 6 | A dawn writes a save and the screen says Autosaved | SAVE-01, SAVE-02, WORLD-04, WORLD-07 | plan | game rows, script | 3 | pass |
| 09-07-2 | 6 | The complete ledger and all places | SAVE-01, SAVE-02, WORLD-04, WORLD-07 | plan | game rows, script | 2 | pass |
| 09-07-3 | 6 | A failed save stays until it is dismissed, on every screen | SAVE-01, SAVE-02, WORLD-04, WORLD-07 | plan | game rows, script | 2 | pass |
| 09-07-4 | 6 | Dawn only once, and the row with five dawns | SAVE-01, SAVE-02, WORLD-04, WORLD-07 | plan | script, self-test, game rows | 5 | pass |
| 09-08-1 | 7 | Leave saves the run and then opens the menu | SAVE-01, SAVE-05, SESSION-06 | plan | game rows, script | 3 | pass |
| 09-08-2 | 7 | The three choices, the new texts and a defeat during the save | SAVE-01, SAVE-05, SESSION-06 | plan | game rows, script | 2 | pass |
| 09-08-3 | 7 | Quit and closing the window | SAVE-01, SAVE-05, SESSION-06 | plan | game rows, script, build | 3 | pass |
| 09-08-4 | 7 | The row exit and the packaged game | SAVE-01, SAVE-05, SESSION-06 | plan | self-test, game rows | 4 | pass. `survivors.packaged` ran first in 09-22 |
| 09-09-1 | 8 | A save of a made-up older format opens, and its file stays equal | SAVE-04, SAVE-07, SAVE-08 | plan | game rows, script | 2 | pass |
| 09-09-2 | 8 | The camp works on an old layout, and the player can take the old item out | SAVE-04, SAVE-07, SAVE-08 | plan | game rows, script | 3 | pass |
| 09-09-3 | 8 | A save that this game cannot understand is refused politely | SAVE-04, SAVE-07, SAVE-08 | plan | game rows, script | 2 | pass |
| 09-09-4 | 8 | The rule for later releases | SAVE-04, SAVE-07, SAVE-08 | plan | game rows, script | 2 | pass |
| 09-10-1 | 8 | One wrong value in time.json comes out with four parts | DATA-03 | plan | game rows, script | 2 | pass |
| 09-10-2 | 8 | The sweep, and an exact reason in every reader | DATA-03 | plan | game rows, script | 2 | pass |
| 09-10-3 | 8 | Missing, empty and too large files, and 30 minutes for day and night | DATA-03 | plan | game rows, script | 2 | pass |
| 09-10-4 | 8 | One readable example for each file, and the start of the game | DATA-03 | plan | game rows, script, data check | 5 | pass |
| 09-25-1 | 9 | run.json, the first file in which every field has an effect | DATA-01, DATA-02 | plan | game rows, script, data check | 3 | pass |
| 09-25-2 | 9 | The other 15 shared files | DATA-01, DATA-02 | plan | game rows, script, data check, self-test | 5 | pass |
| 09-25-3 | 9 | The game reads its two client files | DATA-01, DATA-02 | plan | game rows, script | 3 | pass |
| 09-25-4 | 9 | True purposes and ranges, then the hash chain | DATA-01, DATA-02 | plan | data check, script, game rows | 10 | pass |
| 09-11-1 | 10 | New solo run opens the screen, and start night 4 reaches the run | DATA-01, DATA-03, SAVE-06, SESSION-04, UX-01 | plan | game rows, script | 3 | pass |
| 09-11-2 | 10 | All six values: ranges, joint edits, rounding and exact errors | DATA-01, DATA-03, SAVE-06, SESSION-04, UX-01 | plan | game rows, script | 2 | pass |
| 09-11-3 | 10 | The complete screen, its errors and the locked form | DATA-01, DATA-03, SAVE-06, SESSION-04, UX-01 | plan | game rows, script | 2 | pass |
| 09-11-4 | 10 | Every driver goes through the screen, and the row settings runs | DATA-01, DATA-03, SAVE-06, SESSION-04, UX-01 | plan | self-test, game rows | 4 | pass |
| 09-12-1 | 11 | A guest with other content is refused by address and both sides name the content | SESSION-01, SESSION-04 | plan | game rows, script | 2 | pass |
| 09-12-2 | 11 | One typed reason replaces every reason text | SESSION-01, SESSION-04 | plan | game rows, script | 2 | pass |
| 09-12-3 | 11 | The LAN list, the address field and the limits of the session file | SESSION-01, SESSION-04 | T-09-58 | game rows, script | 2 | pass |
| 09-12-4 | 11 | Crafted guest requests change nothing, and both LAN rows run | SESSION-01, SESSION-04 | T-09-56 | game rows, script, self-test | 4 | pass |
| 09-13-1 | 12 | A guest leaves, comes back over the wire and has the same survivor | SESSION-05 | plan | game rows, script | 2 | pass |
| 09-13-2 | 12 | Dead, taken, the race of two players, and a save in between | SESSION-05 | T-09-62 | game rows, script | 2 | pass |
| 09-13-3 | 12 | A silent connection is replaced, a living one is not | SESSION-05 | T-09-62 | game rows, script | 2 | pass |
| 09-13-4 | 12 | The player reads what happened, and the row return runs | SESSION-05 | plan | game rows, script, self-test | 4 | pass |
| 09-14-1 | 13 | A guest joins a full camp, watches, and the next recruit becomes its survivor | SESSION-02, SESSION-03, WORLD-04, WORLD-06, UX-03 | plan | game rows, script | 2 | pass |
| 09-14-2 | 13 | The random choice, also for two joins in one moment | SESSION-02, SESSION-03, WORLD-04, WORLD-06, UX-03 | plan | game rows, script | 4 | pass |
| 09-14-3 | 13 | Save and load with a watcher, and the waiting card | SESSION-02, SESSION-03, WORLD-04, WORLD-06, UX-03 | plan | game rows, script | 2 | pass |
| 09-14-4 | 13 | Late join at dawn, one explored ground, nothing hidden, and the row join | SESSION-02, SESSION-03, WORLD-04, WORLD-06, UX-03 | plan | game rows, script, self-test | 4 | pass |
| 09-24-1 | 14 | A guest leaves and the two others read it | SESSION-02, SESSION-05 | T-09-116 | game rows, script | 2 | pass |
| 09-24-2 | 14 | Joined, lost and the silent host, and when nothing shows | SESSION-02, SESSION-05 | plan | game rows, script, self-test | 4 | pass |
| 09-24-3 | 14 | Number and name above each player's survivor | SESSION-02, SESSION-05 | T-09-116 | game rows, script | 2 | pass |
| 09-15-1 | 15 | The club in the guest's bag shows the damage of the host | SESSION-03, SESSION-06, SAVE-06 | plan | game rows, script | 4 | pass |
| 09-15-2 | 15 | All other readers follow the run, and wrong files never get in | SESSION-03, SESSION-06, SAVE-06 | plan | game rows, script | 2 | pass |
| 09-15-3 | 15 | The loading screen with name, status and Cancel | SESSION-03, SESSION-06, SAVE-06 | plan | game rows, script, self-test | 4 | pass |
| 09-15-4 | 15 | Every end is told once, and the row loss kills a real host | SESSION-03, SESSION-06, SAVE-06 | plan | script, self-test, game rows | 5 | pass |
| 09-16-1 | 16 | Two profiles keep their own volumes and keys | DATA-04, UX-04, SAVE-04, SESSION-06 | plan | game rows, script | 3 | pass |
| 09-16-2 | 16 | No change is lost at a switch, and the pages say whose settings they are | DATA-04, UX-04, SAVE-04, SESSION-06 | plan | game rows, script | 2 | pass |
| 09-16-3 | 16 | The record of an open run and the recovery line | DATA-04, UX-04, SAVE-04, SESSION-06 | plan | game rows, script | 2 | pass |
| 09-16-4 | 16 | The row killed: two kills during a write, and the way back | DATA-04, UX-04, SAVE-04, SESSION-06 | plan | self-test, game rows | 3 | pass |
| 09-17-1 | 17 | E at a rally beside a tower opens the list, and one row is used | UX-02 | plan | game rows, script | 2 | pass |
| 09-17-2 | 17 | Every rule of the list: order, ties, rows that go, rows that cannot be used | UX-02 | plan | game rows, script | 2 | pass |
| 09-17-3 | 17 | The hint and the prompt say what E does, and old tests check the new rule as exactly | UX-02 | plan | game rows, script | 3 | pass |
| 09-17-4 | 17 | Drivers name their target, and the assault row runs with the list | UX-02 | plan | self-test, game rows | 6 | pass |
| 09-18-1 | 18 | The scan finds a text in code, and one text of the run menu comes from the catalog | UX-07 | plan | self-test, script | 4 | pass |
| 09-18-2 | 18 | Every other text outside the inventory comes from the catalog, and no color reads words | UX-07 | plan | data check, script, game rows | 6 | pass |
| 09-18-3 | 18 | Names in every script through the fonts of the computer (issue 51) | UX-07 | plan | game rows, script | 4 | pass |
| 09-18-4 | 18 | The game guide, then fresh check sums of the content | UX-07 | plan | data check, script, game rows | 5 | pass |
| 09-19-1 | 19 | The inventory takes its texts from the catalog, first the page row of the stash, then all | UX-06, UX-07 | plan | script, self-test, game rows | 5 | pass |
| 09-19-2 | 19 | The night and the alarm stay readable above the run menu, and each warning is shown without sound | UX-06, UX-07 | plan | game rows, script | 2 | pass |
| 09-19-3 | 19 | Whole numbers for health and stamina, and no tooltip that repeats its button | UX-06, UX-07 | plan | game rows, script, self-test, data check | 4 | pass |
| 09-20-1 | 19 | One text row runs through the whole driver with a recorded session | ASSET-04 | plan | self-test | 1 | pass |
| 09-20-2 | 19 | The other 14 text and data rows | ASSET-04 | plan | self-test | 1 | pass |
| 09-20-3 | 19 | The seven sound rows and the seven mixed rows | ASSET-04 | plan | self-test | 1 | pass |
| 09-20-4 | 19 | The rows are required, in two groups that fit the limit | ASSET-04 | plan | self-test, game rows | 2 | pass |
| 09-21-1 | 20 | One screen of the main menu is seen, judged and turned into a row, at a chosen window size | UX-01, UX-02, UX-03, UX-05, UX-06, UX-07, WORLD-06, WORLD-07 | plan | game rows, script, self-test | 3 | pass |
| 09-21-2 | 20 | The rows for the screens and for the world that goes on | UX-01, UX-02, UX-03, UX-05, UX-06, UX-07, WORLD-06, WORLD-07 | plan | self-test | 1 | pass |
| 09-21-3 | 20 | The walk over all screens, at both sizes, with the longer texts | UX-01, UX-02, UX-03, UX-05, UX-06, UX-07, WORLD-06, WORLD-07 | plan | self-test | 1 | pass |
| 09-21-4 | 20 | The LAN rows, the catalog and the scenario page | UX-01, UX-02, UX-03, UX-05, UX-06, UX-07, WORLD-06, WORLD-07 | plan | self-test, game rows | 2 | pass |
| 09-22-1 | 21 | The newest dev and all quick checks on one commit | SAVE-06, SAVE-07, SAVE-08 | plan | script, game rows, build | 6 | pass. `--pr` ran last on `98a8c362`. Its four rows passed again later |
| 09-22-2 | 21 | Content rows and all headless groups | SAVE-06, SAVE-07, SAVE-08 | plan | game rows | 2 | pass |
| 09-22-3 | 21 | Orchestrator - review of the whole phase in rounds | SAVE-06, SAVE-07, SAVE-08 | plan | script | 1 | pass |
| 09-22-4 | 21 | Look at every new screen, then keep the first save for ever | SAVE-06, SAVE-07, SAVE-08 | plan | game rows, script | 4 | pass |
| 09-23-1 | 22 | Orchestrator - free space, the desktop, and the pictures of 22 | WORLD-04, WORLD-06, WORLD-07, SESSION-01, SESSION-02, SESSION-03, SESSION-04, SESSION-05, SESSION-06, SAVE-01, SAVE-02, SAVE-03, SAVE-04, SAVE-05, SAVE-06, SAVE-07, SAVE-08, DATA-01, DATA-02, DATA-03, DATA-04, UX-01, UX-02, UX-03, UX-04, UX-05, UX-06, UX-07, ASSET-04 | plan | script | 1 | done by the orchestrator. Free space and answers are not recorded here |
| 09-23-2 | 22 | The new window rows, one after another | WORLD-04, WORLD-06, WORLD-07, SESSION-01, SESSION-02, SESSION-03, SESSION-04, SESSION-05, SESSION-06, SAVE-01, SAVE-02, SAVE-03, SAVE-04, SAVE-05, SAVE-06, SAVE-07, SAVE-08, DATA-01, DATA-02, DATA-03, DATA-04, UX-01, UX-02, UX-03, UX-04, UX-05, UX-06, UX-07, ASSET-04 | plan | script | 1 | pass: 7 window rows and 29 hub rows, after repairs of scripts |
| 09-23-3 | 22 | The one full pass | WORLD-04, WORLD-06, WORLD-07, SESSION-01, SESSION-02, SESSION-03, SESSION-04, SESSION-05, SESSION-06, SAVE-01, SAVE-02, SAVE-03, SAVE-04, SAVE-05, SAVE-06, SAVE-07, SAVE-08, DATA-01, DATA-02, DATA-03, DATA-04, UX-01, UX-02, UX-03, UX-04, UX-05, UX-06, UX-07, ASSET-04 | plan | script | 1 | done. The full pass failed with 276 of 278 rows |
| 09-23-4 | 22 | Orchestrator - a decision for each red row | WORLD-04, WORLD-06, WORLD-07, SESSION-01, SESSION-02, SESSION-03, SESSION-04, SESSION-05, SESSION-06, SAVE-01, SAVE-02, SAVE-03, SAVE-04, SAVE-05, SAVE-06, SAVE-07, SAVE-08, DATA-01, DATA-02, DATA-03, DATA-04, UX-01, UX-02, UX-03, UX-04, UX-05, UX-06, UX-07, ASSET-04 | plan | script | 1 | pass: 278 rows, 0 open, no issue needed |
| 09-23-5 | 22 | Evidence, validation page, issues and cleanup | WORLD-04, WORLD-06, WORLD-07, SESSION-01, SESSION-02, SESSION-03, SESSION-04, SESSION-05, SESSION-06, SAVE-01, SAVE-02, SAVE-03, SAVE-04, SAVE-05, SAVE-06, SAVE-07, SAVE-08, DATA-01, DATA-02, DATA-03, DATA-04, UX-01, UX-02, UX-03, UX-04, UX-05, UX-06, UX-07, ASSET-04 | plan | script, game rows | 2 | pass: 29 requirements with a report. The comments at the issues are drafts |
| 09-23-6 | 22 | Orchestrator - verification, and the final state of pull request 61 | WORLD-04, WORLD-06, WORLD-07, SESSION-01, SESSION-02, SESSION-03, SESSION-04, SESSION-05, SESSION-06, SAVE-01, SAVE-02, SAVE-03, SAVE-04, SAVE-05, SAVE-06, SAVE-07, SAVE-08, DATA-01, DATA-02, DATA-03, DATA-04, UX-01, UX-02, UX-03, UX-04, UX-05, UX-06, UX-07, ASSET-04 | plan | script | 2 | open, the orchestrator does it |

---

## Wave 0 Requirements

- [x] The table `E001` to `E053` in `09-SPEC.md`, plan 02. `edge-check.cjs 09` finds 53 edges with one test each
- [x] One shared start step, a private folder in every launcher, `fixture-step` for a loaded run, text into fields, plan 01. Every row of the game uses them
- [x] Groups, impact tag, `09-SCENARIOS.md`, judges for N-01 and N-02 with a good and a bad sample, plan 01
- [x] Two stops inside a save write, plan 04. `persistence.headless.killed` uses both
- [x] Window size option and the new layers in the draw observer, plan 21. `persistence.solo.surfaces-large` runs at 1920x1080
- [x] One real save of the first format as a tracked file, plan 22. There are two: `first-format.kzsave` and `first-format-fight.kzsave`

---

## Manual-Only Verifications

| Behavior | Requirement | Why Manual | Test Instructions | State |
| --- | --- | --- | --- | --- |
| The three warnings are enough, retaliation stays silent | R25, U-03 | A creator decision that contradicts an older sentence | Mute the sound, open the inventory, destroy a portal and wait for the answer. Say if the silence is right | good, the creator on 2027-01-02 |
| Screens feel clear and calm to a player | UX-01, UX-05 | Taste cannot be measured | Start a run with changed values, save, leave, load, and join from a second computer | good, the creator on 2027-01-02 |

Everything else has automated checks. The run did not mark these two as passed. The creator did them, see [09-UAT](09-UAT.md).

---

## Validation Sign-Off

- [x] All tasks have `<automated>` verify or Wave 0 dependencies
- [x] Sampling continuity: no 3 consecutive tasks without automated verify
- [x] Wave 0 covers all MISSING references
- [x] No watch-mode flags
- [x] Feedback latency below 120 s for the quick run. The strict build took 72.9 s in run `0c1d255b`, and one test class takes 3 to 10 s
- [x] `nyquist_compliant: true` set in frontmatter

**Approval:** the creator reported on 2027-01-02 that all seven checks of a person are good
