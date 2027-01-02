# Phase 9 research appendix: saves, frozen configuration, versions, dawn, restore

**Researched:** 2026-12-29, branch `feature/09-persistence-and-complete-player-experience`, from `dev` at `1b3b3f0e`
**Scope:** the core part. The client and LAN part and the tests part have their own researchers. Seams to them are named, not solved.
**Confidence:** HIGH for present code, MEDIUM for the design, LOW where a line says `[ASSUMED]`

How to read these notes:

- Paths are relative to `src/godot-game/`. A reference such as `core/x.cs:10-20` is current code that I opened.
- **Proposal** marks design advice. `[ASSUMED]` marks something I did not check.
- No build and no test was run, because another session was using this PC for timing tests. Every claim about running behavior comes from reading.
- 1 u = 1000 subunits. Run time is in whole milliseconds.

<user_constraints>
## User Constraints (from CONTEXT.md)

### Locked decisions that bind the core work

Shortened here. The full wording in `09-CONTEXT.md` is binding.

- **D-01:** Two percentages, one for regular night waves and one for retaliation waves. Each scales that count in every stage of `zombie-progression.json`. Scaled counts pass the same checks as the file fields. An error names the screen control with its value and reason.
- **D-02, D-03, D-04:** Stepper with typed input and a shown range. Day and night in minutes, half-minute steps, stored as seconds. A changed row shows the file value. One reset button.
- **D-05:** One exit save slot per run, outside the keep-three rule. The old exit save goes only after the new one is fully written. `session-save.json` and its field documentation change to this rule.
- **D-06:** Every older save stays loadable. A new format adds parameters and the loader fills them. The compatibility mark keeps one value until the creator approves a break. The refusal path is tested with a made-up save only. One-way decision.
- **D-07:** Loading an older save keeps the newer ones. New saves continue the numbering after the highest existing save.
- **D-08:** A defeat writes no save, and leaving the defeat screen writes no exit save. A save's result is "in progress" or "victory".
- **D-09, D-10:** Two panes. "Load solo" and "Load hosted" both go through the locked settings screen.
- **D-11, D-12:** Host notices for saving. Default run name is "<profile name>'s camp". A save is labelled by kind and day.
- **D-13, D-14, D-15:** Join screen, entry notice and session notices (client part).
- **D-16:** A recovery line after a run that did not end normally. It needs a record that a run was open. A run with no save shows no line.

### Claude's discretion (core share)

- Range and step of the two percentages, and the rounding. Keep at least one where the file has one.
- Whether the recovery line goes away after one load or after the host dismisses it.

### Deferred ideas (OUT OF SCOPE)

None in CONTEXT. The SPEC excludes: applying edited files to saved runs, a time limit for the save pause, loading across major releases, Load from the in-run menu, editing values beyond the three groups.
</user_constraints>

<phase_requirements>
## Phase requirements served by the core work

| SPEC | Global IDs | What the core must supply | Section |
|---|---|---|---|
| 1, 2, 3 | SAVE-01, SAVE-02, SAVE-05 | Capture at a step boundary, store, retention, exit slot | 3, 4, 11 |
| 4 | SAVE-02 | A header that lists without parsing the run | 2 |
| 5 | SAVE-03 | Missing state, resume into a new session | 1, 9, 12 |
| 6 | SAVE-04 | Reasons, untouched earlier files | 2, 3 |
| 7 | SAVE-06 | Frozen documents in the run | 5 |
| 8 | SAVE-04, SAVE-07, SAVE-08 | Format version, conversion chain, legacy layouts | 2, 10 |
| 9, 10 | DATA-01, DATA-03 | Settings applied to documents before validation, four-part errors | 5, 6 |
| 11 | DATA-01, DATA-02 | Unread fields | 7 |
| 13, 14 | SESSION-02, SESSION-03, SESSION-05 | Random join, spectator, player link | 12 |
| 18 | WORLD-04 | Dawn once | 8 |
| 27 | - | Spec 11.2, SAVE-06, A-42 and other amendments | 14, plan C-11 |
</phase_requirements>

## 0. The short version

1. **The in-memory snapshot is nearly complete.** Missing are the configuration, the run's identity data, the player links and the save facts. Nothing in combat, camp or campaign has to be added.
2. **Freeze the 16 raw documents, not parsed values.** They total 105,536 bytes, about 18.6 KB compressed. `RunDefinitions.Load` already takes a `read` function, so a loaded run passes through the same reader as a new one.
3. **Host changes are edits of two documents before `Load`.** The stage interval needs three edits at once, and the start night needs two.
4. **`TryRestoreRunSnapshot` is not a load.** It restores into the present session with that session's definitions, ID and players. Loading needs a new entry that builds a session from a save and rebinds the host. This is the largest new piece.
5. **A loaded run would ignore the host's first commands.** The saved command fences hold high sequence numbers and the game layer starts again at 1. Section 9.3 has the one-line fix.
6. **A captured root is immutable.** Pin it under the lock and do the rest on a worker. A dawn save must pin the root right after the step that crossed dawn.
7. **The save file is a small readable header, its own checksum, and one gzip body.** The conversion chain works on JSON before the strict reader runs.
8. **Issue 39 must be fixed first.** A legacy item that camp people store can throw out of `Step`, and the item rules contradict each other for a changed footprint.
9. **About 260 documented fields in the 16 "read" files are not read**, far more than the SPEC background suggests. Decide the removal rule before planning C-11.
10. **The day length already sits at its upper limit.** `daylightSeconds` is 600 and `MaximumDurationSeconds` is 600.

**Primary recommendation:** add `core/saves` (pure: container, conversion, documents, settings) and `game/foundation/saves` (files, worker, retention). Build order: errors, documents, snapshot additions, resume, codec, store, service.

## 0.1 Responsibility map

| Capability | Owner | Second | Why |
|---|---|---|---|
| Capture, resume, player links | `core/session`, `core/snapshot` | - | Host authority under one lock (decision 0003) |
| Save bytes, header, conversion | `core/saves` (new) | - | Pure, testable without Godot |
| Settings values to documents | `core/saves` or `core/content` | screen in game | The same validators must judge both |
| Files, retention, recovery record | `game/foundation/saves` (new) | `LocalFile` | File system and user folder |
| Save time | game layer | passed to core as a number | `System.DateTime` is a banned symbol |
| Worker and result hand-over | game layer | - | Decision 0003, guarded frame dispatch |
| Lists, notices, confirmations | client researcher | - | - |

## 1. What the snapshot holds and what is missing (Q1)

### 1.1 Coverage of specification 11.1

`RunSnapshotDocument` is built in `core/snapshot/RunSnapshotCodec.cs:77-105` and the receipts in `core/session/SessionPersistence.cs:93-131`.

