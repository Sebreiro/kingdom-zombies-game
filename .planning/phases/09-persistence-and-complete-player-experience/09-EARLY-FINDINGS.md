# Phase 9: findings of the early review

Two reviewers read the code of plans 09-01 to 09-14 before the last plans began. Review A looked at the saves, the way out of a run and the Load screen. Review B looked at the LAN side, the menus and the joining. This page says what happens with each finding.

A finding with a commit is repaired. A finding with a plan is repaired in that plan. "Open for 09-22" means that the review at the end of the phase decides it.

## All findings

| ID | Priority | Finding | Where |
| --- | --- | --- | --- |
| A-01 | P1 | While a player without a survivor is connected, no save works | 09-14 Task 3, `c000e5c4` |
| A-02 | P2 | To look into an older save and leave deletes the newest exit save | Round 1, `f31258d1` |
| A-03 | P2 | An error that comes back in each step of the world locks the game, and the window cannot be closed | Round 1, `044ae392` |
| A-04 | P2 | A save with very many rows blocks the Load screen and then the main thread | Round 1, `d794fcc5` |
| A-05 | P3 | The X of the window is ignored while the game saves on the way to the menu | Round 1, `4b1e86fd` |
| A-06 | P3 | A disk that hangs keeps the player for ever | Open for 09-22 |
| A-07 | P3 | An old receipt can make every save fail after the stash grid shrinks. It needs a future format step | Open for 09-22 |
| A-08 | P3 | One file with the highest number ends all saves of a run | Round 1, `1359f444` |
| A-09 | P3 | Two open games can break each other's save | Open for 09-22 |
| A-10 | P3 | "Saved" can show before the new name is safe on the disk | Open for 09-22 |
| A-11 | P3 | A virus scanner that holds the new file for a moment makes the save fail | Open for 09-22 |
| A-12 | P3 | A dawn in the very first step after a load writes no autosave | Round 1, `0865e44a` |
| A-13 | P3 | A late answer of a load can replace the screen of another choice | Round 1, `29d473d6` |
| B-01 | P1 | Load game blames a good save when only the profile name is wrong | Round 2 |
| B-02 | P2 | Load hosted blames the save when the session file of this computer is wrong | Round 2 |
| B-03 | P2 | One repeating error in the world step makes the game impossible to close. It is the same as A-03 | Round 1, `044ae392` |
| B-04 | P2 | LAN discovery keeps the network adapters of the game start | Round 2 |
| B-05 | P3 | Between "ready" and the first world the LAN screen works on | 09-15 |
| B-06 | P3 | A lost join can show the defeat of an earlier run | Round 2, and 09-15 checks it |
| B-07 | P3 | After a failed or cancelled join the state line of the LAN list stands still | Round 2 |
| B-08 | P3 | After a failed join from the list the focus can stand on a dead button | 09-15 |
| B-09 | P3 | A guest waits for the whole time limit although the host is gone | 09-15 |
| B-10 | P3 | Some run names let no guest in | Round 2 |
| B-11 | P3 | A profile name of many-part emoji gives a default run name that is refused | Round 2 |
| B-12 | P3 | A guest that floods the host delays all others | Open for 09-22 |
| B-13 | P3 | A second judgement of a returning player can throw | Round 2 |
| B-14 | P3 | Adverts can hold long names and line breaks | Round 2 |
| B-15 | P3 | A session that has just ended still looks open for up to 3.5 s | Open for 09-22 |
| B-16 | P3 | "The host ended the session" is not true for a lost host (U-55) | 09-18 |

## Round 1

Each finding got a test first. All seven findings were right.

### A-02: a look into an older save keeps the newest exit save

- **Failed first:** five of the eight tests in `ExitSaveTests`, and one row of `SaveFileTests` for the new header field.
- **Repair:** an exit save goes only when the run has passed it. Day, night and the played time decide. The time is the new header field `elapsed`; a save without it loads as before (U-71). `Format`, `Compatibility` and the inner version are the same.
- **Cost:** each exit reads the old exit saves of its run. For a file of 1.2 MB with 100,000 rows the check of the header and the check sums took 1 ms.

### A-03 and B-03: an error of the world no longer locks the game

- **Failed first:** all six tests of the new `RunTurnTests`, run against the old order of a frame. They are Leave to the menu, Quit, the close of the window with a guest, a save that fails too, a manual save, and the telling of the error.
- **Repair:** the new class `RunTurn` has the order of a frame: the world, the defeat, the saves, the closing sessions, the way out. An error of the world waits until the others had their turn. The exit save has the last state that the world published. The game and the tests use the same class.
- **The error** still comes out of the frame, so it reaches the log and the tests. Each different error comes out once for each run, and a run tells at most 16 (U-72).
- **Not covered:** an error of a session that is already closing. It only says goodbye then and steps no world.

### A-04: a very large save loads in seconds

What a real run can reach was looked at first. Piles and corpses stay as long as something lies in them, and a dead zombie keeps its rows as long as its corpse does. So thousands of rows are real, and there is no new limit. The stash gets a new page only for a thing that fits on no other page, and it never loses one. So a real run has at most as many pages as things that were ever put there.

