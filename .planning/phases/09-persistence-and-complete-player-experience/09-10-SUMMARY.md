---
phase: 09-persistence-and-complete-player-experience
plan: "10"
subsystem: configuration-core
status: complete
tags: [configuration, validation, error-parts, U-04, E-26, N-02]
requires: ["09-03: RunDocuments and the saved rule files", "09-26: the texts config.reason.*"]
provides: [DefinitionFault, DefinitionReason, DefinitionReader, FieldRules, FaultCause, FieldFault, FieldPath, ConfigurationMutation, RunCampDefinitions.MaximumPhaseSeconds]
affects: ["plan 11 shows the parts on the settings screen", "plan 12 uses them in the LAN list", "plan 25 starts with the sweep and sets the documented range of the two phase lengths to 1,800"]
tech-stack:
  added: []
  patterns: [a refusal names the element and not a path text, the path comes from the place in the bytes, the parts travel inside the InvalidDataException]
key-files:
  created:
    - src/godot-game/core/content/DefinitionCause.cs
    - src/godot-game/core/content/DefinitionFault.cs
    - src/godot-game/core/content/DefinitionReader.cs
    - src/godot-game/core/content/DefinitionReason.cs
    - src/godot-game/core/content/FaultCause.cs
    - src/godot-game/core/content/FieldFault.cs
    - src/godot-game/core/content/FieldPath.cs
    - src/godot-game/core/content/FieldRules.cs
    - src/godot-game/tests/verification/ConfigurationErrorTests.cs
    - src/godot-game/tests/verification/ConfigurationExampleTests.cs
    - src/godot-game/tests/verification/ConfigurationMutation.cs
  modified:
    - src/godot-game/core/content/CombatDefinitionsReader.cs
    - src/godot-game/core/content/InventoryDefinitionsReader.cs
    - src/godot-game/core/content/JsonFields.cs
    - src/godot-game/core/content/RunDefinitions.cs
    - src/godot-game/core/content/RunDocuments.cs
    - src/godot-game/core/content/SessionSettings.cs
    - src/godot-game/core/camp/definitions/CampBuildingRulesReader.cs
    - src/godot-game/core/camp/definitions/CampBuildingsReader.cs
    - src/godot-game/core/camp/definitions/CampJobsReader.cs
    - src/godot-game/core/camp/definitions/CampStructuresReader.cs
    - src/godot-game/core/camp/definitions/CampWorldReader.cs
    - src/godot-game/core/camp/definitions/MapIdReader.cs
    - src/godot-game/core/camp/definitions/RunCampDefinitions.cs
    - src/godot-game/core/campaign/definitions/CampaignFields.cs
    - src/godot-game/core/campaign/definitions/CampaignRules.cs
    - src/godot-game/core/campaign/definitions/PortalPlaceReader.cs
    - src/godot-game/core/campaign/definitions/PortalReader.cs
    - src/godot-game/core/campaign/definitions/ProgressionReader.cs
    - src/godot-game/core/campaign/definitions/SpitReader.cs
    - src/godot-game/core/campaign/definitions/WeightTable.cs
    - src/godot-game/core/campaign/definitions/ZombieLootReader.cs
    - src/godot-game/core/campaign/definitions/ZombieReader.cs
    - src/godot-game/game/foundation/RootResources.cs
    - src/godot-game/tests/verification/CampClockTests.cs
    - src/godot-game/tests/verification/CampDefinitionsTests.cs
    - .planning/phases/09-persistence-and-complete-player-experience/09-DECISIONS.md
decisions:
  - "U-42: a right value that has a slash in it is shown whole, because a host has to type it"
  - "U-43: a fraction above 0 is shown as from 0.001, and one below 1 as up to 0.999"
  - "U-44: four rules for IDs keep the reason Other, and the test holds the full list"
  - "U-45: an old word in a field that is still used gives Fixed with the word to use, not Retired"
requirements-completed: []
coverage:
  - id: D1
    description: "A wrong value in any of the 17 files is refused with file, field, value and reason"
    requirement: DATA-03
    verification:
      - kind: unit
        ref: "ConfigurationErrorTests.Sweep_EveryField_NamesFileFieldValueAndReason, ConfigurationExampleTests.Example_EachFile_ReadsLikeTheContract"
        status: pass
    human_judgment: false
  - id: D2
    description: "A missing, an empty and a too large file have three reasons (E-26)"
    verification:
      - kind: unit
        ref: "ConfigurationErrorTests.Phase09_E026_MissingOrEmptyFile_NamesTheFile"
        status: pass
    human_judgment: false
  - id: D3
    description: "No old message changed and no document that loaded is refused now"
    verification:
      - kind: other
        ref: "Comparison of 112,128 changed files with the start commit, a scratch test that is not in the branch"
        status: pass
    human_judgment: false
  - id: D4
    description: "A day and a night of 30 minutes load, play, save and restore (U-04)"
    verification:
      - kind: unit
        ref: "ConfigurationErrorTests.Time_ThirtyMinutes_AreAccepted, CampClockTests.Clock_ThirtyMinutePhases_SurviveARestore"
        status: pass
    human_judgment: false
  - id: D5
    description: "The game starts with the changed reader of the native resource tree"
    verification:
      - kind: other
        ref: "survivors.headless.start"
        status: pass
    human_judgment: false
