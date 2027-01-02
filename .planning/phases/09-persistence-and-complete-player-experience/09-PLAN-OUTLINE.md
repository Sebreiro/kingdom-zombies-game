# Phase 9 plan outline

This page fixes everything that two plans could disagree about. The authors of `09-01-PLAN.md` to `09-26-PLAN.md` work at the same time and see only this page and the documents. Details that belong to one plan stay in the research and are not repeated here.

Inputs, strongest first: [09-SPEC.md](09-SPEC.md), [09-CONTEXT.md](09-CONTEXT.md) (D-01 to D-16), [09-DECISIONS.md](09-DECISIONS.md) (U-01 to U-17 and later), [09-UI-SPEC.md](09-UI-SPEC.md), this page, [09-RESEARCH.md](09-RESEARCH.md) with its [core](09-RESEARCH-CORE.md), [client](09-RESEARCH-CLIENT.md) and [test](09-RESEARCH-TESTS.md) parts, [09-PATTERNS.md](09-PATTERNS.md), [09-VALIDATION.md](09-VALIDATION.md).

**Phase story.** **As a** solo or LAN player, **I want to** save, resume, join and reconnect to the complete campaign, with safe configuration changes, one shared explored map and finished screens, **so that** I can reliably go on with my run, alone or with others.

The ROADMAP goal is not written as a story. This one restates it and adds nothing. Every plan puts it at the top of its objective.

**First complete slice, done by plan 09-06.** The host starts a run, presses Save game while the world goes on, leaves, opens Load game, sees the run name, day, result, time, kind and compatibility of each save, chooses Load solo or Load hosted, and goes on from the saved moment. Everything after 09-06 makes this slice safer, wider or clearer.

**Shape: 26 plans in 22 waves.** 01 to 23 keep the numbers of the research, because the validation page uses them. Three plans were split, each into two kinds of work. The new halves are 24, 25 and 26, so no number has a second meaning.

| Split | First half | New half | Reason |
| --- | --- | --- | --- |
| 02 | 02: specification, session file, version | **26**: about 200 new texts | Two checks, two kinds of content. Phase 8 did the same with 08-03 and 08-05. 03 needs only the first half |
| 10 | 10: errors with four parts | **25**: unread fields go or get a reader | Both pass through more than 20 readers, and only the second changes the tables. The mutation test of 25 needs the errors of 10 |
| 14 | 14: a player without a survivor | **24**: joined, left and lost notices, name label | The first is the deepest core change of the phase. The second is one message and two views |

Executors run one after another in one worktree. Plans of one wave share no file and can change places.

## Paths

| Short | Path |
| --- | --- |
| `core/` | `src/godot-game/core/` |
| `F/` | `src/godot-game/game/foundation/` |
| `D/` | `src/godot-game/game/content/` |
| `V/` | `src/godot-game/tests/verification/` |
| `S/` | `src/godot-game/tests/scenarios/` |
| `T/` | `src/godot-game/tools/` |
| `P9/` | `.planning/phases/09-persistence-and-complete-player-experience/` |

A plan writes full paths in its front matter and in `<files>`. A plan number without the phase means a plan of this phase: "12" is 09-12.

## 1. Plans

- **Wave** is the order. Some waves are later than the dependencies need, on purpose: 09 and 10 wait until the first slice and the exit save work, and 17 waits because pull request 62 changes the same panel.
- **Requirements** goes into the front matter field `requirements`. Section 7 names the plan that closes each one.

| Plan ID | Objective | Wave | Depends On | Requirements |
| --- | --- | --- | --- | --- |
| 09-01 | Test base: one start step for all drivers, private folders, debug switches, planned rows, judges | 1 | none | SAVE-01, SESSION-01 |
| 09-02 | Specification and planning documents, session file with real values, release number | 1 | none | SAVE-06, DATA-01, DATA-02 |
| 09-03 | Open a run from its saved state in core | 2 | 09-02 | SAVE-03, SAVE-06, WORLD-04 |
| 09-26 | All new texts of the UI contract in the catalog | 2 | 09-02 | UX-07 |
| 09-04 | Save files and their folder | 3 | 09-03 | SAVE-02, SAVE-04 |
| 09-05 | Save game in the run menu | 4 | 09-01, 09-04, 09-26 | SAVE-01, WORLD-07, SESSION-04 |
| 09-06 | Main menu and Load screen | 5 | 09-05 | SAVE-02, SAVE-03, UX-01 |
| 09-07 | Autosave at dawn and the notice stack | 6 | 09-05, 09-06 | SAVE-01, SAVE-02, WORLD-04, WORLD-07 |
| 09-08 | Leave, Quit and window close save first | 7 | 09-06, 09-07 | SAVE-01, SAVE-05, SESSION-06 |
| 09-09 | Older saves and old layouts | 8 | 09-04, 09-08 | SAVE-04, SAVE-07, SAVE-08 |
| 09-10 | Every configuration error has four parts | 8 | 09-02, 09-03, 09-08, 09-26 | DATA-03 |
| 09-25 | Every configuration field has an effect | 9 | 09-10 | DATA-01, DATA-02 |
| 09-11 | Run settings screen | 10 | 09-01, 09-06, 09-08, 09-25 | DATA-01, DATA-03, SAVE-06, SESSION-04, UX-01 |
| 09-12 | Versions, refusals and the LAN list | 11 | 09-11, 09-25 | SESSION-01, SESSION-04 |
| 09-13 | Come back as the same survivor | 12 | 09-03, 09-12 | SESSION-05 |
| 09-14 | Random survivor or spectator | 13 | 09-07, 09-13 | SESSION-02, SESSION-03, WORLD-04, WORLD-06, UX-03 |
| 09-24 | Who joined, left or lost the connection, and the name label | 14 | 09-07, 09-14 | SESSION-02, SESSION-05 |
| 09-15 | The rules of the run for everybody, loading screen, host loss | 15 | 09-11, 09-24 | SESSION-03, SESSION-06, SAVE-06 |
| 09-16 | Settings per profile and the recovery line | 16 | 09-08, 09-11, 09-15 | DATA-04, UX-04, SAVE-04, SESSION-06 |
| 09-17 | Target selector | 17 | 09-01, 09-16, 09-26 | UX-02 |
| 09-18 | All texts in the catalog, names in every script | 18 | 09-16, 09-17, 09-25 | UX-07 |
| 09-19 | Inventory texts, visible warnings, small faults | 19 | 09-18 | UX-06, UX-07 |
| 09-20 | Inspection hub rows of the handoff | 19 | 09-18 | ASSET-04 |
| 09-21 | Window rows and the walk over all screens | 20 | 09-19, 09-20 | UX-01, UX-02, UX-03, UX-05, UX-06, UX-07, WORLD-06, WORLD-07 |
| 09-22 | Merge, review and a look at real pictures | 21 | 09-21 | SAVE-06, SAVE-07, SAVE-08 |
| 09-23 | The one full pass | 22 | 09-22 | WORLD-04, WORLD-06, WORLD-07, SESSION-01, SESSION-02, SESSION-03, SESSION-04, SESSION-05, SESSION-06, SAVE-01, SAVE-02, SAVE-03, SAVE-04, SAVE-05, SAVE-06, SAVE-07, SAVE-08, DATA-01, DATA-02, DATA-03, DATA-04, UX-01, UX-02, UX-03, UX-04, UX-05, UX-06, UX-07, ASSET-04 |

Size: M leaves an agent room to spare, L is the most that one fresh agent should get. It is a judgement, not a measurement.

| Plan | Size | A player sees after this plan |
| --- | --- | --- |
| 01 | M | nothing |
| 02 | M | nothing |
| 03 | L | nothing |
| 26 | M | nothing |
| 04 | L | nothing |
| 05 | L | Save game in the run menu, "Saving…", "Saved", and a file on the disk |
| 06 | L | A new main menu and the Load screen. The first complete slice |
| 07 | M | "Autosaved" at each dawn. A failure stays until dismissed |
| 08 | M | Leaving saves first. A failure gives three choices |
| 09 | M | An older save opens, and an item that no longer fits can be taken out |
| 10 | L | nothing, the errors get their screen in 11 |
| 25 | L | Every value in a configuration file does something |
| 11 | L | The run settings screen. A broken file is explained there. A load shows it locked |
| 12 | L | LAN rows with all facts, and a refusal that names what differs |
| 13 | M | "You are back as Survivor 7." with the same items |
| 14 | L | A random free survivor, or watching until one is free |
| 24 | M | "Anna joined", "Anna left", "Anna lost connection", and names above survivors |
| 15 | L | The joining screen with Cancel. Guests see the prices of this run. A lost host is told once |
| 16 | M | Own sound and keys for each profile. The menu offers the last save after a crash |
| 17 | M | E with several things in reach opens a short list |
| 18 | L | Names in Chinese or Cyrillic letters are readable everywhere |
| 19 | M | Night and alarm signs stay readable above the run menu |
| 20 | L | nothing |
| 21 | L | nothing |
| 22 | L | nothing, but every screen was looked at |
| 23 | L, mostly machine time | nothing |

**Tracer first.** Task 1 of every plan is `type="tracer"`: the thinnest path through all layers of that plan, with a real check. In section 5 it is the first task. For the phase, 03, 04, 05 and 06 together are the tracer.

## 2. Contracts between plans

**Contract** means the exact name, place and shape. An author who needs another shape writes the change here first. **Suggestion** means a good name that the owner may change, because no other plan uses it.

Rules for all contracts:

- **Core types used by the game are `public`.** The game project cannot see internal types of core. `InternalsVisibleTo` names only the test assembly, and that assembly also compiles the client files, so a wrong use passes the tests and breaks the game build. A public signature uses only public types. Every public member has a documentation comment. (`RunDefinitions` stays internal. The research missed this.)
- **`FoundationSession` has no free method in a debug build** (20 of 20). It gets only properties. New calls go to other public types that take the session.
- No primary constructors, so records have `required` properties with `init`.
- "Main" is the main thread. "Worker" is the one background job of `SaveService`. "Any" means no engine call and no shared state.

### 2.1 The files of a run: `RunDocuments` (contract, owner 03)

`core/content/RunDocuments.cs`, namespace `KingdomZombies.Core.Content`.

```csharp
public sealed class RunDocuments
{
    public const int MaximumDocumentBytes = 65536;
    public const string SessionPath = "content/config/session-save.json";
    public static ImmutableArray<string> Paths { get; }      // 17, session-save.json last
    public static ImmutableArray<string> RulePaths { get; }  // the 16 others, the order of the wire
    public static RunDocuments Read(Func<string, int, byte[]?> read);
    public byte[]? Bytes(string path, int limit);            // a copy. Fits every "read" parameter
    public RunDocuments With(string path, byte[] bytes);
    public RunDocuments WithRules(IReadOnlyDictionary<string, byte[]> rules);  // added by 15
    public SessionSettings Session { get; }
    internal RunDefinitions Definitions { get; }
}
```

| Point | Rule |
| --- | --- |
| Content | The raw bytes, not parsed values. `Read`, `With` and `WithRules` run all checks of `RunDefinitions.Load`, so a wrong set never exists as an object |
| Errors | `InvalidDataException` with the present message prefix. From 10 on it carries a `DefinitionFault`, see 2.4 |
| `read` result | `null` means the file is missing. An empty array means an empty file. A file above the limit gives an array of `limit + 1` bytes. `F/RootResources.cs` drops all three cases today; 10 changes it |
| 17th file | `RunDefinitions.DocumentPaths` gets `session-save.json` as the last entry, and `RunDefinitions.Load` keeps the parsed `Session`. So `RequiredRunResources`, `RootResources` and all test readers follow without a change. The embedded list in `core/KingdomZombies.Core.csproj` gets the file too |
| On the session | New property `public RunDocuments Documents` on `FoundationSession`. The internal constructor gets one optional parameter `RunDocuments? documents = null`; without it the embedded files count |
| Thread | Any. The object never changes |
| Used by | 04, 05, 06, 09, 11, 14, 15, 25 |

### 2.2 Values of the session file (contract, file owner 02, reader owner 03)

`D/config/session-save.json` after 02. Nothing else stays in it.

```json
{
  "id": "DT-16",
  "version": 1,
  "session": {"participantLimit": 4, "connectionLossSeconds": 10, "joinTimeoutSeconds": 30},
  "saves": {"autosavesPerRun": 3, "autosaveTriggers": ["dawn"]},
  "hostSettings": {
    "startNight": {"minimum": 1, "maximum": 30, "step": 1},
    "dayMinutes": {"minimum": 1, "maximum": 30, "step": 0.5},
    "nightMinutes": {"minimum": 2, "maximum": 30, "step": 0.5},
    "stageDays": {"minimum": 1, "maximum": 30, "step": 1},
    "nightWavePercent": {"minimum": 10, "maximum": 200, "step": 10},
    "retaliationWavePercent": {"minimum": 10, "maximum": 200, "step": 10}
  }
}
```

| Field | Allowed | Read from |
| --- | --- | --- |
| `participantLimit` | 1 to 4 | The run's own copy. Works from 25 on, when `run.json` loses `playerLimit` |
| `connectionLossSeconds` | 3 to 60. More than the 2 s of U-12 | The present file of each computer (Rec-10) |
| `joinTimeoutSeconds` | 5 to 120 | The present file of each computer |
| `autosavesPerRun` | 1 to 100 | The run's own copy |
| `autosaveTriggers` | `["dawn"]` or `[]` | The run's own copy. An empty list turns dawn saves off |
| `hostSettings` | Six rows. Minimum at most maximum, step above 0, inside the limits of the value it changes | The present file, by the screen |

**There is no field for the exit slot.** D-05 fixes one exit save per run, and U-06 removes a field that can hold only one value. The rule stands in the field documentation.

Reader: `core/content/SessionSettings.cs`, `HostSettings.cs`, `HostRange.cs`, all public sealed records.

