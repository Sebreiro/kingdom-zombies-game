---
phase: 09-persistence-and-complete-player-experience
plan: "13"
subsystem: lan-session
status: complete
tags: [return, survivor-links, entry-kinds, silent-connection, entry-notice, scenario-rows, E-33, E-34, N-01]
requires: ["09-03: SessionLinks in the save", "09-05: RunFlow and the frame record of the saves", "09-06: highest and selectSave", "09-08: the exit save", "09-12: SessionReason, persistence-lan.cjs and the first message", "09-26: the texts entry.*"]
provides: [EntryKind, SessionEntry.Of, SessionEntry.Replace, "RunPopulation.Reserve with survivorId", FoundationHostAdmission.SessionName, FoundationHostAdmission.SettleReturns, FoundationConnectionLifetime.SilentMilliseconds, FoundationGuestReplica.Joined, FoundationCoordinator.Entry, JoinedState, EntryText, EntryNotice, FoundationSpectator.Copy, persistence.Entry, entry-text.cjs, "persistence-lan.cjs second", persistence.headless.lan.return]
affects: ["plan 14 adds the waiting player to the entry kinds and to the first message", "plan 23 runs survivors-lan.cjs in a window", "plan 24 reads the catalog from FoundationSpectator.Copy"]
tech-stack:
  added: []
  patterns: [the run judges how a player came in and the game only makes the sentence, silence is judged one update after the hello so that waiting messages count first, drivers compare one shared set of sentences]
key-files:
  created:
    - src/godot-game/core/session/EntryKind.cs
    - src/godot-game/core/session/SessionEntry.cs
    - src/godot-game/game/foundation/automation/EntryObservation.cs
    - src/godot-game/game/foundation/notices/EntryNotice.cs
    - src/godot-game/game/foundation/notices/EntryText.cs
    - src/godot-game/game/foundation/session/JoinedState.cs
    - src/godot-game/tests/scenarios/persistence/return.cjs
    - src/godot-game/tests/verification/SessionReturnTests.cs
    - src/godot-game/tools/lan-checks/entry-text.cjs
  modified:
    - .planning/phases/09-persistence-and-complete-player-experience/09-DECISIONS.md
    - .planning/phases/09-persistence-and-complete-player-experience/09-SCENARIOS.md
    - docs/architecture/boundaries.md
    - src/godot-game/core/population/RunPopulation.cs
    - src/godot-game/core/population/RunSuccession.cs
    - src/godot-game/core/session/RunResume.cs
    - src/godot-game/core/session/SessionRoster.cs
    - src/godot-game/game/foundation/RootScene.cs
    - src/godot-game/game/foundation/automation/FoundationDiagnostics.cs
    - src/godot-game/game/foundation/automation/FoundationNativeRegression.cs
    - src/godot-game/game/foundation/automation/PersistenceObservation.cs
    - src/godot-game/game/foundation/hud/FoundationSpectator.cs
    - src/godot-game/game/foundation/hud/FoundationSpectatorPanel.cs
    - src/godot-game/game/foundation/inventory/InventoryTargetLabels.cs
    - src/godot-game/game/foundation/network/FoundationEnvelope.cs
    - src/godot-game/game/foundation/network/FoundationProtocol.cs
    - src/godot-game/game/foundation/network/ProtocolFrame.cs
    - src/godot-game/game/foundation/session/FoundationConnectionLifetime.cs
    - src/godot-game/game/foundation/session/FoundationCoordinator.cs
    - src/godot-game/game/foundation/session/FoundationGuestReplica.cs
    - src/godot-game/game/foundation/session/FoundationHostAdmission.cs
    - src/godot-game/game/foundation/session/FoundationPeerLink.cs
    - src/godot-game/game/foundation/session/FoundationRunPublisher.cs
    - src/godot-game/game/foundation/setup/RunFlow.cs
    - src/godot-game/tests/scenarios/persistence-drivers.test.cjs
    - src/godot-game/tests/scenarios/persistence-headless-lan.cjs
    - src/godot-game/tests/scenarios/persistence-lan.cjs
    - src/godot-game/tests/scenarios/survivors-drivers.test.cjs
    - src/godot-game/tests/scenarios/survivors-lan.cjs
    - src/godot-game/tests/verification/FoundationLanAuthorityTests.cs
    - src/godot-game/tests/verification/FoundationLanLifecycleTests.cs
    - src/godot-game/tests/verification/FoundationLanProtocolTests.cs
    - src/godot-game/tests/verification/SurvivorsPublicationTests.cs
    - src/godot-game/tests/verification/SurvivorsUiStateTests.cs
    - src/godot-game/tools/game-tests/catalog.json
    - src/godot-game/tools/game-tests/headless.cjs
