---
phase: 07-camp-economy-and-development
plan: "09"
subsystem: core-clock, foundation-hud, foundation-audio
tags: [csharp, camp-clock, dawn-events, hud, audio, tier-1]

requires:
  - phase: 07-camp-economy-and-development
    provides: "07-01 RunCampClock seam and dawn hooks, 07-02 TimeSettings, 07-03 FoundationCampCopy, 07-05 public Clock header and CampEvents"
provides:
  - "Host-only camp clock: DT-02 600/300 s phases turned at exact boundary instants, Nightfall/Dawn events, opening dawn, current-day processed IDs, dawn hooks in DT-02 order"
  - "RunCampClock.Duration, DawnEventId, Outstanding, Segment and Segments for 07-10, 07-12, 07-16 and 07-22"
  - "TXT-01 HUD clock with the 30 s night warning and the moved world hint"
  - "Engine-free FoundationCampAudio cue table, resource checks, mix rules and once-per-event ledger, plus the guarded Godot player"
  - "frames.ndjson campClock and campCues observation fields"
affects: [07-10, 07-12, 07-13, 07-16, 07-22, 07-24, 07-25, 07-26, 07-27, 07-28, 07-30, 07-31]

actuals:
  tokens: 22700
  tasks: 4
  commits: 4
plan_head_before: a8a6541d49961e39a31b63b36ae82c5211672dfc
plan_head_after: 3b979126e384293838c2e1ac26865669c0125055
plan_close_gate: blocked-handoff

tech-stack:
  added: []
  patterns:
    - "The clock crosses at most 128 whole cycles a step one boundary at a time and jumps older cycles arithmetically, so a long step stays bounded"
    - "Engine-free resource half linked into tests, plus a Godot partial whose every engine call sits in an exact presenter tuple"

key-files:
  created:
    - src/godot-game/game/foundation/FoundationCampAudio.cs
    - src/godot-game/game/foundation/FoundationCampAudio.Player.cs
    - src/godot-game/tests/verification/Phase07ClockTests.cs
    - src/godot-game/tests/verification/Phase07CampAudioTests.cs
  modified:
    - src/godot-game/core/RunCampClock.cs
    - src/godot-game/game/foundation/FoundationHudState.cs
    - src/godot-game/game/foundation/FoundationHud.Live.cs
    - src/godot-game/game/foundation/FoundationRoot.cs
    - src/godot-game/game/foundation/Foundation.tscn
    - src/godot-game/game/foundation/FoundationDiagnostics.cs
    - src/godot-game/tests/verification/EngineAccessPolicy.cs
    - src/godot-game/tests/verification/KingdomZombies.Phase1.Tests.csproj
    - src/godot-game/tests/verification/FoundationLinkedSources.cs

key-decisions:
  - "The camp clock saturates instead of overflowing: a phase ending at long.MaxValue never ends, and the clock stops in the night before a day that int cannot number, so Step(long.MaxValue) stays valid"
  - "A step crossing more than 128 whole day-night cycles jumps the older cycles arithmetically, without events or dawn effects; the newest boundaries are replayed one at a time with events and dawns"
  - "Opening dawn: a run's first Step processes day InitialDay's six dawn IDs and the RefillPlants and IntroduceWildlife hooks, and appends no Dawn event"
  - "Processed always holds only the current day's dawn.{day}.{event} IDs; each dawn replaces the list"

requirements-completed: []

