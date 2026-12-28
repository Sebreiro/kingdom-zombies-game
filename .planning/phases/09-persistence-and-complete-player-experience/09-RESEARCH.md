# Phase 9: Persistence and complete player experience - Research

**Researched:** 2026-12-29, branch `feature/09-persistence-and-complete-player-experience`, base `dev` at `1b3b3f0e`
**Domain:** saves on disk, frozen run configuration, LAN sessions, menus and texts of the Godot/C# game
**Confidence:** HIGH for the present code, MEDIUM for the design and the plan sizes, LOW where a line says `[ASSUMED]`

This document joins three part documents. It decides where they disagree and gives one plan cut. Details, line numbers and evidence stay in the parts:

| Short name | Document |
| --- | --- |
| **CORE** | [09-RESEARCH-CORE.md](09-RESEARCH-CORE.md) |
| **CLIENT** | [09-RESEARCH-CLIENT.md](09-RESEARCH-CLIENT.md) |
| **TESTS** | [09-RESEARCH-TESTS.md](09-RESEARCH-TESTS.md) |
| **UI** | [09-UI-SPEC.md](09-UI-SPEC.md). It wins for places, texts and screen behavior |

If a part and this document differ, this document wins. If this document and [09-CONTEXT.md](09-CONTEXT.md) or [09-DECISIONS.md](09-DECISIONS.md) differ, those win. Code paths are relative to `src/godot-game/`. `F/` means `game/foundation/`. New type names are proposals.

<user_constraints>
## User Constraints (from CONTEXT.md)

One line for each decision. The full text in [09-CONTEXT.md](09-CONTEXT.md) and [09-DECISIONS.md](09-DECISIONS.md) binds.

### Locked Decisions

| ID | Decision of the creator |
| --- | --- |
| D-01 | Two percentages, one for regular night waves and one for retaliation waves, scale the count of every stage. The numbers per stage stay in the file. Scaled counts pass the file checks, and an error names the screen control |
| D-02 | Each value is a stepper with typed input and a visible range |
| D-03 | Day and night length in minutes, in half-minute steps. The run stores seconds |
| D-04 | A changed row is marked and shows the file value. One "Reset to defaults" |
| D-05 | One exit save per run, outside the keep-three rule. It replaces the old one only after it is fully written |
| D-06 | Every older save stays loadable. A new format adds parameters. The compatibility mark keeps one value until the creator approves a break. The refusal is tested with a made-up save. **One-way decision** |
| D-07 | Loading an older save keeps the newer ones. Numbering goes on after the highest existing save |
| D-08 | A defeat writes no save, and leaving the defeat screen writes none. A result is "in progress" or "victory" |
| D-09 | Load screen with two panes, runs left and saves right, newest first, six facts per save |
| D-10 | "Load solo" and "Load hosted" both open the settings screen with locked values and one Start |
| D-11 | The host sees "Saving…", then "Saved" or "Autosaved". A failure stays until dismissed. Guests see nothing |
| D-12 | Default run name "<profile name>'s camp". Saves are labelled by kind and day, with date and time |
| D-13 | Full loading screen between Join and control, with name, status and Cancel |
| D-14 | Entry notice: back as, now control (with the reason), or spectating |
| D-15 | Everybody sees who joined, left or lost the connection. The name label of a survivor follows its controller |
| D-16 | After a run that did not end normally, one line in the main menu offers its last save. No save, no line |

### Claude's Discretion

Settled by U-04 (ranges), U-05 (recovery line) and the UI contract (wording, places, order, error layout, look of bad rows, delete question).

### Decisions made in this run

| ID | Decision |
| --- | --- |
| U-01 | Use the existing specification and context |
| U-02 | No AI design contract |
| U-03 | Retaliation keeps no warning. Three warnings: damage, approaching night, disconnection |
| U-04 | Percentages 10 to 200 in steps of 10, typed whole percents, nearest whole number, never below 1. Day 1 to 30 min, night 2 to 30 min, both with an own limit of 1800 s. Start night and stage interval 1 to 30. Ranges are fields of `session-save.json`. An untouched file value outside the range is accepted |
| U-05 | The recovery line goes away after its run starts, after Dismiss, or after another run starts. It loads in the old mode |
| U-06 | A value the specification calls configurable is read and used. A rule in words or a field with one possible value is removed. Display and scale fields go. A test proves that every remaining field has an effect or an error |
| U-07 | One full pass at the end. After a repair only failed and affected cases |
| U-08 | Names with letters outside the font are repaired in this phase (issue 51) |
| U-09 | A scan script checks for texts outside the catalog, no new analyzer |
| U-10 | A joiner without a free survivor is in the waiting queue at once |
| U-11 | Release = `config/version` in `project.godot`, "0.1.0". Content identity = one hash over the content packs without the rule files. The protocol number rises once. The first part of the greeting has a fixed form. The save mark is separate from the release |
| U-12 | The LAN is trusted. A controlled survivor is never handed over. A connection silent for more than 2 s is replaced by the returning player |
| U-13 | On load the host gets the survivor linked to the loading profile if it is alive and free, else the one the host had |
| U-14 | Sound and keys move to the profile. Present settings are copied when a profile first needs them |
| U-15 | A started exit save finishes even when the camp falls. A second close request is no answer. A guest who closes the window says goodbye first |

### Deferred Ideas (OUT OF SCOPE)

None in CONTEXT. The exclusions are in 09-SPEC under "Out of scope", for example listening verdicts, display and scale settings, a lobby, Load in the in-run menu, and four-player window tests.
</user_constraints>

## Summary

The base is good. The in-memory snapshot already holds nearly the whole run. `RunDefinitions.Load` takes a `read` function, so frozen files can pass through the same checks as shipped ones. `LocalFile` already replaces a file safely. Missing are the save file itself, a way to **open a new session from a save**, a flow for screens before a run, a protocol that can explain a refusal, and a spectator who never had a survivor.

Four things decide the order of the plans:

1. **The settings screen breaks every game driver**, because each test starts a run with one press. A shared start step comes first.
2. **Several client classes are full** (`FoundationRoot`, `RootScene`, `FoundationMenu`, `FoundationRunMenu`, `RunMenuPanel`, `FoundationCoordinator`). A small flow class must take over start, join and exit before a screen can be added.
3. **Tables, texts and specification share one chain of hashes.** Only one plan at a time may own them.
4. **The 16 rule files hold hundreds of fields that nothing reads.** Cleaning them and giving every error its four parts is one job, because both go through the same readers.

**Primary recommendation:** 23 plans. After four plans of groundwork the host can save (05) and load (06). Then autosaves and exit, old saves, configuration, LAN, profile, texts, and one long pass at the end.

### Which part answers which question

| Question | Read |
| --- | --- |
| What does the snapshot hold, what is missing, which state could be refused? | CORE 1 |
| File format, header, limits, conversion chain, file names | CORE 2 |
| Atomic writing, order of retention, disk errors | CORE 3 |
| Threads, pinning, one save at a time | CORE 4 |
| Frozen files, joint edits, errors with four parts, unread fields | CORE 5 to 7, TESTS 5.2 |
| Dawn once, resume edits, command fence, old layouts, issue 39 | CORE 8 to 10 |
| Player links, random join | CORE 12, CLIENT 5.4 |
| Start path, exit paths, room under the size limits | CLIENT 1, 2 |
| Notices, LAN list, join messages, refusals | CLIENT 3 to 5 |
| Who shows rule values on the client | CLIENT 8 |
| Selector, texts, warnings, preferences | CLIENT 11 to 14 |
| Tests that change on purpose | CORE 16, CLIENT 19, TESTS 2.3 |
| Proof for each criterion, new rows, debug switches | TESTS 2, 3 |
| Hub rows of the asset handoff | TESTS 4 |
| Hash chain, document edits | TESTS 7, 8 |
| Phase end | TESTS 9 |

## Architectural Responsibility Map

