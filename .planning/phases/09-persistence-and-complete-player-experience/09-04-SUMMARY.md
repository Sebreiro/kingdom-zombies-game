---
phase: 09-persistence-and-complete-player-experience
plan: "04"
subsystem: saves-disk
status: complete
tags: [save-container, save-store, retention, damaged-saves, stored-enums, save-hold]
requires: ["09-03: RunPin, SavedRun, RunResume and the refusal codes of a saved run", "09-02: application/config/version and autosavesPerRun"]
provides: [SaveContainer, SaveHeader, SaveKind, SaveReason, SaveException, SaveConversions, SaveStore, SaveEntry, RunEntry, RunListing, SaveHold, RootPlaces.SaveDirectory, RootPlaces.Release, RootPlaces.Modified]
affects: ["plan 05 puts the store into the game", "plan 09 fills SaveConversions", "plan 12 kills the game at the stops of SaveHold", "every plan that adds a value to a stored enum"]
tech-stack:
  added: []
  patterns: [a save is read back from the disk before it gets its name, retention goes by number and runs last, file names are checked by building them again]
key-files:
  created:
    - src/godot-game/core/saves/SaveContainer.cs
    - src/godot-game/core/saves/SaveConversions.cs
    - src/godot-game/core/saves/SaveException.cs
    - src/godot-game/core/saves/SaveHeader.cs
    - src/godot-game/core/saves/SaveHeaderText.cs
    - src/godot-game/core/saves/SaveKind.cs
    - src/godot-game/core/saves/SaveReason.cs
    - src/godot-game/game/foundation/automation/SaveHold.cs
    - src/godot-game/game/foundation/saves/RunEntry.cs
    - src/godot-game/game/foundation/saves/RunListing.cs
    - src/godot-game/game/foundation/saves/SaveEntry.cs
    - src/godot-game/game/foundation/saves/SaveFolder.cs
    - src/godot-game/game/foundation/saves/SaveStore.cs
    - src/godot-game/tests/verification/SaveEnumTests.cs
    - src/godot-game/tests/verification/SaveFileTests.cs
    - src/godot-game/tests/verification/SaveHoldTests.cs
    - src/godot-game/tests/verification/SaveListTests.cs
    - src/godot-game/tests/verification/SaveStoreTests.cs
  modified:
    - src/godot-game/game/foundation/LocalFile.cs
    - src/godot-game/game/foundation/RootPlaces.cs
    - src/godot-game/tests/verification/CampaignCostTests.cs
    - .planning/phases/09-persistence-and-complete-player-experience/09-DECISIONS.md
decisions:
  - "U-27: unknown header fields are left alone, fields outside their limits are shown empty, version numbers fit into 32 bits"
  - "U-28: a folder or link with the name of a save takes its number, and a copied file never names the run where it lies"
  - "09-04: names and paths stand in SaveFolder, the order of a save in SaveStore"
requirements-completed: []
coverage:
  - id: D1
    description: "A run written to a file opens as an equal run"
    verification:
      - kind: unit
        ref: "SaveStoreTests.Write_OneRun_ReadsBackEqual"
        status: pass
    human_judgment: false
  - id: D2
    description: "Every bad file has its own reason, and no file crashes the game"
    verification:
      - kind: unit
        ref: "SaveFileTests"
        status: pass
    human_judgment: false
  - id: D3
    description: "Whatever step of a save fails, all earlier files keep their bytes"
    verification:
      - kind: unit
        ref: "SaveStoreTests.Write_FaultAtEachStep_KeepsEveryEarlierFile"
        status: pass
      - kind: unit
        ref: "SaveStoreTests.Write_ReaderRefuses_KeepsEveryEarlierFile"
        status: pass
    human_judgment: false
  - id: D4
    description: "A renamed, moved or inserted value of a stored enum turns a test red"
    verification:
      - kind: unit
        ref: "SaveEnumTests.StoredEnums_KeepNameAndNumber"
        status: pass
    human_judgment: false
  - id: D5
    description: "A killed game leaves all earlier saves good"
    verification:
      - kind: unit
        ref: "SaveListTests.Phase09_E020_LeftoverOfAKilledSave_IsNotListed"
        status: pass
    human_judgment: true
    rationale: "Only the files that a kill leaves are tested here. No real game was killed. Plan 12 does that with SaveHold."