| State of 11.1 | Status | Where |
|---|---|---|
| Run identity | **missing** | Only `SessionId`, which should be new for each opening |
| Run name, release, save time, kind, sequence | **missing** | Put them in the header |
| Content and map version | **missing** | `FoundationSnapshot.ContentId` is a fixed text and is not in the document |
| Configuration | **missing** | Section 5 |
| Previous survivor of each player | **missing** | Section 12 |
| Day, phase, fraction, processed dawn work | held | `Camp.Clock`: day, night, start, end, `Processed` |
| Victory and defeat record | held | `Campaign.Outcome` |
| Exploration | held | `Campaign.Explored` |
| Characters, health, stamina, timers, jump height | held | `Population.Survivors` |
| Items, containers, stash pages, quick references, layouts | held | `Inventory`; the full layout is repeated on every item |
| Corpses, piles, cleanup timers | held | `Loot`, `World.Anchors` |
| Arrows and spit in flight | held | `Combat.Arrows` with position, velocity, gravity, expiry |
| Buildings, paid work, damage, cleared ground | held | `Camp.Sites`, `Camp.Territory`, `World.Defenses` |
| Jobs, cargo, reservations, squads | held | `Camp.People`, `Campaign.Orders`, `Campaign.Warriors` |
| Plants, wildlife, foraging, sawmill, workshop | held | `Camp.Resources`, `Camp.Works` |
| Waves with their frozen inputs | held | `Campaign.Waves[].Inputs` |
| Random state | held | Succession, wildlife and foraging: seed and draw. Campaign: `Secret` |
| Command receipts, held movement | held | Intents, food, attack, respawn, item, camp |
| Drawn bow, open bag | dropped on purpose | "they last only while a player holds them, and nobody holds them after a load" |
| Arrow marks (`CombatState.Marks`) | dropped | Only shows where arrows ended, for clients |
| Cloth, falling bodies, dropped item motion | not state | Spec 17.11: "It is not saved and not sent". Spec 17.12: "It changes no combat rule and no save" |

### 1.2 Would a legal running state be refused?

| State | Result by reading |
|---|---|
| Middle of a fight | Accepted. Arrows must have `ExpiresAt > now` (`SnapshotHistoryValidation.cs:262`), and a step keeps only `now < arrow.ExpiresAt` |
| Arrow of a fallen tower | Accepted. `RunCampGuards.ValidSource` reads the structure record, which stays after destruction |
| Arrow of a zombie that is gone | Accepted through `IssuedZombie` |
| Jumping survivor | Accepted. Height up to the jump height, with `JumpStartedAt` |
| Item transfer in progress | Cannot exist. A transfer is one command under the lock, so each item is in one place in every published root (E-17) |
| Worker carrying cargo | Accepted. Cargo and reservations are saved |
| The step at dawn | Accepted. A step is atomic, so no root shows half of a dawn |
| First second of day 1 | Accepted. A null phase end is legal only at elapsed 0 (`RunCampClock.Validate`) |
| Guest who died and waits | Accepted |
| Guest who left earlier | Accepted. The binding stays in `IssuedBindings`, and `RunItemActions._bindings` keeps an old receipt that `ValidFence` allows |
| **Spectator who never had a survivor** | **Refused**, `RUN_SNAPSHOT_PARTICIPATION` (`SnapshotPopulationValidation.cs:56-64`). It asks for a lease or a death of each participant. This state does not exist today, but SESSION-03 creates it |
| Run after a very long time | `COUNTER_*` limits at half of each range. Not reachable in play |

Two consequences:

- Loading must drop all guests anyway (section 9). The check still has to accept a live spectator, because `CaptureRunSnapshot` followed by a plain restore is what about 54 test files do.
- Reading cannot prove that no rare state is refused. Plan C-12 needs a long run that captures and restores every few seconds of game time over several days. `CampaignCostTests.CampaignCost_Scenes_StepWithoutError` already does this for five samples per scene and is the pattern to extend.

### 1.3 Three open issues

| Issue | State |
|---|---|
| 47, event counter at its end | `ValidateCounters` contains `("CAMP_EVENT", document.Camp.NextEventSequence, long.MaxValue)`. It looks fixed on this branch. Confirm with `SavedCounterTests`, then close it |
| 46, lowered maximum health refuses the run | Cannot happen with a frozen configuration. It returns only when a conversion lowers a maximum. Rule: such a conversion clamps the values itself |
| 39, legacy item stops the run | Must be fixed (section 10) |

## 2. File format (Q2)

### 2.1 Container (proposal)

| Part | Size | Content |
|---|---|---|
| Magic | 8 bytes | fixed text, for example `KZSAVE01` |
| Header length | 4 bytes, little endian | at most 65,536 |
| Header | JSON, UTF-8 | see below |
| Header checksum | 32 bytes | SHA-256 of the header bytes |
| Body | gzip | the run |

Header fields: `format`, `compatibility`, `release`, `runId`, `runName`, `kind` (manual, dawn, exit), `sequence`, `day`, `night`, `result` (in-progress, victory), `savedAt` (Unix seconds), `bodyLength`, `bodyLimit` (inflated length), `bodySha256`.

Body: one JSON object `{ documents, settings, players, run }`. `documents` maps each path to its text, `settings` holds the five screen values, `run` is the present snapshot document.

Why this shape:

- The list needs only the header. A header of a few hundred bytes is independent of the size of the run.
- `format`, `compatibility` and `release` are read first and leniently, before anything else is judged. A save of another major release can then still show its name and day.
- A cut file is found by its length, a zero-length file by its magic, and a changed byte by its checksum.
- The gzip checksum is only CRC-32. Do not rely on it for the damage rule.

**Verify the body checksum in the list too.** Files are about 200 KB, so a hundred saves are about 20 MB of reading, done on the worker. The damaged row is then correct before the host clicks it (E-13, E-18). `[ASSUMED]` that this is fast enough. If it is not, check only the header and the length in the list.

### 2.2 Size

I built 7,900 synthetic item rows in the present shape (300 zombies and 500 corpses with 8 items each, 100 people with 15 each) and measured with Node:

| Data | Raw | gzip, fast | gzip, default |
|---|---|---|---|
| Items with the layout on every row (today) | 4.2 MB | 140 KB, 7 ms | 107 KB, 19 ms |
| Items without layouts | 1.9 MB | 109 KB, 3 ms | 87 KB, 10 ms |
| The 16 documents | 105.5 KB | - | 18.6 KB |

The item mix is synthetic, so real files will differ. The raw size is the only reason to compress. Moving the layouts into one table would save about 20 KB per file and is not worth a new shape: a conversion needs the layout to know what the item looked like.

Limits when reading: file at most 32 MB, inflated body at most 64 MB, checked while inflating and not from the header. Depth limit as in the present reader.

### 2.3 Versions