coverage:
  - id: D1
    description: "Exact host clock boundaries, Nightfall/Dawn events and the TXT-01 HUD clock with the night warning"
    requirement: "ECON-03"
    verification:
      - kind: unit
        ref: "Phase07ClockTests#ClockTracer_FreshSession_SchedulesOnFirstStep, ClockTracer_NightfallBoundary_ReachesHudText, HudClock_LastThirtySeconds_WarnsOnlyInDaylight, HudClock_MissingClockOrSchedule_ReadsNull, Phase07_E001_PhaseTurnsAtExactBoundaries, Phase07_E002_SplitStepsMatchOneStep"
        status: pass
    human_judgment: false
  - id: D2
    description: "Dawn events once in DT-02 order, opening dawn, restore without replay or loss, guest convergence, step segments"
    requirement: "ECON-05"
    verification:
      - kind: unit
        ref: "Phase07ClockTests#ClockDawn_FirstStep_ProcessesOpeningDawnOnce, ClockSegments_LongStep_SplitsAtEveryBoundary, Phase07_E003_RestoredClockNeverReplaysDawn, Phase07_E004_PeersConvergeOnOneHostClock, Phase07_E165_EmptyDawnRecordsIdentitiesOnly, Phase07_E166_DawnEventsFollowSourceOrder"
        status: pass
    human_judgment: false
  - id: D3
    description: "Camp AU cue table pinned to the packaged catalog, packs and PCM banks; tampered inputs fail closed; one play per committed event inside the mix limits"
    verification:
      - kind: unit
        ref: "Phase07CampAudioTests (6 methods)"
        status: pass
    human_judgment: false
  - id: D4
    description: "Native composition of the copy and audio, the hint geometry and the campClock/campCues diagnostics"
    verification:
      - kind: integration
        ref: "check.cjs --case basic.headless bf4073ed; --group phase06.headless d3b2ee15; verification/check.cjs --case engine.source-policy 47bf7cba"
        status: pass
    human_judgment: false

duration: 33min
completed: 2026-12-01
status: complete
---

# Phase 7 Plan 09: Host Camp Clock, HUD Clock and Camp Cues Summary

**The camp clock now advances only from host elapsed time. It turns at the exact DT-02 boundary instants (600 000 ms nightfall, 900 000 ms dawn), even inside one long step. Each turn commits one Nightfall or Dawn event, and each dawn runs its six DT-02 events once in source order under current-day `dawn.{day}.{event}` identities. A TXT-01 HUD clock with the 30 s night warning sits above the panels. An engine-free cue table and ledger play each committed camp event once, through a guarded player. The plan-close `--pr` gate is blocked by two 07-01 seam assertions that the live clock contradicts. Under this plan's hand-off rule, they go to 07-26 and the orchestrator.**

## Performance

- **Duration:** about 33 min (13:27Z to 14:00Z, 2026-12-01)
- **Tasks:** 4 of 4
- **Files:** 4 created, 9 modified (1863 insertions, 11 deletions)

## Accomplishments

- **Task 1, tracer (857ac8e):**
  - `RunCampClock.Duration` and the scheduling of an open phase.
  - Exact-instant transitions with `night.{day}` and `dawn.{day}` subjects, appending the newest `MaximumEvents` events.
  - `FoundationHudState.ClockView`, `ReadClock`, `NightWarningMilliseconds` (30 000) and `WarningGlyph` (`!`).
  - The HUD clock backplate, warning glyph and text. The hint moves to (636, 36, 290, 97).
  - `FoundationRoot._campCopy`. The hint now hides whenever `WorkspaceInput?.CapturesWorld == true`.
  - Tracer gate: the automated verify passed again before expansion (strict build, Phase07ClockTests 4/4, Phase07CampWireTests 22/22, engine.source-policy, basic.headless).
- **Task 2 (8419458):**
  - `DawnEventId`, `Outstanding` and `Segment`/`Segments`.
  - The private `Dawn` step completes the current day's outstanding events: the opening dawn, or the remainder after a partial restore.
  - Each dawn transition clears `Processed`, then processes the new day's events.
  - The `refill-plants` and `introduce-wildlife` hooks are called. `advance-day`, `update-stage`, `retreat-eligible-zombies` and `autosave` are recorded only.
  - Eight behaviors were added, including edges E001–E004, E165 and E166. Phase07ClockTests passes 12/12.
- **Task 3 (6ffd141):**
  - `FoundationCampAudio.cs` is engine-free and linked into the proof project and `FoundationLinkedSources.Paths`, per the orchestrator amendment.
  - It holds the 18-row cue table, `EventCue`, `BoundKeys`, `ParseCatalog`, `ParsePack`, `BoundSamples`, `ValidHeader`, `VerifyPcm`, `VolumeDb`, `Victim` and `Ledger`.
  - Phase07CampAudioTests passes 6/6.