```csharp
public sealed record SessionSettings   // int ParticipantLimit, ConnectionLossSeconds, JoinTimeoutSeconds,
{                                      // AutosavesPerRun; bool SavesAtDawn; HostSettings Host
    public static SessionSettings Parse(ReadOnlyMemory<byte> json);   // errors like RunDocuments
}
public sealed record HostSettings;     // HostRange StartNight, DayMinutes, NightMinutes, StageDays, NightWaves, RetaliationWaves
public sealed record HostRange;        // decimal Minimum, Maximum, Step
```

### 2.3 The six values of the host: `RunSettings` (contract)

`core/content/RunSettings.cs`, public sealed record. **03 creates it** with the properties, `From` and the JSON form, because the save body holds it from the first format. **11 adds** `Check`, `Apply` and `Counts`.

```csharp
public required decimal StartNight, DaySeconds, NightSeconds, StageDays, NightWavePercent, RetaliationPercent  // six properties
public static RunSettings From(RunDocuments documents);                                   // file values, 100 percent
public (RunSetting setting, DefinitionFault fault)? Check(RunDocuments documents);        // first wrong row, or null
public RunDocuments Apply(RunDocuments documents);                                        // throws the fault of Check
public static ImmutableArray<int> Counts(RunDocuments documents, RunSetting wave, decimal percent);
public enum RunSetting { StartNight, DayLength, NightLength, StageDays, NightWaves, RetaliationWaves }  // own file, 11
```

- `Apply` changes only values that differ from `From(documents)`, so an untouched file value outside the screen range stays as it is (U-04).
- Which file fields change together: 09-RESEARCH-CORE 5.4. 25 must keep every one of them: `firstScheduledNight`, `openingWaveFreeDays`, `daylightSeconds`, `nightSeconds`, `escalationIntervalDays`, `intervalDays`, `stages[i].days`, `regularPerPortal`, `retaliationPerPortal`.
- In a save the values stand under `settings` with the names `startNight`, `daySeconds`, `nightSeconds`, `stageDays`, `nightWavePercent`, `retaliationPercent`.

### 2.4 Errors with four parts: `DefinitionFault` (contract, owner 10)

`System.IO.InvalidDataException` is sealed, so no type of ours can derive from it (U-23). The readers go on throwing `InvalidDataException` with the present message, and every present catch and test stays as it is. The parts travel inside:

- `core/content/DefinitionFault.cs`: `public sealed record DefinitionFault`, a plain value and no exception. `public static DefinitionFault? Of(Exception? error)` finds it in an exception or in its inner ones, or gives null.
- `core/content/DefinitionCause.cs`: `internal sealed class DefinitionCause : Exception` holds the fault (`Fault`) and the place in the file (`Place`). Like every own exception it has the three standard constructors, because RCS1194 is on. It is the inner exception of the `InvalidDataException`; the first error is the inner exception of the cause.
- The game assembly makes the few errors that it finds itself through the public constructor of `DefinitionFault`, and an error to throw through one public method of 10.

| Member | Meaning |
| --- | --- |
| `string File` | File name without a folder, for example `time.json` |
| `string Field` | Path of the field in the file, empty for a whole file |
| `string? Value` | The value as text, `null` when missing |
| `DefinitionReason Reason` | Own enum `DefinitionReason`, one value for each `config.reason.*` key: `WholeRange`, `Range`, `Step`, `Empty`, `Number`, `NameEmpty`, `NameLong`, `Scaled`, `MissingFile`, `EmptyFile`, `Format`, `Relation`, `Unknown`, `Other` |
| `decimal? Minimum`, `Maximum`, `Step`, `string? Other` | The numbers or the other field of the text |

The message of the thrown `InvalidDataException` stays unchanged: `"RUN_DEFINITION_INVALID " + path + ": " + field`. Existing tests compare it.

- `F/setup/FaultText.cs` (owner 11, engine free) turns a fault into the lines of the side panel. 12 uses it for the browser line.
- A broken `session-save.json` on a computer that wants to join: Join LAN opens, the feedback line shows file, field and reason with `config.error.line`, and no join starts. Host and solo show it on the settings screen.

### 2.5 One moment of a run and the way back (contract, owner 03)

`core/session/`, namespace `KingdomZombies.Core.Session`.

```csharp
public sealed class RunPin
{
    public static (int day, bool night)? Look(FoundationSession session);  // cheap, once per frame. Null when closed
    public static RunPin? Take(FoundationSession session);                 // null when closed or when the run has ended
    public int Day { get; }  public bool Night { get; }  public bool Victory { get; }
    public SavedRun Build(RunSettings settings);                           // slow, on the worker
}
public static class RunResume
{
    public static FoundationSession Open(SavedRun saved, string sessionId, string playerId, string actorId, string label);
    public static long LastSequence(FoundationSession session);            // highest saved command number of "local"
}
```

| Point | Rule |
| --- | --- |
| `Take` | Main, under the session lock. It keeps the immutable publication and copies held movements and receipts. It takes less than a frame |
| `Ended` | `Take` is the only guard for D-08. No other place asks |
| `Open` | Any thread that owns the result. `InvalidDataException` when the content is wrong. The edits before the strict checks: 09-RESEARCH-CORE 9.3. It builds a session with the documents of the save and restores the edited snapshot into it, so `FoundationSession` needs no new constructor |
| Identity | A new session ID, actor ID and binding set each time. The run ID is not in core state; it belongs to the save |
| `LastSequence` | The coordinator sets `Requests.Sequence` to it before the first command (06) |
| Old methods | `CaptureRunSnapshot` and `TryRestoreRunSnapshot` keep their meaning. About 54 test files use them |

**Player links.** Internal `core/session/SessionLinks.cs`: an immutable list of player ID and survivor ID, newest last, at most 64, the oldest goes (T-09-61). In a save they are the member `Links` of `RunSnapshotDocument` (rows `SnapshotLinkData` with `PlayerId`, `SurvivorId`), so the inner `Version` goes from 2 to 3 once, in 03. 03 stores and restores them and takes the departing guests of a save into them. 13 writes them when a player leaves and uses them for a join.

**What kind of entry a player had.** Public enum `EntryKind` in `core/session/EntryKind.cs` (owner 13): `Returned`, `Assigned`, `AssignedDead`, `AssignedTaken`, `Waiting`. Reader: `public static class SessionEntry { public static EntryKind Of(FoundationSession session, string bindingId); }`. The roster keeps the kind for each binding. 13 gives the first four, 14 adds `Waiting`. After a load the host has `Returned` for the survivor of the loading profile, else `Assigned` (U-13). `AddParticipant` keeps its signature and its `bool`.

### 2.6 The save file (contract, owner 04, body owner 03)

`core/saves/`, namespace `KingdomZombies.Core.Saves`.

| Part | Size | Content |
| --- | --- | --- |
| Mark | 8 bytes | `KZSAVE01` in ASCII |
| Header length | 4 bytes, little endian | 1 to 65,536 |
| Header | that many bytes | UTF-8 JSON |
| Header check | 32 bytes | SHA-256 of the header bytes |
| Body | to the end of the file | gzip of one UTF-8 JSON object `{documents, settings, run}` |

Header fields in this order: `format` 1, `compatibility` 1, `release`, `runId`, `runName`, `kind` (`manual`, `dawn`, `exit`), `sequence`, `day`, `night`, `result` (`in-progress`, `victory`), `savedAt` (Unix seconds), `bodyLength`, `bodyLimit` (size after unpacking), `bodySha256` (64 lower-case hex digits). `documents` maps each of the 17 paths to its text.

```csharp
public sealed class SavedRun                 // 03
{   public RunDocuments Documents { get; }  public RunSettings Settings { get; }  internal RunSnapshotDocument Run { get; }
    public byte[] ToBody();  public static SavedRun FromBody(ReadOnlyMemory<byte> json); }
public sealed record SaveHeader;             // 04: the header fields. SaveKind Kind, bool Night, bool Victory
public enum SaveKind { Manual, Dawn, Exit }  // 04
public static class SaveContainer            // 04
{   public const int MaximumFileBytes = 32 * 1024 * 1024;  public const int MaximumBodyBytes = 64 * 1024 * 1024;
    public static byte[] Write(SaveHeader header, SavedRun run);           // fills the three body fields itself
    public static (SaveHeader? header, SaveReason reason) Check(ReadOnlyMemory<byte> file);  // whole file, never throws
    public static SavedRun Read(ReadOnlyMemory<byte> file, SaveConversions? conversions = null); }  // throws SaveException
public sealed class SaveException : Exception { public SaveReason Reason { get; init; } }  // the three standard constructors (RCS1194);  // neither an IOException nor an InvalidDataException
public sealed class SaveConversions;         // 04 creates it with no step, 09 gives it steps
```

`SaveReason` (public enum, owner 04) and its text:

| Value | Key | Used when |
| --- | --- | --- |
| `None` | none | All is well |
| `Space`, `Access`, `Write` | `save.reason.space`, `.access`, `.write` | Writing failed. `Write` when the error code is not known |
| `Read` | `save.reason.read` | The file or folder cannot be opened |
| `Cut`, `Empty`, `Changed` | `save.reason.cut`, `.empty`, `.changed` | Too short, zero bytes, wrong check sum, wrong mark, wrong form |
| `UnknownContent` | `save.reason.unknown-content` | The content names an item, building or place that this game does not have. The ID goes to the log only |
| `Release` | `load.reason.release` | `compatibility` is not 1, or `format` is higher than this game knows (Rec-3) |
| `Gone`, `Delete` | `save.reason.gone`, `.delete` | The file vanished, or it cannot be deleted |

- `compatibility` stays 1 until the creator approves a break. That is D-06, the one-way decision of the phase. It is settled, so no plan adds a checkpoint for it.
- `Check` reads `format`, `compatibility`, `release` and the other facts leniently, so a refused or damaged save still shows what can be read. `Release` is judged before the body.
- Unpacking stops at 64 MB and at the size the header names, whichever comes first. JSON depth has the limit of the present snapshot reader.
- No IP address, host name, folder or run secret goes into a header or body (N-01).

### 2.7 Folder and store (contract, owner 04)

`<root>/<runId>/<sequence>-<kind>.kzsave`: the run ID is `Guid.ToString("N")`, the sequence has 8 digits and starts at `00000001`.

`F/RootPlaces.cs` gets `SaveDirectory()` (`<KZ_PROFILE_ROOT>/saves` in a debug build when it is set, else `user://saves`) and `Release()` (the setting `application/config/version`, written by 02). Both on main.

`F/saves/SaveStore.cs`, engine free, blocking, called only on the worker and in tests:

```csharp
internal SaveStore(string directory, Action<string, string>? publish = null, Action<string>? hold = null);
internal SaveEntry Write(SaveHeader header, SavedRun run);     // chooses the sequence, writes, then applies retention. Throws SaveException
internal RunListing List();                                    // checks whole files. Never throws
internal SavedRun Read(SaveEntry entry);                       // throws SaveException
internal SaveReason Delete(SaveEntry entry);                   // None also when the file is already gone
internal SaveReason DeleteRun(string runId);                   // None when nothing is left
```

| Record | Members |
| --- | --- |
| `SaveEntry` | `string RunId`, `long Sequence`, `SaveKind Kind`, `SaveHeader? Header`, `SaveReason Reason`, `long SavedAt` (header, else time of the file), `bool Loadable` |
| `RunEntry` | `string RunId`, `string? Name`, `ImmutableArray<SaveEntry> Saves` (newest first by `SavedAt`, then by sequence) |
| `RunListing` | `ImmutableArray<RunEntry> Runs` (newest first), `SaveReason Reason` for a folder that cannot be read |

- Next sequence is the highest number in any file name of the run plus one, damaged files included (D-07, E-06).
- Retention runs only after the new file is complete: a dawn save removes the dawn saves with the lowest sequence above `Documents.Session.AutosavesPerRun`; an exit save removes older exit saves. A removal that fails is logged and tried again after the next save. It is no failed save.
- A leftover `.tmp` file is never listed and is removed when no save runs.
- Only folders and files with exactly these names are seen. Links are refused as in `LocalProfileStorage`. The run name is never part of a path. Delete works by ID.

**Hold for tests** (`F/automation/SaveHold.cs`, debug only, owner 04). In an owned observation folder a file `save.hold` with the text `half` or `whole` stops the next save after half of the bytes or before the move. The game deletes the request, writes `save.held`, and goes on when `save.go` exists. Only the worker waits. 06, 07 and 16 use it.

### 2.8 One worker for all disk work: `SaveService` (contract, owner 05)

`F/saves/SaveService.cs`, engine free. All calls on main. All file work of saves goes through it, so no two jobs touch the folder at once.

```csharp
internal SaveService(SaveStore store, string release, Func<long> unixSeconds, Action<Action>? run = null);
internal bool Saving { get; }
internal SaveReport Report { get; }                                   // what the menu and the notices show
internal SaveReport? Ended { get; }                                   // the save that ended in this Step, or null
internal SaveAnswer Save(FoundationSession session, OpenRun run, SaveKind kind, Action<SaveReason?>? ended = null);
// ended comes once, when this very save has ended: None = file complete, a reason = failed, null = the run ended first
internal void Step(FoundationSession? session, OpenRun? run);         // once per frame after Update
internal void List(Action<RunListing> done);
internal void Load(SaveEntry entry, Action<SavedRun?, SaveReason, InvalidDataException?> done);
internal void Delete(SaveEntry entry, Action<SaveReason> done);
internal void DeleteRun(string runId, Action<SaveReason> done);
```

| Type | Members |
| --- | --- |
| `SaveAnswer` enum | `Started`, `Waiting` (dawn or exit behind another save), `Busy` (manual, E-03), `Refused` (run closed or ended) |
| `SaveReport` record | `SaveKind? Kind`, `SaveStage Stage` (`Idle`, `Saving`, `Done`, `Failed`), `SaveReason Reason`, `long Number` (rises with each finished job), `SaveEntry? Last` (last good save of this run) |
| `OpenRun` record | `string RunId`, `string Name`, `bool Hosted`, `RunSettings Settings`. `RunFlow` owns the current one. 05 creates a run ID at each new run |