| Capability | Primary tier | Secondary tier | Rationale |
| --- | --- | --- | --- |
| Capture, resume, player links, random join | Core `session`, `snapshot`, `population` | none | Host authority under one lock |
| Save bytes, header, conversion | Core `saves` (new) | none | Pure, testable without the engine |
| Frozen files, session values, settings edits, error parts | Core `content` | screen shows them | One set of checks for files, screen and save |
| Save folder, retention, worker, recovery record | Client `F/saves` (new) | `LocalFile` | File system and user folder |
| Start, join, exit, main menu flow | Client `F/setup` (new) | `FoundationRoot` | The only place that creates and closes a session |
| Release, content identity, refusal, entry kind, rule files for guests | Client `F/network`, `F/session` | Core gives documents and join result | Host decides before any control |
| Notices, lists, loading screen, selector | Client views with engine-free models | none | Models in unit tests, layout in one window walk |
| Texts, tables, specification | Content tools | Core readers | One owner of the hash chain |

## Differences between the parts

| # | Subject | The parts say | Resolution and reason |
| --- | --- | --- | --- |
| 1 | Day and night range | CORE 1 to 30 and 2 to 30 min. TESTS and the first UI draft 1 to 10 and 1.5 to 10 | **U-04.** The UI contract follows it now. `MaximumDurationSeconds = 600` stays, because restore checks and work times use it. The two phase lengths get their own 1800 s |
| 2 | Percentages | CORE 25 to 300 in 25s. UI 10 to 200 in 10s | **U-04.** Both rounding formulas give the same number: `max(1, (count × percent + 50) / 100)` in whole numbers |
| 3 | Unread policy fields | CORE remove. TESTS check against a fixed word | **U-06**, remove |
| 4 | `presentation.json` | CORE removes the file. TESTS removes scale fields only | **Keep the file, cut to values that the game reads.** Two reasons that no part saw: it is the required source of obligation DT-17 in `core/content/ObligationSources.cs`, and specification 12.2 names "Presentation" as a configuration domain, so U-06 asks for reading. Its camera values are outdated (80 units; the code has `Zoom = 2.5`). `tools/asset-pipeline/cases/audio.cjs` reads the file too and must change in the same plan |
| 5 | Whose survivor on load | CORE by link. CLIENT the host's | **U-13** |
| 6 | Texts outside the catalog | TESTS 215 in code and 24 in scenes. CLIENT about 330 | **Plan for 330.** TESTS counts sentences only and calls it a lower bound. A count of string literals with a letter gives 66 in `ControlCopy.cs` (CLIENT 55, TESTS 27) and 37 in `RunMenuCopy.cs` (CLIENT 37, TESTS 25). The scan script gives the true list |
| 7 | Number of unread fields | CORE about 260. TESTS 230 of 1,113 | Both compare names and miss some. **Neither number is a target.** The test finds the list |
| 8 | How to prove "read" | CORE breaks each field and expects an error. TESTS records what is read | **CORE's way.** It is what U-06 asks, it needs no change in the readers, and it also proves R10. Values that only the client reads get the same test on their client reader |
| 9 | Who sends which rules to guests | CORE leaves it open. CLIENT sends all 16 between `baseline` and `ack` | **CLIENT.** The host sends the exact bytes its session uses, compressed, in parts. 18.6 KB compressed become about 25 KB as text, close to the message limit of 32,768 bytes, so parts are needed. One core type `RunDocuments` in `core/content`, because it is used without any save |
| 10 | 16 or 17 frozen files | CORE adds `session-save.json` as the 17th. CLIENT forbids it in the wire set | **Both are right.** The save holds 17, the wire sends 16. The autosave count and the participant limit come from the run's copy. The timeouts come from the present file of each computer, because a guest needs them before it knows the host |
| 11 | Where ranges live | CORE `core/saves` with a table in `hostSettings`. UI the same section | `session-save.json`, section `hostSettings`. A core reader `SessionSettings` gives them to the screen and to the checks. No number in the screen |
| 12 | Participant limit | CORE "keep one of the two". TESTS from the session file | **Session file, 1 to 4.** Remove `playerLimit` from `run.json`. It can only be 4 today (`minimum: 4, maximum: 4`, `core/content/RunDefinitions.cs:318`), so it is no setting |
| 13 | Release | CORE: `VersionPrefix` 0.1.0 in `Directory.Build.props:13`. CLIENT: none exists | **U-11**, `config/version`. CLIENT missed the build property. A unit test keeps both equal |
| 14 | Content identity | CLIENT: hash of the pack hashes `[ASSUMED]` to be enough. TESTS: change a file in a second copy | Checked: `game/content/pack-index.json` holds a SHA-256 for each of 140 files and ships as JSON. Hash the sorted path and SHA-256 of the `runtime` files under `assets/` and `content/`, without `config/`, `text/`, `schema/`, `fixtures/`, the obligation list, and the packs `text-data`, `delivery` and `compatibility`, which carry hashes of the rest. 93 files remain. **The index is read, not the files**, so the test must change an entry of the index in the second copy |
| 15 | Save folder in tests | CORE `KZ_PROFILE_ROOT/saves`. TESTS new switch `KZ_SAVE_ROOT` | **CORE.** Both launchers set `KZ_PROFILE_ROOT` already, and `launch` in `tools/lan-checks/network.cjs` can keep that root for a restarted host. One switch cannot be forgotten |
| 16 | Recovery record | CORE one file per computer. CLIENT and UI one per profile | **Per profile.** CLIENT stores a process ID to notice a second running copy. Simpler: the running game keeps the record file open without sharing; a file that can be opened belongs to a run that is gone `[ASSUMED on Linux]` |
| 17 | Later survivor for a spectator | CORE by the Respawn button. CLIENT queue at once | **U-10** |
| 18 | When links are written | CORE when a player leaves, and at capture. CLIENT also at join and succession | **CORE.** The living lease is the link while the player is there. A dead player who leaves keeps the link of the last lease, so "your old survivor is dead" can be told |
| 19 | Where the dawn save starts | CORE inside `Update`, right after `Step` | **After `Update` returns.** Checked in `FoundationCoordinator.Update`: it receives, then steps once, then sends. Nothing changes the run after the step. So the flow class can look at the day after `Update`, and the full coordinator needs no new field. Compare with the last day seen, because a test step runs outside `Update` |
| 20 | Texts of the new screens | CLIENT all rows first. TESTS one full list in the document plan | New keys of the UI contract in plan 02. Existing texts in plan 18, together with the code that loses them |
| 21 | Hash chains | TESTS two. CORE one | **Three, plus one after the last merge** if `dev` moved: plans 02, 10, 18 and 22. One plan for everything would be too large for one agent. Each has one owner |
| 22 | Font repair | CLIENT with the inventory texts | In plan 18. `InspectionTheme.tres` and `project.godot` are in the pack index, so both changes need a chain |
| 23 | Hub rows | TESTS first, in parallel | After plan 18, because tables and texts that the pages show change before |
| 24 | Text for a save of a newer format | CORE own reason. UI has only the release text | Use `load.reason.release`. It names the release and is true in both cases |
| 25 | Name label that follows its controller (D-15) | CLIENT: the marker shows only "P2" | **UI contract, UA-23.** The marker above the figure shows number and name |

## Recommended architecture

### New places

| Place | Main types | Job |
| --- | --- | --- |
| `core/content` | `RunDocuments`, `SessionSettings`, `RunSettings`, `DefinitionFault` | Frozen files, session values and ranges, five edits with rounding, errors with file, field, value and reason |
| `core/session` | `RunPin`, `RunResume`, new entry in `SessionOpening` | One moment of a run. The edits before a saved run opens |
| `core/saves` | `SavedRun`, `SaveContainer`, `SaveHeader`, `SaveConversions`, `SaveReason` | Body, bytes with checksums, facts for the list, chain of formats |
| `F/saves` | `SaveStore`, `SaveService`, `OpenRunRecord` | Files and retention, one worker with a queue, recovery |
| `F/setup` | `RunFlow`, `RunExit`, `SetupModel`, `SetupScreen`, `LoadModel`, `LoadScreen`, `LoadingScreen` | Start, join, exit and the screens before a run |
| `F/notices` | `NoticeLedger`, `NoticePanel` | One stack for save and session notices |
| `F/session` | `SessionReason`, rule files of the run | Reasons as codes, one source for every client reader |