- **Task 4 (3b97912):**
  - `FoundationCampAudio.Player.cs` adds the guarded loader and the one-shot `AudioStreamPlayer` pool under the `CampAudio` container.
  - Nine `_presenters` tuples were added.
  - `FoundationRoot` gains `_campAudio` and calls its observe, reset and dispose.
  - `FoundationDiagnostics` adds `campClock` and `campCues`.
  - The scene `Hint` offsets are now 636/36/926/133.

## Delivered names (for later plans)

- **RunCampClock:**
  - `Duration(RunDefinitions, bool night)`: ceiling milliseconds, so 0.0015 s lasts 2 ms.
  - `DawnEventId(int day, string dawnEvent)` = `dawn.{day}.{event}`.
  - `Outstanding(State, RunDefinitions)`: the current day's unprocessed IDs, in authored order.
  - `Segment(From, To, Day, Night)` and `Segments(State, RunCamp.Interval)`, computed from the post-tick state. If a step crossed more than 260 boundaries, the oldest segment starts at `Previous`.
  - Event subjects: `night.{day}` (Nightfall) and `dawn.{day}` (Dawn). Event `At` is the boundary instant.
- **Opening-dawn contract (07-12, 07-16):**
  - The first Step of a run processes day 1's dawn. `RefillPlants` and `IntroduceWildlife` then run once for day 1, and once at every later dawn.
  - A wildlife-free Tier-1 camp sets both `livingWildlifeCap` (run.json) and `livingCap` (food-wildlife.json) to 0, as `Phase07_E165` does.
  - `dawn.{day}.introduce-wildlife` is the zone/day batch identity.
- **Phase and time (07-10, 07-16, 07-22):** read `camp.Clock.Night`, and split timed work with `RunCampClock.Segments(clock, interval)` in the same tick.
- **HUD:**
  - Controls: `RunHud/ClockBackplate`, `RunHud/ClockBackplate/ClockWarning` and `RunHud/ClockBackplate/Clock`.
  - `FoundationHud.Clock` holds the current `ClockView`.
  - The constructor is `FoundationHud(Control, MainThreadGateway, FoundationCampCopy, Action)`.
  - `FoundationRoot._campCopy` is the only copy instance (07-13, 07-24 and 07-25 reuse it).
- **Audio:**
  - `FoundationCampAudio.Load(MainThreadGateway)`, `Observe(FoundationRunReadback?, Node)`, `Reset()`, `Dispose()` and `Played` (`{EventId}:{Kind}:{RouteId}`, newest 64).
  - 07-25 adds its triggers through the same table and ledger.
  - Bound kinds: Dawn → day, Nightfall → night, Payment, SaleProceeds, Recruited, JobAssigned and OrderAccepted.
- **Diagnostics:** each frames.ndjson row carries `campClock` (Day, Night, RemainingMilliseconds, Warning, Text, or null) and `campCues` (the played list).
- **Final `_presenters` tuples:** all are on `src/godot-game/game/foundation/FoundationCampAudio.Player.cs|KingdomZombies.Foundation.FoundationCampAudio`:
  - `Load(MainThreadGateway)`
  - `ReadDocument(MainThreadGateway,string)`
  - `ReadSample(MainThreadGateway,Sample,Bank)`
  - `Observe(FoundationRunReadback?,Node)`
  - `Start(Play,Node)`
  - `Reset()`
  - `Dispose()`
  - `Reap()`
  - `Stop(long)`

## Verification

