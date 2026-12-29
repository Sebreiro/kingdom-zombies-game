---
phase: 09-persistence-and-complete-player-experience
plan: "09"
subsystem: saves-core
status: complete
tags: [save-format, conversion, old-layout, issue-39, inventory, camp]
requires: ["09-03: a restored run without old things has no saved layout", "09-04: SaveContainer, SaveHeaderText and SavedRun", "09-05: SaveStore"]
provides: [SaveConversions, "SaveContainer.Check and Read with a chain of steps", CampDeposit, RunSavedLayout.Resettled, RunSavedLayout.Refused, InventoryCellSearch.RoomIn, InventoryCellSearch.StashRoom, docs/architecture/saves.md]
affects: ["plan 16 adds the other failures of a save", "plan 22 plays the acceptance row of SAVE-07 and SAVE-08", "every later release that changes a configuration file or the run part"]
tech-stack:
  added: []
  patterns: [each edit of the items goes through RunInventory.WithItems, an old thing takes the present rules part by part when it is touched, a search asks for the room and never for the saved size]
key-files:
  created:
    - src/godot-game/core/saves/SaveConversions.cs
    - src/godot-game/core/camp/CampDeposit.cs
    - src/godot-game/tests/verification/SaveConversionTests.cs
    - src/godot-game/tests/verification/OldLayoutTests.cs
    - src/godot-game/tests/verification/OldLayoutItemTests.cs
    - docs/architecture/saves.md
  modified:
    - docs/architecture/README.md
    - src/godot-game/core/saves/SaveContainer.cs
    - src/godot-game/core/saves/SaveHeaderText.cs
    - src/godot-game/core/camp/RunCampPolicy.cs
    - src/godot-game/core/camp/CampTrials.cs
    - src/godot-game/core/camp/duty/GatherDuty.cs
    - src/godot-game/core/camp/duty/HandGoods.cs
    - src/godot-game/core/camp/duty/HaulDuty.cs
    - src/godot-game/core/camp/duty/HuntDuty.cs
    - src/godot-game/core/camp/duty/RoleDuty.cs
    - src/godot-game/core/camp/duty/ShelterDuty.cs
    - src/godot-game/core/camp/duty/StoreCarry.cs
    - src/godot-game/core/combat/RunCombatRefill.cs
    - src/godot-game/core/inventory/CarriedPlacement.cs
    - src/godot-game/core/inventory/InventoryCellSearch.cs
    - src/godot-game/core/inventory/RunInventory.cs
    - src/godot-game/core/inventory/RunInventoryRules.cs
    - src/godot-game/core/inventory/RunItemTransfer.cs
    - src/godot-game/core/inventory/RunSavedLayout.cs
    - src/godot-game/core/inventory/RunStash.cs
    - src/godot-game/core/session/SessionRevisions.cs
    - src/godot-game/core/snapshot/SnapshotInventoryRecords.cs
    - src/godot-game/tests/verification/CampMovementTests.cs
    - src/godot-game/tests/verification/CampTrialMemoryTests.cs
    - src/godot-game/tests/verification/CampaignCostTests.cs
    - src/godot-game/tests/verification/ContainerDepthTests.cs
    - src/godot-game/tests/verification/RunResumeTests.cs
    - .planning/phases/09-persistence-and-complete-player-experience/09-DECISIONS.md
decisions:
  - "U-39: the saved layout holds only old things, so one line of a test from plan 03 changed"
  - "U-40: a container may take its present size when it had a mark; that it was empty is proved at the edit"
  - "U-41: a test looks at the memory of the camp trials itself, because no run can show any more that it was cleared"
requirements-completed: []
coverage:
  - id: D1
    description: "A save of an older format opens through its steps, and its file stays equal (E022)"
    verification:
      - kind: unit
        ref: "SaveConversionTests.Phase09_E022_OlderFormat_FileStaysEqual, OlderFormat_AllItemsAreThere"
        status: pass
    human_judgment: false
  - id: D2
    description: "A camp works for a day on an old layout and the step never throws (issue 39)"
    verification:
      - kind: unit
        ref: "OldLayoutTests"
        status: pass
    human_judgment: false
  - id: D3
    description: "A player can take an old thing out and cannot put it back where it does not fit"
    verification:
      - kind: unit
        ref: "OldLayoutItemTests, through the edit of the session and not through the screen"
        status: pass
    human_judgment: false
  - id: D4
    description: "A save of another release is listed, refused and kept"
    verification:
      - kind: unit
        ref: "SaveConversionTests, the five tests through SaveStore"
        status: pass
    human_judgment: false
  - id: D5
    description: "The rule for later releases is written down"
    verification:
      - kind: other
        ref: "docs/architecture/saves.md, basic.repository"
        status: pass
    human_judgment: false
metrics:
  duration: 60 min
  completed: 2026-12-29
actuals:
  tokens: 31800
  tasks: 4
  commits: 5
plan_head_before: 1bf289633089a76bdcdec183971a570d659b4c4d
plan_head_after: 67371b382606f8adadef07387764f5171c66387e
---

# Phase 9 Plan 09: Older saves Summary

**A save of an older format opens through conversion steps, and its file stays as it is. A thing that no longer fits stays in its place until somebody touches it, a player can take it out, and it never stops the run.**

`compatibility` is still 1. No older save became unreadable. The first release has no older format, so the steps are proved with a made-up one.

The requirements SAVE-04, SAVE-07 and SAVE-08 stay open. Their rules are built here, but plan 16 adds other failures of a save, and plan 22 plays the acceptance row.

## Commits