metrics:
  duration: 85 min
  completed: 2026-12-29
actuals:
  tokens: 75500
  tasks: 4
  commits: 4
plan_head_before: 4881ec3f56f4758eb11a5df0dd551dd4f0e20a55
plan_head_after: f2e06a81980d43b9600d056b3ee5ca4340f8a1ff
---

# Phase 9 Plan 10: Configuration errors with four parts Summary

**Each refusal of the 17 configuration files now says which file, which field, which value and why, with the numbers or the other field. A day and a night can last 30 minutes.**

A host who writes 0 for the night gets: `time.json`, `nightSeconds`, `0`, "Must be a number from 0.001 to 1800." No screen shows this yet. Plan 11 does that, so DATA-03 stays open.

## Commits

| Task | Commit | Subject |
| --- | --- | --- |
| 1 | `038630eb` | feat(09-10): give a wrong configuration value four parts |
| 2 | `652da156` | feat(09-10): name the exact reason in every reader |
| 3 | `4451365e` | feat(09-10): tell file errors apart and allow 30 minutes |
| 4 | `f2e06a81` | test(09-10): add one readable error for each file |

## For plans 11 and 12: the reasons

`DefinitionFault.Of(error)` finds the fault at any depth of an error. `File` has no folder. `Field` is a path with dots, and a row has its number: `stages.2.days`. `Value` is null when the field is missing. The key of the text is `config.reason.` and the name below.

| Reason | Text key ends with | Parts besides file, field and value | What `Other` holds |
| --- | --- | --- | --- |
| `WholeRange` | `whole-range` | `Minimum`, `Maximum` | |
| `Range` | `range` | `Minimum`, `Maximum` | |
| `Step` | `step` | `Step` | |
| `Empty` | `empty` | none, `Value` is null | |
| `Number` | `number` | none | |
| `Relation` | `relation` | `Other` | the other field: `walkSpeedUnitsPerSecond`, or `items.json: IT-07.maxStack` for one in another file. Some name a whole group, like `map-sites.json: walls` |
| `Fixed` | `fixed` | `Other` | the right value: `6`, `false`, `null`, a word, `true or false` for a free flag, `-1 or 1` for a direction |
| `Unknown` | `unknown` | none | |
| `Twice` | `twice` | none, the place is the second one | |
| `Entries` | `entries` | none, the place is the list or the object | |
| `Text` | `text` | none | |
| `Retired` | `retired` | none | |
| `Format` | `format` | none, `Field` is empty and `Value` null | |
| `MissingFile` | `missing-file` | the same | |
| `EmptyFile` | `empty-file` | the same | |
| `LargeFile` | `large-file` | the same, and `Maximum` is 65536 | |
| `Other` | `other` | none. Only four rules for IDs, see U-44 | |
| `NameEmpty` | `name-empty` | not used yet, plan 11 | |
| `NameLong` | `name-long` | not used yet, plan 11 | |
| `Scaled` | `scaled` | not used yet, plan 11 sets `Other` and `Maximum` | the scaled number |

- The placeholders of the texts are `{minimum}`, `{maximum}`, `{step}`, `{field}` for `Relation` and `{expected}` for `Fixed`. `ConfigurationExampleTests.Sentence` fills them, and plan 11 can do the same.
- `Entries` also stands for an object with the wrong members. Its text speaks of a list.
- A wrong value in one file can make a value of another file wrong. The fault then names the other file, and `Other` names the field that was changed.
- `Value` can have a slash, and so can `Other` of `Fixed` for eight fields (U-42). These are names inside the game files.

## The sweep, for plan 25

It gives wrong values to each distinct field of a file. Both test classes together, 47 tests, took 10.5 s. The limit is 30 s.