Folder names are one lower-case word and must not repeat a type name. The style check decides `[ASSUMED]`.

### Threads

| Work | Thread |
| --- | --- |
| Step, commands, pin (take the immutable root, copy the receipts) | main, under the session lock |
| Build rows, JSON, gzip, SHA-256, write, retention, read the list | one worker |
| Take the result, notices, state changes | main, in the next frame, from a queue |

`Task.Wait`, `Task.Result` and `GetResult` are build errors, so nobody blocks on the worker. Nothing of the engine is touched on it.

### File

Fixed text, header length, small JSON header (`format`, `compatibility`, `release`, run ID and name, kind, sequence, day, night, result, time, lengths, SHA-256), header checksum, gzip body `{documents, settings, players, run}`. Name: `saves/<run ID>/<sequence>-<kind>.kzsave`. The run name is never part of a path. The five screen values are stored too, because a percentage cannot be read back from rounded counts.

### Wire

| Message | Change |
| --- | --- |
| Every message | A small fixed head with protocol, release, content and kind is read before anything else |
| `hello`, `reject` | Refusal with a code. Both sides name the first part that differs: protocol, release, content |
| `baseline` | Adds the entry kind: returned, assigned, old one dead, old one taken, waiting |
| `document-part` | New, between `baseline` and `ack`: the 16 rule files |
| `notice` | New, reliable: joined, left, lost, with a rising number |
| Discovery | Query text without the protocol number. Advert adds the release. An unknown newer advert shows as incompatible |
| Save, load, settings | **No message exists.** An unknown kind is counted and dropped |

The protocol number goes from 8 to 9 once, in plan 12.

### Order of the four main flows

**Save**

1. Press, dawn (day changed since the last look) or exit. No save when the run has ended.
2. Pin on the main thread. A manual request while the worker is busy is refused. A dawn pin waits, at most one.
3. Worker: build, compress, checksum, temporary file, flush, move.
4. Only then: remove the oldest dawn save above the limit, or the older exit save. The lowest number goes, not the oldest date.
5. Result to the main thread, then the notice.

**Load**

1. The list reads headers and checks checksums on the worker.
2. The locked settings screen shows the stored values.
3. Start: container, compatibility mark, conversions, `RunDocuments`, `RunDefinitions.Load`.
4. `RunResume` changes the document before the strict checks: new session ID, guests out and into the links, host identity and survivor (U-13), held movement stopped.
5. Decode, new session, open the port if hosted. The host's command counter starts above the saved one.

**Exit**

1. `RunExit` keeps the target: menu, quit, new run or Load.
2. Host input is held, the world goes on, guests stay connected.
3. Wait for a running save, then pin and write.
4. Success, or "Leave without saving": `RequestClose`, guests answer for at most 1.5 s, then the target.
5. Failure: Retry, Return to play, Leave without saving. A defeat closes the page; a started write finishes.

**Join**

1. Connect, `hello`, compare head. A difference ends it here.
2. Under the lock: linked survivor if alive and free, else a random free one from the succession stream, else no lease and a place in the queue.
3. `baseline`, rule files, `ack`, world parts, private views.
4. World or spectator view appears, then the entry notice. The others read "joined".

## Standard Stack

No package is added, so no legitimacy audit applies. The game keeps Godot .NET 4.7.2 and .NET 10 with the runtime contract `dotnet-10.0.15/next-int64-v1`. Saves use `System.Text.Json`, `GZipStream` and `SHA256` from .NET. Tests keep xUnit v3 with Shouldly, and Node.

## Don't Hand-Roll

| Problem | Use instead |
| --- | --- |
| Atomic write | `F/LocalFile.cs` |
| Random choice | `RunSuccession.Choose` with its saved stream |
| Checks of a loaded run | the present restore checks and `RunDefinitions.Load` |
| Killing an owned game, private copy, longer texts, leaving a run | `terminal.cjs`, `network.prepareProject`, `prepareExpanded`, `run-menu.cjs` |
| Must-not rules | the pattern of `tests/scenarios/campaign-prohibitions.cjs` |
| `en.json` and `expanded.json` | never by hand, only through `text-data.cjs` |

## Plan cut

23 plans in 19 waves. They run one after another in one worktree. A plan without a "Player sees" line has no visible result of its own. Two plans with the same wave share no file, so they could change places. Most waves have one plan, because each scenario plan edits the catalog. Sizes are judgement: M leaves an agent room to spare, L is the most that one fresh agent should get. No plan is S.

| Plan | Wave | Title | Size | Needs |
| --- | --- | --- | --- | --- |
| 09-01 | 1 | Test base: one start step, private folders, debug switches | M | none |
| 09-02 | 1 | Rules, session files and new texts | L | none |
| 09-03 | 2 | Open a run from its saved state (core) | L | 02 |
| 09-04 | 3 | Save files and store | L | 03 |
| 09-05 | 4 | Save game in the run menu | L | 01, 04 |
| 09-06 | 5 | Main menu and Load screen | L | 05 |
| 09-07 | 6 | Autosave at dawn and notices | M | 05 |
| 09-08 | 7 | Leave, Quit and window close save first | M | 06, 07 |
| 09-09 | 8 | Older saves and old layouts | M | 04 |
| 09-10 | 8 | Every field counts, every error has four parts | L | 02, 03 |
| 09-11 | 9 | Run settings screen | L | 01, 06, 08, 10 |
| 09-12 | 10 | Versions, refusals and the LAN list | L | 02, 11 |
| 09-13 | 11 | Come back as the same survivor | M | 03, 12 |
| 09-14 | 12 | Random survivor or spectator, session notices | L | 07, 13 |
| 09-15 | 13 | The rules of the run for everybody, loading screen, host loss | L | 11, 14 |
| 09-16 | 14 | Settings per profile and the recovery line | M | 08, 11, 15 |
| 09-17 | 14 | Target selector | M | 01, 02 |
| 09-18 | 15 | All texts in the catalog, names in every script | L | 10, 16, 17 |
| 09-19 | 16 | Inventory texts, visible warnings, small faults | M | 18 |
| 09-20 | 16 | Inspection hub rows of the handoff | L | 18 |
| 09-21 | 17 | Window rows and the walk over all screens | L | 19, 20 |
| 09-22 | 18 | Merge, review and a look at real pictures | L | 21 |
| 09-23 | 19 | The one full pass | L, mostly machine time | 22 |

### 09-01 Test base

- **Tasks:** (1) One shared "start a run" step in all drivers. It presses `Menu/Start` or `Menu/Host`, then `Setup/Start` when that node exists, so it works before and after plan 11. (2) A self-test that no launcher starts the game without a private `KZ_PROFILE_ROOT`. (3) `fixture-step` for every debug run in an owned observation folder; text into a named field. (4) Groups `persistence.*` with their rows as planned, impact tag, `09-SCENARIOS.md`, judges for N-01 and N-02 with a good and a bad sample.
- **Files:** `tools/lan-checks/{network,scenarios,terminal-fixture}.cjs`, `tools/game-tests/{headless.cjs,basic.cjs,catalog.json}`, `tools/gameplay-checks/rendered.cjs`, `tests/scenarios/{survivors,camp}-*.cjs`, `F/session/FoundationFixtureEntry.cs`, `F/automation/`.
- **Serves:** proof of all. N-01, N-02 judges.
- **Risk:** ten drivers behave differently in small ways. Run one existing headless row before and after.

### 09-02 Rules, session files and new texts

