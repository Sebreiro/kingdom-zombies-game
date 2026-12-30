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
| B-01 | P1 | Load game blames a good save when only the profile name is wrong | Round 2, `508326ad` |
| B-02 | P2 | Load hosted blames the save when the session file of this computer is wrong | Round 2, `d8484756` |
| B-03 | P2 | One repeating error in the world step makes the game impossible to close. It is the same as A-03 | Round 1, `044ae392` |
| B-04 | P2 | LAN discovery keeps the network adapters of the game start | Round 2, `0e310e2a` |
| B-05 | P3 | Between "ready" and the first world the LAN screen works on | 09-15 |
| B-06 | P3 | A lost join can show the defeat of an earlier run | Round 2, `0e3f28dc`, and 09-15 checks it |
| B-07 | P3 | After a failed or cancelled join the state line of the LAN list stands still | Round 2, `46c36787` |
| B-08 | P3 | After a failed join from the list the focus can stand on a dead button | 09-15 |
| B-09 | P3 | A guest waits for the whole time limit although the host is gone | 09-15 |
| B-10 | P3 | Some run names let no guest in | Round 2, `e77cfee3` |
| B-11 | P3 | A profile name of many-part emoji gives a default run name that is refused | Round 2, `d928eb1b` |
| B-12 | P3 | A guest that floods the host delays all others | Open for 09-22 |
| B-13 | P3 | A second judgement of a returning player can throw | Round 2, `6d3d6ad2` |
| B-14 | P3 | Adverts can hold long names and line breaks | Round 2, `922813ee` |
| B-15 | P3 | A session that has just ended still looks open for up to 3.5 s | Open for 09-22 |
| B-16 | P3 | "The host ended the session" is not true for a lost host (U-55) | 09-18 |
| C-01 | P2 | A session that fails while it closes locks the way out. It was found while Round 1 was read | Round 2, `297baf4c` |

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

Each finding got a test first. All ten findings were right, and two of them were worse than written.

### B-01: Load game asks for the profile name

- **Failed first:** two cases of the new theory `Start_LockedFailsOutsideTheSave_KeepsTheForm` in `SetupVisitTests`, and the new step `emptyName` of `persistence.headless.settings`. The game stood on the Load screen and called a good save changed.
- **Repair:** Load game takes the profile name first, like New run and Join do. With an empty name the menu stays, and the player reads why. A later start blames the save only when the save itself cannot be opened. Every other error stays on the form.
- `RunFlow.Load` asks for the name too, unless the Load screen calls it. So the buttons of plan 09-16 have this already.

### B-02: a wrong session file is named

- **Failed first:** `Start_LockedHostWithAWrongSessionFile_NamesTheFile`. The step `brokenSession` of the settings row came with the repair and was not seen to fail.
- **Repair:** the form shows the four parts that it has for its own files: file, field, value and reason. The save stays in the list and is not called changed. No new text was needed.

### B-06: no defeat of an earlier run

- **Failed first:** both cases of `Enter_AfterADefeat_ForgetsItsDay` in `OutcomeCardTests`: "The camp fell on day 5".
- **Repair:** `DefeatDay` moved from the menu to `FoundationRuntimeState`. The new method `Enter` clears it together with the last end, and both a new run and a join call it. Code that read `Menu.DefeatDay` reads `Runtime.DefeatDay` now.

### B-07: the line about the search follows the list

- **Failed first:** the new part of the menu check in `lan-checks.network.discovery-profile`, with the menu as it was before. It stood still after a cancelled attempt. An earlier red of the same check does not count, because the check itself was wrong then.
- **Repair:** the line is always written when no attempt runs. The reason of the attempt has its own line and stays.

### B-10: every run name lets guests in

- **Failed first:** the three cases of `SessionName_NothingOfItFits_GivesTheHostLabel` and `SessionName_HostLabelDoesNotFitEither_IsStillReadable`.
- **Repair:** when nothing of the name fits a message, the name of the host stands there. When that is one endless letter too, a part of this letter does.

### B-11: the first name keeps both limits

- **Failed first:** `Name_DefaultOfLongLetters_FitsBothLimits` with 40 families.
- **Repair:** the name of the profile is cut between two letters until the whole has at most 40 letters and 256 units. A profile name whose first letter alone is too long leaves only the rest of the name, for example "'s camp".

### B-13: a refused greeting is judged once

