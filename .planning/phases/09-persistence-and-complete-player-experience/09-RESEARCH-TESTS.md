# Phase 9 research: tests, proof, content chain and documents

**Researched:** 2026-12-29, branch `feature/09-persistence-and-complete-player-experience` at `3f8e155d`, on top of `dev` `1b3b3f0e`
**Domain:** proof of saves, sessions, settings and screens with the project's own runner
**Confidence:** HIGH for files, counts and rules read in this session; MEDIUM for time estimates; LOW where a line says `[ASSUMED]`

What I ran: read-only commands and small Node scripts (catalog load, selection simulation, literal scan, field scan). I built nothing, ran no test and opened no game window.

Path short forms: `G/` = `src/godot-game/`, `C/` = `src/godot-game/game/content/`, `F/` = `src/godot-game/game/foundation/`, `T/` = `src/godot-game/tools/`, `V/` = `src/godot-game/tests/verification/`, `S/` = `src/godot-game/tests/scenarios/`, `P4/`, `P8/`, `P9/` = the phase folders under `.planning/phases/`.

<user_constraints>
## User Constraints (from CONTEXT.md)

Copied from `P9/09-CONTEXT.md`. Only long dashes were replaced. The original file wins.

### Locked Decisions

**Run settings screen**

- **D-01:** Show the zombie wave counts as two controls: one percentage for the regular night waves and one for the retaliation waves. Each percentage scales that count in every stage of `zombie-progression.json`. The per-stage numbers stay file-only. This replaces "regular and retaliation wave counts" as separate numbers in SPEC requirement 9; amend that sentence with the other document edits of requirement 27. The scaled counts must pass the same checks as the file fields (requirement 10), and an error names the screen control with its value and reason.
- **D-02:** Each value row is a stepper: minus and plus buttons and a number field that also accepts typing. Show the allowed range beside the value.
- **D-03:** Show the day length and night length in minutes, changed in half-minute steps. The run stores seconds, as `time.json` does.
- **D-04:** Mark a changed row and show its file value beside it (for example "default 2"). One "Reset to defaults" button restores every row to the file values.

**Save rules**

- **D-05:** The exit save is kept apart from the autosaves. Each run has one exit save slot, and the next exit of that run replaces it. The keep-three rule counts dawn autosaves only. `session-save.json` lists "normal-host-exit" under the autosave triggers today; change the file and its field documentation to this rule. Replace the old exit save only after the new one is fully written, as edge criterion E-04 demands for autosaves.
- **D-06:** Every older save stays loadable. A new save format adds parameters to the old one and the loader fills them when it converts an older save. No breaking change is planned. A change that would stop older saves from loading needs the creator's approval before it is planned; ask first. The save carries the compatibility mark that requirement 8 needs, and it keeps one value until the creator approves a break. The refusal path for another major release is built and tested with a made-up test save only. **Reversibility:** one-way: every save written by a released build must keep loading; undoing this needs a creator-approved break and leaves players' saves unusable.
- **D-07:** Loading an older save of a run and playing on keeps the newer saves of that run. The run stays one entry in the list. New saves continue the run's numbering after the highest existing save, and the keep-three rule goes on by that numbering (edge criterion E-06).
- **D-08:** A defeat writes no save, and leaving the defeat screen writes no exit save. The Load list keeps the run's earlier saves, so the host can return to a point before the defeat. The result shown for a save is therefore "in progress" or "victory".

**Load list and save feedback**

- **D-09:** The Load screen has two panes: the runs on the left, newest first, and the saves of the selected run on the right, newest first. Each save row shows the six facts of requirement 4.
- **D-10:** The save pane has "Load solo" and "Load hosted". Both open the run settings screen with the stored values locked and one Start button. This is the same path as a new run, and a hosted session becomes visible on the LAN only at Start.
- **D-11:** The host sees a short notice in a HUD corner: "Saving…", then "Saved" or "Autosaved" for a few seconds. A failure notice stays until the host dismisses it and names the reason. Guests see no save notice.
- **D-12:** The default run name is "<profile name>'s camp". A save is labelled by its kind and day, for example "Autosave · Day 4", "Manual save · Day 4 night" and "Exit save · Day 5", with the save date and time beside it.

**Join and reconnect feedback**

- **D-13:** Between Join and control, the joiner sees a full loading screen with the session name, a status line ("Connecting", "Receiving the world", "Ready") and Cancel. The world appears only when control or the spectator view is granted.
- **D-14:** On entry the player gets a notice for a few seconds that names the place: "You are back as <name>", "You now control <name>" with the reason when the old survivor is dead or taken, or "No free survivor - you are spectating".
- **D-15:** Every player in the session sees a short notice when someone joins, leaves or loses the connection: "<name> joined", "<name> left", "<name> lost connection". The survivor's name label follows its controller.
- **D-16:** After a run that did not end normally, the main menu shows one line at the next start: the run name, that it did not end normally, and a button that loads its last successful save through the locked settings screen (D-10). The line needs a record that a run was open and was not closed by Leave or Quit. A run with no save shows no line (edge criterion E-36).

### Claude's Discretion

- The allowed range and step of the two wave percentages (D-01), and how a scaled count is rounded. Keep a count of at least one where the file has one.
- The exact wording of all notices, labels and the recovery line, within the catalog rules of requirement 24, and how long a notice stays.
- Placement, sizes and visual treatment of the run settings screen, the two Load panes, the loading screen and the notices, in the style of the existing menus.
- The order of the main menu entries, the layout of a configuration error with its four parts, the look of a damaged or incompatible save row, and the delete confirmation.
- Whether the recovery line (D-16) disappears after the run is loaded once or after the host dismisses it.

### Deferred Ideas (OUT OF SCOPE)

None. The SPEC boundaries also exclude: listening verdicts, interface scale, window mode and resolution settings, applying edited files to saved runs, a waiting lobby, Load from the in-run menu, a time limit for the save pause, saves across major releases, real Windows and Linux LAN, four-player window tests (Phase 11), inventory filtering (Phase 12).
</user_constraints>

<phase_requirements>
## Phase Requirements

| ID | Description | Proof in this document |
| --- | --- | --- |
| WORLD-04 | Dawn events once, also across save, load and late join | C-28, E-40 to E-42 |
| WORLD-06 | Own cameras, shared explored map | C-29, E-43, E-44 |
| WORLD-07 | Play goes on in menus, saves and the victory card | C-30, E-45 |
| SESSION-01 | LAN list and manual address with facts | C-19, C-20, E-27 to E-31 |
| SESSION-02, -03 | Late join, no new survivors or supplies, coherent state first | C-21, C-22, C-27, E-32, E-39 |
| SESSION-04 | Host-only save, load, settings | C-25, E-35 |
| SESSION-05 | Leave and reconnect | C-23, C-24, E-33, E-34 |
| SESSION-06 | Host exit and host loss | C-26, E-36 to E-38 |
| SAVE-01, -02 | Manual, dawn, exit saves; runs and retention | C-01, C-02, C-04 to C-06, E-01 to E-13 |
| SAVE-03 | Coherent state | C-07, C-08, E-14 to E-17 |
| SAVE-04, -05 | Failures keep old saves; exit choices | C-03, C-09, E-07, E-08, E-18 to E-20 |
| SAVE-06 to -08 | Configuration at start; old layouts | C-10 to C-12, E-21, E-22 |
| DATA-01 to -03 | Complete, documented, checked configuration | C-13 to C-18, E-23 to E-26 |
| DATA-04, UX-04 | Own preferences and bindings | C-33, E-50 |
| UX-01, -02, -05 | Screens and panel rules | C-31, C-32, E-46 to E-49 |
| UX-03 | Spectators see permitted facts only | C-22, C-29 |
| UX-06 | Warnings with muted sound | C-35, E-53 |
| UX-07 | English catalog, longer texts | C-34, E-51, E-52 |
| ASSET-04 | 29 handoff rows | C-36, section 4 |
</phase_requirements>

