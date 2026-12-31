---
phase: 09-persistence-and-complete-player-experience
plan: "14"
subsystem: lan-session
status: complete
tags: [late-join, watcher, survivor-queue, random-draw, dawn, explored-ground, scenario-rows, R18, E-32, E-42, E-43, E-44]
requires: ["09-03: SessionLinks and the body of the save", "09-07: the dawn save", "09-08: the exit save", "09-12: persistence-lan.cjs", "09-13: SessionEntry, EntryKind, entry-text.cjs", "09-26: the texts entry.* and spectator.*"]
provides: [EntryKind.Waiting, SessionSeat, RunSuccession.Draw, RunPopulation.Issue, SuccessionWait.NeverControlled, FoundationSpectator.Waiting, FoundationSpectator.FirstChoice, SpectatorChoice, SpectatorWaitingCard, "entry-text.cjs watchText", persistence.headless.lan.join]
affects: ["plan 15 loses a host with waiting players", "plan 22 runs the older rows without a window", "plan 23 looks at the waiting card in a window", "plan 24 adds the notices to the row join"]
tech-stack:
  added: []
  patterns: [a player who never had a survivor waits with a ticket of epoch 0, every random choice of a survivor moves the saved stream, a test that needs a certain survivor gives the player a link first]
key-files:
  created:
    - src/godot-game/core/session/SessionSeat.cs
    - src/godot-game/game/foundation/hud/SpectatorChoice.cs
    - src/godot-game/game/foundation/hud/SpectatorWaitingCard.cs
    - src/godot-game/tests/scenarios/persistence/join.cjs
    - src/godot-game/tests/verification/JoinDrawTests.cs
    - src/godot-game/tests/verification/LateJoinBench.cs
    - src/godot-game/tests/verification/LateJoinTests.cs
    - src/godot-game/tests/verification/WatcherSaveTests.cs
  modified:
    - .planning/phases/08-zombie-campaign-and-outcomes/08-SCENARIOS.md
    - .planning/phases/09-persistence-and-complete-player-experience/09-DECISIONS.md
    - .planning/phases/09-persistence-and-complete-player-experience/09-SCENARIOS.md
    - src/godot-game/core/population/RunPopulation.cs
    - src/godot-game/core/population/RunSuccession.cs
    - src/godot-game/core/population/SuccessionWait.cs
    - src/godot-game/core/session/EntryKind.cs
    - src/godot-game/core/session/FoundationSession.cs
    - src/godot-game/core/session/SessionRoster.cs
    - src/godot-game/core/snapshot/SnapshotHistoryValidation.cs
    - src/godot-game/core/snapshot/SnapshotPopulationValidation.cs
    - src/godot-game/game/foundation/hud/FoundationSpectator.cs
    - src/godot-game/game/foundation/hud/FoundationSpectatorPanel.cs
    - src/godot-game/game/foundation/notices/EntryNotice.cs
    - src/godot-game/game/foundation/notices/EntryText.cs
    - src/godot-game/game/foundation/session/FoundationHostAdmission.cs
    - src/godot-game/game/foundation/session/JoinedState.cs
    - src/godot-game/tests/scenarios/campaign-headless-lan.cjs
    - src/godot-game/tests/scenarios/persistence-drivers.test.cjs
    - src/godot-game/tests/scenarios/persistence-headless-lan.cjs
    - src/godot-game/tools/game-tests/catalog.json
    - src/godot-game/tools/lan-checks/entry-text.cjs
decisions:
  - "U-68: the play of three days gives its guests the first free survivor again"
  - "U-69: a lost run may hold a player who has no survivor and does not wait"
  - "U-70: the join row takes four survivors out of a real save"