| Name | Meaning | First value |
|---|---|---|
| `format` | Shape of the header and body. Each change adds one conversion step | 1 |
| `compatibility` | The major release rule of D-06. Another value means "listed, refused, kept" | 1, constant |
| `release` | Text for the player, from `VersionPrefix` 0.1.0 in `Directory.Build.props:13` | `0.1.0` |
| Snapshot `Version` | Inner number, now 2 (`RunSnapshotCodec.cs:107`) | 3 with the player links |

Use only `format` to choose conversions. Let the inner number follow the code.

`project.godot` holds no version. Read the release from the assembly's informational version in the game layer. `[ASSUMED]` that the build puts `VersionPrefix` there without a source hash; strip everything after `+`.

### 2.4 Conversion chain

```text
bytes -> container check -> compatibility mark -> JsonNode body of format N
      -> step N to N+1 ... -> current format -> RunDefinitions.Load -> RunSnapshotCodec.Decode
```

- One pure function per older format: `JsonObject` in, `JsonObject` out. The steps are a list, and the codec takes the list as a parameter. Tests pass a made-up format 0 with one step.
- A conversion may touch the documents too. A new required field in `jobs.json` must be added to the frozen `jobs.json` of an old save, or the reader refuses it. **This is the main cost of D-06:** from the first release on, every new required configuration field needs a conversion step. Write this rule into the architecture documents.
- The file is never rewritten (E-22).
- A newer `format` with the same mark means a save of a newer game. Refuse it with its own reason. The specification does not cover it, and guessing would be unsafe.
- Refusal test: a made-up save with `compatibility` 2.

### 2.5 Reasons

The reasons are an enum in core and the texts are in the catalog: damaged, empty, unknown item or content, other major release, newer game, configuration invalid, disk full, folder not writable, file gone, unknown. The detail text (`RUN_SNAPSHOT_...`) is shown small to the host and goes to the log. It must never go to a guest (N-02).

### 2.6 Places and names

- Root: `user://saves`, beside `user://profiles`. `RootPlaces.ProfileDirectory()` is the pattern. It reads `KZ_PROFILE_ROOT` in debug builds only.
- **Proposal:** `RootPlaces.SaveDirectory()` uses `KZ_PROFILE_ROOT/saves` when that variable is set. Existing game tests set it already, so dawn saves never land in the real player folder.
- Path: `saves/<runId>/<sequence, 8 digits>-<kind>.kzsave`. The run ID is `Guid.ToString("N")`, made at Start. Accept only folders and names of exactly this form.
- The run name never reaches a path. That closes path traversal and solves equal names (E-10).
- Saves belong to the computer, not to a profile. SPEC 23 asks for loading "a save made under the other profile".

## 3. Atomic writing (Q3)

`game/foundation/LocalFile.cs` already does the hard part: a temporary file in the same folder, `Flush(flushToDisk: true)`, then a move. Its comment says that a stop in the middle "leaves one behind. Nothing ever reads it".

| Case | Behavior |
|---|---|
| New save | The name is new, so `File.Move` runs. It refuses an existing target, which protects against a wrong sequence |
| Killed before the move (E-20) | Only a `.tmp` stays. The list reads only `.kzsave` |
| Disk full | `IOException`. Windows `HResult` 0x80070070, Linux errno 28 `[ASSUMED]`. The temporary file is deleted |
| Folder not writable | `UnauthorizedAccessException` or `IOException` |
| Linux, power loss right after the move | The folder entry is not flushed. .NET has no call for it `[ASSUMED]`. A killed process is safe, so E-20 holds |
| Leftover `.tmp` | Delete files of our own name form when the store opens and no save runs |

**Order of one save:**

1. Next sequence = highest sequence in any file name of the run, damaged files included, plus 1.
2. Write the new file.
3. After success only: for a dawn save delete the lowest dawn sequences above the limit. For an exit save delete older `exit` files.
4. A failed deletion is logged and tried again at the next save. It is not a failed save.

Two files of the exit kind can exist after a kill between 2 and 3. The next exit removes both. The list can show both honestly.

Sequence numbers come from the store and not from the run's state. After loading an older save, the next one is still above every existing one (D-07, E-06).

## 4. Cost, thread and coherence (Q4)

### 4.1 What is immutable

`RunPublication` is replaced as a whole and never changed. The mutable parts beside it are `Intents`, `FoodRequests`, `AttackRequests`, `CampRequests` and the item receipts (`FoundationSession.cs:275-286`). `RespawnReceipts` is immutable.

Today `CaptureRunSnapshot` builds all rows under the lock and encodes outside it.

**Proposal: pin, then work.**

| Step | Thread | Work |
|---|---|---|
| Pin | main, under `_gate` | Take the root reference and copy the receipts. A few small arrays |
| Build | worker | `RunSnapshotCodec.Capture`, JSON, gzip, SHA-256 |
| Write | worker | `LocalFile.Replace`, retention |
| Report | main | The coordinator takes the finished result in its next `Update` |

- The lazy lookup tables of `RunInventory` and `ItemIndex` are documented as safe when two threads build them.
- Memory: the worker holds one old root for the time of the save. Roots share most of their data.
- `Task.Result`, `Wait` and `GetResult` are banned symbols. Let the worker put its result into a `ConcurrentQueue` that `Update` empties.
- Closing must wait for the running save. Use the drain phase of the client's close path, not a blocking wait on the main thread.

I measured no .NET time. My estimate is some tens of milliseconds on the worker for the largest world `[ASSUMED]`. There is no limit in this phase, but even then the main thread should stay smooth.

### 4.2 One at a time (E-03)

- One worker slot. A manual request while it is busy is refused with "Saving in progress".
- A dawn save that comes due is pinned at its own step and queued. At most one waits, and a newer dawn replaces it.
- The exit save waits for the running one, then pins the newest root.

### 4.3 Where the calls belong

`FoundationCoordinator.Update` calls `_session.Step(...)` and then publishes. The dawn pin belongs directly after `Step`, before anything else reads packets. Nothing can then slip between the dawn and its save.

## 5. Frozen configuration (Q5)

### 5.1 The files

`RunDefinitions.DocumentPaths` (`core/content/RunDefinitions.cs:61-65`) names 16 files. All are read in that order by `Load`, each with an ID check, version 1 and a limit of 65,536 bytes.