- **Tasks:** (1) Amendment 17.x (next free number), scenario rows A-42, A-43, A-46, REQUIREMENTS, ROADMAP, asset plan, closure exception, and the `E001` table in 09-SPEC. The wording of U-03 where it is still missing. (2) Cut `session-save.json`, `presentation.json` and `local-preferences.json` to real values. Move their field documentation to `content/schema/`. Triggers `["dawn"]`, an exit slot, `hostSettings` with six ranges and steps. `config/version`. (3) All new keys of the UI contract, with types and plural prefixes. (4) Hash chain, bindings check.
- **Files:** `specs/0.1/`, `.planning/{REQUIREMENTS,ROADMAP}.md`, `game/content/{config,schema,text,packs}/`, `game/project.godot`, `tools/asset-pipeline/cases/{data-*,text-data,audio}.cjs`, `core/content/CompletedIndexReader.cs`.
- **Serves:** R27, R11, R24. D-01, D-05, D-08 in the documents, D-12 texts. U-03, U-04, U-11.
- **Risk:** the case scripts pin long lists of fields (row 4 above). Fetch `origin/dev` first: PR 62 changes the same files.

### 09-03 Open a run from its saved state

- **Tasks:** (1) `RunDocuments` with 17 paths and `SessionSettings` with limit, timeouts, count, triggers and ranges. The session keeps the documents. (2) `RunPin` and the saved body with player links; inner version 3. (3) `RunResume` and the new entry in `SessionOpening`, the first command number, no saved layout when nothing is old. (4) The proof: two sessions, one goes on, one loads, equal bytes two days later. A long run that captures and restores every few seconds.
- **Files:** `core/content/`, `core/session/{SessionOpening,SessionPersistence}.cs`, `core/snapshot/{RunSnapshotCodec,RunSnapshotDocument,SnapshotInventoryRecords}.cs`, `core/saves/SavedRun.cs`, `F/session/FoundationRunRequests.cs`.
- **Serves:** R5, R7 (core), R18 (core). D-07 basis. U-13. E-01, E-14 to E-17, E-21.
- **Risk:** the resume. See pitfall 2. Keep `CaptureRunSnapshot` and `TryRestoreRunSnapshot` as they are; about 54 test files use them.

### 09-04 Save files and store

- **Tasks:** (1) Container, header, limits, reasons, refusal of another compatibility mark. (2) `SaveStore`: names, next number, retention rule, exit slot, delete, leftovers, list with damaged rows. It takes a folder and a time, so tests need no engine. (3) Two debug stops inside the write for the kill test. (4) Tests for every kind of bad file.
- **Files:** `core/saves/`, `F/saves/SaveStore.cs`, `F/RootPlaces.cs`, `F/LocalFile.cs`.
- **Serves:** R6, R2 (rule), R4 (facts), R8 (refusal). D-05, D-06, D-07. N-01. E-02, E-04 to E-06, E-10 to E-13, E-18 to E-20.
- **Risk:** a wrong order of write and delete loses a save.

### 09-05 Save game in the run menu

- **Player sees:** the host presses Save game during play. "Saving…", then "Saved", and a file exists.
- **Tasks:** (1) `RunFlow` takes start, join, return and quit out of `FoundationRoot`, with no change in behavior. The text loader starts before the menu. (2) `SaveService`: worker, one at a time, result queue. (3) The entry Save game and its state line for solo and host, none for a guest. Split `RunMenuPanel` first. (4) Driver changes for the new entry.
- **Files:** `F/setup/RunFlow.cs`, `F/saves/SaveService.cs`, `F/FoundationRoot.cs`, `F/RootScene.cs`, `F/menu/{RunMenuModel,RunMenuPanel,RunMenuCopy,FoundationRunMenu}.cs`, `tools/gameplay-checks/run-menu.cjs`.
- **Serves:** R1, R15 (menu), R20 (save). D-11 in the menu.
- **Risk:** the move out of `FoundationRoot` touches every start and every end. Do it as an own commit before anything new.

### 09-06 Main menu and Load screen

- **Player sees:** the first complete slice. The host saves, leaves, opens Load game, sees all facts and goes on, alone or hosted.
- **Tasks:** (1) Main menu with six entries and a Settings page for Sound and Controls. (2) `LoadModel` and `LoadScreen` with two panes, bad rows, empty state and delete with a question. (3) Load solo and Load hosted. Until plan 11 they start directly; plan 11 puts the locked screen between. (4) Load save on the defeat screen. Rows `persistence.headless.list` and `.battle`.
- **Files:** `F/Foundation.tscn`, `F/menu/FoundationMenu.cs`, `F/setup/{LoadModel,LoadScreen}.cs`, `F/campaign/Outcome*.cs`, `F/campaign/surfaces/{DefeatScreen,OutcomeCard}.cs`, `tools/gameplay-checks/menu-navigation.cjs`.
- **Serves:** R4, R22 (Load), R5 (through a file). D-07, D-09, D-10, D-12. E-09.
- **Risk:** the fixed order of menu controls is tested in two places and changes on purpose.

### 09-07 Autosave at dawn and notices

- **Player sees:** each dawn "Autosaved" in the corner. The newest three stay.
- **Tasks:** (1) Dawn trigger after `Update`, one waiting pin, count and trigger from the run's file. (2) `NoticeLedger` and `NoticePanel` with the places for each open panel. (3) Failure with Dismiss, also in the run menu. (4) Dawn and "play goes on" tests; row `persistence.headless.saves`.
- **Files:** `F/saves/SaveService.cs`, `F/notices/`, `F/RootCampaign.cs` or a new small owner, `F/hud/HudPaneCover.cs`.
- **Serves:** R2, R18, R20, R1. D-05, D-08, D-11. E-03, E-40, E-41, E-45.
- **Risk:** a Dismiss button that takes the focus stops the character.

### 09-08 Leave, Quit and window close save first

- **Player sees:** leaving saves. If it fails, there are three choices.
- **Tasks:** (1) `RunExit` with its states and the event "defeated". (2) Pages for saving and failure, new texts for leaving. (3) `AutoAcceptQuit` off, the close request, Quit with a goodbye for guests and from guests. (4) Row `persistence.headless.exit`, one more step in `survivors.packaged`.
- **Files:** `F/setup/{RunExit,RunFlow}.cs`, `F/FoundationRoot.cs`, `F/menu/{RunMenuModel,RunMenuCopy,FoundationRunMenu}.cs`, `tests/scenarios/survivors-packaged.cjs`.
- **Serves:** R3, R16 (normal end). D-05, D-08. U-15. E-07, E-08.
- **Risk:** the save must finish before `RequestClose`. Set `AutoAcceptQuit` in `FoundationRoot`, not in the project file, or the inspection hub changes too.

### 09-09 Older saves and old layouts

- **Player sees:** an older save opens, and an item that no longer fits can be taken out. A save of another major release is listed and refused.
- **Tasks:** (1) The chain of conversions as a list that tests can replace. (2) A moved old item loses its old mark; an emptied container takes the present size; camp workers check the result of a deposit (issue 39). (3) Made-up older format that changes one footprint; made-up other mark. (4) The rule for later releases in the architecture documents: a new required field needs a conversion step.
- **Files:** `core/saves/SaveConversions.cs`, `core/inventory/{RunSavedLayout,RunInventoryRules,RunStash}.cs`, `core/camp/RunCampPolicy.cs`, `core/camp/duty/RoleDuty.cs`, `docs/architecture/`.
- **Serves:** R8. D-06. E-22. Closes issue 39.
- **Risk:** `RunCampPolicy.cs` has 493 of 500 lines. Move something out before adding.

### 09-10 Every field counts, every error has four parts

- **Tasks:** (1) `DefinitionFault` and the shared helpers with value and reason; the old message prefix stays. (2) The mutation test, then the list of unread fields with the choice for each, then the edits: read or remove. `playerLimit` goes, key defaults and presentation values are read. (3) The own limit of 1800 s for day and night. (4) One broken value per file, missing and empty file; hash chain.
- **Files:** `core/content/`, `core/camp/definitions/`, `core/session/SessionRoster.cs`, `game/content/config/`, `game/content/schema/`, `tools/asset-pipeline/cases/data-*.cjs`, `docs/content/fields.md`, `F/controls/ControlBindings.cs`.
- **Serves:** R10 (core), R11. U-04, U-06. E-26.
- **Risk:** the largest edit of tables. Write the list first, remove by script, and run the mutation test after each file.