metrics:
  completed: 2026-12-29
actuals:
  tokens: 37200
  tasks: 4
  commits: 5
plan_head_before: 658391d8a653042f54852a91886cf05d99ab9b40
plan_head_after: 43bf7b75142cd000255504e78e1048ce27c3834d
---

# Phase 9 Plan 04: Save files and the save folder Summary

**A run is written to one checked `.kzsave` file, read back from the disk before it gets its name, listed with a plain reason when it is bad, and no fault of a save takes an older one away.**

A player sees nothing new: no screen uses the store before plan 05. So `requirements-completed` is empty.

## Commits

| Task | Commit | Subject |
| --- | --- | --- |
| 1 | `3d845941` | feat(09-04): write a run to one file and read it back |
| 2 | `6817f317` | feat(09-04): give every bad save file its reason |
| 3 | `d9986393` | feat(09-04): keep every older save whatever goes wrong |
| 3, repair | `75b8a65a` | fix(09-04): keep odd letters out of the names of the test rows |
| 4 | `43bf7b75` | feat(09-04): name the places of the saves and let a test stop a save |

## Final signatures

```csharp
// core/saves
public const int SaveContainer.MaximumFileBytes = 33_554_432;
public const int SaveContainer.MaximumBodyBytes = 67_108_864;
public static byte[] SaveContainer.Write(SaveHeader header, SavedRun run)
public static (SaveHeader? header, SaveReason reason) SaveContainer.Check(ReadOnlyMemory<byte> file)   // never throws
public static SavedRun SaveContainer.Read(ReadOnlyMemory<byte> file, SaveConversions? conversions = null)
public enum SaveKind { Manual, Dawn, Exit }
public enum SaveReason { None, Space, Access, Write, Read, Cut, Empty, Changed, UnknownContent, Release, Gone, Delete }
public sealed class SaveException : Exception { public SaveReason Reason { get; init; } }
public sealed record SaveHeader     // the caller gives: Release, RunId, RunName, Kind, Day, Night, Victory, SavedAt
                                    // the store and the container give: Sequence, Format, Compatibility, BodyLength, BodyLimit, BodySha256
// game/foundation/saves
internal SaveStore(string directory, Action<string, string>? publish = null, Action<string>? hold = null, Func<string, long>? modified = null)
internal string? SaveStore.RetentionFault { get; }
internal SaveEntry SaveStore.Write(SaveHeader header, SavedRun run)   // throws SaveException
internal RunListing SaveStore.List()                                 // never throws, deletes nothing
internal SavedRun SaveStore.Read(SaveEntry entry)                     // throws SaveException
internal SaveReason SaveStore.Delete(SaveEntry entry)
internal SaveReason SaveStore.DeleteRun(string runId)
internal sealed record SaveEntry    // RunId, Sequence, Kind, Header?, Reason, SavedAt, Loadable
internal sealed record RunEntry     // RunId, Name?, Saves
internal sealed record RunListing   // Runs, Reason
// game/foundation
internal static void LocalFile.Replace(string path, byte[] bytes, Action<string, string>? publish = null, Action<string>? hold = null)
internal static string RootPlaces.SaveDirectory()
internal static string RootPlaces.Release()
internal static long RootPlaces.Modified(string path)
internal SaveHold(string directory, TimeSpan longest)                 // debug only
internal static Action<string>? SaveHold.Open()                       // debug only, null outside a test run
internal void SaveHold.At(string point)
```

## Check row and test case

Each row was taken out of the code once, and the named cases failed.

