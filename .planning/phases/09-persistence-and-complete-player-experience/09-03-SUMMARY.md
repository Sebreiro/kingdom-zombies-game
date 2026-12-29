---
phase: 09-persistence-and-complete-player-experience
plan: "03"
subsystem: saves-core
status: complete
tags: [saved-run, frozen-configuration, run-pin, resume, player-links, snapshot-version-3, long-proof]
requires: ["09-02: session-save.json contract and its ranges in campaign-limits.json"]
provides: [RunDocuments, SessionSettings, HostSettings, HostRange, RunSettings, RunPin, SavedRun, RunResume, SessionLinks, snapshot version 3, SavedDaysTests.Play]
affects: ["plan 04 wraps the refusals and writes the body to disk", "plan 25 plays SavedDaysTests.Play twice", "every plan that loads a run"]
tech-stack:
  added: []
  patterns: [a pin is taken under the lock and built outside it, a saved run goes through the same strict restore as a snapshot]
key-files:
  created:
    - src/godot-game/core/content/RunDocuments.cs
    - src/godot-game/core/content/RunSettings.cs
    - src/godot-game/core/content/SessionSettings.cs
    - src/godot-game/core/content/HostSettings.cs
    - src/godot-game/core/content/HostRange.cs
    - src/godot-game/core/saves/SavedRun.cs
    - src/godot-game/core/session/RunPin.cs
    - src/godot-game/core/session/RunResume.cs
    - src/godot-game/core/session/ResumeEdits.cs
    - src/godot-game/core/session/SessionLinks.cs
    - src/godot-game/core/snapshot/SnapshotLinkData.cs
    - src/godot-game/tests/verification/SavedRunTests.cs
    - src/godot-game/tests/verification/SavedRunFieldTests.cs
    - src/godot-game/tests/verification/SavedDaysTests.cs
    - src/godot-game/tests/verification/SavedDaysRun.cs
    - src/godot-game/tests/verification/RunResumeTests.cs
    - src/godot-game/tests/verification/RunPinTests.cs
    - src/godot-game/tests/verification/FrozenConfigurationTests.cs
    - src/godot-game/tests/verification/SessionSettingsTests.cs
  modified:
    - src/godot-game/core/content/RunDefinitions.cs
    - src/godot-game/core/session/SessionPersistence.cs
    - src/godot-game/core/session/SessionOpening.cs
    - src/godot-game/core/session/FoundationSession.cs
    - src/godot-game/core/snapshot/RunSnapshotCodec.cs
    - src/godot-game/core/snapshot/RunSnapshotDocument.cs
    - src/godot-game/core/snapshot/SnapshotInventoryRecords.cs
    - src/godot-game/core/snapshot/SnapshotPopulationValidation.cs
    - src/godot-game/core/KingdomZombies.Core.csproj
    - src/godot-game/core/snapshot/SnapshotDeathData.cs
    - src/godot-game/core/snapshot/SnapshotIntentData.cs
    - src/godot-game/core/snapshot/SnapshotItemReceiptData.cs
    - src/godot-game/core/snapshot/SnapshotLeaseData.cs
    - src/godot-game/core/snapshot/SnapshotLootData.cs
    - src/godot-game/core/snapshot/SnapshotParticipantData.cs
    - src/godot-game/core/snapshot/SnapshotPopulationData.cs
    - src/godot-game/core/snapshot/SnapshotSuccessionData.cs
    - src/godot-game/core/combat/CampCombatFixture.cs
    - src/godot-game/core/combat/RunCombatFixture.cs
    - src/godot-game/tests/verification/SurvivorsSnapshotTests.cs
    - src/godot-game/tests/verification/CampDefinitionsTests.cs
    - src/godot-game/tests/verification/CampaignDefinitionsTests.cs
    - src/godot-game/tests/verification/ReleaseQueueTests.cs
decisions:
  - "09-03: the script of the three days stands in its own class SavedDaysRun, and the field sweep in SavedRunFieldTests"
  - "09-03: samples of SavedDaysTests are 45 s of game time apart, because 30 s took 11.9 s of the 10 s"
requirements-completed: []
coverage:
  - id: D1
    description: "A run saved in a fight equals the run that went on, two game days later"
    verification:
      - kind: unit
        ref: "SavedRunTests.SavedRun_TwoDaysLater_EqualsTheRunThatWentOn"
        status: pass
    human_judgment: false
  - id: D2
    description: "A run opened under any profile obeys its first command with the right survivor"
    verification:
      - kind: unit
        ref: "RunResumeTests"
        status: pass
    human_judgment: false
  - id: D3
    description: "Edited files never reach a saved run"
    verification:
      - kind: unit
        ref: "FrozenConfigurationTests.Phase09_E021_SameSaveTwice_AfterFileEdits_GivesTheSameValues"
        status: pass
    human_judgment: false
  - id: D4
    description: "Every sampled state of three days with guests can be saved and opened"
    verification:
      - kind: unit
        ref: "SavedDaysTests.SavedDays_ThreeDaysWithGuests_EveryStateOpens"
        status: pass
    human_judgment: false
  - id: D5
    description: "A wrong field of the run is refused with one kind of exception, or the run opens and goes on"
    verification:
      - kind: unit
        ref: "SavedRunFieldTests.SavedRun_EveryBrokenField_IsRefusedOrOpens"
        status: pass
    human_judgment: false
