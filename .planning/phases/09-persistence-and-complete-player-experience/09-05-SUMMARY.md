---
phase: 09-persistence-and-complete-player-experience
plan: "05"
subsystem: saves-client
status: complete
tags: [run-flow, save-service, run-menu, state-line, frame-record]
requires: ["09-01: the judge addresses", "09-04: SaveStore, SaveHeader, SaveReason and SaveHold", "09-26: the texts save.*, menu.run.address and run-settings.name.default"]
provides: [RunFlow, RunTools, RunStage, RunAdvert, ExitTarget, OpenRun, SaveService, SaveReport, SaveAnswer, SaveStage, RunMenuFacts, RunMenuMainPane, RunMenuCopy.SaveLine, RunMenuCopy.HostNote, PersistenceObservation, SaveObservation, FoundationEndpoint.DefaultPort]
affects: ["plan 06 uses Save with an exit kind and Ended", "plans 07 and 08 add entries to the run menu", "plans 11 and 12 use RunAdvert and the listing of SaveService", "all rows of the phase read persistence from the frame record"]
tech-stack:
  added: []
  patterns: [one owner of the running game, the world is copied on the main thread and written on a worker, one place turns a report into menu text]
key-files:
  created:
    - src/godot-game/game/foundation/setup/ExitTarget.cs
    - src/godot-game/game/foundation/setup/RunAdvert.cs
    - src/godot-game/game/foundation/setup/RunFlow.cs
    - src/godot-game/game/foundation/setup/RunStage.cs
    - src/godot-game/game/foundation/setup/RunTools.cs
    - src/godot-game/game/foundation/saves/OpenRun.cs
    - src/godot-game/game/foundation/saves/SaveAnswer.cs
    - src/godot-game/game/foundation/saves/SaveReport.cs
    - src/godot-game/game/foundation/saves/SaveService.cs
    - src/godot-game/game/foundation/saves/SaveStage.cs
    - src/godot-game/game/foundation/menu/RunMenuFacts.cs
    - src/godot-game/game/foundation/menu/RunMenuMainPane.cs
    - src/godot-game/game/foundation/automation/PersistenceObservation.cs
    - src/godot-game/game/foundation/automation/SaveObservation.cs
    - src/godot-game/tests/verification/SaveServiceBench.cs
    - src/godot-game/tests/verification/SaveServiceTests.cs
  modified:
    - src/godot-game/game/foundation/FoundationRoot.cs
    - src/godot-game/game/foundation/RootPlaces.cs
    - src/godot-game/game/foundation/RootScene.cs
    - src/godot-game/game/foundation/automation/FoundationDiagnostics.cs
    - src/godot-game/game/foundation/automation/FoundationNativeRegression.cs
    - src/godot-game/game/foundation/menu/FoundationMenu.cs
    - src/godot-game/game/foundation/menu/FoundationRunMenu.cs
    - src/godot-game/game/foundation/menu/RunMenuAction.cs
    - src/godot-game/game/foundation/menu/RunMenuControlsPane.cs
    - src/godot-game/game/foundation/menu/RunMenuCopy.cs
    - src/godot-game/game/foundation/menu/RunMenuEntry.cs
    - src/godot-game/game/foundation/menu/RunMenuModel.cs
    - src/godot-game/game/foundation/menu/RunMenuPanel.cs
    - src/godot-game/game/foundation/network/FoundationEndpoint.cs
    - src/godot-game/game/foundation/session/FoundationRuntimeState.cs
    - src/godot-game/tests/verification/ControlsPageModelTests.cs
    - src/godot-game/tests/verification/KingdomZombies.Verification.Tests.csproj
    - src/godot-game/tests/verification/RunMenuModelTests.cs
    - src/godot-game/tools/game-tests/headless.cjs
    - src/godot-game/tools/gameplay-checks/run-menu.cjs
    - .planning/phases/09-persistence-and-complete-player-experience/09-DECISIONS.md
decisions:
  - "U-29: the port shows in the address line of the host only when it is not 47778, the real usual port"
  - "U-30: a waiting save that another one replaces hears null, and a waiting dawn save goes before a repeated exit save"
