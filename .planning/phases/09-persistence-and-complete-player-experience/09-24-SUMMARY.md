---
phase: 09-persistence-and-complete-player-experience
plan: "24"
subsystem: lan-session
status: complete
tags: [session-notices, silent-host, let-go, player-label, scenario-rows, U-77]
requires: ["09-07: NoticeLedger and the notice stack", "09-14: persistence.headless.lan.join, JoinedState", "09-13: persistence.headless.lan.return", "09-26: the texts notice.* and campaign.map.*"]
provides: [ProtocolNotice, SessionNotice, SessionNotices, FoundationHostAdmission.Announce, FoundationGuestReplica.TakeNotices, FoundationConnectionLifetime.HostSilent, FoundationRunRequests.LetGo, FoundationPresentation.HasLabel, FoundationPresentation.LabelText, FoundationPresentation.LabelWidth, "persistence-lan.cjs listen and heardBy", "survivors-headless.cjs heldUntil"]
affects: ["plan 15 loses a host after the silence notice", "plan 18 removes the hidden line Roster/Waiting", "plan 23 looks at the labels and the notices in a window"]
tech-stack:
  added: []
  patterns: [the host tells each ready guest about the others with one numbered frame, silence is judged once in each update after everything that arrived was read, a driver presses a held key again after a silence that the guest really read]
key-files:
  created:
    - src/godot-game/game/foundation/network/ProtocolNotice.cs
    - src/godot-game/game/foundation/notices/SessionNotices.cs
    - src/godot-game/game/foundation/session/SessionNotice.cs
    - src/godot-game/tests/verification/HostSilenceTests.cs
    - src/godot-game/tests/verification/NoticeRoom.cs
    - src/godot-game/tests/verification/PlayerLabelTests.cs
    - src/godot-game/tests/verification/SessionNoticeTests.cs
  modified:
    - .planning/phases/09-persistence-and-complete-player-experience/09-DECISIONS.md
    - .planning/phases/09-persistence-and-complete-player-experience/09-SCENARIOS.md
    - src/godot-game/game/foundation/FoundationWorld.tscn
    - src/godot-game/game/foundation/RootScene.cs
    - src/godot-game/game/foundation/automation/FoundationNativeRegression.cs
    - src/godot-game/game/foundation/camp/cues/FoundationCampCues.cs
    - src/godot-game/game/foundation/hud/FoundationHud.cs
    - src/godot-game/game/foundation/inventory/FoundationBagWorkspace.cs
    - src/godot-game/game/foundation/network/FoundationProtocol.cs
    - src/godot-game/game/foundation/network/ProtocolFrame.cs
    - src/godot-game/game/foundation/notices/NoticeLedger.cs
    - src/godot-game/game/foundation/session/FoundationConnectionLifetime.cs
    - src/godot-game/game/foundation/session/FoundationCoordinator.cs
    - src/godot-game/game/foundation/session/FoundationGuestReplica.cs
    - src/godot-game/game/foundation/session/FoundationHostAdmission.cs
    - src/godot-game/game/foundation/session/FoundationRunRequests.cs
    - src/godot-game/game/foundation/session/FoundationView.cs
    - src/godot-game/game/foundation/session/JoinedState.cs
    - src/godot-game/game/foundation/setup/RunFlow.cs
    - src/godot-game/game/foundation/world/FoundationPresentation.cs
    - src/godot-game/game/foundation/world/FoundationWorldInput.cs
    - src/godot-game/tests/scenarios/camp-headless.cjs
    - src/godot-game/tests/scenarios/campaign-headless.cjs
    - src/godot-game/tests/scenarios/persistence-drivers.test.cjs
    - src/godot-game/tests/scenarios/persistence-lan.cjs
    - src/godot-game/tests/scenarios/persistence/join.cjs
    - src/godot-game/tests/scenarios/persistence/return.cjs
    - src/godot-game/tests/scenarios/survivors-drivers.test.cjs
    - src/godot-game/tests/scenarios/survivors-headless.cjs
    - src/godot-game/tests/verification/FoundationLanInputTests.cs
    - src/godot-game/tests/verification/NoticeLedgerTests.cs
    - src/godot-game/tests/verification/SurvivorsPublicationTests.cs
    - src/godot-game/tools/game-tests/catalog.json
decisions:
  - "U-77: a driver presses a held key again after a silence that its guest read"