- Callbacks run on main from `Step`, never from the worker. Every job ends with a callback or a report, also after an unexpected error.
- The last value of the callback of `Load` is the `InvalidDataException` of the rule files in the save, or `null`. The type stays; 11 reads the parts with `DefinitionFault.Of`.
- A manual save during another save is refused. At most one dawn pin waits, a newer one replaces it. An exit save waits and then pins the newest state.
- Dawn (07): `Step` compares `RunPin.Look` with the last day it saw. The first look after a start or a load only remembers. The trigger lies after `Update`, because a test step also runs outside `Update`.
- Clock: `Time.GetUnixTimeFromSystem` from the engine layer. No .NET clock.

### 2.9 Start, play and end: `RunFlow` and `RunExit`

`F/setup/RunFlow.cs` (contract, created by 05, engine). It takes `Enter`, `JoinAddress`, `ShowWorld`, `ReturnToMenu` and `Quit` out of `FoundationRoot`, first in an own commit without a change of behavior.

| Member | Meaning | From |
| --- | --- | --- |
| `FoundationCoordinator? Coordinator` | The present session | 05 |
| `OpenRun? Current` | The present run, `null` for a guest | 05 |
| `void NewRun(bool hosted)` | 05: starts at once. 11: opens the settings screen | 05, 11 |
| `void Begin(OpenRun run, RunDocuments? documents, SavedRun? saved)` | The only real start. Exactly one of the two is given. `TakeFixture` and `ShouldFailEntry` stay beside it, and a saved run takes no fixture | 05, 06, 11 |
| `void OpenLoad()` | Shows the Load screen | 06 |
| `void Load(SaveEntry entry, bool hosted, SetupOpener opener)` | 06: reads and begins. 11: opens the locked form first | 06, 11 |
| `void Browse()`, `void JoinAddress()` | As today | 05, 12, 15 |
| `void Leave(ExitTarget target)` | The only way out of a run | 05 closes at once, 08 through `RunExit` |
| `void ReturnToMenu(SessionReason reason = None)` | Shows the main menu, once with a reason | 05 without the reason, 12 |
| `void Step(long elapsed)` | Once per frame: `Update`, then `SaveService.Step`, then screens | 05 |

- `F/setup/RunAdvert.cs` (owner 05, engine free) takes `Advertise` out of `FoundationMenu`. The session name is the profile text of today until 11, then `Current.Name`.
- `FoundationCoordinator.Resume(bool host, int port, SavedRun saved)` (owner 06) stands beside `Start`, which keeps its signature. It has no free field.

`F/setup/RunExit.cs` (contract, owner 08, engine free):

```csharp
internal enum ExitTarget { Menu, Quit, NewRun, Load }
internal enum ExitState { Idle, Saving, Failed, Leaving, Done }
internal RunExit(Func<Action<SaveReason?>, SaveAnswer> save, Action close, Func<bool> closed, Action<ExitTarget> arrive);
internal void Ask(ExitTarget target, bool saves);   // saves is false for a guest and after a defeat
internal static Func<Action<SaveReason?>, SaveAnswer> Through(SaveService saves, Func<FoundationSession?> session, Func<OpenRun?> run);
internal void Retry();  internal void Stay();  internal void LeaveUnsaved();  internal void Defeat();  internal void Step();
```

- Only `RunExit` calls `RequestClose`, and only in `Leaving`. `RequestClose` closes the session at once, so nothing can be saved after it.
- For the target `Menu` the state goes from `Saving` to `Done` in the step of the close. `NewRun`, `Load` and `Quit` wait in `Leaving` until every session is closed, at most 1.5 s, and `Quit` also waits for the save worker.
- `Ask` in `Saving` or `Failed` changes nothing (U-15). `Defeat` in `Saving` lets the file finish and ends in `Idle`.
- `AutoAcceptQuit` is set to false in `FoundationRoot`, never in the project file, because the inspection hub shares it.

### 2.10 Screens and node names (contract)

All new screens are children of the scene root and are made in code. Their models are engine free. Drivers and the draw observer use these paths.

| Screen | Owner | Paths |
| --- | --- | --- |
| Main menu, in `F/Foundation.tscn` | 06 | Stay: `Menu/Start`, `Menu/Host`, `Menu/Join`, `Menu/Quit`, `Menu/Profiles`, `Menu/Name`, `Menu/NewProfile`, `Menu/Error`. New: `Menu/Load`, `Menu/Settings`. Gone: `Menu/Sound`, `Menu/Controls`. 16: `Menu/Recovery/Load`, `Menu/Recovery/Dismiss` |
| Load, `F/setup/LoadModel.cs`, `LoadScreen.cs` | 06 | `Load/Runs`, `Load/Saves`, `Load/Reason`, `Load/Solo`, `Load/Hosted`, `Load/DeleteSave`, `Load/DeleteRun`, `Load/Back`, `Load/Question/Keep`, `Load/Question/Delete` |
| Run settings, `F/setup/SetupModel.cs`, `SetupRow.cs`, `SetupScreen.cs` | 11 | `Setup/Name`, `Setup/Rows/<RunSetting>/Field`, `/Minus`, `/Plus`, `Setup/Side`, `Setup/Start`, `Setup/Reset`, `Setup/Back` |
| Joining, `F/setup/LoadingScreen.cs` | 15 | `Joining/Name`, `Joining/Status`, `Joining/Cancel` |
| Notices, `F/notices/NoticePanel.cs` | 07 | `Notices`, `Notices/Dismiss` |
| Target selector, `F/campaign/surfaces/TargetPanel.cs` | 17 | `TargetSelector`, `TargetSelector/Rows/<index>` |

- `Setup/Start` has the focus when the screen opens. So a second Enter starts a run in every window driver.
- The full screens need no layer rule, because no run is open behind them. `Notices` lies above the run menu (layer 57) and below the defeat screen (59), so 58, as a later child than the damage tint.
- **Settings of the main menu** is the card of the run menu with a new page `RunMenuPage.Settings` (entries Sound, Controls, Back), opened by `RunMenuModel.ShowSettings()`. It replaces `ShowSound` and `ShowControls`, so 06 frees one method there.
- Additions to the run menu enums:

| Plan | `RunMenuEntry` | `RunMenuPage` | `RunMenuAction` |
| --- | --- | --- | --- |
| 05 | `Save`, after Resume, not for a guest | | `SaveRun` |
| 06 | | `Settings` | |
| 08 | `Retry`, `ReturnToPlay`, `LeaveUnsaved` | `Saving`, `ExitFailed` | `RetrySave`, `StayInRun`, `LeaveUnsaved` |

Leave and Quit stay the last two entries of the main page, so the shared path in `T/gameplay-checks/run-menu.cjs` still works from below. 05 adds the new control name `Save` there, 08 the other three.

### 2.11 Notices (contract, owner 07)

`F/notices/NoticeLedger.cs`, engine free, on main.

```csharp
internal enum NoticeKind { Lost, HostSilent, SaveFailed, Saving, Saved, Joined, Left }   // most important first
internal enum NoticePlace { Stack, SitePanel, LowerBand, Map, Hidden }
internal void Add(NoticeKind kind, string text, long now, string? brief = null);
internal void Remove(NoticeKind kind);
internal void Dismiss();                                   // the failed save
internal ImmutableArray<NoticeRow> Show(NoticePlace place, int width, long now);
internal void Clear();                                     // end of a run and defeat
```

- 07 builds all seven kinds, all times and all places of the UI contract, with tests, and feeds the save kinds. 24 feeds `Joined`, `Left`, `Lost` and `HostSilent`.
- Texts arrive finished. The ledger knows no key and no catalog.
- `HostSilent` stays until `Remove`. `SaveFailed` stays until `Dismiss`, `Clear` or a later good save of the same kind.
- `SurfaceContext.KeepInFront` lets only `DefeatScreen` and `RunMenu` stay last today. 07 adds `Notices` to that list. `Notices` comes before `DefeatScreen`.
- The Dismiss button has no focus mode, because a focused button stops the survivor.

The **entry notice** is not in the ledger. It uses the place of "Control transferred". `F/notices/EntryText.cs` (owner 13, engine free) maps `EntryKind` to `entry.back`, `entry.control`, `entry.control-dead`, `entry.control-taken` and, with 14, `entry.spectate`.

### 2.12 Wire (contract, protocol 9, owner 12)

The number goes from 8 to 9 once, in 12. 13, 14, 24 and 15 add their fields under 9, because no version was released in between.

**Head.** Every message starts with the same four fields: `ProtocolVersion` (number), `Release` (text, at most 32), `ContentId` (64 hex digits), `Kind`. `F/network/ProtocolHead.cs` reads them before anything else and never throws for a well-formed head of another version. `PeerVersion` (record with `int Protocol`, `string Release`, `string Content`) is the own side.

**First difference** is `ProtocolHead.Differs(PeerVersion own)`: `SessionReason.Protocol`, then `Release`, then `Content`, else `None`. Host and guest both compute it, so both name the same part.

| Message | Direction | Change | Owner |
| --- | --- | --- | --- |
| `reject` | host to guest | `Reason` is a code word, no text | 12 |
| `baseline` | host to guest | adds `SessionName` and `Entry` (`returned`, `assigned`, `dead`, `taken`, `waiting`) | 13, `waiting` 14 |
| `document-part` | host to guest | new, reliable, after `baseline` and before `ack`: `File` (one of `RulePaths`), `Index`, `Count` (1 to 5), `Data` (base64 of at most 16,000 bytes of the gzip of that file) | 15 |
| `notice` | host to guest | new, reliable: `Number` (rises by one in a session), `Event` (`joined`, `left`, `lost`), `Name` | 24 |
| save, load, settings | none | **No message exists.** A crafted one is counted in `Link.RejectedPackets` and dropped without an answer | 12 |

- Files come in the order of `RulePaths`, parts in the order of `Index`. Anything else ends the join with `SessionReason.Closed`. Each file unpacks to at most 65,536 bytes.
- The guest sends `ack` only when all 16 files are there and `RunDocuments.WithRules` accepts them. Today `InstallBaseline` sends it at once; 15 moves it.
- A guest that is bound and sends a kind that only a host may send is ignored without a count today (`end`, `state`, `baseline`). 12 adds the missing last branch, so it is counted too.
- `notice` goes only to ready participants, not to the one it names, and never while the host closes.
- **Discovery.** The query text becomes `KZ?`, without a number. The advert keeps schema 1 and adds `release`. `DiscoveryCodec.Decode` accepts an advert without it and shows the host as incompatible.
- **An incompatible host in tests.** No version was released, so hosts from protocol 9 on are enough. A host of protocol 8 would still appear, because every host also sends its advert once a second without a question. Tier 1 uses crafted adverts and heads for each of the three parts. The row `lan.compatibility` uses a second copy of the project in which one entry of `pack-index.json` is changed, because the content identity is read from that index and not from the files.

**Content identity**: `F/network/ContentIdentity.cs` (owner 12, engine free), `internal static string Of(ReadOnlySpan<byte> packIndex)`. SHA-256 over the sorted lines "path, space, SHA-256" of the 93 runtime files named in 09-RESEARCH.md, row 14.

**Reasons**: `F/session/SessionReason.cs` (owner 12), with `SessionRefusal` (record: `SessionReason Reason`, `int HostProtocol`, `string HostRelease`).

| Value | Code word | Key |
| --- | --- | --- |
| `None` | | |
| `Full`, `Ended`, `Connected` | `full`, `ended`, `connected` | `join.refused.full`, `.ended`, `.connected` |
| `Protocol`, `Release`, `Content` | not sent, read from the head | `join.refused.protocol`, `.release`, `.content` |
| `Closed`, `Gone` | `closed`, `gone` | `join.closed`, `join.gone` |
| `Timeout`, `Network` | local | `join.timeout`, `join.network` |
| `HostLost`, `HostEnded` | local | `join.host-lost`, `join.host-ended`. After a defeat the delivered `campaign.defeat.host-left` |
| `Cancelled` | local | the delivered text for a cancelled join |

`FoundationCoordinator.Error` becomes `SessionRefusal End`. The text is chosen only in `F/FoundationCopy.cs`.

### 2.13 One source of rules on the client: `RuleSource` (contract, owner 15)

`F/session/RuleSource.cs`, engine free, one object for the process, on main.

```csharp
internal RuleSource(Func<string, byte[]?> packaged);
internal int Version { get; }                  // rises with Use and Drop, so a cached reader knows that it is old
internal byte[]? Read(string path);            // the files of the run, else the packaged file
internal void Use(RunDocuments documents);     // host: Session.Documents. Guest: the received set
internal void Drop();                          // end of the run
```

Readers that change to it: `F/inventory/InventoryDocuments.cs`, `F/world/FoundationAppearanceAssets.cs`, `F/campaign/surfaces/SplashView.cs`, `F/camp/tabs/CampBuildingLoader.cs`, `F/sound/players/GameSound.cs`. The inspection hub has no run, so it keeps the packaged files.

### 2.14 Profile files and the recovery record (contract, owner 16)

| File | Place | Content |
| --- | --- | --- |
| `preferences.json`, `controls.json` | `<profiles>/<playerId>/` | Same form as today. The first use copies the shared file of the computer (U-14) |
| `open-run.json` | `<profiles>/<playerId>/` | `schema` 1, `runId`, `hosted` |

`F/saves/OpenRunRecord.cs`, engine free: `void Open(OpenRun run)`, `void Close()`, `(string runId, bool hosted)? Left()`. The running game keeps the file open without sharing (Rec-18). `RunFlow.Begin` opens it, `RunFlow.Leave` closes it, also after a defeat. A guest never writes it.

### 2.15 Target selector (contract, owner 17)

`F/campaign/TargetChoice.cs`, engine free. `TargetRow`: `TargetKind Kind` (`Camp`, `Rally`, `Site`, `Nearby`, in this order), `string Id`, `string Text`, `bool Enabled`. Sites stand from left to right, then by ID. People, bodies and items share one row. With one target E works as today. The panel is a surface of `RootCampaign`, so `FoundationRoot` and `RootScene` do not change.

### 2.16 Texts (contract)