requirements-completed: []
coverage:
  - id: D1
    description: "A solo player saves from the run menu, one file is written and the world goes on"
    verification:
      - kind: integration
        ref: "basic.headless, verifySave"
        status: pass
      - kind: unit
        ref: "SaveServiceTests"
        status: pass
    human_judgment: false
  - id: D2
    description: "Only solo and host have the entry Save game, and a guest never reads a save line"
    verification:
      - kind: unit
        ref: "RunMenuModelTests.RunMenu_Save_IsForSoloAndHostOnly, RunMenuModelTests.SaveLine_EveryReport_SaysWhatHappened"
        status: pass
    human_judgment: false
  - id: D3
    description: "The addresses that a host reads never get into its save file"
    verification:
      - kind: unit
        ref: "SaveServiceTests.Save_HostWithAGuest_HoldsNoAddress, SaveFileTests.Save_WithAGuest_HoldsNoAddress"
        status: pass
    human_judgment: false
  - id: D4
    description: "The card of the run menu is at most 640 px high and its buttons scroll"
    verification:
      - kind: unit
        ref: "RunMenuModelTests.ScrollHeight_CardStaysBelowTheLimit"
        status: pass
    human_judgment: true
    rationale: "Only the rule and the size of the solo card were checked. No picture was taken, and no run had a card that must scroll."
  - id: D5
    description: "Each frame record tells the screen, the run and the newest save"
    verification:
      - kind: integration
        ref: "basic.headless and lan-checks.network.tracer, frames.ndjson"
        status: pass
    human_judgment: false
metrics:
  duration: 50 min
  completed: 2026-12-29
actuals:
  tokens: 40500
  tasks: 4
  commits: 5
plan_head_before: e98dab9588eaabc4e06e985eea92342751ea6ed2
plan_head_after: 4e0bf96df3e319aa76f12414592aa184d7a001b4
---

# Phase 9 Plan 05: Save game in the run menu Summary

**A solo player and a host save from the run menu while the world goes on, a line under the button tells what happened, and a driver reads the same from each frame record.**

`requirements-completed` is empty on purpose. SAVE-01, WORLD-07 and SESSION-04 also need the dawn save, the exit save and loading, which come in later plans.

## Commits

| Task | Commit | Subject |
| --- | --- | --- |
| 1 | `1d5e3274` | refactor(09-05): give a run one owner |
| 2, split | `fa3ea86c` | refactor(09-05): split the main page of the run menu |
| 2 | `9b848156` | feat(09-05): save the game from the run menu |
| 3 | `84f435e9` | feat(09-05): tell what happened to a save |
| 4 | `4e0bf96d` | test(09-05): read saves from the frame record |

## Final signatures

```csharp
// F/saves
internal SaveService(SaveStore store, string release, Func<long> unixSeconds, Action<Action>? run = null, Action<string>? log = null)
internal bool Saving; internal SaveReport Report; internal SaveReport? Ended;
internal SaveAnswer Save(FoundationSession session, OpenRun run, SaveKind kind, Action<SaveReason?>? ended = null)
internal void Step(FoundationSession? session, OpenRun? run)
internal void List(Action<RunListing> done)
internal void Load(SaveEntry entry, Action<SavedRun?, SaveReason, InvalidDataException?> done)
internal void Delete(SaveEntry entry, Action<SaveReason> done)
internal void DeleteRun(string runId, Action<SaveReason> done)
// F/menu
internal sealed record RunMenuFacts     // Copy, Save, Seen, Name, Address; all required. Name is null for a guest
internal static (string text, bool error) RunMenuCopy.SaveLine(RunMenuFacts facts, long seen, bool busy)
internal static string RunMenuCopy.HostNote(RunMenuFacts facts)
internal static string RunMenuCopy.ReasonId(SaveReason reason)
internal static double RunMenuModel.ScrollHeight(double rows, double beside)
internal void RunMenuModel.Refuse(long now); internal bool RunMenuModel.Busy(long now)
// F/setup
internal RunFlow(RunTools tools, FoundationServices services, SaveService saves)
internal void RunFlow.Begin(OpenRun run, RunDocuments documents)
internal bool RunFlow.Act(RunMenuAction action)     // false only when a save was refused
internal static ImmutableArray<string> RunAdvert.Addresses(IReadOnlyList<string> all)
internal static string? RunAdvert.Reachable(IReadOnlyList<string> all, int port)
// F/network
internal const int FoundationEndpoint.DefaultPort = 47778;
```

Text keys in use: `save.action`, `save.busy`, `save.saving`, `save.done`, `save.auto-done`, `save.failed`, `save.auto-failed`, the ten `save.reason.*`, `menu.run.address`, `run-settings.name.default`. `SaveReason.Release` has no key. A new save cannot fail with it, so it shows `save.reason.write`.

## Size and coupling

Methods count constructors but not `Dispose`. The limits are 500 lines, 20 methods, 15 fields and 95 coupled types.

| Type | Lines | Methods | Fields | Coupled types |
| --- | --- | --- | --- | --- |
| `RunFlow` | 360 | 16 | 8 | 64 |
| `RootScene` | 309 | 19 | 15 | 73 |
| `FoundationRoot` | 285 | 14 | 10 | 80 |
| `RunMenuPanel` | 436 | 20 | 13 | 75 |
| `RunMenuModel` | 322 | 19 | 5 | not reported |
| `FoundationRunMenu` | 346 | 19 | 14 | 42 |
| `SaveService` | 307 | 15 | 12 | 33 |
| `RunMenuMainPane` | 190 | 10 | 8 | 37 |