## 0. Read this first

1. **Every existing game test starts a run with one press on `Menu/Start` or `Menu/Host`.** Requirement 9 puts a screen between. About 20 call sites in 10 drivers break on the day that screen lands (2.3). One early plan must give all drivers one shared "start a run" step.
2. **A loaded run cannot be stepped by a test today.** `fixture-step` returns false when the run has no fixture name (`F/session/FoundationFixtureEntry.cs:63-66`), and an ordinary or loaded run has none. Without a new debug seam, a dawn after a load costs 15 real minutes. See 3.6.
3. **`edge-check.cjs 09` cannot pass with the present SPEC table.** The tool wants rows `| E001 | ... | ... | resolved |`; the table in `09-SPEC.md` has the category first and no `E###` column. See 1.2.
4. **The texts in `en.json` are generated.** `T/asset-pipeline/cases/text-data.cjs` holds the source texts (`catalogRows()`, `author()` l.264). About 215 texts now in C# and 24 texts in two scenes must move there. See 5.1.
5. **About a fifth of the documented gameplay fields are not read.** 230 of 1,113 distinct field paths in the 16 loaded files have a name that no string literal in `core/` contains. See 5.2.
6. **Most configuration errors name no value and no reason.** `JsonFields` throws the bare field name (`G/core/content/JsonFields.cs`, `Invalid(field)`). Requirement 10 needs all four parts for all 16 files.
7. **The specification contradicts D-05 and D-08 in 11.1 too**, not only in 11.2. `session-save.json` also has a whole `hostSettings` block with the old recalculation rules. See 8.
8. **The SPEC and the UI contract disagree about retaliation.** R25, E-53 and C-35 name four warnings. Section 17.7 and A-46 say that retaliation has no warning, and `09-UI-SPEC.md` (UA-20) follows them with three. A locked criterion cannot be dropped by a test author. See Q12.
9. **The phase-end set has 178 existing rows plus 47 new ones.** One full pass is about 4 to 4.5 hours, two thirds of it with game windows. Look at real pictures before it, and after it rerun only failed and affected rows (section 9).

## Summary

Prove as much as possible in Tier 1, in memory and with a temporary folder. The snapshot, the wave and loot continuation, retention, list order, refusals and frozen configuration need no game process. Then use a small number of headless game runs for what only a process can show: a kill during a save, a real failure of the disk, two clocks, a reconnect, a host loss. Use windows only for what a player sees: layout, clipping, focus, mouse and the few new screens.

The expensive parts are not the new cases. They are the settings screen that touches every driver, the content chain with its checksums (about 22 minutes each time it runs), the 29 inspection hub rows (about 40 minutes of window time) and each repetition of the full pass.

**Primary recommendation:** build one shared start-a-run helper and four debug seams first, prove all 53 edges in Tier 1, add 11 headless rows, 7 window rows and 29 hub rows, run the content chain at most twice, and do one full pass at the end.

## Architectural Responsibility Map

The game has no web tiers. The map uses the project's own ones.

| Capability | Primary tier | Secondary tier | Rationale |
| --- | --- | --- | --- |
| Save content, conversion, refusal | Core (`G/core/snapshot`, new save types) | none | Pure bytes in, state out. Provable in Tier 1 |
| Save folder, retention, atomic write | Client storage (`F/`, `LocalFile`) | Core for the order rule | Disk faults need a temporary folder, not a game |
| Frozen configuration | Core (`RunDefinitions.Load(read)`) | none | The reader takes a delegate, so a test passes bytes |
| Settings screen, Load panes, notices | Client views | Client model types | Model rules in Tier 1, layout in one window walk |
| Join, reconnect, refusal | Host authority and protocol | Client views | Tier 1 with the test connection, then headless LAN |
| Warnings, clipping, focus | Client views | none | Only a drawn frame proves them |
| Documents and checksums | Tools | none | Node checks |

## 1. How to add a test today

### 1.1 The four kinds

| Kind | Files to touch | Rules | Time cost |
| --- | --- | --- | --- |
| Unit test | One class in `V/`, `[Trait("Tier", "1")]`, XML summary, ASCII method names. A client file with Godot types needs `Compile Remove` in the test project | No catalog row; `basic.pure` runs all | Build 1 to 2 min, one class in seconds. Adds to `basic.pure` for ever: 256.6 s of a 360 s limit |
| Headless case | Driver in `S/`, row in `T/game-tests/catalog.json` (`tier` 2, `group`, `runGroup`, `order`, `freshProcessReason`), group names in the two lists at the top of the file, a self-test in `S/*.test.cjs` named in `repositoryControls` (`T/game-tests/basic.cjs:20-33`), a section in `P9/09-SCENARIOS.md` | Driver exports `open`, `cases`, `reset`, `close`, `budgetMs`, `endFiles` | 72 to 78 s fixed per `check.cjs` call, then 15 to 60 s per case |
| Headless LAN case | As above, own run group, `roles` host and three guests | Four peers for headless LAN stay the rule (`docs/workflow/local-testing.md:7`) | Launch of four peers about 10 s, then 20 to 90 s |
| Window case | As above, `tier` 3, `needsGameWindow: true`, `freshProcessReason`; needs a clean review file and a clean tree | Host and one guest; the four-player form is a planned `<id>.four-player` row with owner 11 | 60 to 90 s per row plus about 96 s setup per group |

More rules that cost time when missed:

- Default group limit 20 minutes, `budgetMs` at most 60 minutes (`T/game-tests/scenario-group.cjs:14`: `const maximumBudgetMs = 60 * 60_000;`), and 5 minutes margin. Set each allowance to at least 1.4 times the slowest measured pass.
- `sourceIds` may name the planned release rows (A-28, A-39, A-40 to A-46). Those 15 release rows of owner 9 stay `planned`.
- A row may not be Critical unless it is in `criticalSmoke`. Keep the smoke set as it is.
- A helper class in `V/` without a trait selects all six verification groups, `verification.rules` (about 80 minutes) included. Put helpers inside a class file that has the trait. The same happens when the test project file changes. Batch all `Compile Remove` lines into one plan.
- Impact tags: new files under `core/`, `game/foundation/` and `tests/scenarios/` are already covered. A simulation with a new driver file gave no `SELECTION_UNKNOWN_IMPACT`. Add a tag `persistence` with these folders plus `tools/lan-checks/`, `content/config/` and `content/text/`.

### 1.2 Edges

`T/game-tests/edge-check.cjs` reads `## Edge Coverage` with this pattern `[VERIFIED: src/godot-game/tools/game-tests/edge-check.cjs:12-29]`:

```js
const row = /^\| (E\d{3,}) \| [^|]+ \| [^|]+ \| ([^|]+) \|/.exec(line);
assert.ok(['resolved', 'deferred'].includes(disposition.trim()), 'EDGE_SPEC_DISPOSITION ' + id);
```

It then wants exactly one Tier-1 method per resolved edge, named `Phase09_E001_Description`. The present table fails with `EDGE_SPEC_EMPTY`.

**Do this in the documents plan:** put a second table into the same section with the columns `Edge | Category | Requirement | Status | Criterion`, rows `E001` to `E053`, status `resolved`. `E-20` becomes `E020`. Keep the present table with the dismissed rows. The tool is in no catalog row; run it by hand after the last code plan: `node src/godot-game/tools/game-tests/edge-check.cjs 09`.

### 1.3 Must-not criteria

Follow `S/campaign-prohibitions.cjs`: a judge function, a `.test.cjs` file, and one `<rule>.good.json` and `<rule>.bad.json` each. Then call the same judge on the live rows.

| Rule | Judge | Live use |
| --- | --- | --- |
| N-01 | Scans all string values of a save for IPv4, IPv6, `host:port` and the names `address`, `endpoint`, `remote` | Every save the LAN rows write. The peers join `127.0.0.1`, so the judge must not except loopback |
| N-02 | Scans every text a guest shows (notices, errors, loading screen, list rows) for drive letters, `\\`, `/home/`, `user://`, `res://` and the run folder of the host | Every frame record of every guest |