| Rule | Owner |
| --- | --- |
| All keys of the tables in the UI contract, section "Copywriting Contract", with the exact IDs and texts | 26 |
| One key that the UI contract lacks: `config.error.line` = "{file}, {field}: {reason}" | 26 |
| Plural forms for the prefixes `load.`, `target.`, `join.`; new placeholder types from the same section | 26 |
| Texts that exist in code today | 18 writes all rows, inventory rows too. The inventory code uses them from 19 on |
| Changed texts `campaign.defeat.next`, `campaign.defeat.host-note` | 26 writes them. The change shows at once, before 06 adds the button. That is one plan of time and no release |
| Call | `FoundationCampCopy.Text(id)`, `Format(id, params CampCopyArgument)` |
| Lists with counts | `RequiredIds` and the pinned counts in `V/CampCopyTests.cs` change in 26, 18 and 19 only |

From 05 on no plan writes a player text in code. A plan that needs another text asks 26 for the key here, or 18 when 26 is done.

`CampCopyLoader.Load` runs before the menu exists from 05 on. The loaded catalog is a parameter of `RootScene`.

### 2.17 Test tools (contract, owner 01 unless named)

| Piece | Shape |
| --- | --- |
| `T/lan-checks/run-start.cjs` | `startRun(driver, {hosted = false, before = null})`. `driver` has `activate(path)`, `record()` and `wait(check, name)`. It presses `Menu/Start` or `Menu/Host`, waits until the record shows a run or `persistence.Screen === 'Setup'`, calls `before`, then presses `Setup/Start`. It works before and after 11 |
| Call places | `T/game-tests/headless.cjs` 289, 618; `T/lan-checks/network.cjs` 209, 252, 311, 405, 421, 435; `scenarios.cjs` 47, 49, 382; `terminal-fixture.cjs` 16; `S/camp-headless.cjs` 277; `S/camp-solo.cjs` 632, 1906; `S/survivors-headless.cjs` 102; `S/survivors-rendered.cjs` 416, 445; `S/survivors-drivers.test.cjs` 81, 197, 832, 837, 956 |
| `fixture-step` | Works for each host or solo run in an owned observation folder, also without a fixture name. All other fixture actions still need the name |
| `text` request | `{action: "text", control, text}` writes into a `LineEdit` and sends its change signal. Headless and debug only |
| `close-window` request | Owner 08. Sends the close request of the window |
| `persistence` in each frame record | Owner 05: `F/automation/PersistenceObservation.cs`, one record behind one property of `FoundationDiagnostics`. Names inside it have capitals, as in `runMenu` |
| Restart on the same folder | `launch(..., retainedRoot)` in `network.cjs` keeps `KZ_PROFILE_ROOT`, so also the saves |
| Judges | `S/persistence-prohibitions.cjs` with `addresses(text, known)` (N-01, loopback counts) and `paths(text, roots)` (N-02), samples `<rule>.good.json` and `<rule>.bad.json` in `S/persistence-prohibitions/` |
| Save reader | Owner 06: `S/persistence-records.cjs` with `readSave(file)`, `writeSave(header, body)`, `hashes(folder)` |
| Kill rows | `T/lan-checks/terminal.cjs` allows a kill only for named cases. 15 adds `persistence.headless.lan.loss`, 16 adds `persistence.headless.killed`, 21 adds `persistence.lan.loss` |

The rows of the target selector go into the present block `campaign` of the record as `Targets` (17), because 16 and 17 were planned side by side. Fields of `persistence` and who fills them:

| Field | Values | Plan |
| --- | --- | --- |
| `Screen` | `Menu`, `Load`, `Setup`, `Browser`, `Joining`, `World`, `Defeat` | 05, then each screen |
| `RunId`, `RunName`, `Save` (`Stage`, `Kind`, `Reason`, `Number`) | from `OpenRun` and `SaveReport` | 05 |
| `Load` (runs, saves, selected, reason, question) | the model | 06 |
| `Notices` (kind, text, place) | the ledger | 07 |
| `Exit` (`State`, `Target`, `Reason`) | `RunExit` | 08 |
| `Setup` (values, errors, locked, focused) | the model | 11 |
| `Sessions` (rows with state), `End` | browser, `SessionRefusal` | 12 |
| `Entry` | `EntryKind` and text | 13 |
| `Join` (`Stage`, `Name`) | loading screen | 15 |
| `Recovery` | shown run or `null` | 16 |

**Rows.** All in `T/game-tests/catalog.json`, owner 9, procedure `P9/09-SCENARIOS.md`, impact tag `persistence`.

| Row | Run group and order | Driver | Turned on by |
| --- | --- | --- | --- |
| `persistence.headless.battle`, `.list` | `persistence.headless` 1, 2 | `S/persistence-headless.cjs` | 06 |
| `persistence.headless.saves` | 3 | same | 07 |
| `persistence.headless.exit` | 4 | same | 08 |
| `persistence.headless.settings` | 5 | same | 11 |
| `persistence.headless.killed` | 6 | same | 16 |
| `persistence.headless.lan.compatibility`, `.host` | `persistence.headless.lan` 1, 2 | `S/persistence-headless-lan.cjs` | 12 |
| `persistence.headless.lan.return` | 3 | same | 13 |
| `persistence.headless.lan.join` | 4 | same | 14, notices 24 |
| `persistence.headless.lan.loss` | 5 | same | 15 |
| `persistence.solo.screens`, `.play-on`, `.surfaces`, `.surfaces-large` | `persistence.solo` 1, 2, `persistence.solo.expanded` 1 and `persistence.solo.large` 1 | `S/persistence-solo.cjs` | 21 |
| `persistence.lan.join`, `.return`, `.loss`, and three planned `.four-player` rows of owner 11 | `persistence.lan`, `persistence.lan.four-player` | `S/persistence-lan.cjs` | 21 |
| 29 hub rows | `persistence.inspection.data`, `persistence.inspection.audio` | `S/persistence-inspection.cjs` | 20 |

- A planned row needs its driver file and its procedure file. So 01 creates both headless drivers, `09-SCENARIOS.md` and the 11 headless rows with `status: planned`. The named plan removes the status. 21 adds the window rows itself.
- All rows of one run share one driver. To keep each plan in its own file, the two drivers stay thin and call `S/persistence/<case>.cjs`, one file for each case.
- Both headless run groups are in the group `persistence.headless`.

### 2.18 Threat IDs (contract)

Plan `p` uses `T-09-(5p-4)` to `T-09-5p`: 01 has T-09-01 to T-09-05, 12 has T-09-56 to T-09-60, 26 has T-09-126 to T-09-130. The next free ID is T-09-131. `T-09-SC` is reserved for package installs. The phase installs none, so each plan writes "no package installed" there. ASVS level 1. An open threat of severity high blocks the phase.

These IDs are fixed, because other plans name them:

| ID | Threat | Severity | Answer |
| --- | --- | --- | --- |
| T-09-11 | Files or state of a save skip the checks of a new run | high | The same readers and the same strict restore checks (03) |
| T-09-16 | A run name or a crafted folder name becomes a path | high | Names from ID and number only, links refused, delete by ID (04) |
| T-09-17 | A small save unpacks to a very large body | high | Limits while unpacking, not from the header (04) |
| T-09-18 | A damaged or crafted save | high | Check sums, known names, depth limit. The list still opens (04) |
| T-09-19 | A failed write destroys an earlier save | high | New file, flush, move, and only then retention (04) |
| T-09-20 | N-01: a network address in a save | high | Nothing of the connection enters the body. The judge reads real saves (04, rows from 12 on) |
| T-09-56 | A guest asks for a save, a load, settings or a close | high | No message exists. Counted, dropped, no file (12) |
| T-09-57 | N-02: a refusal or error shows a host path to a guest | high | Code words only (12) |
| T-09-58 | A crafted head or advert | medium | Fixed form, length limits, no exception (12) |
| T-09-61 | A guest fills the player links | medium | At most 64, the oldest goes (13) |
| T-09-62 | A guest uses the identity of another player | medium | Accepted on a trusted LAN (U-12). A controlled survivor is never handed over, and this is written in the documentation (13) |
| T-09-71 | Wrong, extra or too large rule files from a host | high | Exactly 16 known names, 5 parts, 65,536 bytes, the same readers (15) |
| T-09-116 | A player name is read as markup | low | Shown as plain text, 256 characters at most on the wire (24) |

## 3. Files

The full list of each plan is in section 5. This section covers files that more than one plan needs.

### 3.1 Single-writer order

A later plan reads the summary of the plan before it in the row and adds to its work. The table is made from `files_modified` of the plans, in the order of the waves. Where this outline and a plan differ in another place, the plan is right.

| Order of plans | Files |
| --- | --- |
| 01, 06, 07, 08, 25, 11, 12, 13, 14, 24, 15, 16, 18, 21, 22 | `T/game-tests/catalog.json` |
| 01, 06, 07, 08, 11, 12, 13, 14, 24, 15, 16, 21 | `P9/09-SCENARIOS.md` |
| 01, 06, 07, 08, 11, 12, 13, 14, 24, 15, 16 | `S/persistence-drivers.test.cjs` |
| 05, 06, 07, 08, 25, 13, 24, 15, 16, 18, 19 | `F/RootScene.cs` |
| 05, 06, 07, 08, 11, 12, 13, 24, 15, 16 | `F/setup/RunFlow.cs` |
| 05, 06, 07, 08, 11, 12, 13, 15, 16 | `F/automation/PersistenceObservation.cs` |
| 05, 06, 11, 12, 15, 16, 18 | `F/menu/FoundationMenu.cs` |
| 01, 06, 07, 08, 11, 16 | `S/persistence-headless.cjs` |
| 01, 08, 11, 13, 17, 19 | `S/survivors-drivers.test.cjs` |
| 05, 06, 07, 08, 16, 18 | `F/menu/RunMenuPanel.cs` |
| 06, 12, 13, 24, 15, 18 | `F/session/FoundationCoordinator.cs` |
| 01, 05, 06, 13, 16 | `T/game-tests/headless.cjs` |
| 01, 12, 13, 14, 15 | `S/persistence-headless-lan.cjs` |
| 02, 26, 25, 18, 22 | `D/pack-index.json`, `D/packs/compatibility.json`, `D/packs/delivery.json`, `D/packs/text-data.json`, `T/asset-pipeline/cases/text-data.cjs`, `docs/content/fields.md` |
| 05, 06, 08, 16, 18 | `F/menu/RunMenuCopy.cs`, `V/RunMenuModelTests.cs` |
| 05, 06, 08, 25, 18 | `F/FoundationRoot.cs` |
| 06, 12, 15, 16, 18 | `F/Foundation.tscn` |
| 08, 12, 13, 14, 15 | `V/FoundationLanLifecycleTests.cs` |
| 12, 13, 14, 24, 15 | `F/network/FoundationProtocol.cs`, `F/network/ProtocolFrame.cs`, `F/session/FoundationGuestReplica.cs`, `F/session/FoundationHostAdmission.cs` |
| 12, 13, 24, 15, 18 | `F/session/FoundationConnectionLifetime.cs` |
| 26, 06, 08, 12, 18 | `V/OutcomeCardTests.cs` |
| 01, 06, 08, 11 | `T/gameplay-checks/rendered.cjs` |
| 01, 06, 12, 15 | `T/lan-checks/scenarios.cjs` |
| 01, 08, 20, 21 | `T/game-tests/catalog.test.cjs` |
| 01, 12, 15, 21 | `T/lan-checks/network.cjs` |
| 01, 18, 20, 21 | `T/game-tests/basic.cjs` |
| 05, 06, 07, 08 | `F/menu/RunMenuFacts.cs` |
| 05, 06, 08, 16 | `F/menu/RunMenuModel.cs` |
| 05, 06, 08, 18 | `F/menu/FoundationRunMenu.cs` |
| 06, 15, 18, 21 | `F/automation/FoundationDrawObserver.cs` |
| 12, 14, 15, 18 | `V/FoundationServiceSubstitutionProof.cs` |
| 13, 14, 18, 19 | `F/hud/FoundationSpectatorPanel.cs`, `V/SurvivorsUiStateTests.cs` |
| 25, 13, 14, 18 | `F/hud/FoundationSpectator.cs` |
| 26, 25, 18, 22 | `D/text/en.json`, `D/text/expanded.json` |
| 01, 08, 11 | `S/survivors-packaged.cjs` |
| 01, 17, 21 | `S/survivors-rendered.cjs` |
| 02, 25, 18 | `T/README.md` |
| 02, 25, 22 | `D/packs/ui-camp.json`, `D/packs/ui-inventory.json`, `D/packs/ui-legacy-stash.json`, `D/schema/fields-foundation.json`, `D/schema/fields-items-combat.json`, `T/asset-pipeline/required-cases.json` |
| 03, 10, 15 | `core/content/RunDocuments.cs` |
| 03, 10, 25 | `core/content/RunDefinitions.cs` |
| 03, 13, 14 | `core/session/RunResume.cs`, `core/session/SessionPersistence.cs` |
| 03, 25, 14 | `V/SurvivorsSnapshotTests.cs` |
| 05, 07, 08 | `F/saves/SaveService.cs`, `V/SaveServiceTests.cs` |
| 05, 11, 12 | `F/setup/RunAdvert.cs` |
| 05, 12, 18 | `F/automation/FoundationDiagnostics.cs` |
| 06, 07, 17 | `F/campaign/surfaces/OutcomeCard.cs` |
| 06, 08, 12 | `F/campaign/OutcomeState.cs` |
| 10, 11, 15 | `F/RootResources.cs` |
| 11, 15, 16 | `F/setup/StartScreen.cs` |
| 12, 14, 15 | `V/FoundationLanAuthorityTests.cs`, `V/FoundationLanProtocolTests.cs` |
| 12, 14, 18 | `V/CampaignSurfaceTests.cs` |
| 12, 15, 18 | `F/automation/FoundationNativeRegression.cs`, `F/menu/MenuBrowserPane.cs` |
| 15, 16, 21 | `T/lan-checks/terminal.cjs` |
| 15, 17, 19 | `F/camp/tabs/CampSiteFlow.cs` |
| 15, 18, 19 | `F/inventory/FoundationInventoryArt.cs` |
| 25, 24, 18 | `F/session/FoundationView.cs` |
| 26, 17, 18 | `V/CampaignHudTests.cs` |
| 26, 18, 19 | `F/camp/FoundationCampCopy.cs`, `V/CampCopyTests.cs` |
| 01, 08 | `F/automation/FoundationAutomation.cs` |
| 01, 11 | `S/persistence-session.cjs` |
| 01, 14 | `V/CampaignFixtureTests.cs` |
| 01, 17 | `S/camp-headless.cjs`, `S/survivors-headless.cjs` |
| 02, 25 | `D/config/presentation.json`, `D/schema/fields-session.json`, `D/schema/fields-world.json`, `T/asset-pipeline/campaign-limits.json`, `T/asset-pipeline/cases/data-camp.cjs`, `T/asset-pipeline/cases/data-campaign.cjs`, `T/asset-pipeline/cases/data-foundation.cjs` |
| 03, 09 | `core/snapshot/SnapshotInventoryRecords.cs` |
| 03, 10 | `V/CampDefinitionsTests.cs`, `core/content/HostRange.cs`, `core/content/HostSettings.cs`, `core/content/SessionSettings.cs` |
| 03, 11 | `core/content/RunSettings.cs` |
| 03, 13 | `core/session/SessionLinks.cs` |
| 03, 14 | `V/CampaignDefinitionsTests.cs`, `core/session/FoundationSession.cs`, `core/session/ResumeEdits.cs`, `core/snapshot/RunSnapshotCodec.cs` |
| 03, 18 | `core/session/SessionOpening.cs` |
| 04, 09 | `V/CampaignCostTests.cs`, `core/saves/SaveContainer.cs`, `core/saves/SaveConversions.cs`, `core/saves/SaveHeaderText.cs` |
| 05, 06 | `F/menu/RunMenuMainPane.cs` |
| 05, 08 | `F/menu/RunMenuAction.cs`, `F/menu/RunMenuEntry.cs`, `F/session/FoundationRuntimeState.cs`, `T/gameplay-checks/run-menu.cjs` |
| 05, 15 | `F/setup/RunStage.cs` |
| 05, 18 | `F/menu/RunMenuControlsPane.cs` |
| 05, 25 | `V/KingdomZombies.Verification.Tests.csproj` |
| 06, 08 | `F/campaign/OutcomeChoice.cs`, `F/campaign/surfaces/DefeatScreen.cs`, `F/menu/RunMenuPage.cs` |
| 06, 11 | `F/setup/LoadModel.cs`, `F/setup/LoadScreen.cs`, `S/persistence/battle.cjs`, `S/persistence/list.cjs`, `V/LoadModelTests.cs` |
| 06, 16 | `T/gameplay-checks/menu-navigation.cjs` |
| 06, 17 | `S/campaign-headless.cjs`, `S/campaign-window.cjs` |
| 07, 11 | `S/persistence/saves.cjs` |
| 07, 17 | `F/RootCampaign.cs` |
| 07, 24 | `F/notices/NoticeLedger.cs`, `V/NoticeLedgerTests.cs` |
| 08, 11 | `S/persistence/exit.cjs` |
| 08, 17 | `F/campaign/CampaignWorkspace.cs` |
| 10, 25 | `V/ConfigurationMutation.cs` |
| 11, 17 | `S/campaign-solo.cjs` |
| 12, 13 | `F/network/FoundationEnvelope.cs`, `F/session/FoundationRunPublisher.cs` |
| 12, 14 | `V/CampDefeatTests.cs`, `V/CampWireTests.cs`, `V/FoundationLanAdmissionTests.cs`, `V/HostileRowsTests.cs`, `V/SurvivorsPublicationTests.cs` |
| 12, 18 | `F/FoundationCopy.cs`, `F/menu/FoundationBrowser.cs`, `F/network/LanDiscoveryService.cs`, `F/session/FoundationServices.cs`, `V/FoundationLanServicesTests.cs` |
| 13, 14 | `F/notices/EntryText.cs`, `V/SessionReturnTests.cs`, `core/population/RunPopulation.cs`, `core/session/EntryKind.cs`, `core/session/SessionRoster.cs` |
| 13, 24 | `F/session/JoinedState.cs`, `S/persistence/return.cjs` |
| 14, 24 | `S/persistence/join.cjs` |
| 16, 18 | `F/menu/LocalProfileService.cs`, `F/menu/MenuProfilePane.cs`, `V/SoundSettingsTests.cs` |
| 17, 18 | `V/CampSitePanelTests.cs` |
| 17, 19 | `F/inventory/FoundationInventoryWorkspace.cs`, `F/inventory/InventoryPaneExternal.cs`, `S/survivors-solo.cjs` |
| 18, 19 | `F/hud/FoundationHudState.cs`, `F/hud/HudPaneActions.cs`, `F/hud/HudPaneCover.cs`, `F/hud/HudPaneVitals.cs`, `P9/09-18-words.json`, `T/player-text/allow.json`, `T/player-text/scan.test.cjs`, `src/godot-game/game/inspection/camp/CampSiteStage.cs` |
| 22, 23 | `P9/09-REVIEW.md` |
| 24, 17 | `F/inventory/FoundationBagWorkspace.cs` |
| 24, 18 | `F/hud/FoundationHud.cs`, `F/session/FoundationRunRequests.cs` |
| 25, 14 | `V/CampReservesTests.cs`, `V/SurvivorsInventoryTests.cs`, `V/SurvivorsStashTests.cs`, `V/SurvivorsSuccessionTests.cs` |
| 25, 16 | `F/controls/ControlBindingFile.cs` |
| 25, 22 | `D/animation/bow.json`, `D/animation/locomotion-melee.json` |