| Task | Commit | Subject |
| --- | --- | --- |
| 1 | `0eefd120` | feat(09-09): open a save of an older format through its steps |
| 2, move only | `d1c4ab54` | refactor(09-09): give the deposit of camp workers a class of its own |
| 2 | `ec40e3ed` | feat(09-09): keep the camp at work with things of an older save |
| 3 | `eed5c88b` | test(09-09): prove that a save of another release is refused and kept |
| 4 | `67371b38` | docs(09-09): write down what an older save depends on |

## Issue 39

The test stood before the fix. The step ended with this exception:

```text
System.IO.InvalidDataException : RUN_CAMP_INVENTORY
  at KingdomZombies.Core.Session.SessionRevisions.AdvanceCamp(...) SessionRevisions.cs:230
```

Three of the five cases failed with it: a larger size, a higher stack limit, and the club of a warrior who changes the job. The other two, a lower stack limit and a size without any room, passed before the fix too. They keep it that way.

The pull request text of the phase must name issue 39 as closed. It was only read here and is still open.

## How it works now

- `RunInventory.WithItems` is the one way for an edit. With a saved layout it calls `RunSavedLayout.Resettled`, without one it costs one null check.
- `Resettled` gives a touched thing each present rule that it can keep, and takes the mark away when no old part is left. An edit that breaks a present rule makes the layout `Refused`, and such an inventory is never valid.
- `RunStash.Deposit` gives null for a refused result. So a worker keeps the goods and goes on.
- Every search asks `InventoryCellSearch.RoomIn` or `StashRoom`. They give the smaller of the saved and the present size.

## What came first, the test or the code

- Task 1: tests and code were written together. The tests were not seen failing without the code.
- Task 2: the tests of issue 39 came first, as above. The other tests of old layouts came after the code. Four of them failed at first, and each time the test was wrong, not the code.
- Task 3: all five tests passed at once. Plan 04 and task 1 had already built the behavior, so `SaveContainer` needed no repair.

## Existing tests that changed

| Test | Change | Why |
| --- | --- | --- |
| `CampMovementTests` | Two calls name `CampDeposit` | Planned |
| `ContainerDepthTests` | The layout gets the definitions | Planned |
| `CampaignCostTests` | The same. The rows "container at a lower saved limit" and "saved stack at its old limit" expect true | Planned. The present rules allow both |
| `CampTrialMemoryTests.Restore_IntoALivingSession_ForgetsTheAnswers` | Both sessions end with the same activity, and the memory must be a new one | Planned in part, see U-41. It failed when `ForgetTrials` was taken out for one run |
| `RunResumeTests.Restore_NothingOld_HasNoSavedLayout` | The layout has one entry, not one for each thing | Not planned, see U-39 |

`Phase06_E119` passes unchanged.

## Deviations from Plan

**Rules in another form**

1. `KeepsIdentities` does not ask whether the container is empty at the end of the step (U-40).
2. A saved limit of container levels below the present one makes no layout, because everything it allowed is legal.
3. Goods may go into a container that lies too deep. Only another container may not.
4. The check of a player's move, `RunItemTransfer.CheckPlacement`, uses the same room as the searches. The plan did not name this file.

**Tests in two classes.** One class would have had 27 methods, and the limit is 20. The six tests with one thing are in `OldLayoutItemTests`. Whoever runs `OldLayoutTests` must run both.

**Comment in `SessionRevisions`.** The old reason for `ForgetTrials` was no longer true.

No fault outside of the phase was found, so there is no issue draft.

## Checks

| Check | Result |
| --- | --- |
| `basic.strict-build` | pass at the end, 55 s. Several earlier runs failed on format and analyzer rules and were repaired |
| `SaveConversionTests`, `SaveFileTests`, `SaveStoreTests`, `SaveListTests` | 100 of 100, 6.0 s |
| The classes of the first command of task 2, with `OldLayoutItemTests` and `RunResumeTests` | 91 of 91, 9.0 s |
| `CampaignCostTests`, `CampCoherenceTests`, `SavedRunTests` | 77 of 77, 38.5 s |
| Ten more classes of camp, fight, death and saves | 128 of 128, 13.7 s |
| `OldLayoutTests` alone, sum of its tests | about 2.1 s, limit 10 s |
| `basic.repository` | first run failed, because the new page was not known to git yet. Pass after `git add`, 88 s |
| `ArchitectureRuleTests`, `NamespaceRuleTests`, `EngineBoundaryTests` | 19 of 19, 8 min |
| `edge-check.cjs 09` | E022 is no longer missing. It still exits with 1, for the edges of later plans |

**A try with random sizes.** A temporary test gave every item but money random sizes, limits and storage, and played about 1,000 steps with a save and a load in between. It is deleted again. In 24 tries `RUN_CAMP_INVENTORY` never came. Two of the first eight tries ended with `RUN_INVENTORY_BATCH`: the loot of a zombie did not fit into its made-up container, and it was not valid without a saved layout either. The later 16 tries stopped quietly at that error, so it is not known how many of them played to the end.

## Not proven

- No real older save exists, so no step for one was tried.
- Nobody moved an old thing on the screen. The tests use the edit of the session.
- The test of one day compares all gear and all money. Food and wood change in a day, so a lost piece of these would not show there.
- No game window and no packaged build ran.

## For later plans

- A new required field needs a higher `format`, a step and a kept save. `docs/architecture/saves.md` has the list.
- Never build a `RunInventory` with `new` for an edit, and never search in `StorageGrid` or `StashGrid` directly.
- `SaveConversionTests` has helpers for a save of an older format: `Chain`, `Older`, `Steps`.

## Self-Check: PASSED

The six new files exist, and the five commits are in the branch.