### 09-11 Run settings screen

- **Player sees:** New run opens a screen with the run name and six values. Start night 4 really gives the first attack in night 4. A broken file is explained there. A load shows the same screen locked.
- **Tasks:** (1) `RunSettings`: joint edits, rounding, errors that name the control. (2) `SetupModel` and `SetupScreen` with the side panel. (3) `RunFlow` for new run, load, and New run after a defeat. Automation takes its fixture at the second press. (4) Second press proven in all drivers; row `persistence.headless.settings`.
- **Files:** `core/content/RunSettings.cs`, `F/setup/{SetupModel,SetupRow,SetupScreen,RunFlow}.cs`, `F/campaign/OutcomeChoice.cs`, `F/RootResources.cs`.
- **Serves:** R9, R10, R7 (new run and old run), R22. D-01 to D-04, D-10, D-12. U-04. E-23 to E-25.
- **Risk:** the stage interval needs three edits that fit together, the start night two (CORE 5.4). Pitfall 1.

### 09-12 Versions, refusals and the LAN list

- **Player sees:** the list shows name, host with address, count, in progress and why a session cannot be joined. A refusal names the part.
- **Tasks:** (1) `SessionReason` instead of texts. (2) Fixed head, release, content identity, protocol 9; discovery that shows other versions. (3) List rows and address feedback; the session name is the run name; timeouts from the file. (4) Crafted guest requests; rows `lan.compatibility` and `lan.host`.
- **Files:** `F/network/`, `F/session/{FoundationHostAdmission,FoundationConnectionLifetime,FoundationGuestReplica,SessionReason}.cs`, `F/menu/{FoundationBrowser,MenuBrowserPane}.cs`, `F/FoundationCopy.cs`, `F/campaign/OutcomeState.cs`.
- **Serves:** R12, R15, R17, R11 (timeouts, limit). U-11. N-02. E-27 to E-31, E-35, E-39, E-49.
- **Risk:** each side rejects the other's refusal today, because every message is checked first.

### 09-13 Come back as the same survivor

- **Player sees:** a guest who leaves and returns gets the same survivor and items, also after a save and load. "You are back as Survivor 7."
- **Tasks:** (1) Links written on leave, at most 64, used on join, under the lock. (2) A silent connection is replaced after 2 s. (3) Entry kind on `baseline`, entry notice instead of "Control transferred", also for the host after a load. (4) Row `lan.return`.
- **Files:** `core/session/SessionRoster.cs`, `core/population/RunPopulation.cs`, `F/session/{FoundationHostAdmission,FoundationGuestReplica}.cs`, `F/hud/FoundationSpectatorPanel.cs`.
- **Serves:** R14. D-14. U-12, U-13. E-33, E-34.
- **Risk:** two players and one survivor in one frame. Decide only inside the lock.

### 09-14 Random survivor or spectator, session notices

- **Player sees:** a late guest gets a random free survivor, or watches and gets the next free one. Everybody reads who came and went.
- **Tasks:** (1) Random choice; a participant without a survivor in core, checks and the queue. (2) The spectator view without a death. (3) The `notice` message and the player's name above the survivor. (4) Late join at dawn, explored ground equal for all, nothing hidden on the wire; row `lan.join`.
- **Files:** `core/population/{RunPopulation,RunSuccession}.cs`, `core/snapshot/SnapshotPopulationValidation.cs`, `F/network/ProtocolFrame.cs`, `F/hud/{FoundationSpectator,FoundationSpectatorPanel}.cs`, `F/session/{FoundationHostAdmission,FoundationView}.cs`, `F/notices/`.
- **Serves:** R13, R18, R19. D-14, D-15. U-10. E-32, E-42 to E-44.
- **Risk:** pitfall 5. The largest hidden piece of the phase.

### 09-15 The rules of the run for everybody, loading screen, host loss

- **Player sees:** guests and a loaded run show the prices and damage of that run. Joining has a full screen with Cancel. A lost host is told once.
- **Tasks:** (1) One source of rule files for every client reader, dropped with the run. (2) `document-part` and its checks. (3) `LoadingScreen`; the world appears only with control or the spectator view. (4) End and loss during a join; row `lan.loss` with a real kill.
- **Files:** `F/session/`, `F/inventory/InventoryDocuments.cs`, `F/world/FoundationAppearanceAssets.cs`, `F/campaign/surfaces/SplashView.cs`, `F/camp/CampBuildingFacts.cs`, `F/sound/players/GameSound.cs`, `F/setup/LoadingScreen.cs`.
- **Serves:** R7 (shown values), R13, R16. D-13. E-37, E-38.
- **Risk:** these readers are cached for the whole process. Test two runs with different damage in one process.

### 09-16 Settings per profile and the recovery line

- **Player sees:** each profile keeps its own sound and keys. After a crash the menu offers the last save.
- **Tasks:** (1) Files per profile, first use copies the shared ones, a pending write is finished before the switch. (2) `OpenRunRecord` and the line in the menu. (3) Two profiles through a load and a join. (4) Row `persistence.headless.killed`.
- **Files:** `F/sound/SoundPreferenceFile.cs`, `F/controls/ControlBindingFile.cs`, `F/menu/{LocalProfileService,MenuProfilePane,FoundationMenu}.cs`, `F/saves/OpenRunRecord.cs`, `F/RootScene.cs`.
- **Serves:** R23, R16, R6. D-16. U-05, U-14. E-36, E-50.
- **Risk:** the record must go away on every orderly end, also after a defeat.

### 09-17 Target selector

- **Player sees:** E with several things in reach opens a short list.
- **Tasks:** (1) `TargetChoice`, order by kind and place. (2) The panel with keys and mouse. (3) World hint and rally prompt. (4) Drivers that press E at a rally beside a tower choose the row.
- **Files:** `F/campaign/{TargetChoice,RallyReach,CampaignWorkspace}.cs`, `F/campaign/surfaces/RallyPanel.cs`, `F/camp/FoundationCampInteraction.cs`, camp and campaign drivers.
- **Serves:** R21. E-46 to E-48.
- **Risk:** E changes its meaning at every rally point beside a tower. PR 62 changes `RallyPanel` too.

### 09-18 All texts in the catalog, names in every script

- **Player sees:** Chinese or Cyrillic names are readable everywhere.
- **Tasks:** (1) The scan script with a bad sample and an allow list with reasons; the test that every used key exists. (2) Rows for all remaining texts, inventory included; hash chain. (3) Menus, controls, connection, HUD and spectator use them. Colors no longer depend on the first words of a text. (4) Font with a system fallback.
- **Files:** `tools/asset-pipeline/cases/text-data.cjs`, a new scan under `tools/`, `F/controls/ControlCopy.cs`, `F/menu/`, `F/hud/`, `F/session/`, `F/FoundationCopy.cs`, `game/assets/ui/InspectionTheme.tres`, `F/style/`.
- **Serves:** R24. U-08, U-09. E-51, E-52. Closes issue 51.
- **Risk:** about 330 texts. The scan starts with the inventory folder on its list, and plan 19 empties it.

### 09-19 Inventory texts, visible warnings, small faults

- **Player sees:** night and alarm signs stay readable above the run menu. The small faults of issue 53 are gone.
- **Tasks:** (1) Inventory code uses the keys; the scan list is empty. (2) Clock plate and alarm sign above the menu cover; three warnings with muted sound. (3) The parts of issue 53 that belong to these screens.
- **Files:** `F/inventory/InventoryPane*.cs`, `F/hud/{HudPaneCover,HudPaneAlarm,HudPaneVitals}.cs`.
- **Serves:** R25, R24. U-03. E-53.
- **Risk:** low.

### 09-20 Inspection hub rows of the handoff