The `Compile Remove` patterns of 05, all under `../../game/foundation/`: `setup/RunFlow.cs`, `setup/*Screen.cs`, `setup/*Pane.cs`, `notices/*Panel.cs`, `menu/RunMenu*Pane.cs`, `hud/SpectatorWaitingCard.cs`. `campaign/surfaces/**`, `menu/Menu*Pane.cs` and `Root*.cs` are covered already. A pattern without a file does no harm. **A new file that uses the engine must have a name that fits one of these patterns.** Every other new client file is engine free and is compiled into the tests.

### 3.2 Types without room

The counts are in [09-PATTERNS.md](09-PATTERNS.md), section 3. Limits: 500 lines, 20 methods, 15 fields, 95 coupled types. Who makes room:

| Type | Who | How |
| --- | --- | --- |
| `FoundationRoot` | 05 | Start, join, return and quit move to `RunFlow`, own commit first |
| `RootScene` | 05 | The text loader moves out. Nothing else is added; new owners hang on `RunFlow` or `RootCampaign` |
| `FoundationMenu` | 05, 06 | `Advertise` moves to `RunAdvert` (05). The six entries get `F/menu/MenuHomePane.cs` (06) |
| `RunMenuPanel` | 05 | The main page moves to `F/menu/RunMenuMainPane.cs` |
| `FoundationRunMenu` | 05, 08 | Only `Apply` changes. The two exit pages get `F/menu/RunMenuExitPane.cs` (08) |
| `FoundationCoordinator` | 12, 15 | No field. Timeouts, own version and rules live in the parts it owns |
| `FoundationSession` | 03 | Properties only |
| `RunSnapshotCodec.Decode` | 03 | One private method is split out first |
| `RunCampPolicy` | 09 | `Deposit` moves to its own class first |
| `FoundationSpectatorPanel` | 13, 14 | 13 changes the text in place. The waiting card of 14 is its own class |
| `FoundationDiagnostics` | 05 | One property, all new facts in `PersistenceObservation` |
| `JsonFields`, `CampaignFields` | 10 | `DefinitionFault`, `DefinitionCause` and their helpers are own types |
| `FoundationProtocol` | 12 | The head goes to `ProtocolHead`; new frames go to their own classes |
| `FoundationWorldInput`, `HudRunScene`, `InventoryPanePointer`, `FoundationInventoryWorkspace`, `FoundationCampWindow`, `UpkeepDuty`, `HuntDuty` | nobody | No plan adds to them. 18 and 19 only exchange texts, line for line |

## 4. Rules for every plan

| Rule | Detail |
| --- | --- |
| Start | Work in the phase worktree. `git fetch origin dev`. When something landed, merge it before the first task (U-17). Plans that own the hash chain check this again before the chain |
| Commands | As in [09-VALIDATION.md](09-VALIDATION.md), each with `KZ_GODOT=<path of the Godot console executable>` in front, because the app shell does not set it |
| Each task | One commit. Before it the changed test classes, at most 30 s |
| End of a plan | Strict build (`check.cjs --case basic.strict-build`), `basic.repository`, the new and the directly affected classes, `node --test` for changed drivers. At most one headless row, when the plan completes that behavior |
| Debug code | All switches inside `#if DEBUG`. A plan that adds one also builds Release once |
| Hash chain | 02, 26, 25 and 18 run the chain and `asset-bindings.cjs --check` as their last task. `--pr` stays green with stale hashes, so it proves nothing here |
| Not allowed | A whole suite, `basic.pure`, or a game window before 22. Two test runs at the same time in this worktree. A build beside a running test |
| Tests | One class has one owner. An edge test is named `Phase09_E001_<What>`. A test that must change keeps an equally exact check. A check is never made weaker, and a limit is never raised to get green |
| Files in tests | Bad saves are made by the test. A test reads only tracked files, own files and the documented setup |
| Texts | From 05 on only through the catalog. Documents have no em dash |
| Names | One lower-case word for a folder, the namespace follows it, and no folder repeats a type name: `saves`, `setup`, `notices` |
| Blocking | No clock of .NET, no `Task.Wait`, `Task.Result`, `Thread.Sleep`, `Random.Shared`. All are build errors |
| Decisions | Nobody asks. The recommended answer is taken and named in the summary; the orchestrator records it in `09-DECISIONS.md` |
| End of a run | Deleted: bulky output of the own test runs |

## 5. The plans in detail

"First" names what must move before anything is added. "Owns" lists the requirements R, the edges E and the rows of the table "UI Considerations" in the UI contract (UI 1 to UI 44, counted from the top). An edge and a UI row have exactly one owner, who writes the test and lifts it into `must_haves.truths`. "Respects" names the decisions that the plan cites in its tasks.

### 09-01 Test base

- **Tasks:** (1) `run-start.cjs`, used by one driver, and one present headless row passes before and after. (2) All other call places of section 2.17, and a self-test that no launcher starts the game without a private `KZ_PROFILE_ROOT`. (3) `fixture-step` without a fixture name, and the `text` request. (4) Impact tag, headless groups, 11 planned rows, two thin drivers, `09-SCENARIOS.md`, judges with samples.
- **Files:** `T/lan-checks/{run-start, network, scenarios, terminal-fixture}.cjs`, `T/lan-checks/run-start.test.cjs`, `T/game-tests/{headless, basic}.cjs`, `T/game-tests/catalog.json`, `T/game-tests/catalog.test.cjs`, `T/gameplay-checks/rendered.cjs`, `S/{camp-headless, camp-solo, survivors-headless, survivors-rendered, persistence-headless, persistence-headless-lan, persistence-prohibitions}.cjs`, `S/{survivors-drivers, persistence-drivers, persistence-prohibitions}.test.cjs`, `S/persistence-prohibitions/`, `P9/09-SCENARIOS.md`, `F/session/FoundationFixtureEntry.cs`, `F/automation/FoundationAutomation.cs`.
- **Tests:** the four `*.test.cjs`, the catalog test.
- **Owns:** N-01 and N-02 as judges.
- **Respects:** U-07, U-16 (Rec-12, Rec-17), U-17.
- **Risk:** ten drivers differ in small ways. Change them one by one.
- **Proof:** `survivors.headless` runs one row green with the new step; the bad samples fail and the good ones pass; no new row can be selected yet.

### 09-02 Specification, session file and release

- **Tasks:** (1) `session-save.json` in the form of section 2.2, its field documentation in `D/schema/`, and the list of fields in `data-foundation.cjs`. (2) Amendment 17.x with the next free number (Rec-15): SAVE-06, SAVE-07, SAVE-08, UX-05, A-42, A-43, A-46, also 11.1 for D-05 and D-08, 12.2, R25 as three warnings (U-03), and 13.1 without a lobby (Rec-5). REQUIREMENTS, ROADMAP with ASSET-04 in the line of this phase, asset plan, closure exception. The edge table with `E001` to `E053` in `09-SPEC.md`. (3) `config/version="0.1.0"` and a test that it equals `VersionPrefix`. Hash chain and bindings.
- **Files:** `specs/0.1/{initial-spec, assets-and-resources}.md`, `.planning/{REQUIREMENTS, ROADMAP}.md`, `P9/09-SPEC.md`, `D/config/session-save.json`, `D/schema/fields-foundation.json`, `D/pack-index.json`, `D/packs/`, `docs/content/fields.md`, `T/asset-pipeline/cases/{data-foundation, text-data}.cjs`, `core/content/CompletedIndexReader.cs`, `src/godot-game/game/project.godot`, `V/ReleaseVersionTests.cs`.
- **Tests:** `ReleaseVersionTests`, the data cases as scripts.
- **Owns:** R27. The start of R11 and R24.
- **Respects:** D-01, D-05, D-06, D-08, U-01, U-03, U-04, U-06, U-11, U-16 (Rec-5, Rec-15, Rec-20), U-17.
- **Risk:** `text-data.cjs` pins the number of fields (5139 today). Change the pin with the removed fields, and never the check.
- **Proof:** `asset-bindings.cjs --check` and `basic.repository` pass. `edge-check.cjs 09` reads 53 rows and complains only about missing tests.

### 09-03 Open a run from its saved state