metrics:
  completed: 2026-12-29
actuals:
  tokens: 44300
  tasks: 4
  commits: 4
plan_head_before: 60de8e05e99ab46395a673ceee700aa0f30d1aa4
plan_head_after: 921761246376918e2f5fed93c8c0620ab10972bc
---

# Phase 9 Plan 03: The saved run in core Summary

**One moment of a running game becomes bytes with its 17 files, its settings and its run. A session opened from these bytes is byte for byte the run that went on, also two game days after a save in the middle of a fight.**

A player sees nothing new. There is no save file and no screen yet, so `requirements-completed` is empty.

## Commits

| Task | Commit | Subject |
| --- | --- | --- |
| 1 | `a72ace23` | feat(09-03): turn one moment of a run into bytes and open it again |
| 2 | `8be5b305` | feat(09-03): keep all 17 files and the survivor of each player in a run |
| 3 | `c0bfd4fa` | feat(09-03): let whoever loads a run act at once with the right survivor |
| 4 | `92176124` | feat(09-03): prove that a saved run is the same run |

## Final signatures

```csharp
// core/content
public static ImmutableArray<string> RunDocuments.RulePaths { get; }
public static RunDocuments RunDocuments.Read(Func<string, int, byte[]?> read)
public byte[]? RunDocuments.Bytes(string path, int limit)
public RunDocuments RunDocuments.With(string path, byte[]? bytes)
public static RunSettings RunSettings.From(RunDocuments documents)
    // StartNight, DaySeconds, NightSeconds, StageDays, NightWavePercent, RetaliationPercent
public static SessionSettings SessionSettings.Parse(ReadOnlyMemory<byte> json)
    // ParticipantLimit, ConnectionLossSeconds, JoinTimeoutSeconds, AutosavesPerRun, SavesAtDawn, Host
// core/session
public static (int day, bool night)? RunPin.Look(FoundationSession session)
public static RunPin? RunPin.Take(FoundationSession session)      // null for a closed or lost run
public SavedRun RunPin.Build(RunSettings settings)                // off the lock; Day, Night, Victory
public static FoundationSession RunResume.Open(SavedRun saved, string sessionId, string playerId, string actorId, string label)
public static long RunResume.LastSequence(FoundationSession session)
// core/saves
public byte[] SavedRun.ToBody()
public static SavedRun SavedRun.FromBody(ReadOnlyMemory<byte> json)
```

- `FromBody` and `Open` refuse only with `InvalidDataException`. The codes are `SAVED_RUN_BODY`, `SAVED_RUN_DOCUMENTS`, `SAVED_RUN_SETTINGS`, `SAVED_RUN_DEFEAT` and `SAVED_RUN_SEQUENCE`. A wrong link inside the run gives `RUN_SNAPSHOT_LINKS`.
- The body has the members `documents`, `settings` and `run`. The inner snapshot has version 3 and at most 64 player links.

## Tests that changed, and why

| Test | Change |
| --- | --- |
| `SurvivorsSnapshotTests` | Three version numbers: 2 became 3, versions 1 and 2 are both refused, and the unknown one is 4 |
| `CampDefinitionsTests` | The list of run files has the 17th path |
| `CampaignDefinitionsTests` | Seventeen files, also in the name of the test |
| `ReleaseQueueTests` | The helper gives the new required argument `links: []`. The plan does not list this file |
| `SavedRunTests.SavedRun_OpenedWithNewIds_HasNoOldId` | A test of task 1, changed in task 3: a link holds the player ID of the old host on purpose. The test checks this link and then looks for old IDs in the rest |

## The long proof

Measured alone, with one thread, on the final code:

| Test | Time |
| --- | --- |
| `SavedDays_ThreeDaysWithGuests_EveryStateOpens` | 6.4 s |
| `SavedRun_OpenedEveryTenSeconds_EqualsOneRun` | 2.6 s |
| `SavedRun_TwoDaysLater_EqualsTheRunThatWentOn` | 1.9 s |
| `SavedRun_EveryBrokenField_IsRefusedOrOpens` | 1.9 s |
| Both cases of `Dawn_SavedInTheDawnStep_HappensOnce` | 0.3 s each |
| `SavedRunTests`, `SavedRunFieldTests`, `SavedDaysTests`, `RunResumeTests`, `RunPinTests`, whole run | 18.1 s |
| `FrozenConfigurationTests` and `SessionSettingsTests`, the sum of their tests | about 0.9 s |