## 2. Cheapest honest proof

### 2.1 Proposed new rows

| Id | What one run proves |
| --- | --- |
| `persistence.headless.saves` | Manual save with the clock running, two saves in a row, refusal while saving, autosaves over five dawns, notices |
| `persistence.headless.exit` | Exit save, folder fault, Retry twice, Return, Leave without saving, window close, defeat writes nothing |
| `persistence.headless.battle` | Save in a fight, play on, load, play the same span, compare |
| `persistence.headless.settings` | Settings screen model and native wiring, start night 4, locked on load, edited files, one broken file on screen |
| `persistence.headless.killed` | Kill during a save twice, restart, list, recovery line, loaded run |
| `persistence.headless.list` | Prepared saves: good, damaged, empty, unknown definition, other major release, same names; delete; Load from the defeat screen |
| `persistence.headless.lan.host` | Guest requests rejected, save while a guest plays, guest actions still work, N-02 |
| `persistence.headless.lan.join` | Late join counts and clock, two at once, full, spectator, explored spans, join in the dawn step, notices |
| `persistence.headless.lan.return` | Leave and return three times, survivor dead, survivor taken, return after save and load |
| `persistence.headless.lan.loss` | Dawn save, host killed, one message, a peer still joining, host restarts, loads hosted, guests return |
| `persistence.headless.lan.compatibility` | Peers from a second project copy with changed content: list reason, manual address, no control |
| `persistence.solo.screens` (window) | Settings screen and Load panes by mouse and keyboard, save notices, delete confirmation, Escape order |
| `persistence.solo.play-on` (window) | Clock and damage behind each open surface, clicks on each panel, victory card |
| `persistence.solo.surfaces` (window) | Walk over all 13.1 surfaces, 1280x720, longer texts |
| `persistence.solo.surfaces-large` (window) | The same walk, 1920x1080, longer texts |
| `persistence.lan.join` (window) | List row facts, refusal reason, loading screen with Cancel, entry and session notices, name label |
| `persistence.lan.return` (window) | Leave, return, "You are back as", spectator notice |
| `persistence.lan.loss` (window) | Muted sound and open inventory on the guest: damage, night, lost connection, and retaliation if Q12 keeps it |

Plus three planned `persistence.lan.*.four-player` rows with owner 11.

### 2.2 The 37 criteria

The order is the order in `09-SPEC.md`. T1 = unit test, H = headless solo, L = headless LAN, W = window. "New" names a row of 2.1 without its prefix.

| # | Criterion (short) | Tier | Case | Must assert |
| --- | --- | --- | --- | --- |
| C-01 | Save in the menu, clock runs | T1, L | new `lan.host` | Elapsed of host and guest grows between press and "Saved"; the new file loads |
| C-02 | One autosave per dawn, newest three stay | T1, H | new `saves` | After five dawns three autosave files with the three highest numbers; all manual files still there |
| C-03 | Leave and Quit save first, three choices | T1, H | new `exit` | With the fault each choice does its one thing; without it a file exists before the menu shows |
| C-04 | Load list facts, main menu and defeat | T1, H, W | new `list`, `solo.screens` | Six facts per row as catalog text |
| C-05 | Any compatible save loads solo and hosted | H, L | new `battle` (solo), `lan.loss` (hosted) | Same saved elapsed and survivors in both |
| C-06 | Delete one save or a run after a question | T1, H | new `list` | File set before, after No, after Yes |
| C-07 | Mid-battle state equal after load | T1, H | new `CampaignCoherence` cases plus `battle` | Capture of the loaded run equals the saved bytes |
| C-08 | Same next loot and wave | T1, H | extend `Phase08_E155_RestoredRun_EqualsTheControl` through a file | Same generated items, wave stage, count and spawn order |
| C-09 | Truncated, unknown, half-written | T1, H | `SaveFileTests`, `list`, `killed` | Reason text; SHA-256 of all other files unchanged |
| C-10 | Frozen configuration | T1, H | `FrozenConfigurationTests`, `settings` | Saved run keeps the old number after the edit, a new run has the new one |
| C-11 | Older format loads, old layout can be emptied | T1 | `SaveConversionTests` | Item leaves the layout by the present rules; source file bytes unchanged |
| C-12 | Other major release refused | T1, H | `list` | Row says incompatible, Load is disabled, bytes unchanged |
| C-13 | Start and Host open the screen | H, W | `settings`, `solo.screens` | No run exists before Start; values equal the files |
| C-14 | Start night 4 | T1, H | `settings` | No regular wave in nights 1 to 3, first one in night 4 |
| C-15 | Locked list on load | T1, H | `settings` | Stored values shown, every control disabled |
| C-16 | One broken value per file | T1 for all 16, H for one | `ConfigurationErrorTests`, `settings` | File, field, value, reason; no run. One native case proves the way to the screen |
| C-17 | Unread or undocumented field fails | T1 | `ConfigurationFieldTests` (5.2) | List of unread paths is empty |
| C-18 | Session values come from the file | T1 | `SessionSettingsTests` | Changed bytes give another timeout, limit and autosave count; four stays the upper limit |
| C-19 | LAN row facts | T1, L, W | `lan.join` both | Five facts, count changes after a join |
| C-20 | Incompatible session, both ways | T1, L | `lan.compatibility` | Reason; join by list disabled, by address refused |
| C-21 | Late join changes no count | L | `lan.join` | Survivors, money, food, arrows equal; host elapsed grows |
| C-22 | No free survivor: spectator | T1, L | `lan.join` | No lease, spectator view, Respawn state |
| C-23 | Same survivor and items | T1, L | `lan.return`, `lan.loss` | Same survivor ID and item IDs, also after save and load |
| C-24 | Dead or controlled survivor | T1, L | `lan.return` | Other survivor or spectator; one lease per survivor |
| C-25 | Guest save, load, settings rejected | T1, L | `lan.host` | Each kind rejected, folder listing unchanged, a camp action accepted |
| C-26 | Host killed | L, W | `lan.loss` both | Real kill; message, menu, host restarts and loads the dawn save |
| C-27 | Other content identity refused | T1, L | `lan.compatibility` | Reason before any lease or snapshot |
| C-28 | Dawn save, load, join at next dawn | T1, L | `DawnOnceTests`, `lan.join` | Plants, wildlife and wave schedule equal to the uninterrupted control |
| C-29 | Explored spans equal, nothing hidden | T1, L | `lan.join`; privacy judge of Phase 8 | Equal spans for host, loaded run, late joiner; no unknown portal or zombie in any guest record |
| C-30 | Clock and damage behind open surfaces | H, W | `play-on` | For each of five surfaces elapsed and health change |
| C-31 | Panel clicks, Escape | T1, W | `RunMenuModelTests`, `MenuKeyTests`, `play-on`, `screens` | World revision without own command; one panel per Escape |
| C-32 | Every 13.1 surface at both sizes | W | `surfaces`, `surfaces-large` | Named facts per surface, no clipped, overlapping or escaping control |
| C-33 | Two profiles keep preferences | T1, H | `SoundSettingsTests`, `ControlSettingsTests`, `list` | Files of both profiles byte-equal after a load and a join; Reset gives all defaults |
| C-34 | No literal outside, no clipped text | node test, W | 5.1; both `surfaces` rows | Empty finding list; `clipped` false for each text |
| C-35 | Four warnings, muted, inventory open | T1, W | `lan.loss` (window) | Each warning of the decided list visible with master 0 (four in the SPEC, three in the UI contract, Q12) |
| C-36 | Handoff rows | W | section 4 | 29 rows pass |
| C-37 | Documents | node, verification docs | section 8 | Checks pass; no file still demands an interface scale |

### 2.3 The 53 edges and existing drivers

All 53 get one Tier-1 method. Only these also need a game:

| Edges | Extra proof |
| --- | --- |
| E-03, E-04, E-07, E-08 | `saves`, `exit` |
| E-10, E-15, E-30, E-52 | One window row must show a non-Latin name as real letters. Issue #51 says the HUD shows boxes today. A text comparison passes while the player sees boxes, so test the font (`font.HasChar`) and look at the picture |
| E-20 | `killed`, with a real process kill |
| E-27, E-28, E-31, E-32, E-34 | `lan.join`, `lan.return` |
| E-36 to E-38, E-42 | `lan.loss`, `lan.join` |
| E-45, E-49, E-53 | `lan.host`, `surfaces`, `lan.loss` |

Useful present tests: `V/CampaignCoherenceTests.cs`, `V/CampCoherenceTests.cs`, `V/SurvivorsSnapshotTests.cs`, `V/RestoreAtomicityTests.cs`, `V/FoundationLanServicesTests.cs`, `V/FoundationLanAdmissionTests.cs`, `V/MenuKeyTests.cs`, `V/RunMenuModelTests.cs`.

Present checks that Phase 9 changes. Plan each on purpose; never relax one silently:

| Place | Why |
| --- | --- |
| `SavedRun_VersionOne_IsRefused` (`V/SurvivorsSnapshotTests.cs:162`) | Snapshot version 1 was never written to disk, so refusing it does not break D-06. Keep it, and say so in its summary |
| `Coherence_ChangedConfiguration_KeepsAcceptedTerms`, `Coherence_ChangedLimits_ReconcileOnNextStep`, `Coherence_LayoutOrIntervalChange_RejectsWhole` (`V/CampCoherenceTests.cs:389, 411, 479`), `ChangedTables_KeepWaitingWaves` (`V/CampaignCoherenceTests.cs:455`) | They prove 11.2 recalculation. Frozen configuration makes the path unreachable for players. Keep them: conversion of older saves still uses it |
| `RunMenuCopy_EveryPageAndRole_SaysWhatIsLost` (`V/RunMenuModelTests.cs:268-278`) | Expects "progress is lost" for a solo leave. Exit saves make that false |
| `menu-navigation.cjs`, `navigation.test.cjs`, `basic.headless` | Fixed order of nine menu controls and fixed texts. The UI contract gives the main menu six buttons in two columns (New solo run, New hosted run, Load game, Join LAN, Settings, Quit); Sound and Controls move behind Settings |
| `T/gameplay-checks/run-menu.cjs` | Leave and Quit now save first. The Save entry changes the number of Up presses |
| `S/survivors-packaged.cjs` | Its probe presses Start in its first frame |
| `network.lifecycle` | `FRESH_REPLACEMENT_ACTOR` compares `ActorId`, a new GUID per join (`F/session/FoundationCoordinator.cs:85`), not the survivor. It can stay |

Call sites of the start step: `T/lan-checks/network.cjs` (6), `T/lan-checks/scenarios.cjs`, `T/lan-checks/terminal-fixture.cjs`, `T/game-tests/headless.cjs` (2), `T/gameplay-checks/rendered.cjs`, `S/survivors-headless.cjs:102`, `S/camp-headless.cjs:277`, `S/survivors-rendered.cjs`, `S/camp-solo.cjs`, the packaged probe. The driver self-tests name the control too.

### 2.4 What needs a packaged or a second copy

| Need | How |
| --- | --- |
| Edited files, expanded texts, other content identity | The private copy that `prepareProject` makes under the run folder. No export needed |
| Release build writes saves without debug switches | Extend `survivors.packaged` by one step: leave, find one exit save under the private `APPDATA`, load it. About 10 to 20 s more in a row of 150 to 204 s |
| Everything else | The debug build |

## 3. Isolation, faults and copies

### 3.1 Own save folder

`F/RootPlaces.cs:12-20` `[VERIFIED: src/godot-game/game/foundation/RootPlaces.cs:12-20]`:

```csharp
string directory = Path.Combine(path1: OS.GetUserDataDir(), path2: "profiles");
directory = System.Environment.GetEnvironmentVariable(variable: "KZ_PROFILE_ROOT") ?? directory;
```

The second line is inside `#if DEBUG`. `T/lan-checks/network.cjs` also gives each process its own `APPDATA`, `LOCALAPPDATA` and `XDG_*` folders, so `user://` is private already.

Put the save folder into `RootPlaces` as well, with a debug switch `KZ_SAVE_ROOT` (new name, `[ASSUMED]`). A restart test needs the switch: `launch` creates `<role>/userdata` with `fs.mkdirSync` and fails when the role folder exists. So a restarted host uses a new role name and passes the old profile root and save root. `launch` already has `retainedRoot` for profiles; add the same for saves.

**Danger:** a driver that sets no save root would write into the real user folder of the PC. `launch` must always set it, and `gameplay-checks/rendered.cjs`, `headless.cjs` and the inspection drivers start games without `launch`. Add a self-test: no driver starts the game without a private user folder.

### 3.2 Edited configuration

`RootResources.Load` reads the files from `res://` when a run starts (`F/RootResources.cs`), and headless drivers run from the copy `<run>/imported-game`. So a test can write `imported-game/content/config/time.json` between two runs of one process. Restore the file in `reset`.

For the 16 broken values use Tier 1: `RunDefinitions.Load(read)` takes a delegate. The 16 files `[VERIFIED: src/godot-game/core/content/RunDefinitions.cs:131-146]`: `inventory`, `survivors`, `items`, `run`, `combat`, `food-wildlife`, `time`, `jobs`, `map-sites`, `structures`, `towers`, `buildings`, `zombies`, `zombie-loot`, `portals-assaults`, `zombie-progression`.

### 3.3 Folder that cannot be written

Use a plain file in the place of the folder. I tried it on this PC with .NET Framework through PowerShell:

| Fault | Result |
| --- | --- |
| Save folder replaced by a file, then write | `DirectoryNotFoundException` |
| Same, then create the folder | `IOException` |
| Folder with the read-only mark | The write **succeeds**. This method proves nothing on Windows |

Both errors are `IOException` types. That .NET 10 gives the same ones is `[ASSUMED]`; the game must catch `IOException` and `UnauthorizedAccessException` anyway. The method needs no rights and works on Linux too, also for root, where `chmod` does not.

Steps for `exit`: rename `saves` to `saves.kept`, write a file named `saves`, Leave, Retry (fails again), Return, Leave, then swap back and Retry (works). At the end compare the hashes of the kept files. In Tier 1 use the `publish` delegate of `LocalFile.Replace(path, bytes, publish)`.

### 3.4 Kill during a save (E-20)

`LocalFile.Replace` writes `<name>.<guid>.tmp` in the same folder, flushes, then moves it. A kill leaves at most that file. Without a hold the kill almost never lands inside the write, and a test that kills "around" a save proves nothing.

Seam: a debug switch that stops the writer at a named point until a file appears. Two points are enough: half of the bytes written, and all bytes written but not moved. The driver waits for the `.tmp` file, calls `terminateExpected` from `T/lan-checks/terminal.cjs`, and starts a new process on the same save root. Assert: equal hashes of all earlier saves, no list row for the `.tmp`, the recovery line names the run, and an earlier save loads. The Tier-1 method `Phase09_E020_...` lays the same leftover files by hand.

If the save is written on another thread, the hold must stop only that thread. Then `saves` can also hold it to prove E-03 without a race.

### 3.5 Second content identity

`network.cjs` starts a peer from `context.project`. Make a second imported copy, change one gameplay value, and pass it as the project of one guest. A second import costs about 20 to 30 s `[ASSUMED]`; try to copy the first imported folder instead. The present mark is a constant text (`F/network/FoundationProtocol.cs:19-20`, `Content`), so it does not see a changed file. For E-39 the protocol, release and content parts each need a Tier-1 case.

Note: with a frozen configuration sent by the host, a different balance file on a guest is no conflict. The core research must say what the identity covers. The test must change something inside it, for example the map or the item list.

### 3.6 Debug seams the plans must add