requirements-completed: []
coverage:
  - id: D1
    description: "A guest joins a camp without a free survivor, watches, and gets the next free one without pressing anything (E-32)"
    verification:
      - kind: unit
        ref: "LateJoinTests, with Phase09_E032"
        status: pass
      - kind: integration
        ref: "persistence.headless.lan.join, two watchers and one handover"
        status: pass
    human_judgment: false
  - id: D2
    description: "A join without a remembered survivor draws from the saved stream"
    verification:
      - kind: unit
        ref: "JoinDrawTests and SessionReturnTests"
        status: pass
    human_judgment: false
  - id: D3
    description: "Manual save, dawn save, exit save and the load of each work with a watcher (A-01)"
    verification:
      - kind: unit
        ref: "WatcherSaveTests with the real SaveStore"
        status: pass
      - kind: integration
        ref: "persistence.headless.lan.join, a dawn save with two watchers and its load"
        status: pass
    human_judgment: false
  - id: D4
    description: "A join in the step of a dawn repeats nothing, and a loaded dawn save equals the run that went on (E-42, R18)"
    verification:
      - kind: unit
        ref: "LateJoinTests, Phase09_E042 and SavedAtDawn_LoadedAndJoinedAtTheNextDawn_EqualsTheRunThatWentOn"
        status: pass
    human_judgment: false
  - id: D5
    description: "Everybody knows the same ground, and a watcher gets nothing hidden of the run (E-43, E-44). It gets the rule files like every player, and they are packed, so the search leaves them out"
    verification:
      - kind: unit
        ref: "LateJoinTests, Phase09_E043, Phase09_E044 and Watcher_JoiningAtNight_ChangesAndLearnsNothing"
        status: pass
      - kind: integration
        ref: "persistence.headless.lan.join, three comparisons and a search in all records"
        status: pass
    human_judgment: false
  - id: D6
    description: "The waiting card looks right in a window"
    verification: []
    human_judgment: true
    rationale: "No window was opened. Nobody has seen a picture."
metrics:
  duration: 221 min from the start commit to the last code commit and its checks, with two executors and all waiting
  completed: 2026-12-30
actuals:
  tokens: 45954
  tasks: 4
  commits: 7
plan_head_before: 979fc807492c11e22cab9ea39a555c67dba8eac5
plan_head_after: 539b5a068a4c5d4150e0eecfd68b9d081887fe03
---

# Phase 9 Plan 14: Join late and wait for a survivor Summary

**A guest can join at any moment while a player number is free. When no survivor is free it watches, reads why, and gets the next free one without pressing anything. A new player gets a random free survivor from the saved stream. Saving and loading work with a watcher in the run. A late player knows the same ground as everybody and gets nothing hidden. A row with four real processes proves it.**

`requirements-completed` is empty on purpose. SESSION-02, SESSION-03, WORLD-04, WORLD-06 and UX-03 also stand in 09-23, and some of them in 09-15, 09-21 and 09-24.

## Commits

| Task | Commit | Subject |
| --- | --- | --- |
| 1 | `1e8237d7` | feat(09-14): join without a free survivor |
| | `cf3ad2ff` | docs(09): decisions after the early review (by the orchestrator, counted in the 7) |
| 2 | `b06e567f` | feat(09-14): random survivor from the saved stream |
| 3 | `c000e5c4` | feat(09-14): save and load with a watcher |
| 4 | `3625961e` | test(09-14): late join at dawn and LAN join row |
| repair | `fb345508` | fix(09-14): join row removes the orders of the people it takes out |
| repair | `539b5a06` | fix(09-14): orders row takes the warrior that a returning guest had |

Two executors worked on this plan. The first one did task 1 and drafted the rest. The second one did tasks 2 to 4 and this page.

Test first: 2 of 15 tests failed in task 2 before the draw was there. In task 3 16 of 53 failed, because the real save refused a watcher with `RUN_SNAPSHOT_PARTICIPATION`. This was the open point A-01. Task 4 found no fault of the game; its tests prove what the code already did.

## The final rule of `Settle` for epoch 0

A player who comes in and finds nobody free gets a ticket with epoch 0 (`SuccessionWait.NeverControlled`). `Settle` treats it so:

- It looks the player up by its connection and does not ask whether the player is ready. The player may still load the world.
- It keeps the ticket while nobody is free.
- It drops the ticket when the player has left or the run is lost.
- It completes the ticket in the revision that frees a survivor. The survivor comes from `Draw`, and the control gets the number 1.
- The queue has one order for all: first the time, then the player number. A dead player who asked earlier comes first.

A ticket of a dead player has the number of its last control, as before.

## The draw