| Row | Case in `SaveFileTests` |
| --- | --- |
| 1, 0 bytes | `Phase09_E018_EmptyFile_IsRefused`, `Check_EveryLength_NeverThrows` |
| 2, above 32 MB | `Check_AboveTheLargestSize_IsChanged` |
| 3, shorter than 12 bytes | `Check_EveryLength_NeverThrows` |
| 4, mark | `Check_OneChangedByte_IsFound` |
| 5, header length | `Check_HeaderLength_OutOfRange_IsChanged`, `Check_AboveTheLargestSize_IsChanged` |
| 6, header or its check sum not complete, both parts | `Check_EveryLength_NeverThrows` |
| 7, header check sum | `Check_OneChangedByte_IsFound` |
| 8, no JSON object or no version | `Check_HeaderWithoutItsVersion_IsChanged` |
| 9, other release | `Check_OtherRelease_ShowsItsFacts` |
| 10, header field | `Check_HeaderFieldOutsideItsLimit_IsChanged` |
| 11, body too short | `Check_EveryLength_NeverThrows` |
| 12, body too long | `Check_OneChangedByte_IsFound` |
| 12, body check sum | `Phase09_E019_DamagedTwice_SameReason`, `Check_OneChangedByte_IsFound` |
| Limit while unpacking | `Read_UnpackedSizeIsALie_IsChanged` |

The mutation of the row "unknown content" did not build, so it was not tried. `Read_UnknownItem_NamesTheReason` asserts that reason by name.

The same was done with the store. Without the read before the move, all three rows of `Write_ReaderRefuses_KeepsEveryEarlierFile` and both rows of `Write_FileDamagedOnTheDisk_IsNotMoved` failed. With retention before the move, 14 of 38 tests failed, among them all four rows of `Write_FaultAtEachStep_KeepsEveryEarlierFile`.

`SaveEnumTests` was seen red with a value put into the middle of `WaveKind`, and the change was taken back. It showed `WaveKind: Defense=0, Retaliation=1, Probe=2, Regular=3` and this message: "An enum of the saves has changed. Saves hold its numbers. A new value goes to the end, and this table gets the new line. No value is renamed, moved or removed. docs/architecture/saves.md says what else a released format needs." The walk found exactly the 20 enums of the plan.

## Size and time

Debug build, median of five, one thread. A temporary test measured it and is not committed.

| World | File | Body before packing | `Write` as a whole | Strict read alone |
| --- | --- | --- | --- | --- |
| Ordinary run after 5 s | 26,005 bytes | 254,653 bytes | 26.0 ms | 18.3 ms |
| 100 survivors, 300 zombies, 500 corpses | 86,672 bytes | 2,841,691 bytes | 274.5 ms | 158.2 ms |

The targets were 1,000 ms and 500 ms. The slowest single write of the largest world took 458.7 ms, the first one. The largest world is a built scene with many equal values, so it packs well. A real late day may give a larger file.

## Checks

| Check | Result |
| --- | --- |
| `basic.strict-build`, after each task and at the end | pass. It failed twice on the way: a line of 121 characters in task 1, and the banned `Environment.TickCount64` in task 4 |
| `SaveStoreTests`, `SaveListTests`, `ControlSettingsTests` | 60 of 61 passed, 1 skipped, 3.3 s. `ControlSettingsTests` is unchanged |
| `SaveFileTests`, `SaveEnumTests` | 35 of 35, 3.5 s |
| `SaveHoldTests`, `SaveStoreTests` | 45 of 45, 3.3 s |
| All six classes together on the final code | 102 of 103 passed, 1 skipped, 5.6 s |
| `ArchitectureRuleTests`, `NamespaceRuleTests`, `EngineBoundaryTests`, once | 19 of 19, 6 min 33 s |
| Release build | pass, and its DLL does not hold `save.hold`. The same check on the debug DLL ends with 1 |
| `basic.repository` | first run failed, see below; then pass |
| `edge-check.cjs 09` | exit 1, as wanted now: none of the eleven edges of this plan is missing, 36 edges of later plans are |
| `Phase09_E0(02|04|05|06|10|11|12|13|18|19|20)_` | 11 |

**Skipped on this system:** only `SaveListTests.List_LinkedFile_IsNotSeen`, because Windows does not let this user make a link to a file. Links to folders were tested with junctions, which need no right. `Delete_FileInUse_NamesTheReason` ran; on Linux it is skipped.