| Seam | Used by |
| --- | --- |
| `fixture-step` for any debug run in an owned observation folder, not only for a fixture | Every dawn after a load. Highest value |
| `KZ_SAVE_ROOT` and a retained save root in `launch` | All persistence rows |
| Hold of the save write at two points | `killed`, `saves` |
| Text into a named text field (only `Browser/Address` can be set now) | Settings screen, headless |
| Frame record fields: open screen, save notice, list rows, settings rows, session notices, survivor ID of each player | All rows |
| `RunSettings`, `LoadScreen`, `LoadingScreen` and notice layers in the lists of `FoundationDrawObserver` (`_controlPaths` and the layer list) and in `textLayers` (`S/survivors-rendered.cjs:89`) | Clipping judges. A layer that is missing in the lists passes unseen |

Do not weaken a rule for tests: all seams stay inside `#if DEBUG`.

A cheap trick for five dawns: the host can set day and night length on the settings screen. With short lengths five dawns are a few steps, and the row proves the setting too. The UI contract gives a day of 1 to 10 minutes and a night of 1.5 to 10 minutes. Five dawns at the lowest values are 12.5 minutes of game time, so about five steps of 180 s.

## 4. Handoff rows of Phase 9

29 rows, all `planned`, owner 9, tier 3, group `asset-pipeline.G1-hub`, no driver. Requirement ASSET-04.

| Rows | Count | How to reach the state |
| --- | ---: | --- |
| `UIH.UI-TEXT-STATUS`: empty, loading, error, populated, partial, overflow, zero-one-many | 7 | One choice in the `State` list of the data page (`game/inspection/data/DataTextPane.cs`) with an expected text |
| `UIH.DATA-TEXT-INSPECTOR`: the same seven and long-text | 8 | Same page, other definition |
| `UIH.AUDIO-AUDITION`: empty, loading, error, partial, overflow, zero-one-many, long-text | 7 | Audio page: search an unknown ID, Recheck, a removed bank file that `cleanup` restores |
| `heldout.H19`, `H20`, `H22`, `H23`, `H24`, `H25`, `H26` | 7 | Own steps in `P4/04-SCENARIOS.md` |

**Activation:** one entry `[9, {group: 'persistence.inspection', driver: 'src/godot-game/tests/scenarios/persistence-inspection.cjs', tags, inputs}]` in `handoffActivations` (`T/game-tests/catalog.cjs:319`), a copy of entry 8. Do not set `phaseEnd: true`; entry 6 has it, and it forces 18 rows on every later phase. Update `HandoffActivation_OtherOwners_KeepTheirRowsAndGroups` in `catalog.test.cjs`: owner 9 leaves the planned list.

**Time:** Phase 8 needed 832 to 870 s for 11 rows, Phase 7 584 s for 6 rows. For 29 rows expect 30 to 45 minutes `[ASSUMED]`. With 1.4 times allowances the group is close to the 60 minute limit. Split it in two: 15 text and data rows, 14 audio and held-out rows. Setup then runs twice, about 96 s more.

**Points to settle:**

- H19 names UI-scale endpoints. The game gets no scale setting, but the hub has scale samples. Prove the samples and record that this says nothing about the game.
- 1920x1080 samples are looked at inside the 1280x720 hub (`P4/04-UI-SPEC.md:212`).
- No row needs a verdict by ear. Listening is Phase 10.
- This work depends on no game code of Phase 9. It can be built first, in parallel with the core plans. It must run again when `content/` changes after it.

## 5. Text and configuration tests

### 5.1 No player text outside the catalog (R24)

Present state, from a quick heuristic scan of `F/` and `core/` (sentence-like string literals):

| Where | Count |
| --- | ---: |
| All findings | 237 in 38 files |
| Of these debug, fixture or developer text | about 20 |
| `F/controls/ControlCopy.cs` | 27 |
| `F/menu/RunMenuCopy.cs` | 25 |
| `F/inventory/*` | about 80 |
| `F/hud/*` | about 35 |
| `F/FoundationCopy.cs`, `FoundationRoot.cs`, `F/session/*`, rest of `F/menu/*` | about 50 |
| `text = "..."` in `Foundation.tscn` and `FoundationWorld.tscn` | 24 not empty |

The counts are a lower bound: single words such as "On" and texts built with `$"..."` can be missed.

**Recommended test:** a Node test, not a new analyzer. A change under `tools/code-rules/` selects `verification.rules` (about 80 minutes). The Node test runs in `basic.repository` in under a second.

1. Read the string literals of `F/`, `core/` and the scenes, without comments, without `#if DEBUG` files in `automation/`.
2. Report a literal with a word of small letters after a capital or with two words, and any literal assigned to `Text`, `TooltipText`, `PlaceholderText` or passed to a label helper.
3. Compare with an allow list: file, exact text, reason. Allowed kinds: error codes in capitals, node names, developer diagnostics, the game title.
4. Fail for an unlisted literal and for an allow entry without a match.
5. A bad sample in the test proves that the scan finds a literal.

Add a Tier-1 test for the other side: every ID the code asks for exists in `en.json` and `expanded.json` (E-51). `FoundationCampCopy.RequiredIds` does this for camp texts now; `V/CampCopyTests.cs` pins the counts 339 and 257, which change with new `camp.` rows.

**Names of the new rows:** `09-UI-SPEC.md` fixes the keys (`menu.`, `lan.`, `join.`, `run-settings.`, `load.`, `config.`, `hud.`, `inventory.`, `spectator.`, `controls.`). It appeared while I wrote this document. The older fixture rows in `en.json` (718 rows in all), such as `save.failure`, `save.end-unsaved` and `session.save-end`, stay for the hub samples. The game must not use them, and the test for used IDs should allow them by name.

### 5.2 Every field read and documented (R11)

| File group | Result of a quick scan |
| --- | --- |
| 16 loaded files | 1,113 distinct paths (array indexes merged). 230 have a name that no string literal in `core/` contains |
| Worst | `jobs.json` 61, `map-sites.json` 45, `structures.json` 34, `inventory.json` 33, `survivors.json` 17, `combat.json` 11, `run.json` 10 |
| Clean | `buildings`, `portals-assaults`, `time`, `zombie-progression` |
| `session-save.json`, `presentation.json` | Not read by the game |
| `local-preferences.json` | Only the sound part (`F/sound/SoundVolumes.cs:18`) |

The real number is higher, because a name that is read in one file hides the same name in another. Most findings are policy texts, for example `/hauling/returnWhenNoFit` or `/repair/priceFormula`.

**Recommended test:** record what the loader touches. Give the JSON helpers an optional recorder of read paths, load the packaged files once in Tier 1, and compare with all paths of the files. A container counts as read when all its children are. Print the missing paths in the failure. The scan by names can serve as a first work list only.

**Three honest ways to clear a finding:** use the value; check it with `RequireText` or `RequireFlag`, so another value is refused with a reason; or remove the field from the file, its documentation and its schema. For policy texts the second way is the cheapest, and it follows the Phase 8 pattern of "refused with a reason".

**Documents side:** `docs/content/fields.md` is generated, and `asset-pipeline.text.catalog` already fails for a field without documentation (`TEXT_FIELD_UNCOVERED`, `text-data.cjs:286`). No new test is needed, only a Tier-1 check that the five parts are not empty.

**Size trap:** the run loader takes at most 65,536 bytes per file (`G/core/content/RunDefinitions.cs:24`: `internal const int MaximumDocumentBytes = 65536;`). The three unread files are 203,159, 1,044,381 and 123,220 bytes, nearly all of it `fieldDocumentation`. Their values alone are about 6, 22 and 3 KB. Move the documentation into schema files, as Phase 8 did for `portals-assaults.json`. Read the display settings of `local-preferences.json` or remove them: the phase has no display settings, so removal is the honest choice.

## 6. Clipping check at both window sizes

**What exists:**