`RunSuccession.Draw` chooses from the free survivors with the saved seed and position and gives the moved stream back. The caller publishes both in one revision. One free survivor needs no draw. After 1,000,000 draws the stream is used up, and then the first free survivor comes, so no guest can stop the run by coming and going. A player with a link to a living free survivor gets that one and draws nothing.

## The row

| Row | Passes in s | Limit in s |
| --- | --- | --- |
| `persistence.headless.lan.join` | 23.0, 27.0, 22.8, 44.8, 42.6, 38.8, 33.5 | 70 |

What the running game showed:

- `guest-1` got `survivor-02`, the only free one, and read "You now control Survivor 2."
- `guest-2` and `guest-3` pressed Join in the same moment. Both read "No free survivor. You are spectating.", could not press Respawn, and had the camera at the main building.
- The saves before and after the joins have the same 2 survivors and the same number of each of the 30 kinds of items. The clock went on in both joins.
- The dawn save has both waiting players and no address (N-01).
- After `guest-1` left, `guest-2` controlled `survivor-02`. It had the lower player number.
- The list of saves began with the exit save. The row chose the dawn save. After the load one guest had a survivor and one waited.
- All peers knew the same ground three times. The search for hidden facts read 1,751, 1,418 and 1,237 records of the three guests in the first pass.

## Older tests that changed

The draw makes the survivor of a new player random. A test that needs a certain one now gives the player a link first, or reads the survivor from the control. No check became weaker.

| Test | Change and reason |
| --- | --- |
| `FoundationLanAdmissionTests` | "no free survivor" is now `Available`, because this guest gets a place |
| `SessionReturnTests` | the own survivor is read from the control; E-34 with the new player first and the stranger expect `Returned`, because this player has a link to exactly that survivor; `CheckBack` accepts "another than survivor-02" for a drawn one; after the load "new" checks the kind `Assigned` |
| `FoundationLanOrderingTests` | the survivor is read from the control |
| `CampReservesTests`, `SurvivorsDeathTests` (new `Remember`), `SurvivorsPublicationTests` (`Join` with a link, new `Enter` without one, new room from a save) | shared helpers, used by most tests that let a guest join |
| `CampaignConvergenceTests`, `CampaignFixtureTests`, `CampaignMapTests`, `GuardErrandTests`, `SurvivorsAccessTests`, `SurvivorsMovementTests`, `SurvivorsPopulationTests`, `SurvivorsStashTests` | a link before the join, all checks as before |
| `SurvivorsSnapshotTests` | the shuffled save keeps the order of `Links`, because this order says who played last; all other lists are still reversed |
| `SavedDaysRun` | a link to the first free survivor before each join (U-68) |
| `SurvivorsUiStateTests` | more checks, for `FirstChoice` |

## Faults on the way

- **`SavedDaysTests` was red before this plan.** It fails since `e1c79e0a` of 09-13. Older commits showed that the game is right and the script was out of date (U-68).
- **The join row was red once in the final list.** The game refused the thinned save, because people were walking at that moment and their orders still named the four who were taken out. The driver now removes the orders too, and a name that stays is an error of its own. The next three passes had such orders in the save and passed.
- **`campaign.headless.lan.orders` expected `survivor-04` for its last guest.** The draw of this plan broke that, and the row was in no list. Three guests join now, the last one with a warrior leaves, and it must come back for exactly this warrior. It passed four times. Its limit went from 60 s to 110 s after a pass of 72.5 s, and the sum on the page of phase 8 went from 850 s to 900 s.
- **Two rows were red once and green on their single rerun.** `campaign.headless.lan.exploration` failed with "no record between 183565 and 184408" of `guest-1`. `campaign.headless.lan.waves` failed with a time-out, because `guest-3` stood still for 5.2 s and lost the host. During `waves` another session ran its tests on this PC. For `exploration` only the slow run itself points to load: the host drew nothing for 2.9 s, and `battle` took twice its usual time.

## Deviations from Plan