decisions:
  - "U-62: SessionEntry.Of is null for an absent player and for the host of a new run"
  - "U-63: the guests get a run name of at most 40 letters and 160 bytes"
  - "U-64: after a death the sentence of a respawn stands"
requirements-completed: []
coverage:
  - id: D1
    description: "A returning player gets the survivor and the items it had, also after a save and a load (E-33)"
    verification:
      - kind: unit
        ref: "SessionReturnTests, with Phase09_E033"
        status: pass
      - kind: integration
        ref: "persistence.headless.lan.return, three returns and a load with four players"
        status: pass
    human_judgment: false
  - id: D2
    description: "A dead or taken survivor is replaced by another one, and the reason is known (E-34, in both orders)"
    verification:
      - kind: unit
        ref: "SessionReturnTests, with Phase09_E034"
        status: pass
    human_judgment: false
  - id: D3
    description: "A connection that is silent for more than 2 s is replaced in one revision, and a living one never"
    verification:
      - kind: unit
        ref: "SessionReturnTests and FoundationLanLifecycleTests, also after a stall of the host"
        status: pass
      - kind: integration
        ref: "persistence.headless.lan.return, only the refused second game of a living player"
        status: pass
    human_judgment: false
  - id: D4
    description: "The player reads for 4 s which survivor it has and why"
    verification:
      - kind: unit
        ref: "SessionReturnTests and SurvivorsUiStateTests"
        status: pass
      - kind: integration
        ref: "persistence.headless.lan.return and basic.headless, the sentence in the records"
        status: pass
    human_judgment: false
  - id: D5
    description: "The sentence looks right in a window, also with two lines above the rally panel"
    verification: []
    human_judgment: true
    rationale: "No window was opened. Nobody has seen a picture."
metrics:
  duration: 95 min
  completed: 2026-12-29
actuals:
  tokens: 41125
  tasks: 4
  commits: 5
plan_head_before: 3819d67837d3c853ff96fd8afef7634a0e732fd8
plan_head_after: 72c4c17ffffba9d9995eb3361ca7b11b336b67fa
---

# Phase 9 Plan 13: The same survivor after a return Summary

**A player who leaves, crashes or comes back after a load gets the survivor it had, with the same items. When that survivor is dead or belongs to another player, it gets another one. In each case it reads one sentence that says so. A connection that has been silent for more than 2 s is replaced in one revision, and a living one never. A row with four real processes proves the return.**

`requirements-completed` is empty on purpose. SESSION-05 also stands in 09-14 (waiting without a free survivor), 09-23 and 09-24.

## Commits

| Task | Commit | Subject |
| --- | --- | --- |
| 1 | `e1c79e0a` | feat(09-13): same survivor after a return |
| 2 | `55ea8462` | feat(09-13): dead, taken and loaded links |
| 3 | `f2329103` | feat(09-13): replace a silent connection |
| 4 | `1fe61d33` | feat(09-13): entry notice and LAN return row |
| repair | `72c4c17f` | test(09-13): the smoke driver knows the name without a world |

Test first, against stubs: 12 of 19 tests failed in task 2, 9 of 41 in task 3 and 8 of 69 in task 4 before the code was there. One of the 12 failed because of its own wrong check, which now compares place and activity. The tests and code of each task are one commit, because the plan names one commit for each task. The `tdd-red-evidence` classifier was not run.

## Where things live