| File | ID | Bytes | Reader | Error has value and reason |
|---|---|---|---|---|
| inventory | DT-06 | 2,551 | `InventoryDefinitionsReader` | no |
| survivors | DT-03 | 1,833 | `RunDefinitions.ReadSurvivors` | no |
| items | DT-04 | 19,309 | `InventoryDefinitionsReader` | no |
| run | DT-01 | 4,613 | `RunDefinitions` | no |
| combat | DT-05 | 4,852 | `CombatDefinitionsReader` | no |
| food-wildlife | DT-08 | 2,682 | `RunDefinitions`, `CampWorldReader` | no |
| time | DT-02 | 708 | `RunCampDefinitions.ReadTime`, `ProgressionReader.ReadSchedule` | only the schedule part |
| jobs | DT-07 | 9,312 | `CampJobsReader` | no |
| map-sites | DT-09 | 19,581 | `CampWorldReader` | no |
| structures | DT-10 | 14,078 | `CampStructuresReader` | no |
| towers | DT-11 | 4,000 | `CampStructuresReader` | no |
| buildings | buildings | 4,682 | `CampBuildingsReader`, `CampBuildingRulesReader` | partly |
| zombies | DT-13 | 4,845 | `ZombieReader`, `SpitReader` | yes |
| zombie-loot | DT-12 | 6,284 | `ZombieLootReader` | yes |
| zombie-progression | DT-14 | 3,302 | `ProgressionReader` | yes |
| portals-assaults | DT-15 | 2,904 | `PortalReader`, `PortalPlaceReader` | yes |

The three other shipped files are `session-save.json` (203,159 bytes), `presentation.json` (1,044,381) and `local-preferences.json` (123,220). Most of their size is `fieldDocumentation`.

### 5.2 Raw documents or parsed values

**Use the raw documents.**

| | Raw documents | Parsed values |
|---|---|---|
| New code | A dictionary and one `read` lambda | A writer and reader for about 80 definition types |
| Checks on load | The same as at Start | A second set |
| Conversion | JSON edits | Edits of an internal shape that changes often |
| Game-layer readers | Can use the same bytes | Need another path |
| Size | 18.6 KB in each save | Similar |

New type `RunDocuments` (core): an immutable map from path to bytes, limited to the 16 known paths. `RunDefinitions.Load(read: documents.Read)`. The session keeps it. Every save of the run writes the same bytes, so E-21 holds by construction.

### 5.3 The second reader problem

The game layer reads some of the same files directly from `res://`:

| Reader | File |
|---|---|
| `game/foundation/inventory/InventoryDocuments.cs:14-15` | items, combat |
| `game/foundation/world/FoundationAppearanceAssets.cs:97-101` | structures, towers, inventory, buildings |
| `game/foundation/campaign/surfaces/SplashView.cs:94` | zombies |
| `game/foundation/camp/CampBuildingFacts.cs:18`, `sound/players/GameSound.cs:146` | buildings |

So after an edit of the files, a loaded run would simulate with the old values and **show** the new ones. A guest shows its own local values today. Both break SPEC 7.

**Proposal:** one source of documents for the game layer. The host fills it from the session, a guest from the host. Before a run it falls back to `res://`. The readers above ask that source. The guest needs the documents once per join: about 18.6 KB compressed. One wire message holds at most 32,768 bytes (`FoundationProtocol.cs:21`), so it needs its own message or parts. The client researcher owns that choice.

This is also the cleanest answer to "guests use the host run's configuration".

### 5.4 Applying the host's changes

```text
RootResources (16 files) -> RunDocuments -> RunSettings.Apply(five values) -> RunDocuments -> RunDefinitions.Load
```

| Screen value | Edits |
|---|---|
| Start night n | `time.firstScheduledNight = n` **and** `time.openingWaveFreeDays = n - 1` |
| Day length | `time.daylightSeconds` |
| Night length | `time.nightSeconds` |
| Stage interval d | `time.escalationIntervalDays = d`, `progression.intervalDays = d`, **and** `stages[i].days = [1 + i*d, (i+1)*d]`, last row `[1 + i*d, "onward"]` |
| Regular percentage | `stages[i].regularPerPortal` in every stage |
| Retaliation percentage | `stages[i].retaliationPerPortal` in every stage |

The checks that force the joint edits are `ProgressionReader.cs:32-36` ("must be the night after the openingWaveFreeDays"), `:52-53` and `CheckDays` `:138-160`.

With no changed value the original bytes are used untouched. Store the five values beside the documents. The percentages cannot be computed back from rounded counts, and the locked screen must show them.

### 5.5 Four-part errors

Present shape: `RUN_DEFINITION_INVALID <path>: <message>` (`RunDefinitions.cs:205-206`). The file is always there.

- `JsonFields.Invalid(field)` gives only the field name (`JsonFields.cs:115-118`). Most readers use it.
- `CampaignFields.Refuse` gives `field, value <raw JSON>, reason` (`CampaignFields.cs:119-129`) and `Within` puts the section in front.
- A missing or too large file gives the field `bytes`, a wrong ID or version `header`.

Counted calls outside the campaign readers: about 146 `Require(condition...)`, 41 `RequireText`, 85 `RequireFlag`, 22 `RequireSame`.

**Proposal, in three moves:**

1. A `DefinitionFault : InvalidDataException` with `File`, `Field`, `Value`, `Reason`. Its message keeps the old prefix, so tests that look for `RUN_DEFINITION_INVALID`, the path and the field stay green. `RejectChange` (`CampDefinitionsTests.cs:461-469`) uses only `ShouldContain`.
2. The primitives in `JsonFields` know the value and the range. `Integer`, `Number`, `Text`, `Flag`, `RequireText`, `RequireFlag` and `Field` get both parts in one place. That covers most fields without touching a reader.
3. For bare `Require(condition, field)`: `Read<T>` fills the gap. It looks the named field up in the document and shows its raw value. The reason needs a text at the call. Start with the cross-field rules, and give the rest "is not allowed here".

The four parts from the settings screen: `RunSettings` maps `time.json firstScheduledNight` and the other targets back to the screen control. It replaces the scaled count by the typed percentage.

The error object holds the resource path `content/config/time.json`. It is no host folder path, so N-02 holds even if a guest saw it.

## 6. Values of the settings screen (Q6)

### 6.1 What the validators accept

| Value | Shipped | File rule | Source |
|---|---|---|---|
| Start night | 2 | 1 to 1001 | `ProgressionReader.cs:31` |
| Day length | 600 s | 0.001 to 600 s, and above `eveningLeadSeconds` (45) | `RunCampDefinitions.cs:61-64` |
| Night length | 300 s | 0.001 to 600 s | `RunCampDefinitions.cs:62` |
| Stage interval | 3 | 1 to 1000 | `ProgressionReader.cs:41` |
| Regular per stage | 6, 12, 24, 40, 50 | 1 to 1000 each | `ReadCount`, `MaximumWaveCount = 1000` |
| Retaliation per stage | 6, 10, 16, 24, 32 | 1 to 1000 each | same |
| All waves together | about 500 | at most 10,000 waiting zombies in 256 waves | `PortalReader.CheckCrowd`, `WaveLimits` |

Two relations that no validator checks:

- A regular wave is released over 90 s (`regular.releaseSeconds`) and unreleased zombies are dropped at dawn. A night below 90 s silently loses zombies.
- A step of 0.5 minutes below 1 minute would give a 30 s day, which is below the 45 s evening lead.

### 6.2 Proposed ranges