- `campaign.solo.expanded` replaces `en.json` in the private copy by the longer texts before the process starts (`S/campaign-window.cjs`, `prepareExpanded`). The game reads texts once, so longer texts need an own process.
- `FoundationDrawObserver.ObserveControl` records `clipped`, `bounds` and `drawn` for each button, label and field.
- Judges: `overlapping`, `escaping` (`S/survivors-rendered.cjs:103, 123`), `uncovered`, `textFits` (`S/campaign-window.cjs:137, 183`).

**What is missing for 1920x1080:**

- `launch` passes the fixed argument `1280x720`. The picture check (`T/lan-checks/png.cjs:16`, `evidence.cjs:62-65`) and the observer (`Write(width: 1280, height: 720)`) use fixed numbers too. Add a size to the context, default 1280x720.
- `project.godot` has `window/stretch/mode="canvas_items"` and `aspect="expand"`. Both sizes are 16:9, so the logical size is 1280x720 in both and controls stand at the same places. Differences can only come from text drawn at 1.5 times size. One real run at the large size is therefore enough; more rows add nothing. That the control rects are equal is `[ASSUMED]`; the first run of the large row shows it.
- The desktop is 3840x2160, so the large window fits. Mouse points must be scaled by 1.5 in the driver.

**Cost:** 14 surface rows of 13.1 are about 25 views (menu, settings, browser, Load panes, loading, HUD, People, Food, Stash, inventory, corpse, site, rally, map, spectator, in-run pages, notices, victory, defeat and their empty lists). At 8 to 12 s each one walk is 4 to 5 minutes `[ASSUMED]`. Two walks: 9 to 11 minutes with setup.

**Do not run four walks.** Longer texts at both sizes cover clipping. Normal English at 1280x720 is in all other window rows. Spot-check English at the large size in the pictures of 9.3.

**Save window time:** try the walk headless first. Godot lays out controls without a window, but whether the observer gets draw signals in headless mode is not verified. If it does, most clipping faults show up without the desktop.

## 7. Bindings and checksums

| Changed file | What becomes stale | Renew with |
| --- | --- | --- |
| `specs/0.1/initial-spec.md`, any byte | `sourceSha256` in `C/schema/fields-foundation.json:4` and `fields-items-combat.json:4` | New hash of the whole file |
| Text of a pinned section | `SOURCE_PINS` in `data-campaign.cjs` (3.1, 3.4, 5.6, 7.4, 9.1 to 9.6, 10.1 to 10.4, 11.1, 11.2, 12.3, 13.1 to 13.4, 17.7) and in `data-camp.cjs` (11.2 and 17.7 too), and the copied text in schema or config files | Pins and copied sections |
| A config value | Baseline in the `cases/data-*.cjs` file, schema, `docs/content/fields.md`, packs | Author command, then bindings |
| `en.json`, `expanded.json` | `packs/text-data.json`, field totals | `text-data.cjs` only, never by hand |
| `game/docs/README.md` | `packs/delivery.json`, `pack-index.json` | `asset-bindings.cjs --write` |
| `FoundationRoot.cs`, `FoundationInput.cs` | Version stamp in the asset pipeline (`supportStampOnly`) | Bindings; a stamp alone does not select the asset rows |

Moving the "normal-host-exit" trigger (D-05) also needs a new evidence section. A changed field must quote the text it comes from. Pin the new section 17.x in the same way as 17.7.

**Order:**

1. Merge `origin/dev`. PR 62 changes the same specification and content files.
2. Edit specification, config, `cases/data-*.cjs` and `text-data.cjs` in one plan.
3. `node src/godot-game/tools/asset-pipeline/cases/text-data.cjs --author`.
4. Renew pins and hashes. Commit.
5. `node src/godot-game/tools/verification/asset-bindings.cjs --write`. It refuses other uncommitted changes. Commit alone.
6. `asset-bindings.cjs --check`: 180 valid, about 4 s.
7. Run the content rows (13 in Phase 8, about 15 min with others): `asset-pipeline.data.*`, `.text.*`, `.layouts.camp`, `.layouts.map-warnings`, `.content.census`.

One chain costs about 22 minutes of work and tests. **Plan two:** one early with the config rule, the amendment and the full text list of the UI contract, one late for corrections. Only one plan owns these files at a time. `--pr` stays green when a pin is stale, so green CI is no proof.

## 8. Document edits (R27, D-01, D-05, D-08)

Section 17 begins with "those sentences stay in place because the configuration documents quote their sections". So prose in chapters 11 and 13 stays, and a new section replaces it by quoting it. Tables in 14.3 are edited directly.

**Next free number:** 17.13 on `dev`. PR 62 already uses 17.13, so take 17.14 if it merges first. Check at write time. There is no 17.8 heading.

| File | Place | Change | Read by |
| --- | --- | --- | --- |
| `initial-spec.md` | New 17.x "Saves, run settings and frozen configuration" | All decisions, each with the sentence it replaces | Whole-file hash; new pin |
| | 11.2 first sentence and the rules below | Replaced: the configuration is stored with the run | Pinned, do not edit |
| | 11.1 "Autosave at dawn and on normal session exit", "plus the latest three autosaves per run" | Replaced by D-05: exit save is a slot of its own | Pinned, do not edit |
| | 11.1 "A defeated or victorious exit may save that terminal/continued state" | Replaced by D-08 for defeat | Pinned, do not edit |
| | 13.2 "windowed/fullscreen mode, display resolution, UI scale from 80 to 150%" | Replaced: none of the three | Pinned, do not edit |
| | 5.6 title and 12.3 "legacy-load policy" | Say that old layouts now come only from older formats | Pinned, do not edit |
| | A-42 (l.1002), A-43 (l.1003), A-46 (l.1006) | Edit the rows. Keep the form `\| A-42 \| ... \| ... \|` | `catalog.cjs` parses all 47 rows |
| | 17.6 "Open" item (l.1132) | Mark as dropped, with a link to the new section | Whole-file hash |
| `assets-and-resources.md` | l.49, 430, 513, 528, 608 | UI scale, display mode and resolution out | No pin found |
| `REQUIREMENTS.md` | SAVE-06 (l.230), SAVE-07 (l.231), SAVE-08 (l.232), UX-05 (l.251) | New wording. Keep the bold ID form and the table rows `\| REQ \| Phase 9 \| Pending \|` | `catalog.cjs` |
| `ROADMAP.md` | l.685 | 95 listening verdicts move to Phase 10 | Basic repository checks |
| | l.689 | Remove the 150% inventory item | |
| | l.691 | "section 4" becomes sections 3.2 and 12.2; "following the rules for applying changed host settings" goes | |
| | l.700 and 703 | Criterion 2 "valid host changes apply only at start/load", criterion 5 "UI scales" | |
| | Phase 10 | Add the listening verdicts | |
| `P4/04-CLOSURE-EXCEPTION.md` | l.44 | Owner becomes Phase 10, dated note | Links only |
| `session-save.json` | `saves.autosaveTriggers` | `["dawn"]`, and a field for the exit slot | Content chain |
| | `saves.terminalStateSave` `true` | Victory only | |
| | `hostSettings` block | `apply`, `lowerMaximum`, `progression`, `futurePricesSpeeds` and others state the old rule | |
| `local-preferences.json`, `presentation.json` | `display`, `/ui/scalePercent` | Remove or mark; R11 forces a decision | |
| `09-SPEC.md` | Edge table | `E001` rows (1.2) | `edge-check.cjs` |
| `docs/workflow/local-testing.md` | Group table | Add the new groups like the campaign table | Link checks |

`09-SPEC.md` already carries D-01, D-05 and D-08 since `3f8e155d`.

Checks after the edits: `basic.repository`, `verification.docs`, `basic.cjs` link checks and the content rows of section 7.

## 9. The phase end

### 9.1 Expected selection

Simulated with `select(catalog, {mode: 'phase-end', value: '9', changes})` and 27 typical changed files (specification, config, texts, core, menu, protocol, drivers, runner):