- **Failed first:** `Return_RefusedAndThenSilentAgain_IsNotJudgedTwice`. The host threw an `ArgumentException`.
- **Repair:** a refusal ends the wait of a greeting, and a later outcome replaces an older one. The player gets in with a new attempt.

### B-14: names from the network stay in their line

- **Failed first:** `Advert_ControlCharactersInAName_AreDropped`, `Advert_EveryOwnName_IsHeard`, and the check of the menu with a name of 1,024 letters in words, which covered the buttons.
- **Repair:** an advert with a control character, or a line or paragraph separator, in a name is dropped. The host cleans its own names, so no good run vanishes from the list (U-76). The line about the chosen session has at most four lines and also breaks inside a very long word.

### B-04: the LAN search finds networks that come later

- **Failed first:** nine cases of the new `DiscoveryAdaptersTests`, run against the old order behind the new seam. Only the case without any network at the start passed, because the old code tried again in each frame.
- **Repair:** Refresh begins again with the adapters of this moment. A hosted run looks at its start and every five seconds (U-75). An adapter that fails stops no other, and one that could not join is tried again at each look. The next time of an advert is set before the send, so a failed send waits a second.
- **Cost:** reading six adapters took 140 ms in the middle, 340 ms the first time and 660 ms at most, in 40 reads on one computer. It runs on another thread, and before it held up the first frame of the menu.
- **Seam:** `LanDiscoveryService` takes the list of adapters, the socket and the way to run beside the main thread as arguments. No new test uses an adapter of the computer.
- **Not covered:** a real cable or a real adapter that comes and goes. A guest that stays on the LAN screen looks only with Refresh or when the screen opens again.

### C-01: a session that fails while it closes

The orchestrator found it while reading Round 1. It was right and worse than written. An error of the connection came before the time limit was looked at, so the session never counted as closed. And a farewell that could not be sent left a session that was neither closing nor closed, so even Leave to the menu never ended.

- **Failed first:** the two cases of `Step_ClosingFailsInEachFrame_ThePlayerArrives` and `Step_OldSessionFails_TheNextRunsCanBeLeft` in `RunTurnTests`.
- **Repair:** the farewell goes to every guest although one fails, and the time limits always count: 1.5 s for a host and 0.25 s for a guest. The errors of closing sessions wait until the others had their turn. Each comes out once for each session, at most 16, and several different ones in one frame come out as one error that holds them all (U-74).
- **The test:** its broken frame asks for more time than a clock can hold. That is an error only after the first good frame of a run, so each run of the test has one.
- **Not covered:** an error of the save service itself. A save that never gives an answer still keeps the player, which is A-06.

### Notes for later plans

- `Menu.DefeatDay` is `Runtime.DefeatDay` now. A run or a join begins with `Runtime.Enter`.
- `FoundationMenu` has 20 methods, so none is free.
- The name of a run for a message or a list comes from `JoinedState.NameOf`.
- An error of a closing session goes through `FoundationRuntimeState.Guard` and comes out in `RunTurn.Raise`.
- No older test had to change its meaning. No new text was needed.

### Sizes

| Type | Lines | Methods | Fields | Coupled types |
| --- | --- | --- | --- | --- |
| `RunFlow` | 429 (426 before) | 18 | 10 | 81, limit 95 |
| `RootScene` (not changed) | 328 | 19 | 15 | 80 |
| `RunTurn` | 75 (90 before) | 4 | 5 | 20 |
| `FoundationRuntimeState` | 124 | 8 | 2 | 10 |
| `FoundationConnectionLifetime` | 315 | 12 | 12 | 39 |
| `FoundationHostAdmission` | 371 | 15 | 3 | 32 |
| `FoundationMenu` | 275 | 20, none free | 13 | 39 |
| `SetupModel` | 354 | 19, one free | 7 | 29 |
| `SetupForm` | 222 | 18 | 6 | 39 |
| `LanDiscoveryService` | 156 | 7 | 8 | 29 |
| `DiscoveryLine` (new) | 159 | 9 | 10 | 19 |
| `FoundationNativeRegression` | 463, limit 500 | 16 | 0 | 87 |

Methods count constructors, and fields count constants. A small script counted both, so a number can be off by one. The coupled types come from a temporary copy with a low limit.

### Checks

On the last code of this round, commit `0e310e2a`:

| Check | Result |
| --- | --- |
| `basic.strict-build`, `basic.repository`, `basic.headless` | PASS |
| `persistence.headless.battle`, `.list`, `.saves`, `.exit`, `.settings` | PASS |
| `persistence.headless.lan.compatibility`, `.lan.host`, `.lan.return`, `.lan.join` | PASS |
| `campaign.headless.lan.start`, `campaign.headless.lan.outcomes` | PASS |
| `camp.headless.lan.spectator`, `survivors.headless.lan-privacy` | PASS |
| `lan-checks.network.discovery-profile` | PASS |
| 48 test classes of everything touched, with `SavedDaysTests`, `OldLayoutTests` and `OldLayoutItemTests` | 890 passed, 0 failed, 0 skipped, 90 s |

The 17 rows ran in one call: 17 of 17, 831 s, no row a second time. `persistence.headless.killed` and `persistence.headless.lan.loss` are planned and did not run. No row ran with a window. No test took a real network adapter away.

## The stall of the connection

Work between plans 09-24 and 09-15. A guest got no state from its host for 2 to 5 s although both programs ran. The decision is U-78.

### Cause

Godot sends through ENet, and ENet has a packet throttle from 32 down to 0. A receipt that takes clearly longer than in the calm time before lowers it by 2. At zero, ENet throws away 31 of 32 unreliable messages, and all states are such messages. ENet takes a new measure of the calm time only every 5 s. So some slow frames on one side are enough: the receipts are late, the throttle falls to zero, and it stays there until the next measure. Reliable messages go on in this time, but only one in a round trip.

A world that does not fit in one message had a second fault. It came in reliable parts. A guest stands for 1.4 to 3.6 s while it builds its world after joining. ENet repeats a lost reliable message after the round trip plus four times its variance, and this standstill makes both large, up to 3.8 s. Everything behind the lost part waited.

### Proof

The measure is the longest time in which a guest drew the same state, less its own longest frame. Host and three guests ran without a window. In each pair only the throttle differs.

| Situation | Throttle as before | Throttle kept open |
| --- | --- | --- |
| The host needs 70 ms for each frame, 10 s long | 1856 ms, throttle 0, and 101 other messages came in this time | 140 ms |
| All four programs on two busy cores | 1346 ms, throttle 0 | 251 ms |

| Idea | Result |
| --- | --- |
| A lost reliable part blocks the only channel | Not for a single state, which has its own channel in Godot. True for a large world |
| The throttle falls and states are thrown away | The cause |
| A state larger than one packet goes as reliable parts | No. Godot sets the flag for unreliable parts, and the host sent more states than came, with no repeat |
| The game holds the messages back | No. The guest asked for messages hundreds of times in the gap, and none was waiting |

### Repair

- Both sides keep the throttle open for each connection.
- The host has a pace of its own: a quarter of the round trip for each message of the last state, 250 ms at most. Without it a weak link broke down (3.9 s, second table).
- The parts of a large world are not reliable any more. The guest confirms each whole world with the known message `ack`. When none is confirmed for 250 ms and four worlds, the same world comes again.
- A guest that just came in and builds its world gets a state only each 250 ms until its first sign of life. Its buffer has room then for the reliable messages.
- The protocol stays at 9.

The longest time without a new state for any of the three guests, in ms. A relay between the programs made the links.

| Situation | Before | Only the throttle | Repair |
| --- | --- | --- | --- |
| Slow host | 1856 | 140 | 166 |
| Two busy cores | 1346 | 251 | 177 |
| Wi-Fi, 1 % loss, 4 to 30 ms | 202 | 58 | 222 |
| 5 % loss | 99 and 1317 | 357 | 186 |
| 300 KiB/s for three guests | 6377 | 3947 | 301 |
| Large world, no loss | 752 | 1126 | 179 |
| Large world, 5 % loss, 4 runs each | 4899, 6728, 4199, 3792 | not measured | 242, 237, 588, 290 |
| Large world, 300 KiB/s | 7029 and 8467 | not measured | 420 |

Before the repair the notice of a silent host stood during play in every run with a large world on a weak link. After it there was none. On a good Wi-Fi there is no real difference.

Reliable messages, such as the own figures and the answers to actions, got better too, but not to the end. With a large world and 5 % loss one needed up to 7.1 s before and up to 0.7 s after, once all guests were in for 4 s. In the first 6 s after joining a guest still got none of them for up to 2.3 s. Before it was 4.5 s.

The two rows on a calm PC, without the help in the drivers. The numbers are the longest time without a new state for guest 1, 2 and 3, in ms. "Before" was measured in a copy of the old code, and "after" in the rows themselves.