| Control | Range | Step | Default |
|---|---|---|---|
| Start night | 1 to 30 | 1 | 2 |
| Day length | 1.0 to 30.0 min | 0.5 | 10.0 |
| Night length | 2.0 to 30.0 min | 0.5 | 5.0 |
| Days between stages | 1 to 30 | 1 | 3 |
| Regular waves | 25% to 300% | 25 | 100% |
| Retaliation waves | 25% to 300% | 25 | 100% |

- **The day range needs a code change.** Today only 10 minutes and less pass. Give the two phase lengths their own limit, for example `MaximumPhaseSeconds = 1800`. `MaximumDurationSeconds` must stay 600, because restore checks use it for cooldowns (`SnapshotPopulationValidation.cs:168`). `CampDefinitionsTests.cs:66` pins `600.001` as refused and changes on purpose. If the creator does not want longer days, use 1.0 to 10.0 and nothing changes.
- **Rounding:** `max(1, round half away from zero(count * percent / 100))` in whole-number arithmetic.
- **Proof that every percentage passes with the shipped tables:** 300% gives at most 150 and 96 per wave, below 1000. The largest waiting sum is `2R + 8T + defenses`. With 300% that is about 300 + 768 + a few hundred, far below 10,000.
- With edited tables the product can pass the limit. The normal validator then refuses it, and the error names the control.
- 300% means up to 300 regular zombies in one late night. The performance target of the world is 300 zombies in total. Higher percentages would leave the tested size.

**Where the ranges live:** put the list of controls with minimum, maximum and step into `session-save.json`, section `hostSettings`. Its present content describes the old rule of applying current files on load and has to go anyway. The ranges are then documented, readable fields.

E-23 needs one step outside to be refused. The screen checks its own range first and gives the four parts with the same file and field.

## 7. Unread fields (Q7)

### 7.1 The finding

I compared the field names of the 16 files with the string constants of the core readers. The method is rough: it misses names that occur elsewhere, and it did not scan the game layer. `id` and `version` are false hits and are left out of the examples.

| File | Fields | Apparently unread | Examples |
|---|---|---|---|
| jobs | 175 | 70 | `equipment.dualWield`, `safety.border`, `work.dispatch`, `hauling.capacity` |
| map-sites | 134 | 51 | `rallies[]`, `interaction`, `terrain[].collisionPolygon`, `reveal.shared` |
| structures | 102 | 44 | `repair.priceFormula`, `construction.freeRelocation`, `tiers[].artResource` |
| inventory | 66 | 41 | `hauling`, `legacy`, `dragPolicy`, `numberFormat` |
| survivors | 64 | 22 | `controls` (all keys), `foodRecoveryTiming` |
| combat | 71 | 16 | `criticalHits`, `cosmeticAcid`, `attacks[].releaseSound` |
| run | 39 | 10 | `outcomes`, `livingPortals`, `defaultMap` |
| food-wildlife | 66 | 7 | `sale.location`, `wildlife.corpseHauling` |
| towers | 62 | 7 | `intrinsic`, `resources` |
| items | 22 | 6 | `nameKey`, `handlingSound` (likely read in the game layer) |
| zombies, zombie-loot, zombie-progression, portals-assaults, time, buildings | 312 | 15 | mostly `id` and `version` |

Most are sentences about a rule that code implements, not values. A host who edits them sees no effect, which is exactly what DATA-01 forbids.

### 7.2 Recommendation

| Kind | Action |
|---|---|
| Text or flag that repeats a rule in code | **Remove.** The specification and `docs/content` already say it |
| Name, key, sound, art reference used by the game layer | Keep, and count its reader |
| Value that should work and does not (ranges, limits) | Read it, or remove it with a note |
| `survivors.controls` | Remove. The defaults live in `local-preferences.json` |
| `session-save.json` | Keep the values that are read: participant limit, two timeouts, autosave count, triggers, `hostSettings`. Remove the rest |
| `presentation.json` | Remove from the shipped configuration. The game does not read it. Check the hub and the asset cases first |
| `local-preferences.json` | Keep audio and bindings. Remove `display`, which the creator excluded |

The alternative is to check each sentence with `RequireText`, as several readers do. That counts as read, but it keeps hundreds of fields that can only be left alone.

`session-save.json` carries 200 KB of documentation inside. Move it to a `schema/fields-*.json` file first, as Phase 8 did with `portals-assaults.json` (99,384 to 2,896 bytes). `run.json` also has a player limit. Keep one of the two.

### 7.3 Proving "read"

**A mutation test.** For each distinct field path, replace the value by an object `{}` and call `RunDefinitions.Load`. It must throw. A field whose broken value still loads is unread. One row of each list is enough. This needs no list of names and cannot be fooled by a word in a comment.

For fields that only the game layer reads, the test runs those readers with the same broken document. Where that is impossible without Godot, keep a short table from field to reader and let the test check that the reader's source names it.

### 7.4 The hash chain

A change of a table moves its field documentation, `docs/content/fields.md`, `packs/text-data.json`, two pack files, `pack-index.json`, the case constants and the bindings. The seven steps are in `08-03-SUMMARY.md`, "Repeat the chain after a merge". It costs about 15 minutes of machine time per pass. **All table edits of this phase belong in one plan**, together with the specification amendments, which move the same hashes.

## 8. Dawn exactly once (Q8)

### 8.1 What happens today

- `RunCampClock.Turn` crosses each phase end inside one step. At a dawn it raises the day, clears `Processed` and runs `Dawn`.
- `Dawn` goes through `time.dawnEvents` in order. An identity `dawn.{day}.{event}` joins `Processed` in the same candidate as its effect. A known identity is skipped.
- Only `refill-plants` and `introduce-wildlife` act there. `autosave` is a listed event without an effect.
- The campaign crosses the same dawn in the same step, after the camp.
- The first step of a new run completes the dawn list of day 1.

The whole step is published at once. A capture sees either the state before dawn or the state with all events done. E-40 to E-42 follow from that, and what is missing is the proof through a file.

### 8.2 Where the autosave goes

- Compare `Camp.Clock.Day` before and after `Step`. A higher day means dawn. Pin the root now.
- The saved root already contains `dawn.N.autosave`. Loading it can never request the same autosave again.
- The start of day 1 is no dawn save. A run that was never saved leaves nothing (E-36).
- Several dawns in one long step give one save.
- No save when `Ended`. A dawn step can also be the step of a defeat.
- Whether a dawn saves at all follows `autosaveTriggers` in the session file.

Do not start the save inside `RunCampClock`. Core rules must not know about files, and the rest of the step (campaign, loot, succession) is not finished there.

## 9. Continuing like the saved run (Q9)

### 9.1 Random state and IDs

All random state is a seed or secret plus a draw position. All counters are saved: item, arrow, trigger, zombie, order, recruit, loot target, control generation. `Environment.Version` must be 10.0.15, or the random contract refuses.

### 9.2 Order of lists

Restoring sorts rows by ID. The live order of some lists is the order of creation:

| List | Same as live? | Does the order matter? |
|---|---|---|
| Survivors | yes, kept in ordinal order | - |
| Items | yes. New items are added at the end with rising IDs and a move replaces in place | - |
| Arrows, waves, zombie records | yes | - |
| Hostile contacts | yes up to `zombie-999999` | - |
| **Anchors** | no. `run.corpse.10` sorts before `run.corpse.9` | I checked the core users. All search by ID, sort first or only ask whether any exists |
| Impacts, fatal hits | equal times can swap | Only counts and lookups found |

So I found no order that changes a result. The differential test of C-12 is the proof, not this table.

### 9.3 What a resume must change

A saved document names the old session, the old guests and the old host profile. Change the document before `Decode`, so the strict checks judge the final state:

| Field | Action | Why |
|---|---|---|
| `SessionId`, and the session ID in every live lease and in every lease kept by a death | New ID | `ValidLease` compares all of them. An old ID would let stale packets match |
| Participants except `local` | Remove | They are not connected |
| Their leases, intents, waiting tickets and receipts | Remove | Same as `SessionRoster.RemoveParticipant` |
| Leases kept by their deaths | Keep | Part of the death history. `ValidatePopulation` allows it |
| `IssuedBindings` | Keep | A binding ID is never reused |
| Player links | Add the departing guests | Section 12 |
| Host `PlayerId`, in the participant, the lease and the host's deaths | The present profile | Another profile may load. `MatchesParticipant` compares the player ID with the lease of the last death |
| Host label | The present profile name | - |
| Held movement of `local` | Direction 0, sprint off, sequence kept | Nobody holds a key after a load, else the survivor walks away |

**The command fence.** Every host command needs a sequence above the saved one. `FoundationRunRequests` counts from 0 in a new process (`checked(++_sequence)`, line 109). After loading a run with 5,000 commands, the first 5,000 commands of the host would be refused as stale. **Fix:** the session offers the highest saved sequence of `local` over all receipt kinds, and the coordinator starts its counter there. The receipts then stay complete, and no check changes.

### 9.4 A difference that only a loaded run has

`RestoreInventory` always creates a `RunSavedLayout` with an entry for every item, even when nothing is legacy (`SnapshotInventoryRecords.cs:67-70`). From then on `AllowsContinuation` builds a dictionary of all items on every inventory change. A new run never does this.

**Proposal:** return no saved layout when no item is legacy, the stash has the current grid and the container depth is the same. With a frozen configuration that is the normal case. A loaded run then takes the same path as a new one. It also keeps issue 39 away from ordinary loads.

### 9.5 The proof of R5

Two sessions A and B. A runs into a fight, saves through the file codec and goes on. B loads and gets the same steps and commands. Compare both captures after two more days, with the session ID and the host identity made equal, and with the held movement of A stopped at the save. Equal bytes prove equal loot, waves, wildlife and paths.

## 10. Legacy layouts (Q10)

### 10.1 The contradiction

- `RunInventoryRules.IsValid` checks a legacy item by its **saved** definition (`RunInventoryRules.cs:40`).
- `RunSavedLayout.AllowsContinuation` asks that a moved item fits by its **current** definition (`RunSavedLayout.cs:72-73`).

An item whose footprint changed can satisfy only one of the two in a grid. It can therefore be moved into no grid cell, although 5.6 demands that it can be taken out.

- `AllowsContinuation` also demands that the saved layout is the same object as before (`:61`). A legacy mark can never be cleared.
- `RunStash.Deposit` uses the current definition and returns a result. `RunCampPolicy.Deposit` (`:115`) and `RoleDuty.DepositGear` (`:340`) accept it unchecked. `AdvanceCamp` then checks the whole inventory and **throws `RUN_CAMP_INVENTORY` out of `Step`**. That is issue 39. The run stops in every later step.

### 10.2 The fix

| Rule of 5.6 | Change |
|---|---|
| Extraction uses the current definition | A move of a legacy item to a new place drops its entry from the saved layout. Its saved storage size changes with it |
| An emptied container adopts the current grid | When the last child leaves, drop the container's entry. `KeepsIdentities` compares `StorageGrid` (`RunInventoryRules.cs:96`) and must allow this one change |
| Nothing is forced | Items that do not move keep their entry |
| Oversized stacks | Splitting stays allowed, growing refused, as now |
| An illegal move is refused and the item stays | All paths return null instead of an invalid inventory. Both camp callers check, and the item stays carried |

Do it in one place: a function `Resettled(before, after)` that computes the next saved layout from the moved items. `RunInventory.WithItems` callers do not change. `AllowsContinuation` compares with that result instead of object identity.

The acceptance test needs a legacy layout. With frozen documents it can only come from a conversion, so the made-up format 0 of section 2.4 has a step that changes the footprint of one item. The same fixture serves SPEC 8, E-22 and issue 39.

## 11. Defeat, exit slot, retention, recovery record (Q11)

| Event | Files |
|---|---|
| Manual save | New `manual` file. Never removed by a rule |
| Dawn | New `dawn` file, then keep the newest N, N from the run's session settings |
| Leave or Quit | New `exit` file, then remove the older one |
| Defeat | None. `FoundationSession.Ended` is the guard for all three kinds |
| Leaving the defeat screen | None, and the recovery record is removed |
| Victory, play goes on | Normal saves with the result "victory" |

`game/foundation/FoundationRoot.cs` has two exits today: `Quit()` calls `GetTree().Quit()` at once, and `_ExitTree` closes the coordinator. I found no handler for the window's close request. The exit save needs both to go through one path. The client researcher owns it, and the core store offers only "save now, tell me when done".

**Recovery record:** one file `saves/open-run.json` with a schema number and the run ID. `LocalSettingsFile` shows the style.

- Written when the host's session starts, removed on Leave, on Quit and when the host leaves a defeat.
- At the next start the menu shows the line only when the record exists **and** the run has a loadable save (E-36). It names the newest one.
- A guest never writes it. Host and guest on one PC share the folder in the LAN tests, so this matters.
- **Recommendation:** delete the record when the host loads that run or dismisses the line. A new run replaces it.

"In a new run" in the SPEC means that the autosave count is a value of the run. Freeze the small `session-save.json` with the run as a 17th document and read the count from there. Read the two timeouts and the participant limit for the lobby from the same source.

## 12. Which player had which survivor (Q12)

### 12.1 Today

- The identity is `PlayerProfile.PlayerId`, a GUID made once and kept in `profiles.json`. It is sent in the hello message. It is no secret, so a modified client could claim another player's ID. That is acceptable for LAN play, but write it down.
- `ControlLease` holds player, binding, slot, survivor and generation. `RemoveParticipant` drops it, and the link is gone.
- `RunPopulation.Reserve` takes `Candidates().FirstOrDefault()` (`:103`), the lowest free ID, and refuses when none is free.
- Succession after a death already draws a random candidate from the saved stream (`RunSuccession.Choose`, `:223-241`).