| Change | Rows of 369 |
| --- | ---: |
| Nothing | 82 |
| Documents of the roadmap only | 82 |
| Core and menu code | 148 |
| Everything typical for Phase 9 | 178 (t1 22, t2 68, t3 88) |
| Not selected | 6 verification groups, 41 asset source rows |

| Part | Rows | Time |
| --- | ---: | ---: |
| Basic group, runner tests | 23 | 10 min |
| `survivors.headless`, `survivors.packaged` | 8 | 6 min |
| `camp.headless` with LAN | 23 | 13 min |
| `campaign.headless` with LAN | 18 | 24 min |
| Network and content rows | 18 | 20 min |
| New headless rows | 11 | 12 min `[ASSUMED]` |
| Old window rows | 88 | 110 min (measured for 85 rows) |
| New window rows | 7 | 18 min `[ASSUMED]` |
| New hub rows | 29 | 40 min `[ASSUMED]` |
| **Sum** | **225** | **about 4 h 15 min** |

Add `verification.rules` (about 80 min) and the other five groups (12 min) if the test project file or a shared rule file changes. It will, when new client files need `Compile Remove`. Run them once on the final tree, at night or beside work that builds nothing.

### 9.2 During the plans

Creator rule: after each plan only the strict build and quick checks of what changed. That means the changed Tier-1 classes, the driver self-tests and at most one headless row. No `basic.pure` per plan.

### 9.3 One long pass, not three

Phase 8 lost most time to a first window pass that no judge could stop: wrong pictures, scripts that raced. Do it in this order:

1. All code done. Merge `dev`. Full review until clean.
2. `--pr` once, edge check, content rows, bindings check.
3. New headless rows, then the old headless groups.
4. **Look at real pictures** of every new screen at both sizes, with normal and longer texts, from a private project copy in a window without focus. Repair now, while it is cheap.
5. New window rows alone, one group at a time, until green.
6. The other window rows once. Clear the desktop, idle PC, no second session, at least 35 GB free.
7. After a repair rerun the failed rows and those that the changed file can affect. Nothing else.

Step 7 differs from `docs/workflow/local-testing.md` step 8, which wants the whole set again. The creator's later rule and the Phase 8 record allow it. Write it into `09-DECISIONS.md` with the reason, and list for each repair which rows it can touch.

### 9.4 Rows to watch

No row is known to be red on `dev`. There is also no full pass for the present head `1b3b3f0e`: PRs 57, 58 and 60 came after the last one. Run two or three representative groups on the untouched base early, so an old fault is not taken for a new one.

| Row | Risk |
| --- | --- |
| `basic.pure` | 257 s of 360 s. Budget 30 s for Phase 9. Build one saved run and share it |
| `campaign.lan.night`, `camp.headless.walls`, `.guards`, `camp.headless.lan.*`, `campaign.headless.lan.start` | Fail under load |
| `lan-checks.headless.network.tracer`, `.idle-poll` | 250 ms bounds |
| `asset-pipeline.text.compatibility` | 60 s part limit, and the texts grow |
| `asset-pipeline.rendered.hub-navigation` | 180 s limit; its normal end is `needs_review` |
| `survivors.packaged` | Exports a build; changes with the start step |
| `verification.rules`, `.state` | Long, sensitive to load |

Open issues that touch the phase: #39 (an old item footprint can stop a run at stash deposit, repair before saves load), #46 (mostly gone with frozen configuration, still valid for conversion), #47 (event number at its maximum after a load), #51 (boxes for non-Latin names), #53 (internal survivor ID in a notice).

## Standard Stack

No package is added. No legitimacy audit is needed.

| Tool | Version | Use |
| --- | --- | --- |
| .NET SDK | 10.0.404 | Build, Tier 1 |
| xUnit v3 with Shouldly | pinned in the lock file | Unit tests |
| Node | 24.22.1 on this PC | Runner, drivers, self-tests |
| Godot .NET | 4.7.2 | Game processes |

## Don't Hand-Roll

| Problem | Use instead |
| --- | --- |
| Atomic write | `F/LocalFile.cs` |
| Killing an owned game | `terminateExpected` in `T/lan-checks/terminal.cjs` |
| Private project copy | `network.prepareProject` |
| Longer texts | `prepareExpanded` in `S/campaign-window.cjs` |
| Leaving a run | `leaveRun` in `T/gameplay-checks/run-menu.cjs` |
| State comparison | `CaptureRunSnapshot` bytes and the coherence tests |
| Hidden facts in guest records | The privacy judges of `S/campaign-headless-lan.cjs` |
| Hub recipes | `S/campaign-inspection.cjs`, `S/survivors-inspection.cjs` |
| Must-not rules | The pattern of `S/campaign-prohibitions.cjs` |

## Common Pitfalls

| Pitfall | What happens | Avoid it |
| --- | --- | --- |
| Start step changed in each driver | Ten drivers drift apart | One helper, first plan |
| Test saves in the real user folder | Rows see old saves; the player's saves are touched | Private folder in every launcher, self-test |
| `.tmp` files or unknown files in the list | A half save looks valid | List only names of the save pattern, test with junk files |
| Kill without a hold | E-20 passes and proves nothing | Two hold points |
| Comparing times in saves | Bytes differ by save time | Compare the run part, not the header |
| Computer clock in order tests | Flaky order | Set equal and reversed times by hand; E-06 and E-11 want the number |
| Exit save slows leaving | Many drivers wait a fixed time for the menu | Wait for the menu, not for time |
| Old rows now write saves | Disk use and changed menu entries (Load enabled) | Private folder per run, deleted with it |
| Reading `KZ_GODOT` from the shell | `GODOT_MISSING` | Set it in each command; it is not set for the user or the machine |
| Two sessions on one desktop | Lost clicks | Ask the other session first |
| Snapshot at a load of 65 KB limits | Save with 16 configs is larger than any present limit | Set an own limit and test one byte above |

## Code Examples

One class of tests, after a build:

```sh
eval "$(node src/godot-game/tools/workspace-paths.cjs --print-env sh)" && KZ_PROOF_ROOT="$PWD" \
  dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Verification.Tests.dll \
  --filter-class KingdomZombies.Verification.Tests.SaveStoreTests --no-ansi --progress off
```

An edge method (names of the save types are placeholders, `[ASSUMED]`):

```csharp
/// <summary>The oldest autosave goes only after the fourth is fully written.</summary>
[Fact]
public void Phase09_E004_FailedFourthAutosave_KeepsAllThree()
```

A handoff entry, after entry 8 in `catalog.cjs`:

```js
[9, Object.freeze({group: 'persistence.inspection',
  driver: 'src/godot-game/tests/scenarios/persistence-inspection.cjs',
  tags: ['asset-handoff', 'inspection', 'asset-rendered'], inputs: [/* as entry 8 */]})],
```

## Validation Architecture

`workflow.nyquist_validation` is `true` in `.planning/config.json`.

### Test framework

| Property | Value |
| --- | --- |
| Framework | xUnit v3 (Tier 1), `node --test` (self-tests), `check.cjs` (Tier 2 and 3) |
| Config | `V/KingdomZombies.Verification.Tests.csproj`, `T/game-tests/catalog.json` |
| Quick command | Strict build, then the changed classes as above |
| Pull request command | `node src/godot-game/tools/game-tests/check.cjs --pr` (246 to 272 s) |
| Full command | `node src/godot-game/tools/game-tests/check.cjs --phase-end --phase 9` with the review file, split by group |

### Sampling

| When | What | Limit |
| --- | --- | --- |
| After a task | Changed Tier-1 classes | 30 s after the build |
| After a plan | Strict build, changed classes, driver self-tests, at most one headless row | 5 min |
| After a wave | Edge check for the finished edges; no game groups | 2 min |
| After the content plan | Bindings check and content rows | 20 min |
| Phase end | Section 9.3, once | about 4 h 15 min |

### Requirement map

Section 2.2 is the map. No criterion is manual only. The look at real pictures (9.3 step 4) is an extra check, not a pass.

### Wave 0 gaps