- **Tasks:** (1) A run is pinned, built, turned into a body and opened again in one test, with `RunDocuments`, `SessionSettings`, `RunSettings`, `RunPin`, `SavedRun` and `RunResume` in their smallest true form. (2) All 17 files, `Documents` on the session, player links with inner version 3. (3) All edits of 09-RESEARCH-CORE 9.3, the host's survivor of U-13, `LastSequence`, no saved layout when nothing is old. (4) The long proof: two sessions, one goes on, one loads, equal bytes two days later; and a run that is saved and opened every few seconds.
- **First:** a private method out of `RunSnapshotCodec.Decode`.
- **Files:** `core/content/{RunDocuments, SessionSettings, HostSettings, HostRange, RunSettings, RunDefinitions}.cs`, `core/KingdomZombies.Core.csproj`, `core/session/{RunPin, RunResume, SessionLinks, SessionPersistence, SessionOpening, FoundationSession}.cs`, `core/saves/SavedRun.cs`, `core/snapshot/{RunSnapshotCodec, RunSnapshotDocument, SnapshotLinkData, SnapshotInventoryRecords}.cs`, `V/{SavedRunTests, FrozenConfigurationTests, SessionSettingsTests, RunPinTests}.cs`.
- **Owns:** R5, R7 and R18 in core. E-01, E-14, E-15, E-16, E-17, E-21.
- **Respects:** D-07, U-13, U-16 (Rec-2).
- **Risk:** the resume. A loaded host must be able to move and attack at once, also with another profile and with a dead survivor.
- **Proof:** `SavedRunTests` with the equal bytes, and the present snapshot tests unchanged.

### 09-26 New texts

- **Tasks:** (1) The rows of Save game (`save.*`) go from the script through both catalogs to `Text(id)`. (2) All other tables of the UI contract, `config.error.line`, plural prefixes, placeholder types. (3) `RequiredIds`, pinned counts, hash chain, bindings.
- **Files:** `D/text/{en, expanded}.json`, `D/pack-index.json`, `D/packs/`, `docs/content/fields.md`, `T/asset-pipeline/cases/text-data.cjs`, `F/camp/FoundationCampCopy.cs`, `V/CampCopyTests.cs`.
- **Owns:** UI 37. The new part of R24.
- **Respects:** D-04, D-11, D-12, D-14, D-15, D-16, U-10, U-12, U-17.
- **Risk:** a key that is not in the script is lost at the next run. `en.json` and `expanded.json` are never edited by hand.
- **Proof:** `CampCopyTests` for each key with its forms, and the bindings check.

### 09-04 Save files and store

- **Tasks:** (1) One save is written to a folder and read back as an equal run. (2) Container, header, all limits and reasons, refusal of another mark. (3) `SaveStore`: names, sequence, retention, exit slot, delete, leftovers, list. (4) `SaveHold`, `SaveDirectory`, `Release`, and tests with every kind of bad file.
- **Files:** `core/saves/{SaveContainer, SaveHeader, SaveKind, SaveReason, SaveException, SaveConversions}.cs`, `F/saves/{SaveStore, SaveEntry, RunEntry, RunListing}.cs`, `F/automation/SaveHold.cs`, `F/{LocalFile, RootPlaces}.cs`, `V/{SaveFileTests, SaveStoreTests}.cs`.
- **Owns:** R6, R2 as a rule, R4 as facts. E-02, E-04, E-05, E-06, E-10, E-11, E-12, E-13, E-18, E-19, E-20.
- **Respects:** D-05, D-06, D-07, D-09, U-16 (Rec-3, Rec-17, Rec-21).
- **Reversibility:** the file form is `one-way` and settled by D-06. No checkpoint.
- **Risk:** a wrong order of write and delete loses a save.
- **Proof:** `SaveStoreTests` with a fault at each step: the bytes of all earlier files are equal. N-01 on a save with a connected guest.

### 09-05 Save game in the run menu

- **Tasks:** (1) `RunFlow` takes over from `FoundationRoot` without a change of behavior, own commit. The old tests and one headless row pass. (2) Save game writes a file: `OpenRun`, `SaveService`, the menu entry. (3) The state line, the refusal while saving, no entry for a guest, the 640 px limit of the card. (4) `persistence` in the frame record, shared menu path, all `Compile Remove` patterns.
- **First:** see section 3.2. `RunMenuPanel` is split before the entry is added.
- **Files:** `F/setup/{RunFlow, RunAdvert}.cs`, `F/saves/{OpenRun, SaveService, SaveReport, SaveAnswer, SaveStage}.cs`, `F/{FoundationRoot, RootScene}.cs`, `F/camp/CampCopyLoader.cs`, `F/menu/{FoundationMenu, RunMenuModel, RunMenuEntry, RunMenuAction, RunMenuCopy, RunMenuPanel, RunMenuMainPane, FoundationRunMenu}.cs`, `F/automation/{PersistenceObservation, FoundationDiagnostics}.cs`, `T/gameplay-checks/run-menu.cjs`, `V/KingdomZombies.Verification.Tests.csproj`, `V/{SaveServiceTests, RunMenuModelTests}.cs`.
- **Owns:** R1, R15 in the menu. UI 10, UI 35.
- **Respects:** D-11, U-16 (Rec-8).
- **Risk:** the move touches every start and every end of a run.
- **Proof:** `SaveServiceTests` with a worker that the test runs by hand; one present headless row; a Release build.

### 09-06 Main menu and Load screen

- **Tasks:** (1) Load game lists one save and Load solo goes on from it. (2) `LoadModel` and `LoadScreen` complete: two panes, six facts, bad rows, empty state, delete with a question, keyboard and mouse. (3) Main menu with six entries and the Settings page; Load hosted; Load save on the defeat screen. (4) Rows `battle` and `list`.
- **First:** `MenuHomePane` out of `FoundationMenu`.
- **Files:** `F/Foundation.tscn`, `F/menu/{FoundationMenu, MenuHomePane, RunMenuModel, RunMenuPage, FoundationRunMenu}.cs`, `F/setup/{LoadModel, LoadScreen, SaveText, RunFlow}.cs`, `F/session/FoundationCoordinator.cs`, `F/campaign/{OutcomeState, OutcomeChoice, OutcomeLayout}.cs`, `F/campaign/surfaces/{DefeatScreen, OutcomeCard}.cs`, `F/automation/PersistenceObservation.cs`, `T/gameplay-checks/menu-navigation.cjs`, `T/game-tests/catalog.json`, `P9/09-SCENARIOS.md`, `S/{persistence-records, persistence-headless}.cjs`, `S/persistence/{battle, list}.cjs`, `S/persistence-drivers.test.cjs`, `V/{LoadModelTests, OutcomeCardTests, RunMenuModelTests}.cs`.
- **Owns:** R4, R5 through a file, R22 for this screen. E-09. UI 1, UI 7, UI 14, UI 19, UI 28, UI 31, UI 32, UI 39.
- **Respects:** D-07, D-09, D-10, D-12, U-16 (Rec-21).
- **Risk:** the fixed order of the menu controls is tested in two places and changes on purpose.
- **Proof:** `persistence.headless.battle` and `.list` run green once.

### 09-07 Autosave at dawn and notices

- **Tasks:** (1) A dawn writes a save and the ledger shows "Autosaved". (2) The full ledger and `NoticePanel` with all places, times and the order of importance. (3) Failure with Dismiss, also under Save game; the notice layer in `KeepInFront`. (4) Dawn tests and the row `saves`.
- **Files:** `F/saves/SaveService.cs`, `F/notices/{NoticeKind, NoticePlace, NoticeRow, NoticeLedger, NoticePanel}.cs`, `F/setup/RunFlow.cs`, `F/{RootCampaign, RootScene}.cs`, `F/campaign/surfaces/SurfaceContext.cs`, `F/hud/HudPaneCover.cs`, `F/automation/PersistenceObservation.cs`, `T/game-tests/catalog.json`, `P9/09-SCENARIOS.md`, `S/persistence-headless.cjs`, `S/persistence/saves.cjs`, `V/{NoticeLedgerTests, DawnOnceTests, SaveServiceTests}.cs`.
- **Owns:** R2, R18 for the host, R20 for a running save. E-03, E-40, E-41, E-45. UI 17, UI 25, UI 33.
- **Respects:** D-05, D-08, D-11, U-16 (Rec-9).
- **Risk:** a Dismiss button that takes the focus stops the survivor. A test step can cross a dawn outside `Update`.
- **Proof:** `persistence.headless.saves` with five dawns and exactly three autosaves.

### 09-08 Leave, Quit and window close save first

- **Tasks:** (1) Leave saves and then opens the menu, through `RunExit`. (2) Failure page with three choices, all new texts for leaving, defeat during the save. (3) Quit and the close request, `AutoAcceptQuit`, goodbye to and from guests, the `close-window` request. (4) Row `exit`, and one step in `survivors.packaged`.
- **Files:** `F/setup/{RunExit, ExitState, ExitTarget, RunFlow}.cs`, `F/saves/SaveService.cs`, `F/FoundationRoot.cs`, `F/menu/{RunMenuModel, RunMenuEntry, RunMenuPage, RunMenuAction, RunMenuCopy, RunMenuPanel, RunMenuExitPane, FoundationRunMenu}.cs`, `F/campaign/OutcomeChoice.cs`, `F/automation/{FoundationAutomation, PersistenceObservation}.cs`, `T/gameplay-checks/run-menu.cjs`, `T/game-tests/catalog.json`, `P9/09-SCENARIOS.md`, `S/{persistence-headless, survivors-packaged}.cjs`, `S/persistence/exit.cjs`, `V/{RunExitTests, RunMenuModelTests, FoundationLanLifecycleTests}.cs`.
- **Owns:** R3, R16 for a normal end. E-07, E-08. UI 11, UI 18, UI 24.
- **Respects:** D-05, D-08, D-10, U-15.
- **Risk:** the save must be complete before `RequestClose`. Guests must read "ended" and not "lost".
- **Proof:** `persistence.headless.exit` and the order of events in `RunExitTests`.

### 09-09 Older saves and old layouts

- **Tasks:** (1) A made-up format 0 opens through one conversion step, and its file stays equal. (2) A moved old item loses its old mark; an emptied container takes the present size; no camp worker stores an item that does not fit (issue 39). (3) Refusal of a made-up mark 2 and of a format from the future. (4) The rule for later releases in the architecture documents: each new required field needs a conversion step.
- **First:** `Deposit` out of `RunCampPolicy`.
- **Files:** `core/saves/{SaveConversions, SaveContainer}.cs`, `core/inventory/{RunSavedLayout, RunInventoryRules, RunStash}.cs`, `core/camp/{RunCampPolicy, CampDeposit}.cs`, `core/camp/duty/RoleDuty.cs`, `docs/architecture/`, `V/{SaveConversionTests, OldLayoutTests}.cs`.
- **Owns:** R8. E-22.
- **Respects:** D-06, U-16 (Rec-3).
- **Risk:** the check of the whole inventory throws out of `Step`, and then no later step runs. Test with a camp that works for a full day on the old layout.
- **Proof:** `OldLayoutTests` over one day, and issue 39 has a test that failed before.

### 09-10 Errors with four parts

- **Tasks:** (1) One broken value in `time.json` gives an error that carries a `DefinitionFault` with file, field, value and reason. (2) The shared helpers and all readers give a value and an exact reason; the old message stays. (3) Missing, empty and too large files are told apart, also in `RootResources`. The limit of 1,800 s for day and night, 600 s for all others. (4) One broken value for each of the 17 files.
- **Files:** `core/content/{DefinitionFault, DefinitionReason, JsonFields, RunDefinitions, RunDocuments, SessionSettings, InventoryDefinitionsReader, CombatDefinitionsReader}.cs`, `core/camp/definitions/`, `core/campaign/definitions/`, `F/RootResources.cs`, `V/ConfigurationErrorTests.cs`.
- **Owns:** R10 in core. E-26.
- **Respects:** U-04.
- **Risk:** more than 20 readers, and several are full. `Other` as a reason is a defect when a better one exists, so the test lists each use of it.
- **Proof:** `ConfigurationErrorTests`, and all present definition tests with unchanged messages.

### 09-25 Every field has an effect

- **Tasks:** (1) The mutation test for `run.json`: each field is broken once and must give an error or another result; `playerLimit` goes and `ParticipantLimit` counts. (2) The list of all fields without an effect, with the choice for each: read or remove (U-06). It stands in the plan summary. (3) Removal by script, file by file, with documentation and data cases. `presentation.json` and `local-preferences.json` are cut to values the game reads, and the game reads them (Rec-1, Rec-23). (4) Hash chain and bindings.
- **Files:** `D/config/`, `D/schema/`, `D/pack-index.json`, `D/packs/`, `docs/content/fields.md`, `T/asset-pipeline/cases/{data-foundation, data-camp, data-campaign, text-data, audio}.cjs`, `core/content/{RunDefinitions, ObligationSources}.cs`, `core/session/SessionRoster.cs`, `core/camp/definitions/`, `core/campaign/definitions/`, `F/controls/ControlBindings.cs`, `F/hud/WorldCamera.cs`, `V/ConfigurationFieldTests.cs`.
- **Owns:** R11.
- **Respects:** U-06, U-16 (Rec-1, Rec-16, Rec-23), U-17.
- **Risk:** the largest edit of tables. The fields of section 2.3 must stay. The number of unread fields in the research is an estimate; the test finds the list.
- **Proof:** `ConfigurationFieldTests` for all 19 configuration files, and the bindings check.

### 09-11 Run settings screen

- **Tasks:** (1) New run opens the screen, start night 4 goes through `Apply` into a run whose first attack is in night 4. (2) `Check`, `Apply`, `Counts` with all ranges and rounding. (3) `SetupModel`, `SetupScreen` and the side panel, also locked for a load; New run after a defeat; back with the right focus. (4) The second press in all drivers, one old headless row, and the row `settings`.
- **Files:** `core/content/{RunSettings, RunSetting}.cs`, `F/setup/{SetupModel, SetupRow, SetupScreen, SetupRowPane, FaultText, RunFlow, RunAdvert}.cs`, `F/RootResources.cs`, `F/menu/FoundationMenu.cs`, `F/campaign/OutcomeChoice.cs`, `F/automation/PersistenceObservation.cs`, `T/game-tests/catalog.json`, `P9/09-SCENARIOS.md`, `S/persistence-headless.cjs`, `S/persistence/settings.cjs`, `V/{RunSettingsTests, SetupModelTests}.cs`.
- **Owns:** R9, R10 on the screen, R7 for new and old runs. E-23, E-24, E-25. UI 4, UI 8, UI 12, UI 13, UI 15, UI 16, UI 29, UI 41.
- **Respects:** D-01, D-02, D-03, D-04, D-10, D-12, U-04, U-16 (Rec-7).
- **Risk:** all game drivers stand still when the start step is wrong. The interval needs three edits that agree, the start night two.
- **Proof:** `persistence.headless.settings`, and one old headless row through the new screen.