| File | Refused | Still load |
| --- | --- | --- |
| `buildings.json` | 317 | 8 |
| `combat.json` | 277 | 87 |
| `food-wildlife.json` | 299 | 60 |
| `inventory.json` | 125 | 204 |
| `items.json` | 86 | 36 |
| `jobs.json` | 548 | 442 |
| `map-sites.json` | 472 | 398 |
| `portals-assaults.json` | 381 | 5 |
| `run.json` | 165 | 52 |
| `session-save.json` | 176 | 6 |
| `structures.json` | 303 | 284 |
| `survivors.json` | 206 | 163 |
| `time.json` | 108 | 3 |
| `towers.json` | 311 | 34 |
| `zombie-loot.json` | 438 | 22 |
| `zombie-progression.json` | 288 | 0 |
| `zombies.json` | 281 | 29 |
| Sum | 4,781 | 1,833 |

"Still load" is no fault by itself. It also counts changed values that are allowed. Plan 25 looks for fields without an effect there.

**A known gap for plan 25.** Made-up item sizes can stop a run with `RUN_INVENTORY_BATCH` when the loot of a zombie does not fit. Plan 09 found this. The reader that could refuse such files is `ZombieLootReader.CheckMandatory`. It looks only at money and arrows in empty pockets. No check was added here, because a new one could refuse a file that a kept save holds.

## Old messages and old saves

A scratch test changed every field of the files in many ways, 112,128 times, and wrote down each message. The list of the start commit and the list of the end differ in three lines: `daylightSeconds` with 600.0001, 601 and 1200 loads now. So no message changed, and nothing is refused that loaded before.

This comparison found a fault of my own first commit: `038630eb` changed 1,126 of these messages, all for texts with half a character. Task 2 repaired it. The scratch test is not in the branch. The existing test classes still compare many messages.

## What came first, the test or the code

- Task 2: the sweep came first. 17 of 24 tests failed, one for each file, with 3,137 wrong refusals.
- Task 3: the tests came first. 20 of 83 failed. `File_WrongBytes_IsAFormatError` passed at once, because task 1 had built it.
- Task 4 has only tests, and they passed at once.

## Existing tests that changed

Only `CampDefinitionsTests`: 600.001 became 1800.001, as planned. `CampClockTests` got one new test.

## Deviations from Plan

1. **Tests in two classes.** With all tests in one class it would have had more than 20 methods. The examples, the texts, N-02 and the session file alone are in `ConfigurationExampleTests`. Whoever runs `ConfigurationErrorTests` must run both.
2. **A slash in `Other`** for eight fields (U-42). The test allows it only when the text equals the shipped value.
3. **`Fixed` and not `Retired`** for the old words in `source`, `sources` and `shortage` (U-45).
4. **[Rule 1 - Bug]** The changed messages for half a character, see above. Commit `652da156`.
5. **More than planned:** `Field` is also made one line and cut at 128 characters. A test for `SessionSettings.Parse`. Each example is also compared with its whole sentence.
6. `HostSettings` and `HostRange` hold no checks, so they did not change.

No fault outside of the phase was found, so there is no issue draft.

## Checks

| Check | Result |
| --- | --- |
| `basic.strict-build` | pass at the end of each task. Many earlier runs failed on format and analyzer rules and were repaired |
| The 12 classes of task 2, with `SaveFileTests`, `SaveStoreTests`, `RunResumeTests`, `FrozenConfigurationTests` | 426 of 426, 42 s |
| The classes of task 3 | 100 of 100, 18 s |
| All classes of tasks 2, 3 and 4 together at the end | 474 of 474, 46 s, none skipped |
| `survivors.headless.start` | pass, 76 s |
| `asset-bindings.cjs --check` | `PASS asset-bindings valid=180` |
| `basic.repository` | pass, 131 s, with this summary in it. It read this file without this result and the self-check |
| `ArchitectureRuleTests`, `NamespaceRuleTests`, `EngineBoundaryTests` | 19 of 19, 11 min 27 s |
| `edge-check.cjs 09` | E026 is no longer missing. It still names edges of later plans |
| `git diff --stat` for the game content | empty |

## Not proven

- No player saw these errors. Plan 11 shows them.
- A missing, empty or too large file in the native resource tree was not tried in the running game. `RootResources` compiles, and the game starts with it. The tests cover what the core does with its three results.
- The sweep changes one field at a time and takes the first row of each list. The examples cover some later rows.
- No game window and no packaged build ran.

## For later plans

- A new check needs a place and a cause: `FieldRules.Require(condition, field, place, cause)`, or `CampaignFields.Refuse` in a campaign table. The short forms without a reason are gone.
- An element can be named only while its document is open. For a field of another file, write the text `jobs.json: army.count`.
- `fields-foundation.json` still says 1,000,000 for the two phase lengths. Plan 25 sets it to 1,800.

## Self-Check: PASSED

The eleven new files exist, and the four commits are in the branch.