- **Kinds:** `SessionRoster` keeps one `EntryKind` for each binding. `SessionEntry.Of(session, bindingId)` reads it. It is null for a player who is not there and for the host of a new run (U-62).
- **Links:** `SessionLinks` of 09-03, unchanged. `SessionRoster.AddParticipant` reads the link and `RemoveParticipant` writes it, under the same lock as the seat. The load of a run judges its host in `RunResume.Open`.
- **Final form of `Reserve`:** `RunPopulation.Reserve(string sessionId, string playerId, string bindingId, int slot, string? survivorId = null)`
- **Replacement:** `SessionEntry.Replace(session, oldBindingId, bindingId, actorId, label)` publishes one revision. The survivor is never free in between. An open bag closes and a drawn bow goes down.
- **On the wire:** the first message to a guest has `SessionName` and `Entry` (`returned`, `assigned`, `dead`, `taken`). The protocol stays 9. No file under `core/snapshot/` changed.
- **On the screen:** `EntryText` makes the sentence from the catalog. `EntryNotice` holds it for 4 s. `FoundationSpectator` decides which one is due and has the catalog as `Copy` for 09-24.
- **Record:** `persistence.Entry` has `Type` (the kind) and `Text` (the sentence that stands now).

## The row

| Row | Passes in s | Limit in s |
| --- | --- | --- |
| `persistence.headless.lan.return` | 22.1, 21.6, 11.4, 21.4 | 60 |

What the running game showed:

- `guest-1` left and came back three times. Each time it had `survivor-02` with the items 4, 5 and 6, the kind `Returned` and the sentence "You are back as Survivor 2." The host has about 70 records of each absence. Nobody controlled the survivor in them. Its role was `unassigned` before, during and after.
- The second game with the profile of `guest-2` read "This profile is still connected to the session. Try again in a few seconds, or choose another profile." It got no record of the run, and the focus stayed on Join address. `guest-2` kept its survivor and its connection, and it walked.
- The Load screen began with the exit save, number 2. The row chose the manual save, number 1. After the load all four players had their survivors and items and read that they are back. Since the second pass `guest-3` joins first, so the first free survivor would be the wrong one.
- Both saves hold no address (N-01).

The first pass still let the guests join in their order and compared the role only during the absence.

## Size and coupling

Measured as in 09-05: lines, methods with constructors, instance fields with automatic properties left out, and coupled types from a temporary copy with a low limit. The copy used the existing package folder and is deleted.

| Type | Lines | Methods | Fields | Coupled types |
| --- | --- | --- | --- | --- |
| `RunFlow` | 432 (428 before) | 18 | 9 | 80, limit 95 |
| `RootScene` | 328 | 19 | 15 | 80 |
| `FoundationGuestReplica` | 303 | 14 | 11 | 30 |
| `FoundationHostAdmission` | 367 | 13 | 3 | 32 |
| `SessionRoster` | 326 | 18 | 2 | 51 |
| `FoundationSpectator` | 409 | 20 | 11 | 29 |
| `FoundationSpectatorPanel` | 346 | 20 | 14 | 53 |
| `FoundationDiagnostics` | | | | 82 |
| `FoundationCoordinator` | | | | 60 |

`FoundationSpectator` and `FoundationSpectatorPanel` have no free method. `RootScene` and `FoundationSpectatorPanel` have none and one free field.

## The notice and the panels below it

`RallyPanel.Settle` and `OutcomeCard` read the lower edge of `ControlTransferred` in each frame, and `RallyLayout.Drop` takes the lowest edge. The label gets its text before its size, so a second line counts in the same frame. A notice of two lines moves the rally panel down by its real height, for 4 s in place of 2 s. Nothing had to change there. This is read from the code. Nobody has seen a picture.

## Tests with a changed expected value

Each one still checks an exact value.

| Test | Change |
| --- | --- |
| `SurvivorsUiStateTests`, E128 | the whole sentence "You now control Survivor N." in place of a text that holds the ID; it stands at 3,999 ms and is gone at 4,000 ms, before it was 2,000 ms |
| `SurvivorsUiStateTests`, `Spectator_QueuedRequest_CompletesWithoutRepeating` | the whole sentence |
| `FoundationLanLifecycleTests`, `Lifetime_ProviderDisconnect_PreservesExactResponseDeadline` | the same limit, now also for a second connection of the same player |
| `FoundationLanProtocolTests`, `FoundationLanAuthorityTests`, `FoundationLanLifecycleTests`, `FoundationNativeRegression` | hand-made first messages have the two new fields |
| `survivors-drivers.test.cjs` | samples with the new sentence |
| `headless.cjs`, `survivors-lan.cjs` | the whole sentence with the number of the survivor in place of the start of the old text |