### 09-12 Versions, refusals and the LAN list

- **Tasks:** (1) A guest with other content is refused and reads which part differs, from the list and by address: head, `ContentIdentity`, `PeerVersion`, protocol 9. (2) `SessionReason` and `SessionRefusal` replace all reason texts, also in `Farewell`. (3) List rows, address feedback, session name, limit and timeouts from the session file, discovery with `KZ?` and `release`. (4) Crafted guest requests are counted and dropped; rows `lan.compatibility` and `lan.host`.
- **Files:** `F/network/{ProtocolHead, PeerVersion, ContentIdentity, FoundationProtocol, ProtocolFrame, DiscoveryCodec, LanDiscoveryService}.cs`, `src/godot-game/multiplayer-abstractions/SessionAdvertisement.cs`, `F/session/{SessionReason, SessionRefusal, FoundationCoordinator, FoundationHostAdmission, FoundationGuestReplica, FoundationConnectionLifetime, FoundationServices}.cs`, `F/setup/{RunFlow, RunAdvert}.cs`, `F/menu/{FoundationMenu, FoundationBrowser, MenuBrowserPane}.cs`, `F/Foundation.tscn`, `F/FoundationCopy.cs`, `F/campaign/OutcomeState.cs`, `F/automation/PersistenceObservation.cs`, `T/lan-checks/network.cjs`, `T/game-tests/catalog.json`, `P9/09-SCENARIOS.md`, `S/persistence-headless-lan.cjs`, `S/persistence/{compatibility, host}.cjs`, `V/{FoundationLanProtocolTests, FoundationLanAdmissionTests, FoundationLanAuthorityTests, FoundationLanServicesTests, ContentIdentityTests}.cs`.
- **Owns:** R12, R17, R15 on the wire, N-02 in play. E-27, E-28, E-29, E-30, E-31, E-35, E-39, E-49. UI 2, UI 3, UI 22, UI 38.
- **Respects:** U-11, U-12, U-16 (Rec-4, Rec-8, Rec-10, Rec-12, Rec-24).
- **Risk:** today each side rejects the refusal of the other, because every message is checked for the version first. The largest wire change of the phase.
- **Proof:** `persistence.headless.lan.compatibility` and `.host`.

### 09-13 Come back as the same survivor

- **Tasks:** (1) A guest leaves, returns and has the same survivor and items. (2) Links written on leave, used on join, all inside the roster lock; survivor dead or taken. (3) A connection silent for more than 2 s is replaced, a shorter silence gives `Connected`. (4) `EntryKind` on `baseline`, `EntryText` in place of "Control transferred", also for the host after a load; row `lan.return`.
- **Files:** `core/session/{EntryKind, SessionEntry, SessionLinks, SessionRoster, SessionPersistence, RunResume}.cs`, `core/population/RunPopulation.cs`, `F/session/{FoundationHostAdmission, FoundationGuestReplica, FoundationConnectionLifetime, FoundationCoordinator}.cs`, `F/network/{FoundationProtocol, ProtocolFrame}.cs`, `F/notices/EntryText.cs`, `F/hud/FoundationSpectatorPanel.cs`, `F/automation/PersistenceObservation.cs`, `docs/architecture/`, `T/game-tests/catalog.json`, `P9/09-SCENARIOS.md`, `S/persistence-headless-lan.cjs`, `S/persistence/return.cjs`, `V/{SessionReturnTests, FoundationLanLifecycleTests}.cs`.
- **Owns:** R14. E-33, E-34. UI 21.
- **Respects:** D-14, U-12, U-13.
- **Risk:** two players and one survivor in one frame. Decide only inside the lock.
- **Proof:** `persistence.headless.lan.return`, also with a save and a load in between.

### 09-14 Random survivor or spectator

- **Tasks:** (1) A guest joins a run without a free survivor and watches, and the next recruit becomes its survivor. (2) The random choice from the saved stream of the succession, also for two joins at once. (3) A participant without a survivor passes capture, restore, load and the checks. The waiting card and the camera without a death. (4) Late join in the dawn step, equal explored ground for all, nothing hidden on the wire; row `lan.join`.
- **Files:** `core/session/{SessionRoster, SessionPersistence, RunResume, EntryKind}.cs`, `core/population/{RunPopulation, RunSuccession}.cs`, `core/snapshot/{SnapshotPopulationValidation, RunSnapshotCodec}.cs`, `F/session/{FoundationHostAdmission, FoundationGuestReplica}.cs`, `F/network/{FoundationProtocol, ProtocolFrame}.cs`, `F/hud/{FoundationSpectator, FoundationSpectatorPanel, SpectatorWaitingCard}.cs`, `F/notices/EntryText.cs`, `T/game-tests/catalog.json`, `P9/09-SCENARIOS.md`, `S/persistence-headless-lan.cjs`, `S/persistence/join.cjs`, `V/{LateJoinTests, SurvivorsSuccessionTests, SurvivorsSnapshotTests}.cs`.
- **Owns:** R13, R18 for a join, R19. E-32, E-42, E-43, E-44. UI 27.
- **Respects:** D-14, U-10.
- **Risk:** an autosave fails because somebody only watches. The restore checks refuse a player without a survivor or a death today.
- **Proof:** `LateJoinTests` with an autosave and a load while such a player is connected; `persistence.headless.lan.join`.

### 09-24 Session notices and names

- **Tasks:** (1) A guest leaves and the two others read "left": `notice` from the host through the wire into the ledger. (2) `joined` when a player is ready, `lost` after the limit, `HostSilent` on guests in place of the roster text; none while closing and none over the defeat screen. (3) The label above each controlled survivor with number and name, at most 240 px.
- **Files:** `F/network/{ProtocolNotice, FoundationProtocol, ProtocolFrame}.cs`, `F/session/{SessionNotice, FoundationHostAdmission, FoundationGuestReplica, FoundationView}.cs`, `F/hud/FoundationHud.cs`, `F/setup/RunFlow.cs`, `T/game-tests/catalog.json`, `P9/09-SCENARIOS.md`, `S/persistence/{join, return}.cjs`, `V/SessionNoticeTests.cs`.
- **Owns:** UI 34, UI 40. The visible half of R13 and R14.
- **Respects:** D-15, U-12, U-15, U-16 (Rec-9, Rec-22).
- **Risk:** the reason for a removed player exists only as an argument of `RemovePeer`. "Left" and "lost" must come from there and not from the roster.
- **Proof:** `SessionNoticeTests` with three peers, and `persistence.headless.lan.join` with the notices.

### 09-15 Rules of the run, loading screen, host loss

- **Tasks:** (1) A guest with another `combat.json` shows and feels the damage of the host: `document-part`, `WithRules`, `RuleSource`, one reader. (2) The other readers, and `Drop` at the end of a run. (3) `LoadingScreen` with name, stage and Cancel; the world appears only with control or the spectator view. (4) End, loss and refusal during a join, told once; row `lan.loss` with a real kill.
- **Files:** `core/content/RunDocuments.cs`, `F/session/{RuleSource, JoinStage, FoundationCoordinator, FoundationHostAdmission, FoundationGuestReplica, FoundationConnectionLifetime}.cs`, `F/network/{DocumentParts, FoundationProtocol, ProtocolFrame}.cs`, `F/setup/{LoadingScreen, RunFlow}.cs`, `F/{RootResources, RootScene}.cs`, `F/inventory/InventoryDocuments.cs`, `F/world/FoundationAppearanceAssets.cs`, `F/campaign/surfaces/SplashView.cs`, `F/camp/tabs/CampBuildingLoader.cs`, `F/sound/players/GameSound.cs`, `F/automation/PersistenceObservation.cs`, `T/lan-checks/{network, terminal}.cjs`, `T/game-tests/catalog.json`, `P9/09-SCENARIOS.md`, `S/persistence-headless-lan.cjs`, `S/persistence/loss.cjs`, `V/{DocumentPartsTests, RuleSourceTests, FoundationLanLifecycleTests}.cs`.
- **Owns:** R7 for shown values, R16 for a guest. E-37, E-38. UI 9, UI 20.
- **Respects:** D-13, U-16 (Rec-2, Rec-10).
- **Risk:** the readers keep their files for the whole process. Test two runs with different damage in one process, as host and as guest.
- **Proof:** `persistence.headless.lan.loss`.

### 09-16 Settings per profile and the recovery line

- **Tasks:** (1) Two profiles keep different volumes and keys through a load and a join. (2) The first use copies the shared file; a waiting write ends before the switch; the note on the Sound page names the profile. (3) `OpenRunRecord` and the recovery line. (4) Row `killed` with both holds.
- **Files:** `F/sound/SoundPreferenceFile.cs`, `F/controls/ControlBindingFile.cs`, `F/menu/{LocalProfileService, MenuProfilePane, MenuRecoveryPane, FoundationMenu, RunMenuCopy, RunMenuModel}.cs`, `F/saves/OpenRunRecord.cs`, `F/setup/RunFlow.cs`, `F/RootScene.cs`, `F/Foundation.tscn`, `F/automation/PersistenceObservation.cs`, `T/gameplay-checks/menu-navigation.cjs`, `T/lan-checks/terminal.cjs`, `T/game-tests/catalog.json`, `P9/09-SCENARIOS.md`, `S/persistence-headless.cjs`, `S/persistence/killed.cjs`, `V/{OpenRunRecordTests, ProfileSettingsTests}.cs`.
- **Owns:** R23, R16 for the host's next start. E-36, E-50. UI 5.
- **Respects:** D-16, U-05, U-14, U-16 (Rec-18).
- **Risk:** the record must go away on every orderly end, also after a defeat.
- **Proof:** `persistence.headless.killed`: the process is killed at both holds, all earlier saves are equal, and the line offers the last one.

### 09-17 Target selector

- **Tasks:** (1) E between the main building and a rally point opens the list, and a number, a click or Enter uses one row. (2) `TargetChoice` with order, ties, rows that go away and rows that cannot be used. (3) The world hint and the rally prompt; drivers that press E at a rally point beside a tower choose the row.
- **Files:** `F/campaign/{TargetChoice, TargetKind, TargetRow, RallyReach, CampaignWorkspace, CampaignObservation}.cs`, `F/campaign/surfaces/{TargetPanel, RallyPanel}.cs`, `F/RootCampaign.cs`, `F/camp/FoundationCampInteraction.cs`, `S/{camp-headless, campaign-headless, campaign-solo, campaign-lan}.cjs`, `V/TargetChoiceTests.cs`.
- **Owns:** R21. E-46, E-47, E-48. UI 6, UI 23, UI 30, UI 36.
- **Respects:** U-16 (Rec-6), U-17.
- **Risk:** E changes its meaning at every rally point beside a tower. Pull request 62 changes `RallyPanel` too.
- **Proof:** `TargetChoiceTests`, and the present row `campaign.headless.assault`.

### 09-18 All texts in the catalog

- **Tasks:** (1) The scan finds a bad sample, and one present text moves into the catalog with its key. (2) All other texts except the inventory; colors no longer depend on the first words of a text; every used key exists. (3) Names in other scripts through the fonts of the computer (issue 51). (4) Hash chain and bindings.
- **Files:** `T/player-text/scan.cjs`, `T/player-text/scan.test.cjs`, `T/player-text/allow.json`, `T/game-tests/basic.cjs`, `T/asset-pipeline/cases/text-data.cjs`, `D/text/{en, expanded}.json`, `D/pack-index.json`, `D/packs/`, `docs/content/fields.md`, `src/godot-game/game/project.godot`, `src/godot-game/game/assets/ui/InspectionTheme.tres`, `F/Foundation.tscn`, `F/camp/FoundationCampCopy.cs`, `F/controls/ControlCopy.cs`, `F/FoundationCopy.cs`, `F/menu/{FoundationMenu, FoundationBrowser, LocalProfileService, RunMenuCopy}.cs`, `F/hud/`, `F/network/LanDiscoveryService.cs`, `F/session/FoundationCoordinator.cs`, `F/style/`, `V/{CampCopyTests, ControlSettingsTests}.cs`.
- **Owns:** R24. E-51, E-52. UI 43.
- **Respects:** U-08, U-09, U-16 (Rec-19), U-17.
- **Risk:** about 330 texts. The inventory folder stays on the allow list, and 19 empties it.
- **Proof:** the scan is green with one entry on its list, and the bindings check passes.

### 09-19 Inventory texts, warnings, small faults

- **Tasks:** (1) One inventory pane uses the keys, then all, and the allow list is empty. (2) Clock plate and alarm sign lie above the run menu cover; the three warnings with muted sound. (3) The parts of issue 53 on these screens.
- **Files:** `F/inventory/`, `F/hud/{HudPaneCover, HudPaneAlarm, HudPaneVitals}.cs`, `F/camp/FoundationCampCopy.cs`, `T/player-text/allow.json`, `V/{CampCopyTests, WarningTests}.cs`.
- **Owns:** R25. E-53.
- **Respects:** U-03.
- **Risk:** low. The rows of the inventory texts are written by 18, so 19 needs no hash chain.
- **Proof:** the scan without an exception, and `WarningTests`.

### 09-20 Hub rows

- **Tasks:** (1) One text row runs through the driver with the evidence of today. (2) The other 14 text and data rows. (3) The 14 audio and held-out rows. (4) Activation for owner 9 in two groups, without `phaseEnd`, with catalog tests.
- **Files:** `S/persistence-inspection.cjs`, `S/persistence-inspection.test.cjs`, `T/game-tests/catalog.cjs`, `T/game-tests/catalog.test.cjs`.
- **Owns:** R26.
- **Respects:** U-07.
- **Risk:** one owner has one group today, and one group may last at most 60 minutes. The map needs a small change for two groups.
- **Proof:** the self-tests and `basic.repository`. The rows need a window, so they run in 22 and 23.

### 09-21 Window rows