| Command | Revision | Invocation | Result |
|---|---|---|---|
| `check.cjs --case basic.strict-build` (per task) | each task | 6c672481, 1b092831, f88ace5e, 4deae579 | PASS 1/1 |
| `--filter-class *Phase07ClockTests` | Task 2 | — | 12/12, 0 failed, 0 skipped |
| `--filter-class *Phase07CampAudioTests` | Tasks 3, 4 | — | 6/6 |
| `--filter-class *Phase07CampWireTests` | Tasks 1, 2 | — | 22/22 |
| `--filter-class *Phase07SaleTests` | Tasks 1, 2 | — | 9/9 |
| `--filter-class *Phase07CampSeamTests` | Tasks 1, 2 | — | 19/21: the two hand-off failures below |
| Phase06WorldTests, FoundationMovementTests, Phase06SnapshotTests | Task 2 | — | 6/6, 2/2, 8/8 (Step(long.MaxValue) stays valid) |
| `verification/check.cjs --case engine.source-policy` | Tasks 1, 4 | 4b19698e, 47bf7cba | PASS 1/1 |
| `check.cjs --case basic.headless` | Tasks 1, 4 | 7ec4e427, bf4073ed | PASS 1/1. Frames carry `campClock` and `campCues`, with no CAMP_ error |
| `workspace-cleanup.cjs` | 3b97912 | n/a | 120.6 GiB free on the checkout drive, 12.9 GiB on the profile drive |
| `check.cjs --pr` | 3b979126e384293838c2e1ac26865669c0125055 (clean) | `11b0e347-405f-415d-827b-4e6d2040ae25` | **FAIL 3/4.** basic.strict-build, basic.repository and basic.headless pass. basic.pure ran 363 tests: 361 passed and 2 failed. Both failures are the hand-off methods below. Neither is in the 07-01 baseline (d9838c4d had none) |
| `check.cjs --group phase06.headless` | 3b97912 | `d3b2ee15-7f3c-4e48-9896-36abca20e343` | PASS 6/6 |

Known and not a `--pr` failure: R-67.positive (`SuppressionTests.Scan_ActualRepository_AcceptsExactPermissions`) still fails at `EngineGeneratedTests.VerifyProducer`, with the same stale `phase1-baseline-mtp` signature. 07-30 rebinds it. The other two SuppressionTests methods pass, including the linked-source equality check that the amendment requires.

No game window opened. No rendered group, rule suite, edge census or binding chain ran.

## Hand-offs

- **07-26 and the orchestrator: blocking the plan-close gate.** Two 07-01 tests in `Phase07CampSeamTests.cs` contradict the clock this plan must deliver. That file is 07-07's in wave 3, and this plan may not edit it. Recorded in WINDOWS.md entry 45.
  1. `CampSeam_EveryPublication_CarriesTheCamp`, line 28: `Root(session).Camp.ShouldBeSameAs(initial)` after `Step(100)`. The first Step now schedules `PhaseEndsAt` and records the opening dawn, as the ClockTracer behavior and the opening-dawn truth require. Suggested fix: assert sameness across the unrelated publish only, after a first Step.
  2. `CampSeam_MalformedCampData_RejectsAtomically`, via `RejectEveryCampMember` (line 584): after `Step(10)`, nulling `Camp.Clock.PhaseEndsAt` is a valid unscheduled clock, so the restore no longer rejects. Suggested fix: skip the null mutation for `PhaseEndsAt`, or tighten `RunCampClock.Validate` in 07-26.
- **07-26 (Validate):** may also require processed IDs of the form `dawn.{Day}.{known event}` and a `PhaseEndsAt` after Elapsed.
- **07-30:** rebind `FoundationRoot.cs` (pack-index), every changed C# file (including the new FoundationCampAudio files, EngineAccessPolicy.cs and the proof project) and `docs/code/engine-generated-spans.json`. The `phase1-baseline-mtp` csproj pin also clears R-67.positive.
- **07-27 and 07-28:** read `campClock` and `campCues` in frames.ndjson. The rendered clock is `RunHud/ClockBackplate/Clock`. Record the native once-per-event observation of AU-20 there, and the rendered one in 07-31. No listening verdict is claimed (Phase 9).

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Correctness] The clock saturates and bounds long steps**
- **Found during:** Task 1 (the 07-08 note: `Phase06WorldTests` and `FoundationMovementTests` step by the whole remaining `long` range).
- **Issue:** A per-boundary loop over `long.MaxValue` ms never ends, and the day number overflows `int`.
- **Fix:**
  - `Skip` jumps all but the newest 128 whole cycles arithmetically.
  - A phase whose end would pass `long.MaxValue` ends at `long.MaxValue`, which is treated as never.
  - The clock stops in the night before day `int.MaxValue + 1`.
  - Skipped cycles produce no events and no dawn effects.