The sum is about 19 s of the 20 s, so there is little room left. Beside other work the times grow: an earlier form of these tests took 28.7 s for the three days alone when all classes ran in parallel.

- `SavedDaysTests` took **74 samples**, at least 20 of them also opened by a guest. All 16 states of its list were there.
- The long proof found **no difference** between a saved run and one that went on, and **no refused state**. So nothing was repaired because of it. Everything that failed on the way was the test itself: its script, its counts or its item lookup.
- Before task 4, one real fault came up in task 3: a run without old things opened with a saved layout for old things. `RestoreInventory` no longer writes one.

## Checks

| Check | Result |
| --- | --- |
| `basic.strict-build`, at the end | pass |
| `SavedRunTests`, `SavedRunFieldTests`, `SavedDaysTests`, `RunResumeTests`, `RunPinTests` | 34 of 34, 18.1 s |
| `FrozenConfigurationTests`, `SessionSettingsTests`, `SurvivorsSnapshotTests`, `CampDefinitionsTests`, `CampaignDefinitionsTests`, `CampTrialMemoryTests`, `ContainerDepthTests`, `ReleaseQueueTests`, `SavedCounterTests` | 120 of 120, 10.7 s |
| `ArchitectureRuleTests`, `NamespaceRuleTests`, `EngineBoundaryTests`, once | 19 of 19, 7 min 15 s |
| `basic.repository` | pass |
| `edge-check.cjs 09` | exit 1, as wanted now: E001, E014, E015, E016, E017 and E021 are no longer missing, 47 edges of later plans are |
| `Phase09_E0(01|14|15|16|17)_` in `SavedRunTests`, `Phase09_E021_` in `FrozenConfigurationTests` | 5 and 1 |

**RED and GREEN.** Task 2: 23 of 83 tests failed before the code, then 83 of 83 passed. Task 3: 18 of 20 failed against empty methods, two of them partly because of the test set-up, then all passed. The classifier `check tdd-red-evidence` did not run for these tasks. Task 4 only adds proofs, so it has no RED of its own. Each test stands in the same commit as its code.

## Deviations from the plan

- **Two more test files.** A class may have 20 methods. So the field sweep stands in `SavedRunFieldTests`, and the script of the three days in `SavedDaysRun`. `SavedDaysTests.Play` is still the one entry.
- **The sweep does not send each case through `FromBody`.** It reads the run part with `RunSnapshotCodec.Parse`, shares one set of documents, and counts the exceptions that `FromBody` wraps as refused. `Open_BrokenContent_GivesOneKindOfException` checks the wrapping itself. Most stash items are left out, and the test checks that the kinds of fields stay the same.
- **Samples every 45 s, not 30 s.** With 30 s there were 96 samples and the test took 11.9 s. Calm steps are still 5 s.
- **Own `Kill` in the script** instead of `CampDefeatTests.Slay`: with this many people the places of `Slay` lie beyond the travel limit.
- **More in the script than the plan says.** Just before the last dawn everybody without a player dies and the host waits over the dawn, so the state "player waits" is a real one. One late zombie is put far away at that time, so the state "zombie retreat" does not depend on luck. Dead players ask for a survivor as soon as they may. `left.portal.1` gets its full health back before the second squad, otherwise the squad destroys it before the dusk.
- **Ten more warriors in the fight of `SavedRunTests`.** Without them the camp falls before the two days are over. For the same reason `Later` steps at most 10 s.
- **5 s steps** in the ten-minute proof and in the day loops of `RunResumeTests`, for the time limit.
- **`RunDocuments.With` takes `byte[]?`**, so a test can take a file away. `RunDefinitions.Load` is split into two methods because of the size limits.
- **No static `Lazy` for the prepared run.** The times fit without it.

## Decisions taken without the creator

All are small and stand above. `09-DECISIONS.md` has no new entry, the last one is still U-26.

## For later plans

- **Plan 04:** the refusals are plain `InvalidDataException` with a code in the text. `DefinitionFault` does not exist yet. A capture of a late day has about 470 KB; to restore it took about 22 ms and to encode it about 5 ms in one measurement.
- **Plan 25:** `SavedDaysTests.Play()` without a callback gave equal bytes in two plays. A temporary test checked this once, before the late zombie was added and with other sample times. Your test has to prove it for the present script.
- **After `Open` the guests are gone.** They join again with new bindings. The run remembers the survivor of each player.
- **Command numbers** go on from `RunResume.LastSequence`, not from 0.
- **A new list in the snapshot** needs a place in `ResumeEdits` when it holds a session, player or binding ID.
- **`expectedConfig` in `tests/scenarios/survivors-packaged.cjs`** does not name the session file. It also lacks other files, so it was left as it is.

## Not proven yet

- Nothing writes a save to disk, and no screen offers one.
- No packaged game and no game window ran in this plan.
- The whole `basic.pure` selection did not run. The orchestrator runs it at the end of the phase.

## Self-Check: PASSED

All files of the front matter exist, and all four commits are ancestors of `HEAD`.