| Row | Before | After |
| --- | --- | --- |
| `campaign.headless.lan.waves` | 9 runs: 303/303/303, 92/95/92, 266/261/260, 236/104/236, 90/142/84, 85/84/83, 79/103/74, 130/129/130, 221/139/220 | 6 runs: 71/72/73, 137/176/175, 157/158/71, 254/253/133, 88/87/83, 83/75/82 |
| `persistence.headless.lan.join` | 3 runs: 59/111/124, 41/131/117, 57/160/281 | 3 runs: 27/186/86, 28/172/111, 29/152/71 |

### Tests

| Test | What it proves |
| --- | --- |
| `ConnectionRegression` in `lan-checks.network.discovery-profile` | Two real connections in one program. The guest answers late for a while, and at most 15 states in a row may be missing. With the old throttle it fails with 31 in a row, two times of two. It does not depend on a busy PC |
| `StatePaceTests`, 13 cases | The pace, the pause for each part, the repeat of a lost world, the guest that builds its world, and the guest whose sign of life is late. Nine changes of the repair, one at a time, each made a test fail |
| `HOST_SILENT` in the drivers | A row fails when a guest reads that its host is silent and nobody stopped the host |

- The help of U-77 is gone from the three drivers. A row that stops the host on purpose calls `silenceExpected(guest)` before. Plan 09-15 needs this.
- One old assertion has the opposite meaning now. `PublicFrames_Oversized_InstallTogetherWithoutDelayingPrivateFencing` said that the parts of a large world are reliable messages. This rule itself changed.

### Not covered

- A calm PC shows no difference. The rows passed before too, and their longest gaps are the same. Only the measurements above and the test with two connections show the repair.
- A host that stands still for more than 2 s itself is still silent, and that is right. A row fails then with `HOST_SILENT`, also when only a very busy PC is the reason. With all four programs on two busy cores the longest gap was 177 ms, so this needs a PC that is far busier.
- Reliable messages still wait for the repeat time of ENet. On a link that loses packets they can pause for some seconds after a guest stood still for 1.5 s or more. This is so after joining, with the numbers above, and after any later standstill, which has no slow pace. States go on in this time. A guest that builds its world in smaller steps would end this.
- The links came from a relay on one PC. No real Wi-Fi was measured.
- No row ran with a window.
- `FoundationRunnerTests.Evidence_InvalidRecords_CannotPass` fails, and it failed before this work. It says `UNDECLARED_RESOURCE`, because two files of `game/foundation` name a path that `tools/gameplay-checks/rendered.cjs` does not know: `ShippedFile.cs` in a comment (09-25) and `ContentIdentity.cs` with `content/pack-index.json` (09-12).

### Sizes

| Type | Lines | Methods | Fields |
| --- | --- | --- | --- |
| `FoundationRunPublisher` | 333 | 13 | 8 |
| `FoundationHostAdmission` | 427 | 17 | 4 |
| `FoundationGuestReplica` | 331 | 16 | 11 |
| `FoundationPeerLink` | 98 | 6 | 8 |
| `EnetConnectionService` | 208 | 12 | 8 |
| `ConnectionRegression` (new) | 140 | 6 | 8 |
| `FoundationNativeRegression` | 495, limit 500 | 17 | 0 |

A small script counted methods and fields, so a number can be off by one. The strict build keeps the real limits.

### Checks

On the last code of this work, commit `4262b0ba`:

| Check | Result |
| --- | --- |
| `campaign.headless.lan.waves`, 6 runs, and `persistence.headless.lan.join`, 3 runs | 9 of 9 PASS |
| `basic.strict-build`, `basic.repository`, `basic.headless` | PASS |
| `persistence.headless.lan.compatibility`, `.host`, `.return`, `.join` | PASS |
| `campaign.headless.lan.start`, `.orders`, `.waves`, `.outcomes`, `.exploration` | PASS |
| `camp.headless.lan.spectator`, `.races`, `.orders`, `survivors.headless.lan-privacy` | PASS |
| `lan-checks.network.discovery-profile` | PASS |
| 40 test classes of everything touched | 667 passed, 1 failed (the old fault above), 0 skipped |
| Self-tests of the drivers and the runners | 1241 passed, 0 failed |

The 17 rows ran in one call: 17 of 17, 687 s, no row a second time. `persistence.headless.lan.loss` is planned and did not run.