- **Commit:** 857ac8e.

**2. [Rule 3 - Blocking] `ReadSample` takes the bank**
- **Issue:** `ValidHeader` needs the bank's frame count.
- **Fix:** the signature is `ReadSample(MainThreadGateway, Sample, Bank)`, and the tuple matches it. Two further presenter helpers were added, `Reap()` and `Stop(long)`, as the plan allows ("any stop or reap helper").
- **Commit:** 3b97912.

**3. [Rule 1 - Test correctness] Bound sample count**
- `payment` and `order-begin` share `action.2862.full`, so the seven bound keys map to five distinct samples.
- **Commit:** 6ffd141.

**4. [Rule 1 - Test design] E004 compares by revision**
- Guests trail the host by one publication. The test therefore records the host's public Clock and CampEvents at every revision, and compares each guest world with the host world at the guest's own roster revision. It then requires the final Elapsed of 4000 ms and equality with the current host clock.
- **Commit:** 8419458.

### TDD note

Task 2 carries `tdd="true"` on an execute plan. As in 07-01 through 07-08, its tests were written with the implementation and committed in the same task commit, because the hooked strict build rejects test code that does not compile. This is recorded in WINDOWS.md entry 44.

**Total deviations:** 4 auto-fixed, none architectural. **Impact:** one presenter signature differs from the plan text. The plan-close gate is blocked by the hand-off above.

## Known Stubs

None added. The dawn hooks `RefillPlants` and `IntroduceWildlife` stay 07-01's identity stubs. They are owned by 07-16 and 07-12 and are already recorded.

## Threat surface

T-07-41 to T-07-45 are mitigated as planned:
- T-07-41: current-day IDs only, plus E003 and E166.
- T-07-42: the bounded replay and saturation, with at most 256 events per tick.
- T-07-43: an identity `Reconcile`, plus E004.
- T-07-44: strict parsing, the header and PCM checks, and CAMP_AUDIO_ codes before an instance exists.
- T-07-45: the bounded FIFO ledger, freshness, cooldown, overlap and the global limit.

No other endpoint, file access or trust boundary was added.

## Cleanup

The results were recorded first. Then `workspace-cleanup.cjs --apply --path` deleted only the `imported-game` payloads of runs 7ec4e427, bf4073ed, 11b0e347 and d3b2ee15. All reports stay until the phase ends.

## How to reproduce

From the worktree root at 3b97912, with `PHASE1_ROOT` set to that root for direct DLL runs:

```
node src/godot-game/tools/game-tests/check.cjs --case basic.strict-build
dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class *Phase07ClockTests
dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class *Phase07CampAudioTests
dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class *Phase07CampSeamTests
node src/godot-game/tools/verification/check.cjs --case engine.source-policy
node src/godot-game/tools/game-tests/check.cjs --pr
node src/godot-game/tools/game-tests/check.cjs --group phase06.headless
```

## Self-Check: PASSED

All four created files exist. Commits 857ac8e, 8419458, 6ffd141 and 3b97912 are on HEAD, and `git rev-list --count a8a6541..HEAD` is 4. The plan-close `--pr` gate is not passed; see Hand-offs.

## Orchestrator-authorized fix

Commit b86fd38 (`test(07-09): align camp seam tests with the real clock`) closes the `--pr` hand-off. It changes only `Phase07CampSeamTests.cs`. `CampSeam_EveryPublication_CarriesTheCamp` now asserts that the first step keeps Territory, Sites, People, Resources and Guards by reference. It also asserts no events, NextEventSequence 1, the header (day 1, daylight, 0, 600 000) and the day-1 dawn identities as processed. `RejectEveryCampMember` drops only the `Clock.PhaseEndsAt = null` case, which is now a valid open phase; 07-26 re-adds it with CLOCK_PHASE_END. `basic.strict-build` passed. `--filter-class *Phase07CampSeamTests` passed 21/21. `check.cjs --pr` on clean b86fd38 passed 4/4 (invocation `5a8aa67e-9921-4e35-8aab-8b4bdca32938`); basic.pure ran 363 tests and none failed.