### 12.2 Proposal

- **Store:** an immutable map from player ID to survivor ID on the session, beside `RespawnReceipts`. It is written when a participant leaves. A capture adds the links of the present leases. Nothing has to be updated in each step.
- **Limit:** one entry per player who ever joined. Cap it at 64 and drop the oldest, so a hostile client cannot grow every save.
- **Join order:** the remembered survivor if it is eligible and free, else a random candidate, else spectator. All under the session lock, so E-32 and E-34 hold without more work.
- **Random draw:** reuse `Choose` with the succession stream and save its new position. A single candidate draws nothing, as now.
- **Spectator without a survivor:** `AddParticipant` succeeds without a lease. `HasPlace` must then mean only "a player number is free". Three places need the new state: `ValidatePopulation` (1.2), `SessionRoster.ActorContact` (already falls back to the actor), and `RunSuccession.Check`, which demands a death (`:165-169`).
- **A spectator who wants a survivor that becomes free later:** let the ticket use epoch 0 for "never had one". `ValidateSuccession` then accepts such a ticket without a death. Decide with the client researcher whether this is automatic or by the existing respawn button.
- **NPC role:** the role is a field of the survivor and stays. After the release the camp policy uses it again. A test should prove it.
- **Addresses (N-01):** binding, actor and session IDs are GUIDs (`FoundationHostAdmission.cs`, `Reserve`), the label is the display name. Nothing in the document comes from an address. A test should search the inflated save for the address of a connected guest.

## 13. Recommended structure

```text
core/saves/            SaveContainer   bytes and checksums
                       SaveHeader      facts for the list
                       SaveConversions the chain
                       RunDocuments    the frozen files
                       RunSettings     five values, ranges, edits
                       SavedRun        header + documents + settings + run
core/session/          SessionOpening  + open from a save
                       RunPin          root and receipts of one moment
                       RunResume       the edits of 9.3
game/foundation/saves/ SaveStore       folders, sequence, retention, deletion
                       SaveService     one worker, queue, results
                       OpenRunRecord   recovery record
```

```text
Start:  res:// files -> RunDocuments -> RunSettings -> RunDefinitions.Load -> new session
Dawn:   Step -> day changed? -> RunPin -> worker: capture, encode, write -> retention -> notice
Load:   file -> container -> mark -> conversions -> RunDocuments -> Load -> RunResume -> Decode -> new session
```

**Do not build yourself:** use `System.Text.Json`, `GZipStream`, `SHA256`, `LocalFile` and `ReplayRandom`. No package is needed, so no package audit applies.

**Limits to respect** (analyzers): 500 lines per file and type, 20 methods and 15 fields per type, no partial types, named arguments, one lowercase word per feature folder, documentation on public members. `FoundationSession`, `RunCamp` and `SnapshotHistoryValidation` (345 lines) have little room. Banned: `DateTime`, `Stopwatch`, `Random.Shared`, `Task.Result`, `Task.Wait`.

### 13.1 Project constraints (from AGENTS.md)

- One phase branch and one pull request into `dev`. Workspace cleanup at the end.
- Build after each plan. The full test run comes once, at the end. After a fix only failed and affected tests run again.
- Tests must work on a fresh clone. New edge cases are Tier 1 tests with their E number in the name.
- The specification keeps history as dated amendments in section 17. Checksums are pinned again after such an edit.
- The inspection hub stays.

## 14. Plan cut

Each plan is for one fresh agent, with 2 to 4 tasks.

| Plan | Content | Main files | Needs |
|---|---|---|---|
| **C-01 Error parts** | `DefinitionFault`, `JsonFields` primitives, field paths, one broken value in each of 16 files | `core/content/JsonFields.cs`, `RunDefinitions.cs`, camp readers | - |
| **C-02 Documents** | `RunDocuments`, session keeps them, game-layer readers use one source | `core/saves`, `SessionOpening.cs`, the readers of 5.3 | C-01 |
| **C-03 Settings** | `RunSettings` with ranges, joint edits, rounding, error mapping, phase limit | `core/saves`, `RunCampDefinitions.cs` | C-02 |
| **C-04 Legacy items** | Issue 39, section 10.2 | `RunSavedLayout.cs`, `RunInventoryRules.cs`, `RunStash.cs`, `RunCampPolicy.cs`, `RoleDuty.cs` | - |
| **C-05 Player links** | Map, random join, spectator state, checks | `SessionRoster.cs`, `RunPopulation.cs`, `RunSuccession.cs`, `SnapshotPopulationValidation.cs` | - |
| **C-06 Pin and resume** | `RunPin`, player links in the document, `RunResume`, open from a save, first sequence, no needless saved layout | `SessionPersistence.cs`, `SessionOpening.cs`, `RunSnapshotCodec.cs` | C-02, C-05 |
| **C-07 Save codec** | Container, header, limits, conversions, made-up older and other-major saves | `core/saves` | C-04, C-06 |
| **C-08 Store** | Paths, sequence, retention, exit slot, deletion, reasons, recovery record | `game/foundation/saves`, `RootPlaces.cs` | C-07 |
| **C-09 Service** | Worker, queue, dawn trigger, exit save, defeat guard | `game/foundation/saves`, `FoundationCoordinator.cs` | C-08 |
| **C-10 Session values** | Timeouts, limit, autosave count from the file | `FoundationConnectionLifetime.cs:177-178`, session reader | C-02, C-11 |
| **C-11 Tables and documents** | All table edits, field documentation, mutation test, spec amendments, one hash chain | `content/config`, `docs/content/fields.md`, `specs/0.1` | C-01, C-03 |
| **C-12 Proof** | Long run with captures, file continuation, dawn through a file, killed process, addresses | tests only | C-09 |

First wave: C-01, C-04, C-05. They touch different files. C-11 blocks every other edit of tables, so nobody else edits a table.

The killed-process case (E-20) needs no game window. A small child process that writes saves in a loop and is killed by its own process ID is enough.

## 15. Pitfalls

| Pitfall | How to avoid it |
|---|---|
| Host commands ignored after a load | Start the counter at the saved sequence (9.3). Test: load, then move and attack at once |
| Survivor walks by itself after a load | Stop held movement in the resume |
| Loading works for the saving profile only | Change the host's player ID in participant, lease and deaths. Test with a second profile, and with a dead host |
| Simulation uses old values, screen shows new ones | One document source (5.3) |
| Stage interval changed in one place | Three joint edits (5.4) |
| Autosave in the player's real folder during tests | `SaveDirectory()` follows `KZ_PROFILE_ROOT` |
| Dawn save pinned too late | Pin directly after `Step` |
| Loading a dawn save saves again | Cannot happen when the trigger is a changed day and not the `Processed` list |
| Old file removed before the new one is safe | Order of section 3 |
| A later release adds a required field and old saves fail | Rule in the architecture documents, and a kept save of each released format as a test file |
| Zip bomb or huge header | Limits while inflating |
| Host path in a guest message | Guests get reason codes only |
| Two hash chains | One table plan |