- **The row does not set `startingSurvivors` to 2.** The game accepts only six (U-70). So `reset` has no file to restore.
- **`SessionSeat.cs` is new.** `SessionRoster` had no room for the waiting player. It is now 286 lines.
- **`SpectatorChoice.cs` is new,** because the card has one more first choice. `EntryNotice` changed for the sentence of a watcher.
- **Three more test classes:** `JoinDrawTests`, `LateJoinBench` and `WatcherSaveTests`. `LateJoinTests` was at the limit of 20 methods.
- **Named in the plan and not changed:** `FoundationGuestReplica`, `FoundationProtocol`, `ProtocolFrame`, `RunSnapshotCodec`, `SessionPersistence`, `RunResume`, `ResumeEdits`, `SurvivorsSuccessionTests` and `CampDefeatTests`. They already did what the plan needs. The protocol stays 9, and the body of the save stays 3.
- **A lost run may hold a player without a survivor and without a ticket** (U-69).
- **`campaign-headless-lan.cjs` and the page of phase 8 changed,** see above.
- **Two commits more than the plan names,** both repairs of drivers.

## Checks

| Check | Result |
| --- | --- |
| `basic.strict-build` on the last C# change (`3625961e`) | PASS |
| `basic.repository` with this page in place | PASS |
| `basic.headless` | PASS, 65.3 s |
| `persistence.headless.battle`, `.list`, `.saves`, `.exit`, `.settings` | PASS, 143.1, 65.7, 37.1, 68.1 and 56.4 s |
| `persistence.headless.lan.compatibility`, `.host`, `.return` | PASS, 16.8, 33.4 and 22.1 s; again 51.4, 34.4 and 21.3 s |
| `persistence.headless.lan.join` | PASS three times, FAIL once in the final list, PASS four times on the repair |
| `campaign.headless.lan.start`, `.outcomes` | PASS, 146.7 and 38.0 s |
| `campaign.headless.lan.exploration` | FAIL once, PASS on the rerun, 123.5 s |
| `campaign.headless.lan.orders` | PASS four times on the repair, 66.5, 72.5, 65.2 and 43.3 s |
| `campaign.headless.lan.waves` | FAIL once, PASS on the rerun, 42.8 s |
| `camp.headless.lan.spectator`, `.races`, `.orders`, `survivors.headless.lan-privacy` | PASS, 24.6, 41.0, 43.4 and 74.9 s |
| Test classes of task 1 | 147 passed, 0 failed, 0 skipped |
| The three lists of task 2, 93 classes | 1,718 passed, 1 failed (`SavedDaysTests`); after its repair the 8 classes that share its code: 108 passed, 0 failed, 0 skipped |
| Test classes of task 3, with `OldLayoutTests` and `OldLayoutItemTests` | 403 passed, 0 failed, 0 skipped |
| Test classes of task 4 | `LateJoinTests` 17 passed on the last code; `ExplorationTests`, `WatcherSaveTests`, `JoinDrawTests` and `SurvivorsPublicationTests` passed one edit of `LateJoinTests` earlier |
| Self-tests of `persistence-drivers` and `campaign-drivers` | 196 passed, 0 failed |

The final list ran on `3625961e`. The two commits after it change drivers and pages, no C#. Only the rows of these drivers ran again.

## What a later plan must know

- **A new player gets a random free survivor.** A test or a driver that needs a certain one gives a link first (`SurvivorsDeathTests.Remember`) or lets the player join, leave and come back. `Room.Join` writes a link and `Room.Enter` does not.
- **The fixtures have a fixed secret,** so the draw is the same in each run of a fixture. A test can look stable and still depend on it.
- **Plan 22:** no other row without a window is known to expect a fixed survivor. All LAN rows without a window passed in this plan.
- **Plan 23:** no window driver was run. `survivors-lan.cjs` and `camp-lan.cjs` read the survivor from the records.
- **Plan 24:** `watchText` in `entry-text.cjs` is the sentence of a watcher.
- **A save that a driver edits** may hold people at work. `fewer` in `join.cjs` shows the lists that name them.
- **Load on this PC** doubles the time of the LAN rows. `persistence.headless.lan.compatibility` took 51.4 s once and has a limit of 60 s.

## Not proven yet

- The look of the waiting card and its focus in a window.
- Two computers. All processes ran on one.
- A watcher in a night with a wave between real processes. A test without the game proves it.

## Self-Check: PASSED

The eight new files exist, and the seven commits are in the branch.