- [ ] Edge table with `E001` to `E053` in `09-SPEC.md`
- [ ] `P9/09-SCENARIOS.md` with one section per new row
- [ ] Shared start step in all drivers
- [ ] Debug seams of 3.6
- [ ] Save root in every launcher
- [ ] Groups `persistence.headless`, `.headless.lan`, `.solo`, `.lan`, `.inspection` in the catalog, and an impact tag
- [ ] Must-not judges with samples for N-01 and N-02
- [ ] Prepared save samples made by the test itself, so a fresh clone works. For D-06 also keep one real save of the first format as a tracked file: every later version must load it

## Security Domain

Level 1, enforcement on.

| ASVS | Applies | Control and test |
| --- | --- | --- |
| V2, V3 | Partly | Player identity is the local profile ID. A guest that sends the ID of a connected player is refused (`Duplicate profile`). Reconnect with a copied ID is possible on a trusted LAN; state it, do not solve it |
| V4 | Yes | Host-only save, load, settings: C-25, tested with crafted messages, not only with hidden buttons |
| V5 | Yes | Save files and messages are untrusted input: size limit, depth limit, unique names, known definitions. One Tier-1 case each |
| V6 | No | A checksum finds damage, it is no protection |

| Threat | Type | Test |
| --- | --- | --- |
| Run name as part of a path (`..\..\x`, `CON`, trailing dot) | Tampering | File names from an ID, never from the name; Tier-1 list of bad names |
| Huge or deeply nested save | Denial of service | Size and depth refusal; the list still opens |
| Delete outside the save folder | Tampering | Delete takes an ID; a link or `..` is refused |
| Host path in a guest text | Disclosure | N-02 judge |
| Network address in a save | Disclosure | N-01 judge |

## Environment Availability

| Dependency | State on this PC | Note |
| --- | --- | --- |
| Node 24.22.1, .NET 10.0.404, gh 2.103.3 | Present | |
| Godot 4.7.2 .NET | `KZ_GODOT` not set for user or machine, path not found by me | The orchestrator must pass the path in each command |
| Python with Pillow | `python` opens the store alias only | The setup page has the isolated way; needed for art tools only |
| Desktop | 3840x2160 | Window LAN needs 2700x1780; the large window fits |
| Disk D: | 113 GB free | `campaign.headless` writes about 9 GB |
| CPU | 16 threads | Tier 1 runs serially by option |

## 10. Cut into plans

Test work only. The core and client plans own their Tier-1 classes; do not collect unit tests in a late plan.

| Plan | Content | Needs | Size |
| --- | --- | --- | --- |
| T1 | Shared start step in all drivers, private save root, `fixture-step` for all debug runs, retained roots, self-tests. The helper works with today's menu and with the new screen | none | M |
| T2 | Documents: new 17.x, A rows, requirements, roadmap, edge table, `session-save.json` rule, first content chain with the full text list | UI contract texts | L |
| T3 | Hub driver and activation of 29 rows, two run groups | none | L |
| T4 | Literal scan and its allow list; moving the texts, in two parts: menus and network, then inventory and HUD | T2 | L |
| T5 | Field recorder, unread fields cleared, error with four parts for 16 files | core plan for frozen configuration | L |
| T6 | Must-not judges, catalog groups, impact tag, `09-SCENARIOS.md` | none | S |
| T7 | Headless solo rows | save, list and settings plans, T1, T6 | L |
| T8 | Headless LAN rows | join and reconnect plans, T1, T6 | L |
| T9 | Window size option, new layers in the observer, both surface walks | all screens done | M |
| T10 | Other window rows, planned four-player rows | T7, T8, T9 | M |
| T11 | Merge `dev`, second content chain, review, pictures, repairs | all | M |
| T12 | One phase-end pass, evidence, validation file | T11 | L, mostly machine time |

T1, T3 and T6 can start at once. T2 and T4 share files with each other and with every content change: one after the other. T3 must not run its rows while another session uses the desktop.

## Open Questions

| # | Question | Recommendation and reason |
| --- | --- | --- |
| Q1 | May the phase end rerun only failed and affected rows, against step 8 of the testing page? | Yes. Later creator rule, Phase 8 precedent. Record it in `09-DECISIONS.md` |
| Q2 | Analyzer or Node scan for texts? | Node scan. An analyzer change costs 80 minutes of rule tests |
| Q3 | Unread policy fields: use, check or remove? | Check with a fixed value and a clear refusal; remove the display and scale fields |
| Q4 | Does a save flow join the Critical smoke set? The testing page names saves as a later candidate | Not now. The set has a ten minute limit and no save fault stays hidden with `phaseEnd` rows. Phase 11 can decide |
| Q5 | Headless LAN with four peers or two? | Four, as the page says. Only `lan.compatibility` may use three |
| Q6 | Range of day and night length | Settled by the UI contract: 1 to 10 and 1.5 to 10 minutes. Tests of E-23 take the limits from the same constants as the screen |
| Q7 | What is in the content identity? | Everything the host does not send. Core research decides; the test changes one such thing |
| Q8 | Four size and text combinations or two? | Two, both with longer texts (section 6) |
| Q9 | Limit of `basic.pure` | Keep 360 s and stay under 30 s of new tests. If a run passes 320 s, speed up the slowest classes; do not raise the limit first |
| Q10 | Section number of the amendment | Next free at write time: 17.13, or 17.14 after PR 62 |
| Q11 | Non-Latin letters (#51) | Repair in this phase. E-10, E-30 and E-52 cannot pass honestly without a font that has the letters |
| Q12 | Three or four critical warnings? | The creator decided "no warning" for retaliation in 17.7 (2026-12-22), and A-46 repeats it. The SPEC of 2026-12-28 names four, probably from the old sentence in 13.1. Keep 17.7, record the choice in `09-DECISIONS.md`, edit R25, E-53 and C-35 in the documents plan, and name it in the report to the creator. Until then keep the list in one constant of the judge |

## Assumptions Log

| # | Claim | Risk if wrong |
| --- | --- | --- |
| A1 | Times of new rows (12, 18 and 40 minutes) | The pass gets longer; groups may need another split |
| A2 | .NET 10 throws the same error types for a file in place of the folder | Other catch, small |
| A3 | Control rects are equal at 1280x720 and 1920x1080 | More layout repairs at the large size |
| A4 | The observer may work headless | Only the time saving is lost |
| A5 | Names `KZ_SAVE_ROOT`, `persistence.*` and the test class names | Free to change in planning |
| A6 | The second project copy costs 20 to 30 s | Longer LAN row |
| A7 | The changed-file list of the simulation is typical | Other selection; run the real one with `--phase-end` in list mode |

## Sources

**Primary, read in this session (HIGH):** `09-SPEC.md`, parts of `09-UI-SPEC.md` (state of 2026-12-29, approval pending), `09-CONTEXT.md`, `09-DECISIONS.md`; `docs/workflow/local-testing.md`; `T/game-tests/{catalog,basic,suites,scenario-group,edge-check}.cjs` and `catalog.json`; `T/lan-checks/network.cjs`; `T/asset-pipeline/cases/{text-data,data-campaign}.cjs`; `T/verification/asset-bindings.cjs`; `F/RootPlaces.cs`, `LocalFile.cs`, `RootResources.cs`, `session/FoundationFixtureEntry.cs`, `automation/FoundationDrawObserver.cs`; `G/core/content/{RunDefinitions,JsonFields}.cs`; `S/survivors-packaged.cjs`, `campaign-window.cjs`, `survivors-rendered.cjs`; `specs/0.1/initial-spec.md`; `REQUIREMENTS.md`, `ROADMAP.md`.

**Secondary (MEDIUM):** measured times in `P8/08-RENDERED-EVIDENCE.md` and `P8/08-SCENARIOS.md`; pull requests 59 and 62; issues 39, 46, 47, 51, 53.

**Own measurements:** selection simulation, literal scan, field scan, folder fault trial.

**Valid until:** the merge of PR 62 or any change of the catalog, at the latest 2027-01-28.