- **Tasks:** (1) Driver for the 15 text and data rows. (2) Driver for the 14 audio and held-out rows. (3) Activation for owner 9 in two groups, without the `phaseEnd` mark; catalog tests.
- **Files:** `tests/scenarios/persistence-inspection.cjs`, `tools/game-tests/{catalog,catalog.test}.cjs`.
- **Serves:** R26, ASSET-04.
- **Risk:** the allowance of one group is at most 60 minutes, so two groups. Could move to any place after 02, but then it must be checked again.

### 09-21 Window rows and the walk over all screens

- **Tasks:** (1) Window size as an option, 1280x720 by default; new layers in the draw observer. (2) Rows `solo.screens` and `solo.play-on`. (3) `solo.surfaces` and `solo.surfaces-large` with longer texts. (4) Rows `lan.join`, `lan.return`, `lan.loss`, and three planned four-player rows. Self-tests only; no window opens in this plan.
- **Files:** `tools/lan-checks/{network,png,evidence}.cjs`, `F/automation/FoundationDrawObserver.cs`, new drivers in `tests/scenarios/`, `catalog.json`.
- **Serves:** R19 to R22, R25.
- **Risk:** a layer that is missing in the observer's list passes unseen.

### 09-22 Merge, review and a look at real pictures

- **Tasks:** (1) Merge `dev`, chain and bindings once more, edge check. (2) Review of the whole phase by a fresh agent, repairs. (3) New headless rows, then the older headless groups. (4) Pictures of every new screen at both sizes with normal and longer texts, from a private copy in a window without focus. Look at each. Then one real save of the first format as a tracked file for D-06.
- **Serves:** all. D-06.
- **Risk:** a fault found after this plan costs window time.

### 09-23 The one full pass

- **Tasks:** (1) New window rows until green. (2) The other selected window rows once. (3) After a repair only failed and affected rows (U-07). (4) Evidence, validation file, issues, cleanup, pull request ready.
- **Serves:** all criteria.
- **Risk:** about 4 hours of machine time for one pass (TESTS 9.1). It needs the desktop alone and 35 GB of free space.

### Files with one writer at a time

| File | Order of plans |
| --- | --- |
| Specification, tables, `text-data.cjs`, packs, `fields.md` | 02, 10, 18, 22 |
| `catalog.json`, `09-SCENARIOS.md` | 01, 06, 07, 08, 11 to 16, 20 (`catalog.cjs`), 21 |
| `RunFlow` | 05, 06, 08, 11, 12, 15, 16 |
| `FoundationRoot` | 05, 08 |
| `FoundationMenu` | 05, 06, 11, 12, 16, 18 |
| `RunMenuModel`, `RunMenuCopy` | 05, 08, 16, 18 |
| `FoundationHostAdmission`, `FoundationGuestReplica` | 12, 13, 14, 15 |
| `FoundationProtocol`, `ProtocolFrame` | 12, 13, 14, 15 |
| `SessionRoster` | 10, 13, 14 |
| `RunPopulation` | 13, 14 |
| `SaveService` | 05, 07, 08 |
| `RootScene` | 05, 07, 16 |

### Coverage

| Requirement | Plans | | Requirement | Plans |
| --- | --- | --- | --- | --- |
| R1 | 05, 07 | | R15 | 05, 12 |
| R2 | 04, 07 | | R16 | 08, 15, 16 |
| R3 | 08 | | R17 | 12 |
| R4 | 04, 06 | | R18 | 03, 07, 14 |
| R5 | 03, 06 | | R19 | 14, 21 |
| R6 | 04, 16 | | R20 | 05, 07, 21 |
| R7 | 03, 11, 15 | | R21 | 17, 21 |
| R8 | 04, 09 | | R22 | 06, 11, 21 |
| R9 | 11 | | R23 | 16 |
| R10 | 10, 11 | | R24 | 02, 18, 19 |
| R11 | 02, 10, 12 | | R25 | 19, 21 |
| R12 | 12 | | R26 | 20 |
| R13 | 14, 15 | | R27 | 02 |
| R14 | 13 | | all | 01, 22, 23 |

**Creator decisions:** D-01 to D-04: 11. D-05: 02, 04, 07, 08. D-06: 04, 09, 22. D-07: 03, 04, 06. D-08: 07, 08. D-09: 06. D-10: 06, 11. D-11: 05, 07. D-12: 02, 06, 11. D-13: 15. D-14: 13, 14. D-15: 14. D-16: 16.

**Decisions of the run:** U-03: 02, 19. U-04: 02, 10, 11. U-05: 16. U-06: 02, 10. U-07: 23. U-08, U-09: 18. U-10: 14. U-11: 02, 12. U-12: 13. U-13: 03, 13. U-14: 16. U-15: 08. U-01 and U-02 need no plan.

Each of the 53 edge criteria has exactly one owner plan in the "Serves" lines above.

<phase_requirements>
## Phase Requirements

| ID | Description | Research support |
| --- | --- | --- |
| WORLD-04 | Each dawn event once, also over save, load and late join | CORE 8. Plans 03, 07, 14 |
| WORLD-06 | Own cameras, shared explored map | CLIENT 10: design works, proof is missing. Plans 14, 21 |
| WORLD-07 | Play goes on behind menus, saves and the victory card | Plans 05, 07, 21 |
| SESSION-01 | LAN list and manual address with clear facts | CLIENT 4, 5.2. Plan 12 |
| SESSION-02 | Late join without new survivors or supplies | CLIENT 5.4. Plan 14 |
| SESSION-03 | Coherent state before control | CLIENT 5.6, 8. Plans 14, 15 |
| SESSION-04 | Equal camp rights, host-only session controls | CLIENT 7. Plans 05, 11, 12 |
| SESSION-05 | Leave and reconnect | CORE 12, CLIENT 6. Plan 13 |
| SESSION-06 | Host end and host loss | CLIENT 9. Plans 08, 15, 16 |
| SAVE-01 | Manual, dawn and exit saves while play goes on | CORE 3, 4. Plans 05, 07, 08 |
| SAVE-02 | Several named runs, retention | CORE 2, 3. Plans 04, 06, 07 |
| SAVE-03 | Coherent state | CORE 1, 9. Plan 03 |
| SAVE-04 | Failures keep earlier saves | CORE 2, 3. Plans 04, 09, 16 |
| SAVE-05 | Choices after a failed exit save | CLIENT 2. Plan 08 |
| SAVE-06 | Configuration stored with the run (amended) | CORE 5. Plans 02, 03, 11, 15 |
| SAVE-07, SAVE-08 | Old layouts visible and usable | CORE 10. Plan 09 |
| DATA-01 | Every value editable in files | CORE 7. Plans 02, 10, 11 |
| DATA-02 | Every field documented | TESTS 5.2. Plans 02, 10 |
| DATA-03 | Errors with file, field, value, reason | CORE 5.5. Plans 10, 11 |
| DATA-04, UX-04 | Own preferences and bindings | CLIENT 14. Plan 16 |
| UX-01 | All screens complete | UI contract. Plans 06, 11, 21 |
| UX-02 | Panel rules, selector | CLIENT 11. Plans 17, 21 |
| UX-03 | Spectators see permitted facts only | Plans 14, 21 |
| UX-05 | Readable at both sizes | TESTS 6. Plan 21 |
| UX-06 | Warnings with muted sound | CLIENT 13. Plans 19, 21 |
| UX-07 | English catalog, longer texts | CLIENT 12, TESTS 5.1. Plans 02, 18, 19, 21 |
| ASSET-04 | Hub rows assigned to Phase 9 | TESTS 4. Plan 20 |
</phase_requirements>

## Common Pitfalls

The ten that would cost the most.