- **Failed first:** `Back_WhileASaveIsRead_Leaves` with the key and with the mouse, and the tests of the new `SaveSizeTests` with 40,000 dead and 50,000 people. The test with the piles was only measured on the old code, before it had its limit of 15 s. The test of the stash pages did not end in 400 s and was stopped.
- **Repair:** the checks of a load use sets and tables where they compared each row with each other one: loot, arrows, deaths, respawns, animals, job changes, orders, harvests, borrowed tools, searches, guards, people inside a building and containers inside containers. A thing that is larger than an empty page is refused at once, and no other search looks at more than one empty page. Escape and Back leave the Load screen while a save is read. They still wait while something is deleted.

| Work | Before | After |
| --- | --- | --- |
| Check of 100,000 piles | 43.8 s | 1.4 s |
| Opening of the same run, on the main thread | 42.4 s | 0.8 s |
| Check of 40,000 dead zombies with an arrow in each | 28.6 s | 2.0 s |
| Check of 50,000 people with a job change, a tool and a search | 152.3 s | 1.9 s |
| A thing too large for a page, 2,147,483,647 pages | stopped after 400 s | below 1 ms |

The times are from one computer and a debug build. In a second run right beside other work they were up to three times as long. The tests allow 15 s.

One old test said that Escape does nothing while a save is read. It now asks this of Enter, because the new rule is the opposite for Escape.

### A-05: the X of the window works while the game saves

- **Failed first:** the four cases of `Quit_WhileTheExitSaveRuns_EndsTheGameAfterIt`.
- **Repair:** Quit takes the place of the first target while the exit save runs. It is the same save. When it fails, the three choices show, and Leave without saving ends the game. A Quit that comes while the choices show changes nothing (U-15).
- `Ask_WhileOneIsOnItsWay_ChangesNothing` had the old rule for Quit. It has the new one now, and the rule for every other target is as before.

### A-08: a file with the last number does not end the saves

- **Failed first:** the last part of `Sequence_DamagedFile_StillCounts`, which had asked for the opposite, and `Dawn_BelowTheLastNumbers_KeepsTheNewOnes`.
- **Repair:** the next save takes the number after the highest one that has a free one behind it (U-73). No file is written over. An autosave with a higher number than the new one takes no place of a real autosave, so the new autosave always stays.

### A-12: a dawn right after a load has its autosave

- **Failed first:** `Step_FirstFrameAfterALoad_SavesItsDawn` with a save 5 ms before a dawn.
- **Repair:** the saves look at the day of a run before its first step. A run that was saved right at a dawn still writes no second one.

### A-13: a late answer replaces no other screen

- **Failed first:** `New_WhileASaveIsRead_KeepsTheNewForm` with a good and with a deleted save, and `Load_AskedAgainOrLeft_OnlyTheLastAnswerCounts`.
- **Repair:** a new run drops the answer of a load. Each entry of the main menu does it too, before it opens its screen: `MenuHomePane` has the new argument `drop` for it. After two requests only the last one opens a form.
- No screen asks for such a load yet. Plan 09-16 will, from the main menu. Its buttons must call `RunFlow.Load` like planned and need nothing more.
- **Not covered by a unit test:** the join screen and the settings, because the main menu needs the engine. They use the same close that the tests prove.

### Sizes

| Type | Lines | Methods | Fields | Coupled types |
| --- | --- | --- | --- | --- |
| `RunFlow` | 426 (432 before) | 18 | 10 (9 before) | 81 (80 before), limit 95 |
| `RootScene` (not changed) | 328 | 19 | 15 | 80 |
| `RunTurn` (new) | 90 | 5 | 6 | 13 |
| `RunExit` | 204 | 12 | 7 | 14 |
| `LoadModel` | 348 | 18 | 9 | 22 |
| `SaveService` | 359 | 18 | 15, none free | 36 |
| `SaveStore` | 363 | 19, one free | 4 | 35 |

Methods count constructors. The coupled types come from a temporary copy with a low limit. The copy is deleted.

### Checks

On the last code of this round, commit `91fd4f75`:

| Check | Result |
| --- | --- |
| `basic.strict-build`, `basic.repository`, `basic.headless` | PASS |
| `persistence.headless.battle`, `.list`, `.saves`, `.exit`, `.settings` | PASS |
| `persistence.headless.lan.compatibility`, `.lan.host`, `.lan.return`, `.lan.join` | PASS |
| `campaign.headless.defeat`, `campaign.headless.victory`, `campaign.headless.lan.outcomes` | PASS |
| 49 test classes of everything touched, with `SavedDaysTests`, `OldLayoutTests` and `OldLayoutItemTests` | 923 passed, 0 failed, 0 skipped, 80 s |

The 15 rows ran in one call: 15 of 15, 701 s, no row a second time. On `4dcf59ef`, after the change of the specification, six rows `asset-pipeline.data.*` passed too, and `asset-bindings.cjs --check` found 180 valid bindings. No later commit of this round changes the specification or the data.

No row ran with a window. The way out during an error is proven with the classes of the game but without the engine.

## Round 2

Nothing yet.