What later plans must watch:

- `RunMenuPanel` has no room for a method, and `RootScene` none for a field.
- `RunMenuModel` has room for one method. A new page rule needs its own type, as the Controls page has.
- From `RunFlow`, joining moves out first (`Browse`, `JoinAddress`) into a `RunJoin`.
- From `RootScene`, `Report` moves out first. It touches 30 types alone.

## Changed steps of basic.headless

- After the click test, Down shows `Main/Save`. Enter saves; the menu stays open on Save.
- The record reaches `Done`, `Manual` and a number one higher.
- The clock of the survivor goes on by at least 200 ms. The `saves` folder of the test profile has one non-empty `-manual.kzsave` in the folder of the run. `addresses` finds nothing in the block `persistence`.
- Then Down shows `Main/Sound`, and the old steps go on. No old assertion was removed or loosened.
- `toMap` presses Down three times instead of twice. The plan did not name this second path through the main page.

**Time from the press to "Saved":** 0.35 s in each of two runs (0.351 and 0.348), with the key press of the driver in it. The world went on by 442 and 445 ms from the frame before the press until ten frames after the result.

No save lay in the real user folder of the game after the runs.

## Checks

| Check | Result |
| --- | --- |
| Task 1: strict build | failed 3 times on the way (long lines, an unused using), then PASS |
| Task 1: HubResourceRetentionTests, OutcomeCardTests, RunMenuModelTests, FoundationLanServicesTests | 51 of 51 |
| Task 1: `basic.headless` with the old driver | PASS, 1 min 26 s |
| Split: strict build, RunMenuModelTests, `basic.headless` | PASS, 10 of 10, PASS |
| Task 2, before the code: SaveServiceTests | 24 of 24 failed, as they should |
| Task 2: RunMenuModelTests, ControlsPageModelTests, SaveServiceTests | 41 of 41 |
| Task 3, before the code: RunMenuModelTests, SaveServiceTests | 8 of 43 failed, all of them new |
| Task 3: strict build | failed 3 times on the way (long line, indent, CA1001), then PASS |
| Task 3: the two classes, CampCopyTests, ControlsPageModelTests, FoundationLanServicesTests | 63 of 63 |
| Task 4: `basic.headless` | first run FAIL: "Up reaches the row of the map" timed out because of `toMap`. After the repair PASS |
| Task 4: `runner.test.cjs` | first call 27 of 29, because `KZ_GODOT` was not set in it. With it 29 of 29 |
| Task 4: `ExportRelease` build | PASS. `save.hold` is not in the release DLL (exit 0), and is in the debug DLL (exit 1) |
| Task 4: `lan-checks.network.tracer`, not asked for by the plan | PASS. Host: Menu, World. Guest: Menu, Browser, World, and no run |
| Final commit: strict build, `basic.repository` | PASS |
| Final commit: SaveServiceTests, RunMenuModelTests, OutcomeCardTests, HubResourceRetentionTests, CampCopyTests, ControlsPageModelTests | 98 of 98, 6 s |
| Final commit: `basic.headless` | PASS, 1 min 28 s |

`packages.lock.json` was restored after the release build. The folders `release-check` and `coupling-0905` below `.local/temp` were deleted with the cleanup command.

## Deviations from Plan

1. **[Rule 1] The port in the address line.** The plan names 24680 as the usual port. The game uses 47778. See U-29.
2. **[Rule 3] Files outside the list of the plan.** `FoundationNativeRegression` calls two changed constructors. `ControlsPageModelTests` holds the exact list of main entries. `SaveServiceBench` keeps `SaveServiceTests` below 20 methods. `SaveObservation` is a file of its own because nested types must be private. `RootPlaces` and `FoundationEndpoint` share the port. `CampCopyLoader`, which the plan lists, needed no change.
3. **[Rule 1] `toMap` in `headless.cjs`** needed one more step.
4. **Tests and code of a task stand in one commit.** The plan allows one commit per task. The tests were seen to fail first. The command `check tdd-red-evidence` was not run.

## Not proven yet

- No picture of the menu was taken. The solo card was 563 px high in a headless run. A card above 640 px, where the buttons really scroll, was tested only as a rule with numbers.
- The card of a host with its two lines was not measured.
- A failed save was tested with a store that fails, not in the running game.
- `Screen` was read as `Menu`, `Browser` and `World` in real runs. `Defeat` was not.
- No hosted run pressed Save game. The unit tests cover it.

## Known Stubs

None.

## Self-Check: PASSED

The 16 created files exist, and the five commits are on the branch. The working tree was clean before this summary.