requirements-completed: []
coverage:
  - id: D1
    description: "The others read who joined, who left and who lost the connection, and nobody reads it about itself"
    verification:
      - kind: unit
        ref: "SessionNoticeTests"
        status: pass
      - kind: integration
        ref: "persistence.headless.lan.join and .return with four real processes (joined and left; lost only in unit tests)"
        status: pass
    human_judgment: false
  - id: D2
    description: "A guest reads that its host does not answer after more than 2 s, and lets go of everything the host holds for it"
    verification:
      - kind: unit
        ref: "HostSilenceTests and NoticeLedgerTests"
        status: pass
    human_judgment: false
  - id: D3
    description: "Each living survivor of a player shows the number and the name of its player"
    verification:
      - kind: unit
        ref: "PlayerLabelTests and FoundationLanInputTests"
        status: pass
      - kind: integration
        ref: "lan-checks.network.discovery-profile, the native regression in the engine without a window"
        status: pass
    human_judgment: false
  - id: D4
    description: "The labels and the notices look right in a window"
    verification: []
    human_judgment: true
    rationale: "No window was opened. Nobody has seen a picture."
metrics:
  duration: 106 min from the start to the last code check, with all waiting
  completed: 2026-12-30
actuals:
  tokens: 36341
  tasks: 3
  commits: 5
plan_head_before: d8659ba50001fc4884e9ccb2eb1ece13203d3b2d
plan_head_after: 7fbd56baa5f0ba4ae048051ad0212e55d2c87e2b
---

# Phase 9 Plan 24: Session notices and player labels Summary

**Players read who joined, who left and who lost the connection. A guest reads that its host does not answer after more than 2 s, and then its survivor lets go of everything. Each living survivor of a player shows the number and the name of its player.**

`requirements-completed` is empty on purpose. SESSION-02 and SESSION-05 also stand in later plans.

## Commits

| Task | Commit | Subject |
| --- | --- | --- |
| 1 | `3ce75b88` | feat(09-24): tell the others who left |
| 2 | `b3873da8` | feat(09-24): joined, lost and silent host |
| 3 | `3bf37e36` | feat(09-24): player name above the survivor |
| repair | `fc55f1c3` | fix(09-24): keep the answer to the last press after a silence |
| repair | `7fbd56ba` | test(09-24): press a held key again after a silent host |

Test first: 5 of 5 tests failed in task 1, 13 of 48 in task 2 and 16 of 21 in task 3, each before the code was there.

The proof of task 2 with a changed game: without the call of `LetGo`, and with a clock that is compared where it is read, 7 of 9 tests of `HostSilenceTests` failed. The bow, the bag and the stalled guest were among them. Both changes were in one build.

## The rows

| Row | Passes in s | Limit in s |
| --- | --- | --- |
| `persistence.headless.lan.join` | 17.9, 31.8, 14.3, 13.4 | 70 |
| `persistence.headless.lan.return` | 52.8, 33.8, 27.1, 23.4 | 80, was 60 |

What the running game showed:

- In `join` the host read "Guest 1 joined", "Guest 2 joined", "Guest 3 joined" and "Guest 1 left". Each guest read exactly what came after its own join.
- In `return` the host and the other two guests read "Guest 1 left" and then "Guest 1 joined", three times. `guest-1` read nothing about itself.

## The label

- It shows `P1 · You` for the own survivor and `P2 · Name` for the others. A player who watches, loads or is dead has none.
- The box is 96 to 240 px wide. A longer name ends with an ellipsis. The number stays whole, and no letter is split.
- A label that would cover one with a lower number moves up 28 px. The rule compares the drawn places, also at the edge of the screen.
- When the words of a catalog alone are too long, the label has more lines and grows up. The name may then fill one line.

## Size and coupling

The limits are 500 lines, 20 methods, 15 fields and 95 coupled types. Methods count constructors but not `Dispose`. The coupled types come from a temporary copy with a low limit, as in 09-05. The copy is deleted.

| Type | Lines | Methods | Fields | Coupled types |
| --- | --- | --- | --- | --- |
| `RunFlow` | 431 | 18 | 10 | 82 |
| `RootScene` | 328 | 19 | 15 | 80 |
| `FoundationGuestReplica` | 324 | 16 | 11 | 33 |
| `FoundationHostAdmission` | 417 | not recounted | 5 | 37 |
| `FoundationRunRequests` | 395 | 18 | 10 | 33 |
| `FoundationCoordinator` | 435 | not recounted | 15 | 60 |

`FoundationNativeRegression` has 494 lines and 88 coupled types. The next change there must move something out.

## Faults on the way