| # | What goes wrong | How to notice it early |
| --- | --- | --- |
| 1 | **The settings screen lands and every game test stands still.** Ten drivers expect a world after one press | Plan 01 gives all drivers one start step. Plan 11 runs one old headless row before it ends |
| 2 | **A loaded run ignores the host.** The save remembers high command numbers and a new process counts from 1. The survivor may also walk by itself | Unit test in plan 03: load, then move and attack at once. The same with a second profile and with a dead host |
| 3 | **The exit save runs after the session is closed**, or Quit ends before guests got the goodbye | Only `RunExit` may call `RequestClose`. Test the order of events. Guests must read "ended", not "lost" |
| 4 | **The simulation uses old values and the screen shows new ones.** Client readers keep their files for the whole process | Test in plan 15: two runs with different damage in one process, for host and guest |
| 5 | **An autosave fails because somebody only watches.** The restore checks refuse a player without a survivor or a death (`PARTICIPATION`) | Test in plan 14: autosave, load, with such a player connected |
| 6 | **The hash chain runs again and again**, or a stale hash is found at the end. `--pr` stays green with a stale hash | Four owners only. `asset-bindings.cjs --check` after each. Fetch `dev` before 02, 10 and 18 |
| 7 | **A worker who stores an old item stops the run in every later step** (issue 39) | Plan 09 with the made-up older format. Until then a normal load must create no saved layout (plan 03) |
| 8 | **The kill test proves nothing, or tests write into the player's real folder** | Two stops inside the write. Self-test that every launcher has a private root |
| 9 | **A later release cannot open today's saves**, because a new required field has no conversion | Rule in the architecture documents, one real save as a tracked file, and a test that opens it |
| 10 | **The first long window pass finds wrong pictures.** Each later repair costs window time | Plan 22 step 4: look at every new screen first. New window rows alone before the old ones |

More are in CORE 15, CLIENT 18 and TESTS.

## Code Examples

Shapes only. Names are proposals.

```csharp
// Load: the frozen files pass through the reader that a new run uses.
RunDocuments documents = saved.Documents;
RunDefinitions definitions = RunDefinitions.Load(read: documents.Read);

// Scaled wave count (D-01, U-04): whole numbers, a half goes up, never below one.
int scaled = Math.Max(val1: 1, val2: ((count * percent) + 50) / 100);
```

Values that plans depend on, read in the files in this session:

| Value | Source, verbatim |
| --- | --- |
| Protocol | `internal const int Version = 8;` and `internal const int MaximumBytes = 32768;` `[VERIFIED: F/network/FoundationProtocol.cs]` |
| Private root | `GetEnvironmentVariable(variable: "KZ_PROFILE_ROOT") ?? directory` `[VERIFIED: F/RootPlaces.cs:17]` |
| Limits | `MaximumDurationSeconds = 600`, `MaximumDocumentBytes = 65536` `[VERIFIED: core/content/RunDefinitions.cs:21-24]` |
| Timeouts in code | `JoinTimeoutMilliseconds = 30000`, `ResponseTimeoutMilliseconds = 10000`, `EndMilliseconds = 1500` `[VERIFIED: F/session/FoundationConnectionLifetime.cs:177-187]`, and two more `30000` in `FoundationHostAdmission.cs:101,225` |
| Build version | `<VersionPrefix>0.1.0</VersionPrefix>` `[VERIFIED: Directory.Build.props:13]` |
| Session file | `"participantLimit": 4`, `"connectionLossSeconds": 10`, `"joinTimeoutSeconds": 30`, `"autosavesPerRun": 3`, `"autosaveTriggers": ["dawn", "normal-host-exit"]` `[VERIFIED: game/content/config/session-save.json]` |

## Validation Architecture

`workflow.nyquist_validation` is `true`. This section is the source for `09-VALIDATION.md`.

### Test framework

| Property | Value |
| --- | --- |
| Framework | xUnit v3 with Shouldly (Tier 1), Node drivers on the shared runner (Tier 2 without a window, Tier 3 with one) |
| Config | `tests/verification/KingdomZombies.Verification.Tests.csproj`, `tools/game-tests/catalog.json` |
| Quick run | strict build, then the changed classes |
| Full run | `--phase-end --phase 9`, once |

### Commands

Set `KZ_GODOT=<Godot executable>` in front of each runner command that starts Godot.

| When | Command |
| --- | --- |
| Strict build | `node src/godot-game/tools/game-tests/check.cjs --case basic.strict-build` |
| One class | `eval "$(node src/godot-game/tools/workspace-paths.cjs --print-env sh)" && KZ_PROOF_ROOT="$PWD" dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Verification.Tests.dll --filter-class KingdomZombies.Verification.Tests.<Class> --no-ansi --progress off` |
| Driver self-tests | `node --test <changed>.test.cjs` |
| Links and catalog | the same with `--case basic.repository` |
| Content plans | `node src/godot-game/tools/verification/asset-bindings.cjs --check` |
| Edges | `node src/godot-game/tools/game-tests/edge-check.cjs 09` |
| End, before windows | `check.cjs --pr`, then the groups `persistence.headless`, `persistence.headless.lan`, `survivors.headless`, `camp.headless`, `campaign.headless` |
| End | `check.cjs --phase-end --phase 9 --review <review file>` |

### Sampling

| When | What |
| --- | --- |
| After a task | Changed classes, at most 30 s |
| After a plan | Strict build, changed classes, driver self-tests. At most one headless row, when the plan completes that behavior |
| After 02, 10, 18 | Bindings check too. The slow content rows run once, in plan 22 |
| Plan 22 | `--pr`, edges, content rows, all headless groups, pictures |
| Plan 23 | One full pass. After a repair only failed and affected rows, with the commit of each run named (U-07) |

No plan runs all of `basic.pure`. It used 257 of 360 s; Phase 9 may add about 30 s. Share one saved run between tests.

### Requirement to test map

New classes belong to the plan that builds the behavior. Full map of the 37 criteria: TESTS 2.2.

| Requirement | Unit tests | Game rows (`persistence.` in front) |
| --- | --- | --- |
| R1, R2 | `SaveStoreTests`, `SaveServiceTests` | `headless.saves`, `headless.lan.host` |
| R3 | `RunExitTests` | `headless.exit` |
| R4 | `LoadModelTests` | `headless.list`, `solo.screens` |
| R5, R7 | `SavedRunTests`, `FrozenConfigurationTests` | `headless.battle`, `headless.settings` |
| R6, R8 | `SaveFileTests`, `SaveConversionTests` | `headless.killed`, `headless.list` |
| R9, R10 | `RunSettingsTests`, `ConfigurationErrorTests` | `headless.settings` |
| R11 | `ConfigurationFieldTests`, `SessionSettingsTests` | none |
| R12, R15, R17 | LAN unit tests | `headless.lan.compatibility`, `headless.lan.host`, `lan.join` |
| R13, R14 | roster and succession tests | `headless.lan.join`, `headless.lan.return`, `lan.return` |
| R16 | `OpenRunRecordTests` | `headless.lan.loss`, `lan.loss` |
| R18, R19 | `DawnOnceTests`, map tests | `headless.lan.join` |
| R20 to R22 | model tests of each screen | `solo.play-on`, `solo.surfaces`, `solo.surfaces-large` |
| R23 | sound and control settings tests | `headless.list`, extended by plan 16 |
| R24 | scan script, `CampCopyTests` | both surface rows |
| R25 | none | `lan.loss` |
| R26 | none | 29 hub rows |
| R27 | document checks | none |

Judge N-01 on every save that a LAN row writes, and N-02 on every text a guest shows.

### Wave 0 gaps

- [ ] `E001` to `E053` table in `09-SPEC.md` (plan 02). Without it `edge-check.cjs 09` fails
- [ ] Shared start step, private root in every launcher, `fixture-step` for a loaded run, text into fields (plan 01)
- [ ] Groups, impact tag, `09-SCENARIOS.md`, two judges with samples (plan 01)
- [ ] Two stops inside a write (plan 04)
- [ ] Window size option and new layers in the draw observer (plan 21)
- [ ] Bad saves are made by the test itself. One real save is a tracked file (plan 22)

## Open Questions (RESOLVED)

### Answered by a decision

CORE 1, 2, 10 and TESTS Q6 (ranges): U-04. CORE 3 and TESTS Q3 (unread fields): U-06. CORE 5 and CLIENT 7 (host's survivor): U-13. CORE 8 and CLIENT 2 (spectator's survivor): U-10. CORE 9 and CLIENT 11 (recovery line): U-05. CLIENT 1 and TESTS Q12 (retaliation): U-03. CLIENT 3, 4 and TESTS Q7 (release, content identity): U-11. CLIENT 5, 6 (copied identity, quick return): U-12. TESTS Q1 (reruns): U-07. TESTS Q2 (script): U-09. TESTS Q11 (fonts): U-08.