- **Tasks:** (1) `solo.screens` through one screen with its self-test: window size as an option, new layers in the draw observer and in `textLayers`. (2) `solo.screens` complete and `solo.play-on`. (3) `solo.surfaces` and `solo.surfaces-large` with the longer texts. (4) `lan.join`, `lan.return`, `lan.loss` and three planned four-player rows.
- **Files:** `T/lan-checks/{network, png, evidence, terminal}.cjs`, `T/game-tests/catalog.json`, `T/game-tests/catalog.test.cjs`, `T/game-tests/basic.cjs`, `P9/09-SCENARIOS.md`, `F/automation/FoundationDrawObserver.cs`, `S/{survivors-rendered, persistence-solo, persistence-lan, persistence-window}.cjs`, `S/persistence-window.test.cjs`, `V/DrawObserverTests.cs`.
- **Owns:** R20, R21 and R22 on real screens. UI 26, UI 42, UI 44.
- **Respects:** D-02, D-09, D-13, U-03, U-16 (Rec-13).
- **Risk:** a layer that is missing in the list of the observer passes unseen. The self-test compares the list with the node names of section 2.10.
- **Proof:** the self-tests. **No window opens in this plan.**

### 09-22 Merge, review and real pictures

- **Tasks:** see section 9.
- **Files:** `V/saves/first-format.kzsave`, `V/FirstFormatTests.cs`, and what the repairs need.
- **Owns:** the tracked save of the first format, which keeps D-06 true for every later release.
- **Respects:** D-06, U-07, U-17.
- **Risk:** a fault found after this plan costs window time.
- **Proof:** `--pr`, `edge-check.cjs 09`, the content rows and all headless groups are green, the last review round has no finding of severity medium or higher, and each picture was looked at.

### 09-23 The one full pass

- **Tasks:** see section 9.
- **Files:** `P9/{09-VALIDATION, 09-RENDERED-EVIDENCE}.md`.
- **Owns:** the evidence for every criterion.
- **Respects:** U-07, U-16 (Rec-14).
- **Risk:** about 4 hours of machine time. It needs the desktop alone and 35 GB of free space.
- **Proof:** `check.cjs --phase-end --phase 9 --review <review file>`, once, and after a repair only the failed and affected rows.

## 6. Where the plan cut did not fit the code

| # | What the code does | Resolution | Plan |
| --- | --- | --- | --- |
| 1 | The game sees only public types of core. The research planned internal ones | All shared core types are public | 03, 04, 10, 11, 13 |
| 2 | `FoundationSession` has 20 of 20 methods in a debug build | Only properties. Calls go to `RunPin`, `RunResume`, `SessionEntry` | 03, 13 |
| 3 | `fixture-step` refuses a run without a fixture name, so no loaded run could reach a dawn | It works in every owned observation folder | 01 |
| 4 | A planned row needs an existing driver and procedure file | 01 creates both drivers and the page with the rows | 01 |
| 5 | `09-SPEC.md` lists edges as `E-01`; the edge check reads rows `E001` | 02 adds the table. The words stay | 02 |
| 6 | `text-data.cjs` pins 5139 fields, and `--pr` stays green with stale pins | The pin changes with the fields. The bindings check runs after each chain | 02, 26, 25, 18 |
| 7 | U-06 removes a field with one possible value, and the research wanted a field for the exit slot | No such field. The rule stands in the documentation | 02 |
| 8 | The text catalog is loaded inside `RootScene`, after the menu | The loader runs first | 05 |
| 9 | Client files are compiled into the tests, except the listed ones | One plan adds all patterns, and names follow them | 05 |
| 10 | `KeepInFront` knows only two layers that stay on top | `Notices` becomes the third | 07 |
| 11 | The 600 s limit sits in the shared readers `JsonFields.Milliseconds` and `SnapshotPopulationValidation.ValidReady` | It stays there. Day and night get an own reader with 1,800 s, and the clock check of a restore uses the same number | 10 |
| 12 | `RootResources` treats a missing, an empty and a too large file alike | Three different results, section 2.1 | 10 |
| 13 | Discovery asks with a text that contains the protocol number | Fixed text `KZ?`. Tests show an incompatible host as in section 2.12 | 12 |
| 14 | A host-only message from a bound guest is ignored and not counted | A last branch counts it | 12 |
| 15 | `HasPlace` and the snapshot checks refuse a player without a survivor | All of it is in **14**. 13 only adds links and the entry kind, so between 13 and 14 a full camp still refuses a guest as today | 14 |
| 16 | `RunPopulation.Reserve` takes the first free survivor | The random choice reuses the saved stream of `RunSuccession` | 14 |
| 17 | A guest answers `ack` at once, before files could arrive | `ack` moves behind the last file | 15 |
| 18 | `terminal.cjs` lets only named cases kill a process | Each kill row adds its name | 15, 16, 21 |
| 19 | The catalog knows one inspection group for each owner | A small extension for two | 20 |

## 7. Coverage

Checked with a script over this page.

| Source | Count | Result |
| --- | --- | --- |
| Requirement IDs of the phase | 29 | Each in at least one plan before 23, and all in 23 |
| Requirements R1 to R27 | 27 | Each owned |
| Edges E-01 to E-53 | 53 | Each in exactly one plan |
| UI considerations | 44 (40 covered, 4 backstops) | Each in exactly one plan |
| D-01 to D-16 | 16 | Each cited |
| U-01 to U-17 | 17 | Each cited. U-02 (no AI design contract) is this page itself |
| Rec-1 to Rec-24 | 24 | Each cited. Rec-11 needs no work: the save flow is not added to the smoke set |
| N-01, N-02 | 2 | Judges 01. Proof: N-01 in 04 and all LAN rows, N-02 in 12 and all LAN rows |
| Files in two plans of one wave | 0 | None |
| Out of scope | | The list in `09-SPEC.md`, for example listening verdicts, a lobby, Load in the run menu, four-player windows |

| Requirement | Closed by | Helped by | | Requirement | Closed by | Helped by |
| --- | --- | --- | --- | --- | --- | --- |
| WORLD-04 | 14 | 03, 07 | | SAVE-07, SAVE-08 | 09 | 22 |
| WORLD-06 | 14 | 21 | | DATA-01 | 11 | 02, 25 |
| WORLD-07 | 07 | 05, 21 | | DATA-02 | 25 | 02 |
| SESSION-01 | 12 | 01 | | DATA-03 | 11 | 10 |
| SESSION-02 | 14 | 24 | | DATA-04, UX-04 | 16 | |
| SESSION-03 | 15 | 14 | | UX-01 | 21 | 06, 11 |
| SESSION-04 | 12 | 05, 11 | | UX-02 | 17 | 21 |
| SESSION-05 | 13 | 24 | | UX-03 | 14 | 21 |
| SESSION-06 | 16 | 08, 15 | | UX-05 | 21 | |
| SAVE-01 | 08 | 05, 07 | | UX-06 | 21 | 19 |
| SAVE-02 | 07 | 04, 06 | | UX-07 | 21 | 26, 18, 19 |
| SAVE-03 | 06 | 03 | | ASSET-04 | 20 | |
| SAVE-04 | 16 | 04, 09 | | | | |
| SAVE-05 | 08 | | | | | |
| SAVE-06 | 15 | 02, 03, 11, 22 | | | | |

## 8. Authoring groups

Seven authors write at the same time. Each reads this page, the plans of the group in section 5 and the named sources. Everything that two groups share is in sections 2 and 3.

| Group | Plans | Theme | Main sources |
| --- | --- | --- | --- |
| G1 | 01, 20, 21 | Test base, hub rows, window rows | TESTS 1 to 4, 6; PATTERNS 5.9, 5.13, 5.14 |
| G2 | 02, 26, 10, 25 | Specification, tables, new texts, errors, fields | CORE 5.5, 6, 7; TESTS 5.2, 7, 8; UI "Copywriting Contract" |
| G3 | 03, 04, 09 | Saved run, save file, old saves | CORE 1 to 5, 8 to 11; PATTERNS 5.3 to 5.5 |
| G4 | 05, 06, 07, 08 | Saving, loading and leaving on the client | CLIENT 1 to 3; UI "Load screen", "In-run menu", "Notice stack" |
| G5 | 11, 15, 16, 17 | Run settings, rules for everybody, profiles, selector | CORE 5.3, 5.4; CLIENT 8, 9, 11, 14; UI "Run settings screen", "Joining", "Target selector" |
| G6 | 12, 13, 14, 24 | LAN | CLIENT 4 to 7, 10; CORE 12; PATTERNS 5.7, 5.8, 5.12 |
| G7 | 18, 19, 22, 23 | Remaining texts, warnings, phase end | CLIENT 12, 13; TESTS 5.1, 9; the plans 08-40 to 08-42 as a form |

Rules for all authors:

- Write only the plan files of the group. No author edits this page, `09-DECISIONS.md` or the plans of another group. A contract that cannot work is reported in the return, with the shape that would work.
- Refer to the UI contract by heading. Do not copy its coordinates or texts.
- `must_haves.truths` holds the edges and UI rows of the plan. UI 25, UI 26, UI 42 and UI 44 are backstops: the owner writes the model test, and the picture is judged in 21 to 23.
- Every plan has a threat table with its own IDs from section 2.18, and 2 to 4 tasks.
- An executor does not read this page unless the plan says so. So a plan copies the contract parts that it creates or uses into `<interfaces>`.
- The validation page names 02, 10 and 18 for the bindings check. After the splits it is 02, 26, 25 and 18.

## 9. How 22 and 23 run

An executor cannot start other agents and cannot see the desktop queue. As in Phase 8, both plans have `autonomous: false`. The steps of the orchestrator are tasks of type `checkpoint:human-action`, only because that type makes an executor return. No person is needed. The orchestrator does the step and goes on at once with a fresh executor.

**09-22**

| Task | Who | What |
| --- | --- | --- |
| 1 | executor | Merge `dev`, run the hash chain again when it moved, bindings, edge check, `--pr`, a Release build |
| 2 | executor | The content rows on a quiet PC, then the headless groups in this order: `persistence.headless`, `persistence.headless.lan`, `survivors.headless`, `camp.headless`, `campaign.headless`. Faults are fixed with a test |
| 3 | **orchestrator** | Review of the whole phase by fresh agents that wrote none of it, in lanes: core saves, client flow, LAN, content, tests. A fresh executor repairs. Each repair is read again with every caller. It ends when a round finds nothing of severity medium or higher |
| 4 | executor | Pictures of every new screen at both sizes, with normal and longer texts, from a private copy in a window that takes no focus. The executor looks at each and lists what it saw. Then one real save of the first format as a tracked file, and the test that opens it |

The orchestrator looks at the pictures too before 23 starts, because a repair after the pass costs hours. The picture step needs no exclusive desktop, but it must not run beside a timing test of another session.

**09-23**

| Task | Who | What |
| --- | --- | --- |
| 1 | **orchestrator** | Frees 35 GB. Asks every active session for the desktop and waits for the answers. Minimizes all windows. No answer is not a yes. It ends no program of another session |
| 2 | executor | The new window rows, one after another, until each is green |
| 3 | executor | The one full pass with the review file. Nobody changes a file of the tree during it. A row that fails only on a busy PC runs again alone |
| 4 | **orchestrator** | Decides for each red row: repair in this phase or an issue. After a repair a fresh agent reads the change, and only failed and affected rows run again, each with its commit (U-07) |
| 5 | executor | Evidence page, validation page, issues 39, 51 and 53, cleanup of local output |
| 6 | **orchestrator** | Pull request text and state "ready". **Only the creator merges** |

Plan 23 has six tasks, because three of them are steps between executors.

## 10. An assumption that changes

Until now the game knows **one run** that lives in memory. From this phase on it knows **several named runs** on the disk.

| Point | Rule |
| --- | --- |
| Primary identity | The run ID, a GUID made at Start. Decision: promote. It names the folder, stands in the header and in the recovery record, and is used for each delete and load |
| Name | Shown text only. Two runs may have the same name. It is never a key, a path or a comparison |
| Session ID | A new one for each start and each load. It names a LAN session, never a run |
| Test that keeps it true | `SaveStoreTests.Phase09_E010_SameName_TwoRuns`: two runs with one name are listed apart, and deleting one leaves the other. `SavedRunTests` checks that a loaded run has the old run ID and a new session ID |

The second assumption that changes: "the files on the disk are the rules of the run" becomes "the run carries its rules". `FrozenConfigurationTests` (03) and `RuleSourceTests` (15) keep it true.

## 11. Decisions and open points

Taken here without the creator, for `09-DECISIONS.md`:

| # | Decision |
| --- | --- |
| 1 | 26 plans: 02, 10 and 14 are split. 01 to 23 keep their numbers |
| 2 | Shared core types are public |
| 3 | No configuration field for the exit save. An empty list of triggers turns dawn saves off |
| 4 | Allowed values in the session file: loss limit 3 to 60 s, join limit 5 to 120 s, autosaves 1 to 100 |
| 5 | The player links are part of the saved run document. The body has three parts and not four |
| 6 | A broken session file on a computer that wants to join is told in the feedback line of the LAN screen, and no join starts. One new text, `config.error.line` |
| 7 | Everything about a player without a survivor is in 14. Until then a full camp refuses a guest as today |
| 8 | 09, 10 and 17 run later than they could, so the first visible slice comes early |
| 9 | The run ID is the identity of a run (section 10) |
| 10 | A message that only a host may send is counted when a guest sends it |

Open points:

| Point | Handling |
| --- | --- |
| Old saves | None exists before this phase, so nothing can break. From the first release on each new required field needs a conversion step (09) |
| U-03 differs from what the creator asked for: R25 named four warnings, the game gives three | Waits for the review of the creator at the phase end |
| U-06 removes several hundred fields that never did anything | The list stands in the summary of 25 |
| Pull request 62 is an open draft and changes the specification, packs, `RootScene`, `RallyPanel` and the test project | Fetched before each plan. The earlier it lands, the less work is done twice |
| The phase story is written here and not by the creator | It restates the goal. The orchestrator can change it before the plans are written |

## OUTLINE COMPLETE