- **The releases of a silence hid an answer.** `LetGo` sends requests, and their answers took the place of the answer to what the player had pressed last. `SurvivorsPublicationTests.P02_CleanControl_PreservesPrivateAndLocalAccess` found it in the last unit run. The test stayed as it was, and `fc55f1c3` repaired the game with one more test.
- **Two LAN rows failed because a held key was let go.** `survivors.headless.lan-privacy` failed on `3bf37e36` with a time-out. All processes were slow then, and a single rerun passed. `campaign.headless.lan.waves` failed on `fc55f1c3` with "the first right portal stopped at 11137", and the PC was not busy. The records show the reason: the guest got nothing for 2.5 s while the host went on. The guest let go of the key, as the plan wants, and the driver never pressed again. The drivers now press again as a player does (U-77).

## Draft of an issue

**A guest can get nothing from its host for more than 2 s although both programs run.** In `campaign.headless.lan.waves` the host published revisions 55 to 80 in about 2.5 s, one each 100 ms. The guest drew 113 frames in that time and got none of them, then all at once. Two full runs and one short run had such stalls, mostly soon after several guests joined. 09-14 saw one of 5.2 s that lost the host. All messages use one channel, and large states are sent as reliable parts. One lost part could hold back everything behind it. This cause is a guess and was not tested. A player now reads "The host does not answer" and must press a held key again.

## Deviations from Plan

- **More test classes:** `HostSilenceTests`, `PlayerLabelTests` and the helper `NoticeRoom`. One class would have been over the limits.
- **`JoinedState` became a class,** because it keeps the notices that wait for the screen.
- **`FoundationHud.Project` lost the parameter `waitingForHost`,** because the notice says it now.
- **Changed and not named in the plan:** `FoundationWorld.tscn` (8 px at the sides, line breaks), `FoundationCampCues` (a hidden label takes no room), `FoundationNativeRegression` (it checks the new label in the engine), and the drivers `survivors-headless.cjs`, `camp-headless.cjs` and `campaign-headless.cjs` (U-77).
- **Two commits more than the plan names,** both repairs.

## Checks

| Check | Result |
| --- | --- |
| `basic.strict-build` on `fc55f1c3` and `7fbd56ba` | PASS |
| `basic.repository` | PASS on `fc55f1c3`, 35.6 s, and with this page in place, 34.0 s |
| `basic.headless` | PASS, 51.1 s |
| `persistence.headless.battle`, `.list`, `.saves`, `.exit`, `.settings` | PASS, 89.9, 39.3, 40.8, 51.3 and 51.0 s |
| `persistence.headless.lan.compatibility`, `.host`, `.return`, `.join` | PASS, 8.1, 12.3, 23.4 and 13.4 s |
| `lan-checks.network.discovery-profile` | PASS, 8.1 s |
| `campaign.headless.lan.waves` | FAIL on `fc55f1c3`, PASS on `7fbd56ba`, 26.9 s |
| `campaign.headless.lan.start`, `.orders`, `.outcomes`, `.exploration` | PASS on `7fbd56ba`, 105.0, 27.6, 34.7 and 59.2 s |
| `camp.headless.lan.spectator` | PASS on `7fbd56ba`, 13.5 s |
| `survivors.headless.lan-privacy` | FAIL once on `3bf37e36`, then PASS three times, 21.6, 28.4 and 25.7 s |
| 28 test classes, with `SavedDaysTests`, `OldLayoutTests` and `OldLayoutItemTests` | 408 passed, 0 failed, 0 skipped |
| Self-tests of all scenario drivers | 1,121 passed, 0 failed |

The rows `persistence.*`, `basic.headless` and `lan-checks.*` ran on `fc55f1c3`. The commit after it changes three drivers, their self-test and a page, and no C#. The rows of these drivers that this plan names ran again.

In the last run one guest read a silence. No held key was pressed again in any row, so only the self-test has proved the new help of the drivers.

## What a later plan must know

- **Plan 18:** the hidden line is `Roster/Waiting` in `Foundation.tscn`, line 404. `FoundationDrawObserver.cs`, line 76, names it too. Nothing shows it any more.
- **A survivor stands after a silence** until its player presses again. A driver that holds a key for a guest uses `heldUntil`, or `silenceEnds` with `pressAgain`. The window drivers and the short holds in `host.cjs` and `return.cjs` do not have this yet.
- **A driver that reads notices** uses `listen`, `quiet` and `heardBy` of `persistence-lan.cjs`. A stack shows three at most, so a row waits for `quiet` first where that matters.
- **`ProjectRoster` needs the drawn frame.** Without it no label shows.

## Not proven yet

- The look of the labels and notices in a window.
- "Lost" between real processes. Only tests without the game prove it.
- Two computers. All processes ran on one.
- The cause of the stall in the connection.

## Self-Check: PASSED

The seven new files exist, and the five commits are in the branch.