`tests/scenarios/campaign-window/draws.json` is a recording of an older build and keeps the old words.

## Deviations from Plan

- **`SessionEntry.Of` can be null** (U-62).
- **`EntryNotice` and `EntryObservation` are new files.** `FoundationSpectator` had no room for two more methods, and each part of the record has a file of its own.
- **`InventoryTargetLabels.Ordinal` is shared now.** It already read the number of a survivor from the world.
- **`FoundationDiagnostics` adds `persistence.Entry`,** not `RunFlow`, because only the finished frame knows the sentence.
- **After a death the sentence of a respawn stands** (U-64), also when it is the first control after a load.
- **The run name in the first message is cut** to 40 letters and 160 bytes (U-63).
- **`tools/lan-checks/entry-text.cjs` is new.** Three drivers compare the same sentences.
- **A second hello of the same sender drops the kept first one.** Two crafted hellos could end the host otherwise.
- **One commit more than the plan names,** see the next section.

## Faults on the way

- **`basic.headless` failed once on the commit of task 4,** with "native Respawn commits a real successor". The game showed the right sentence. The records of this check have no world, so the new helper of the drivers found no name to compare with. The helper now takes the number at the end of the ID there, and a self-test covers it. The check passed after that.
- Several builds stopped at style or size rules in new code. Each one is repaired, and no rule is switched off.

## Proofs that a test can fail

- When `SettleReturns` judges in its first call, 6 tests fail, among them the stall of the host.
- When the silence is judged where the hello is read, 9 of 42 tests fail.
- The self-test of the row breaks each judged fact once and expects its own message.

## Checks

| Check | Result |
| --- | --- |
| `basic.strict-build` on the last C# change (`1fe61d33`) | PASS |
| `basic.repository` with this page in place | PASS, 35.8 s |
| `basic.headless` | FAIL on `1fe61d33`, see above; PASS on the repair, 31.6 s |
| `persistence.headless.battle`, `.list`, `.saves`, `.settings`, `.exit` | PASS, 71.9, 41.6, 31.9, 30.0 and 62.5 s |
| `persistence.headless.lan.compatibility`, `.host`, `.return` | PASS, 9.1, 13.1 and 11.4 s; `.return` again on the repair, 21.4 s |
| `campaign.headless.lan.start`, `.outcomes` | PASS, 91.2 and 27.6 s |
| `camp.headless.lan.spectator`, `survivors.headless.lan-privacy` | PASS, 15.6 and 26.8 s |
| Test classes of task 1, 2 and 3 | 150, 118 and 77 passed, 0 failed, 0 skipped |
| Test classes of task 4 | 105 passed, 0 failed, 0 skipped |
| Self-tests of `persistence-drivers` and `survivors-drivers` | 260 passed, 0 failed, 0 skipped |

The rows ran on `1fe61d33`. The repair after it touches only the helper of the drivers, so `basic.headless` and `persistence.headless.lan.return` ran again and the others did not.

## Changed and not run

- `survivors-lan.cjs` needs a window. Only its self-tests ran. 09-23 runs it.

## What a later plan must know

- **Plan 14:** `SessionEntry.Of` is null while a player has no entry. A waiting player needs its own answer there and in `JoinedState`. The first message must name every kind that `JoinedState.Read` knows.
- **Plan 15:** `lan.second` starts a second game with one profile. The replacement of a silent game has no row yet, because no driver may kill a guest before 09-15 names the case.
- **Plan 24:** `FoundationSpectator.Copy` is the catalog. `FoundationSpectator` and `FoundationSpectatorPanel` have no free method.
- A driver that compares the sentence uses `tools/lan-checks/entry-text.cjs`.

## Not proven yet

- The look of the sentence in a window, with one line and with two.
- The replacement of a silent connection between real processes. Tests without the game prove it.
- The sentences for a dead and for a taken survivor in the running game. Tests prove them.
- Two computers. All processes ran on one.

## Left on the disk

The output of the 32 test runs of this plan is still in `.local/runs/game-tests`. The cleanup command refused, because another session holds `desktop.lock` for its window tests. It can go when that lock is free.

## Self-Check: PASSED

Every created file and every commit above exists. `basic.repository` passed with this page in place.