### Recommended, to be recorded

| ID | Question | Recommended answer |
| --- | --- | --- |
| Rec-1 | `presentation.json` (CORE 4) | Keep it, cut to values the game reads. It is a required content source, and specification 12.2 names the domain |
| Rec-2 | Is `session-save.json` stored with the run? (CORE 6) | Yes, as the 17th file of the save. It is not sent to guests |
| Rec-3 | Save of a newer format with the same mark (CORE 7) | List and refuse it with the release text. Never guess |
| Rec-4 | Which files the content identity covers | The 93 runtime files of row 14, read from the pack index |
| Rec-5 | Lobby row of 13.1 (CLIENT 8) | No lobby. Its facts are on the settings screen, the roster, the run menu and the list, as the UI contract says |
| Rec-6 | Selector at a rally beside a tower (CLIENT 9) | Yes, whenever two targets are in reach (UA-21, UA-22) |
| Rec-7 | What "characters" of a run name are (CLIENT 10) | Characters as a player sees them (text elements) |
| Rec-8 | Answer to a crafted guest request (CLIENT 12) | None. It is counted and dropped, and nothing changes |
| Rec-9 | Session notices over the defeat screen (CLIENT 13) | Not shown |
| Rec-10 | Source of the timeouts (CLIENT 14) | The present session file of each computer |
| Rec-11 | Save flow in the Critical smoke set (TESTS Q4) | Not now. The set has a fixed time limit. Phase 11 can decide |
| Rec-12 | Peers in headless LAN (TESTS Q5) | Four. The compatibility row may use three |
| Rec-13 | How many surface walks (TESTS Q8) | Two, one per size, both with longer texts |
| Rec-14 | Limit of `basic.pure` (TESTS Q9) | Keep 360 s. Speed up slow classes before raising it |
| Rec-15 | Number of the amendment (TESTS Q10) | The next free one at write time. 17.14 if PR 62 merges first |
| Rec-16 | Participant limit in two files | Session file only, 1 to 4 |
| Rec-17 | Own switch for the save folder in tests | No. `<KZ_PROFILE_ROOT>/saves` |
| Rec-18 | How the recovery record notices a second running copy | The running game keeps the file open without sharing |
| Rec-19 | Font for other scripts | System fallback, like the start menu has today. No font file is added. A computer without such a font still shows boxes; say so in the documentation |
| Rec-20 | Two version numbers (`config/version`, `VersionPrefix`) | Keep both. A test keeps them equal |
| Rec-21 | Check the whole file in the list, or only the header | The whole file, on the worker. Then a damaged row is marked before a click |
| Rec-22 | Name label of D-15 | As in the UI contract (UA-23). It is built in plan 14 |
| Rec-23 | Key defaults in `local-preferences.json` | The game reads them. The copy in code goes |
| Rec-24 | Stop sending player IDs to other guests | Not in this phase. U-12 trusts the LAN |

### For the creator

- **Breaks an old save:** none.
- **Changes what the creator asked for:** U-03 (R25 named four warnings, the game gives three) waits for a review at the phase end. U-06 removes several hundred fields from the configuration files; no value that worked is lost. During an exit save the host cannot act for a moment, while the world goes on.
- **Only the creator can do it:** merge PR 62 (draft, changes the specification, `fields.md`, packs, `RootScene`, `RallyPanel` and the test project). The earlier it lands, the less is done twice; best before plan 02, else before 18. Merge the pull request of this phase.

## Project Constraints (from AGENTS.md)

There is no `CLAUDE.md`. [AGENTS.md](../../../AGENTS.md) is the index of the rules.

- One phase branch and one draft pull request into `dev`. An agent never merges. Open points are decided and recorded in `09-DECISIONS.md`.
- Limits are build errors: 500 lines per file and type, 20 methods and 15 fields per type, no partial types, named arguments, documentation on public members.
- No clock, no `Random.Shared`, no blocking wait. Save time comes from the engine layer as a number.
- Core has no engine type. New engine classes go on the `Compile Remove` list of the test project, or into a folder that is already on it.
- Tests pass on a fresh clone and read only tracked files, own files and the documented setup.
- After a plan: build and fast checks. No game window before the review of the whole phase is clean. Routine windows are 1280x720; the walk at 1920x1080 is a criterion of this phase.
- The specification keeps its text. A dated amendment in section 17 replaces sentences by quoting them.
- The inspection hub stays. Delete bulky run output during the phase and everything local at its end.

## Security Domain

Level 1, enforcement on.

| ASVS | Applies | Control |
| --- | --- | --- |
| V2, V3 | in part | No accounts. The profile ID is a claim on a trusted LAN (U-12), written in the documentation |
| V4 | yes | No message exists for save, load or settings. Tested with crafted messages |
| V5 | yes | Saves, adverts, rule files and messages have limits for size and depth, known names only, strict checks |
| V6 | integrity only | SHA-256 finds damage. It does not stop a host from changing an own save |

| Threat | Type | Mitigation | Plan |
| --- | --- | --- | --- |
| Run name or crafted folder as a path | Tampering | Names from ID and number only, links refused, delete by ID | 04 |
| Huge, nested or strongly compressed save | Denial of service | Limits while reading, not from the header. The list still opens | 04 |
| Guest fills the player links | Denial of service | At most 64, the oldest goes | 13 |
| Wrong rule files from a host | Tampering | Exactly 16 known paths, 65,536 bytes each, the same readers | 15 |
| Host path or run secret shown to a guest | Disclosure | Reason codes only; files are sent, the snapshot never (N-02) | 12, 15 |
| Network address in a save | Disclosure | N-01 judge on real saves | 04, 12 |
| Guest saves, loads or closes the run | Elevation | Counted and dropped, no file | 12 |

## Environment Availability

| Dependency | State |
| --- | --- |
| .NET SDK 10.0.404, Node 24.22.1, gh 2.103.3 | present |
| Godot 4.7.2 .NET | `KZ_GODOT` is not set in the shell. Pass the path in each command |
| Desktop 3840x2160 (plans 22, 23) | present. One session at a time |
| Disk D: | 113 GB free. Keep 20 GB, and 35 GB before the full pass |

Nothing blocks.

## Assumptions Log

| # | Claim | Risk if wrong |
| --- | --- | --- |
| A1 | Plan sizes | A plan stops half way. The planner may split 02, 10 or 14 first |
| A2 | Encoding the largest world takes tens of milliseconds on the worker | The save takes longer, the game stays smooth |
| A3 | Catalog groups can hold planned rows of owner 9 before their drivers exist | Each plan adds its own row instead |
| A4 | A file held open without sharing is seen as held on Linux too | Use the process ID instead |
| A5 | Controls stand at the same places at 1280x720 and 1920x1080 | More repairs in plan 22 |
| A6 | New folder names pass the style check | Other names |
| A7 | Every actor row on the wire has the survivor's name | One more field in `baseline` |
| A8 | Issue 47 is already fixed on this branch | One more limit in the counter check |

Assumptions of the parts: CORE 20, CLIENT 21, TESTS "Assumptions Log".

## Sources

- The three part documents with their line references, and the four phase documents (`09-UI-SPEC.md` as of commit `3992cdf4`)
- Code and tables read again for this document: the types and files named in "Differences between the parts" and in "Values that plans depend on", and specification 11 and 12 (HIGH)
- `docs/workflow/local-testing.md`, `ai-collaboration.md`, `unattended-decisions.md`, `08-RESEARCH.md`, `08-03-SUMMARY.md` (HIGH)
- GitHub: pull requests 59, 61, 62; issues 39, 46, 47, 51, 53, all open on 2026-12-29 (HIGH)

**Valid until:** the merge of PR 62, or any change of `core/snapshot`, `core/session` or `game/content`.