## 16. Existing tests that change on purpose

| Test | Why |
|---|---|
| `SurvivorsSnapshotTests.SavedRun_VersionOne_IsRefused` (`:162`, expects 2) and the edit to `Version` 3 (`:280`) | The inner version becomes 3 |
| `CampDefinitionsTests` `:66` | Longer days, if accepted |
| `CampDefinitionsTests` `:40` | Only if `DocumentPaths` grows to 17 |
| Join tests that expect the lowest free survivor or a refusal without one | Random choice and spectator |
| `ContainerDepthTests`, `SurvivorsSnapshotTests`, `InventoryLayoutTests` (legacy cases) | A moved item loses its legacy mark |
| `data-campaign.cjs`, `data-foundation.cjs`, `data-camp.cjs`, `text-data.cjs` and their constants | Removed fields |
| `CampaignCostTests` digests, where a value is stored | New document member |

About 54 test files use the in-memory capture and restore. Keep `CaptureRunSnapshot` and `TryRestoreRunSnapshot` with their present meaning. The new load is a separate entry.

## 17. Validation architecture

| Property | Value |
|---|---|
| Framework | xUnit v3 with Shouldly, `tests/verification` |
| Quick run | the built test program with `--filter-class`, as in the Phase 8 plans |
| Full run | `tools/verification/check.cjs`, once at phase end |

| Requirement | Test | Kind | Exists |
|---|---|---|---|
| R1, E-01, E-02, E-17 | Save in a fight, at elapsed 1 s, twice in a row | Tier 1 | new |
| R2, E-04 to E-06 | Five dawns and two manual saves in a temporary folder | Tier 1 | new |
| R4, E-10 to E-13, E-18 | Store with good, empty, cut and changed files | Tier 1 | new |
| R5, E-14 to E-16 | Differential continuation (9.5) | Tier 1 | new |
| R6, E-19, E-20 | Same error twice, bytes unchanged, killed writer | Tier 1 and one child process | new |
| R7, E-21 | Load after a file edit | Tier 1 | new |
| R8, E-22 | Made-up format 0 and mark 2 | Tier 1 | new |
| R9, E-23, E-25 | Each control at both ends and one step outside | Tier 1 | new |
| R10, E-26 | One broken value per file, one missing file | Tier 1 | extend `CampDefinitionsTests` |
| R11 | Mutation test over all paths | Tier 1 | new |
| R13, R14, E-32 to E-34 | Roster under the lock | Tier 1 | new |
| R18, E-40 to E-42 | Dawn save, load, join, compare | Tier 1 | new |
| N-01 | Search the inflated save | Tier 1 | new |

Store and container tests need no Godot if `SaveStore` takes a folder path and a time as parameters, as `LocalProfileStorage` does.

## 18. Security (ASVS level 1)

| Category | Applies | Control |
|---|---|---|
| V2, V3 Authentication, sessions | no accounts | The player ID is a claim. LAN only, documented |
| V4 Access control | yes | Save, load and settings have no guest message at all. An unknown kind is refused by the present router |
| V5 Input validation | yes | Container limits, strict JSON, the restore checks, the definition readers |
| V6 Cryptography | integrity only | SHA-256 finds damage. It does not stop a host from editing its own save |

| Threat | STRIDE | Mitigation |
|---|---|---|
| Path traversal by run name or a crafted folder | Tampering | Names from GUID and number only, strict name form, refuse links as `LocalProfileStorage.Lock` does |
| Save from the internet with extreme values | Denial of service | Size and depth limits, existing counters and wave limits |
| Guest fills the player links | Denial of service | Cap of 64 |
| Host path or run secret sent to a guest | Information disclosure | Reason codes. Documents are sent, the snapshot is not |

## 19. Environment

| Need | State |
|---|---|
| .NET SDK | 10.0.404. The random contract needs runtime 10.0.15 |
| `gh` | 2.103.3 |
| Godot | Needs `KZ_GODOT` per command. Not needed for the core plans except C-02 and C-09 |
| Packages | none new |

## 20. Assumptions

| # | Assumption | If wrong |
|---|---|---|
| A1 | Encoding the largest world takes tens of milliseconds | Only the worker is busy for longer |
| A2 | The assembly carries `0.1.0` as informational version | The release text needs another source |
| A3 | Error codes for a full disk as in section 3 | The host sees the general reason |
| A4 | .NET cannot flush a folder on Linux | None, the design does not depend on it |
| A5 | The unread counts. The scan was by name and core only | The mutation test gives the true list |
| A6 | Item, order and link lists have no other order dependency | The differential test finds it |
| A7 | Issue 47 is fixed on this branch | One more line in `ValidateCounters` |

## 21. Open questions with recommendations

1. **May a day be longer than 10 minutes?** Recommendation: yes, up to 30, with an own limit for the two phases. Otherwise the shipped value sits at the end of its range and the plus button never works.
2. **Range of the percentages?** Recommendation: 25% to 300% in steps of 25. All values pass with the shipped tables, and the largest night stays near the tested world size.
3. **Remove or check the roughly 260 unread fields?** Recommendation: remove. A field that can only hold one text is no setting.
4. **Remove `presentation.json`?** Recommendation: yes, after the tests researcher confirms that the hub and the asset cases do not need it as a shipped file.
5. **Another profile loads the save. Whose survivor does the host get?** Recommendation: the survivor linked to the loading profile if it is alive and free, else the survivor the host had in the save.
6. **Is `session-save.json` frozen with the run?** Recommendation: yes, as a small 17th document, because the SPEC speaks of the autosave count "in a new run".
7. **A save of a newer game with the same mark?** Recommendation: list and refuse it with the reason "made by a newer version".
8. **Does a spectator get a freed survivor automatically?** Recommendation: by the existing respawn request, so the rule is the same as after a death.
9. **When does the recovery line go away?** Recommendation: after loading that run or after dismissing it.
10. **Night below the 90 s wave release?** Recommendation: a screen minimum of 2 minutes. No new file rule.

## Sources

- Code of this branch, files and lines as cited (HIGH)
- `09-SPEC.md`, `09-CONTEXT.md`, `specs/0.1/initial-spec.md` sections 5.6, 11, 12, 17.10 to 17.12 (HIGH)
- `docs/architecture/decisions/0003-state-and-engine.md`, `08-03-SUMMARY.md` (HIGH)
- GitHub issues 39, 46, 47 (HIGH)
- Node measurements of synthetic rows and of the real configuration files (MEDIUM)
- .NET file behavior from training knowledge (LOW, marked `[ASSUMED]`)

**Valid until:** the next merge that touches `core/snapshot`, `core/session` or `content/config`.