**Changed after the plan, by the orchestrator:** `basic.pure` accepts no skipped test, so a `Skip` would have made it fail. Both tests now run on every system. `List_LinkWithTheNameOfASave_IsNotSeen` always tries a link to a folder with the name of a save, and a link to a file only where the user may make one. This Windows user may not, so the link to a file is **not proven here**. `Delete_FileInUse_NamesTheReason` checks on Linux that the open file is gone. `SaveListTests`: 17 of 17, none skipped.

**RED and GREEN.** Task 1: test and code were written together, so its RED was not seen. Task 2: 33 of 34 tests failed first, two of them because of mistakes in the tests themselves; the last one guards a prohibition and was green. Task 3: 35 of 54 failed first. Task 4: 3 of 7 failed first; the other four say that nothing waits, so they were green with an empty stop. The classifier `check tdd-red-evidence` did not run. Tests stand in the same commit as their code.

## Deviations from the plan

- **[Rule 1, own bug] A test row broke the list of all tests.** The emoji of a row in `Phase09_E010_SameName_TwoRuns` became a control character in the console, so `--list-tests json` was no valid JSON. `basic.repository` and the edge check failed. The rows now have the labels `cyrillic`, `japanese` and `emoji`, and the names stand inside the test. Commit `75b8a65a`. Task 3 was already committed with this fault.
- **One more file: `SaveFolder`.** It holds the exact names, the paths and the links. The plan has these as private methods of `SaveStore`.
- **No `Assert.SkipWhen`.** The project bans `Assert`. The one row uses `Skip` with `SkipUnless`, and the links to folders are tests of their own.
- **The wait of `SaveHold` counts looks of 20 ms**, because the game may not read a clock there. 60 s can become somewhat longer.
- **The check for N-01 looks at names only in the header and in the run.** Inside the 17 documents it looks only at the texts, like the judge in `persistence-prohibitions.cjs`, because the rule files have the names `remoteAccess` and `remoteAssignment`.
- **The messages for an unknown site or clearing have only the code** and no ID, because the reader gives none.
- **Tests beyond the plan:** `Check_AboveTheLargestSize_IsChanged`, `Check_HeaderWithoutItsVersion_IsChanged`, `Write_FactsOutsideTheirLimit_AreRefused`, `Write_RunAboveTheLargestSize_IsRefused`, `Write_CraftedRunId_IsRefused`, `Write_LinkedFolder_IsRefused`, `List_LinkedFolders_AreNotSeen`, `List_LinkedFile_IsNotSeen`.

## Decisions taken without the creator

- **U-27:** small points of the form of the file.
- **U-28:** small points of the folder.

## For later plans

- **Plan 05** puts it together: `new SaveStore(directory: RootPlaces.SaveDirectory(), hold: SaveHold.Open(), modified: RootPlaces.Modified)`, the hold only inside `#if DEBUG`. Only one worker may call the store at a time. The caller logs `RetentionFault` after a save.
- **`SaveEntry.Header` can be there although the save is bad**, for example for another release. Use `Loadable` or `Reason`, never the header, to decide whether a save can be opened.
- **`RunEntry.Name` can be null** when no save of the run has a readable header.
- **A save whose content the reader refuses** has the reason `Changed`. The error of the reader is the inner exception.
- **Plan 09:** `SaveConversions` is an empty class, and `Read` takes it as its last argument.
- **Plan 12:** the driver writes `save.hold` and `save.go` under another name and renames them. A `save.go` from before the stop is deleted.
- **Text for a test row:** no letters outside plain ASCII in `InlineData`. See the first deviation.

## Not proven yet

- No real game was killed during a save. The tests put the leftovers of a kill on the disk by hand (E-20).
- `RootPlaces.SaveDirectory`, `Release` and `Modified` are only compiled. They need the engine, and nothing calls them yet.
- `SaveHold.Open` has no test of its own.
- Nothing ran on Linux. The error numbers of Linux are tested with made-up exceptions.
- The whole `basic.pure` selection did not run.

## Self-Check: PASSED

All files of the front matter exist, and all five commits are ancestors of `HEAD`.
