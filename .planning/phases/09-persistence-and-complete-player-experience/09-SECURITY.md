---
phase: "09"
slug: "persistence-and-complete-player-experience"
status: verified
threats_open: 0
threats_open_blocking: 0
threats_total: 126
threats_closed: 126
asvs_level: 1
block_on: high
register_authored_at_plan_time: true
audited_revision: "f805504b6fbdad1595a6cabf93f7e20241c3eb23"
records_revision: "a4c1966f"
repairs_revision: "fbeb3275"
created: "2027-01-01"
---

# Phase 09 - Security

**Result: nothing blocks. All 126 threats are closed.** The last one was T-09-114, medium: the comparison of the pull request texts before they are sent. The orchestrator did it on 2027-01-01, see its row in the evidence table.

The audit itself found 122 closed and 4 open. T-09-46, T-09-110 and T-09-115 were closed after it, see "Repairs after this audit". That part was written by the agent that made the repairs, and no auditor has looked at it again. The rest of this page describes the state of the audit, except for the status of these three threats.

The audit compared the threat models of all 26 plans with the code of commit `f805504b`. It read code, tests, records and reports. It ran no test, no build and no game itself. "Closed" means that the code is there and that a test or a record for it is there. The reports say that the tests pass: `basic.pure` passed on `a0aaea21` in run `6b23c478`, and the newest result of all 278 rows is a pass. Only `.planning/` changed after `f805504b`. The pages of plan 23 were read as they are at `a4c1966f`, and that plan has not ended.

**How the open threats are counted.** `threats_open` counts every open threat, as the order for this audit asks. The template of the workflow counts only threats from the level `high` on. That number is in `threats_open_blocking`.

## Open threats

None. T-09-114 was the last one.

In plan 23 the drafts were searched, and on 2027-01-01 the final texts, before the first was sent. Nothing was found.

## Repairs after this audit

| Threat | What was done | Proof | Status |
| --- | --- | --- | --- |
| T-09-46 | `fbeb3275`: the new `F/PackagedBytes.cs` asks for the length of a file first and never reads more than its limit and one byte. `RootResources.Load`, `RootResources.Packaged`, `RootClientFiles.Bytes` and `SoundBuses.LoadDefaults` use it. Rule files and client files have 65,536 bytes, lists of pictures 2 MiB, because they are up to 1.8 MB (U-195) | `PackagedBytesTests` | closed |
| T-09-110 | An agent that wrote none of the rows opened 17 of the 347 described pictures at full size, chosen by a fixed rule, and compared each with its row. All rows are right (U-198). The other 330 have no second look | "Second look at the pictures" in [09-REVIEW](09-REVIEW.md) | closed, thin proof |
| T-09-115 | The numbers stand on the evidence page now: 44 GB free on drive D and 84 GB on drive C before the full pass | "Before the full pass" in [09-RENDERED-EVIDENCE](09-RENDERED-EVIDENCE.md) | closed |

NS-06 was checked. `scale-pilot.json` holds seven full paths, and `packs/guards.json` one more. The file is bound by its hash to the content identity, so it is no plain change of a text. A draft of an issue is written (U-197).

## Trust Boundaries

| Boundary | Description | Data Crossing |
| --- | --- | --- |
| Save folder to game | A save can come from another person or can be damaged. It is read only when a player opens the list or a save | File names, header, packed body with 17 rule files, settings and run |
| Rule files to game | The host may edit the files beside the game | Numbers, IDs, ranges, number of players |
| Settings files to game | Each profile has a folder for sound, buttons and picture. A record names the run that was open | Volumes, buttons, run ID |
| Main thread to save worker | The worker must never read a run that changes | Immutable pin of the run |
| Guest to host | A guest may run a changed game | Greeting, commands, confirmations |
| Host to guest | The host sends its rules and the public world | Parts of 16 rule files, world, notices, code words for reasons |
| LAN to discovery | Anybody on the network can send a datagram | Session name, address, release, number of places |
| Test driver to game | Only in a debug build and in an owned run | Fixture steps, typed text |
| Agents to shared pages | Evidence, pull request and tracked saves can be read by others | Numbers, pictures, names, paths |

## Threat Register

126 threats: 125 with a number, and T-09-SC, which all 26 plans share. By severity: 37 high, 59 medium, 30 low. No plan transfers a threat. The numbers 60, 65, 70, 119 and 120 do not exist. The mitigation is the text of the plan.

| Threat ID | Plan | Category | Component | Severity | Disposition | Mitigation | Status |
| --- | --- | --- | --- | --- | --- | --- | --- |
| T-09-01 | 09-01 | Tampering | launchers of the game | high | mitigate | `privateFolders` is the only source of the folders, refuses the real data folder of the engine, and `RunStart_EveryLauncher_HasPrivateFolders` finds each new launcher | closed |
| T-09-02 | 09-01 | Elevation of privilege | `fixture-step` without a fixture name | medium | mitigate | Only inside `#if DEBUG`, only in a folder with the matching nonce and owner, only with an own session; tests for guest, limits and all other actions; one Release build | closed |
| T-09-03 | 09-01 | Tampering | `text` request | medium | mitigate | Only in a debug build and in an owned run (`FixtureOwned()`: the owner in the environment is the nonce of the run, and there is an observation folder), with or without a window. Only a visible and editable `LineEdit`; else the request fails with its name. A Release build does not hold the method | closed |
| T-09-04 | 09-01 | Repudiation | judges for N-01 and N-02 | medium | mitigate | Missing or empty data is a violation; a bad sample for each rule; no exception for loopback | closed |
| T-09-05 | 09-01 | Repudiation | start step | low | mitigate | No retry and no swallowed error; the caller still checks the fresh run and its session | closed |
| T-09-06 | 09-02 | Tampering | `session-save.json` | medium | mitigate | Exact limits for each number in `campaign-limits.json`, the checks `HOST_RANGE` and `SUPPORTED_PARTICIPANTS` with controls; the reader of plan 03 refuses the same values | closed |
| T-09-07 | 09-02 | Repudiation | hash chain and pinned totals | medium | mitigate | The chain of task 3 with six named checks; `--pr` is not taken as a proof | closed |
| T-09-08 | 09-02 | Repudiation | amendment and old sentences | low | mitigate | Old sentences stay and are named; `checkEvidence` refuses a replaced sentence as the proof of a value | closed |
| T-09-09 | 09-02 | Denial of service | timeouts of 0 or without an end | medium | mitigate | 3 to 60 s and 5 to 120 s, documented and later checked by the reader | closed |
| T-09-10 | 09-02 | Spoofing | release number | low | mitigate | One number in two files, and a test that they are equal | closed |
| T-09-11 | 09-03 | Tampering | Files and run part of a save | high | mitigate | `RunDocuments` runs every check of a new run, and the edited run goes through `TryRestoreRunSnapshot` as it is. There is no second reader and no way around it. Test: the sweep over every kind of field | closed |
| T-09-12 | 09-03 | Denial of service | A crafted body that throws or overflows in the game | high | mitigate | `FromBody` and `Open` give one exception type. A last command number above half of the range is refused. Depth and unknown members are refused by the present reader | closed |
| T-09-13 | 09-03 | Spoofing | A profile that takes the survivor of another player | medium | accept | Saves belong to the computer and version 0.1 has no accounts (U-12, U-13). The survivor changes only by a link of the save, and a fallback keeps the host's own | closed |
| T-09-14 | 09-03 | Tampering | A worker that reads a session while it changes | high | mitigate | `Take` copies under the lock and keeps only immutable objects. `Build` gets no session. Tests: `Take_WhileTheRunGoesOn_KeepsItsMoment` and E-17 | closed |
| T-09-15 | 09-03 | Information disclosure | Old session or run secrets in the saved bytes | low | mitigate | The run secret was never part of the snapshot. The new session ID replaces the old one in every place, so an old packet cannot match | closed |
| T-09-16 | 09-04 | Tampering | `SaveStore` paths | high | mitigate | Paths come only from a checked run ID, a number and one of three kinds. Links are not followed. Delete works by ID. Test: `List_CraftedNames_AreNotSeen` | closed |
| T-09-17 | 09-04 | Denial of service | `SaveContainer.Read` | high | mitigate | 32 MB for a file before it is read, 64 MB while unpacking in small steps, no buffer from a number of the file. Test: `Read_UnpackedSizeIsALie_IsChanged` | closed |
| T-09-18 | 09-04 | Tampering | A damaged or crafted save | high | mitigate | Check sums for header and body, limits for each field, the strict reader of plan 03, one exception type, and a list that never throws | closed |
| T-09-19 | 09-04 | Denial of service | A failed write destroys an earlier save | high | mitigate | New file, flush, strict read of the file on the disk, move without replacing, retention last. Tests with a fault at each step and with a run that the reader refuses | closed |
| T-09-20 | 09-04 | Information disclosure | N-01: a network address in a save | high | mitigate | Nothing of the connection is part of the body. Test with a guest here, judge on real LAN saves from plan 12 on | closed |
| T-09-21 | 09-05 | Tampering | A worker that reads a session while it changes writes a torn save | high | mitigate | `RunPin.Take` on main, values as arguments, no session in the job. Test: the session steps 5 s while the job waits, and the file holds the moment of the press | closed |
| T-09-22 | 09-05 | Denial of service | A lost result leaves "Saving…" for ever and blocks every later save and the exit | medium | mitigate | Every job is wrapped, an unknown error is a result too. Test with an exception nobody expects | closed |
| T-09-23 | 09-05 | Information disclosure | The local addresses leave the computer of the host | low | mitigate | Shown to the host only, not in `OpenRun`, not in the file, not in the frame record. Test and judge `addresses` | closed |
| T-09-24 | 09-05 | Tampering | The move of the start lets a debug fixture or a skipped check into a normal run | medium | mitigate | Own commit without new behavior, `TakeFixture` and `ShouldFailEntry` stay in their debug block, `basic.headless` unchanged and green, `ExportRelease` build | closed |
| T-09-25 | 09-05 | Elevation of privilege | A guest reaches a save | high | mitigate | No entry for a guest, `Current` is null, `Save` needs a session that only a host has. Tests for both guest roles. Requests over the wire are T-09-56 in 09-12 | closed |
| T-09-26 | 09-06 | Tampering | A crafted file is loaded because its row looks good | high | mitigate | `List` checks the sums of the whole file. `Load` checks again, unpacks within its limits and reads the content before a session exists, and a failed load changes nothing. Row `list` with five kinds of bad files | closed |
| T-09-27 | 09-06 | Denial of service | One bad file hides all others or stops the screen | medium | mitigate | Each file has its own reason, `List` never throws, a damaged run stands under Unknown run. `LoadModelTests` and row `list` | closed |
| T-09-28 | 09-06 | Tampering | Delete removes another file than the one on the screen | high | mitigate | Delete takes the `SaveEntry` of the selected row, the store makes the path from checked parts, the question names the save. Hashes of all other files are equal | closed |
| T-09-29 | 09-06 | Information disclosure | A path or a content ID of the disk stands on the screen | low | mitigate | Fixed texts for each reason, the ID goes to the log. Judge `paths` over the frame records | closed |
| T-09-30 | 09-06 | Spoofing | A late answer of the worker opens a run after the player went elsewhere | medium | mitigate | Each opening and each load has a number, old answers are dropped. Test in `LoadModelTests` | closed |
| T-09-31 | 09-07 | Tampering | Cleaning up autosaves removes a manual save or the only good save | high | mitigate | The store deletes dawn files only, after the new file is complete. Five dawns with hashes of both manual saves in the row | closed |
| T-09-32 | 09-07 | Denial of service | A dawn in each frame or a loop of failures fills the disk or the worker | medium | mitigate | One look per frame, one save for a higher day, at most one waiting pin. Test with several dawns in one step and with a store that always fails | closed |
| T-09-33 | 09-07 | Tampering | A load repeats the events of a dawn and gives animals and plants two times | high | mitigate | The pin is taken after the dawn step, tests E-40 and E-41 | closed |
| T-09-34 | 09-07 | Repudiation | A save fails and nobody sees it | medium | mitigate | The notice stays until dismissed, waits when it finds no place, and the menu shows the same reason | closed |
| T-09-35 | 09-07 | Elevation of privilege | A click on Dismiss reaches the world or an item below | low | mitigate | `Route` and `Covers` know the button, tests for both | closed |
| T-09-36 | 09-08 | Tampering | The process ends or the session closes before the exit save is complete | high | mitigate | Only `RunExit` closes a run, and only in `Leaving`. It learns the end of its own save from the callback of that save, never from `Report`, so the end of another save closes nothing. Quit waits for the worker and for every session that still closes. The old exit save goes away after the new one is complete and was read back. Order tests and row `exit` | closed |
| T-09-37 | 09-08 | Denial of service | A save that never ends keeps the player in a page without a button | medium | mitigate | Every job ends with a result (T-09-22). A failure gives three choices. When the disk itself hangs, ending the process leaves all older files whole | closed |
| T-09-38 | 09-08 | Repudiation | A guest reads that the connection was lost although the host left in order | medium | mitigate | The goodbye is sent and answered before the connection ends, at most 1,500 ms. Test with the harness and row `lan-checks.network.lifecycle` | closed |
| T-09-39 | 09-08 | Tampering | A defeat is escaped by an exit save written after it | medium | mitigate | `RunPin.Take` gives null after a defeat, a waiting exit save is dropped, and a defeat asks for no save. Tests in `RunExitTests` and `SaveServiceTests` | closed |
| T-09-40 | 09-08 | Information disclosure | The reason of a failed save or a folder of the host reaches a guest | low | mitigate | The goodbye has no reason of a save. The harness reads every message of the host during the failure | closed |
| T-09-41 | 09-09 | Tampering | A conversion step loses or changes data | high | mitigate | Steps are pure functions. The result passes every check of an ordinary save. Test: all items by ID, kind, quantity, condition and place | closed |
| T-09-42 | 09-09 | Denial of service | An old item stops the run for ever (issue 39) | high | mitigate | Each edit is judged at once, and a refused deposit is no deposit. Tests: the case of the issue and one full camp day | closed |
| T-09-43 | 09-09 | Tampering | A crafted old layout gives items an illegal place or size | medium | mitigate | An old rule counts only for an item that nobody touched. Every move uses the present size, bounds, stack limit and depth. `RunSavedLayout.Validate` limits each saved rule | closed |
| T-09-44 | 09-09 | Tampering | A save of a later release is misread or overwritten | high | mitigate | `Release` is judged before the body. The core has no access to the file, and the store writes only new files | closed |
| T-09-45 | 09-09 | Denial of service | A conversion makes a very large body | low | mitigate | The packed and unpacked limits hold before the step, and the 64 MB limit holds after it. Steps are code of the game, not data | closed |
| T-09-46 | 09-10 | Denial of service | a very large configuration file | medium | mitigate | `RootResources` looks at the length first and never reads more than the limit; depth stays 16 | closed after the audit |
| T-09-47 | 09-10 | Information disclosure | a path of the host in a message (N-02) | high | mitigate | `File` is a name without a folder; `Fault_NeverHoldsAFolder` and the sweep test it. A refusal over the wire carries a reason code, never this text (plan 12) | closed |
| T-09-48 | 09-10 | Tampering | a check gets lost while 200 checks are edited | high | mitigate | All old messages stay and ten existing classes compare them unchanged; the sweep counts refused documents for each file | closed |
| T-09-49 | 09-10 | Spoofing | a value with line breaks or control characters imitates another line of the screen | low | mitigate | Value text on one line, control characters replaced, at most 64 characters | closed |
| T-09-50 | 09-10 | Denial of service | very long phases through 1,800 s | low | accept | The host decides it for the own run; the limit is documented, and a restore of such a run is tested | closed |
| T-09-51 | 09-11 | Tampering | `RunSettings.Apply` | high | mitigate | The edited set goes through `RunDocuments.Read`, so through every check of a new run. There is no second way to a run | closed |
| T-09-52 | 09-11 | Information disclosure | `FaultText`, side panel | medium | mitigate | Only the file name without a folder. Test `Side_NoFolder` and the judge `paths` in the row | closed |
| T-09-53 | 09-11 | Denial of service | Number and name fields, raw files | medium | mitigate | A number field takes at most 8 characters, the name at most 256 UTF-16 units. A file above 65,536 bytes is refused before it is parsed | closed |
| T-09-54 | 09-11 | Tampering | Run name in save, advert and labels | medium | mitigate | Shown as plain text. Never part of a path (T-09-16). 40 visible characters and 256 units at most | closed |
| T-09-55 | 09-11 | Spoofing | LAN advert before the start | medium | mitigate | The advert exists only while a hosted run is open. The row checks that a failed start announces nothing | closed |
| T-09-56 | 09-12 | Elevation of privilege | `FoundationHostAdmission.ReceiveHost` | high | mitigate | No message for save, load, settings or close exists. A crafted one is counted and dropped, no answer, no file. E-35 and the row `host` prove it | closed |
| T-09-57 | 09-12 | Information disclosure | `SessionReason`, `FoundationCopy` | high | mitigate | Only code words go over the wire, and each side makes its text from its own catalog. The judge `paths` reads all guest records (N-02) | closed |
| T-09-58 | 09-12 | Tampering, Denial of service | `ProtocolHead`, `DiscoveryCodec` | medium | mitigate | Fixed form, fixed lengths, 4096 bytes for an advert. A wrong one is counted or dropped and throws nothing out of `Receive` | closed |
| T-09-59 | 09-12 | Spoofing | Release and content in the head | low | accept | A changed client can claim any version. It then fails on the first message it does not know. The game trusts the LAN (U-12) | closed |
| T-09-61 | 09-13 | Denial of service | `SessionLinks` | medium | mitigate | At most 64 links, the oldest goes. Tested with 70 players and in the size of the save | closed |
| T-09-62 | 09-13 | Spoofing | `FoundationHostAdmission.Admit` | medium | accept | The LAN is trusted (U-12). A survivor whose player answers is never handed over, tested in both orders, and the documentation says it | closed |
| T-09-63 | 09-13 | Denial of service | Replacement of a silent connection | medium | mitigate | Only after more than 2,000 ms without a message. Every ping resets it, and silence is judged one update after the hello and after the messages that have arrived, so a living player is not pushed out, also after a stall of the host. The lease moves in one revision, so the returning player loses nothing to the queue | closed |
| T-09-64 | 09-13 | Information disclosure | Links in the save | medium | mitigate | Profile ID and survivor ID only. The judge `addresses` reads a real save (N-01) | closed |
| T-09-66 | 09-14 | Information disclosure | Public world for a watcher | medium | mitigate | A watcher is no viewer and gets the same filtered world. Tier 1 searches the bytes, the row searches all records | closed |
| T-09-67 | 09-14 | Tampering | Epoch-0 ticket in a save | medium | mitigate | Own strict branch with six refused forms. All present checks stay | closed |
| T-09-68 | 09-14 | Denial of service | Queue and player numbers | low | mitigate | At most four participants and one ticket for each. A leaving guest frees both | closed |
| T-09-69 | 09-14 | Tampering | Draw position of the stream | low | accept | A guest can move the position by joining again. It only changes which free survivor comes next, and neither loot nor waves | closed |
| T-09-71 | 09-15 | Tampering | `DocumentParts`, `WithRules` | high | mitigate | Exactly 16 known names in a fixed order, 1 to 5 parts, 16,000 bytes in a part, 65,536 bytes unpacked with the limit inside the unpacking loop, then all checks of a new run. Nothing is written to a file | closed |
| T-09-72 | 09-15 | Denial of service | Collector of a guest | medium | mitigate | One file is open at a time. A restart of the set is possible only before the ack, and the join limit ends it | closed |
| T-09-73 | 09-15 | Denial of service | Host, repeated `hello` | medium | mitigate | The packed parts are made once for a session. The delivered admission limits (32 attempts, one per connection) stay | closed |
| T-09-74 | 09-15 | Spoofing | `end` before the baseline | medium | mitigate | Accepted only from the present connection and with the own attempt ID. The effect is only the end of this join | closed |
| T-09-75 | 09-15 | Tampering | Session name on the loading screen | low | mitigate | Plain text, at most 160 bytes on the wire (13), wraps and cannot leave its place | closed |
| T-09-76 | 09-16 | Tampering | `LocalProfileService.Folder` | high | mitigate | Only 32 lower-case hex digits become a folder name. Everything else gives no folder, so nothing is read or written | closed |
| T-09-77 | 09-16 | Tampering | `OpenRunRecord.Left` | medium | mitigate | At most 4,096 bytes, schema 1, run ID of 32 lower-case hex digits. The ID is only compared with IDs of the list and never becomes a path. The save itself passes all checks of a load | closed |
| T-09-78 | 09-16 | Denial of service | Record of a second copy | low | mitigate | The file is held without sharing. A second copy sees it as in use, shows no line and does not delete it | closed |
| T-09-79 | 09-16 | Information disclosure | Settings of another person on the same computer | low | accept | All profiles of one user of the computer can read each other's settings, as today. They hold volumes and keys only | closed |
| T-09-80 | 09-16 | Repudiation | A lost volume change at a switch | low | mitigate | The waiting change is written before the next profile is read, proven by a test | closed |
| T-09-81 | 09-17 | Tampering | A chosen row that is old | medium | mitigate | The choice reads the targets once more, and the host checks reach, price and state of every request as today. The list gives no new right | closed |
| T-09-82 | 09-17 | Tampering | A squad sent for a price the player did not read | medium | mitigate | The row sends exactly the shown offer, and a changed offer is disabled for 1 s | closed |
| T-09-83 | 09-17 | Denial of service | Malformed or very long views | medium | mitigate | A wrong row gives an empty list and no exception. People and items are one row, whatever their number | closed |
| T-09-84 | 09-17 | Elevation of privilege | A spectator or a dead player | low | mitigate | No survivor, no targets. Tested for each kind of lost control | closed |
| T-09-85 | 09-17 | Tampering | Names as markup | low | mitigate | Plain labels, no rich text | closed |
| T-09-86 | 09-18 | Tampering | A name with braces such as "{number}" is read as a placeholder | medium | mitigate | `Format` fills the template once and never reads the filled text again; `PlayerTextTests` has a name with braces | closed |
| T-09-87 | 09-18 | Denial of service | A missing key stops a screen in the middle of a run | medium | mitigate | The scan proves each used key and each prefix in both catalogs before a merge (E-51) | closed |
| T-09-88 | 09-18 | Information disclosure | A moved text still carries the reason of an exception with a host path to a guest (N-02) | high | mitigate | Services and refusals give codes; no row has a placeholder for a path except `config.error.line`, which only the own computer shows; the judge `paths` reads the LAN rows | closed |
| T-09-89 | 09-18 | Tampering | Changed content with old check sums | medium | mitigate | The chain is the last task and `asset-bindings.cjs --check` must print `valid=180` | closed |
| T-09-90 | 09-18 | Spoofing | A name in another script that turns the direction of the line around it | low | accept | Players in a LAN know each other; a name is always shown with its number or marker, and it is never a key (outline section 10) | closed |
| T-09-91 | 09-19 | Tampering | An unknown item ID or slot from the host stops the inventory with a missing key | medium | mitigate | `Name` and `Short` show the ID for an unknown item as today; the slots are the fixed 11 of the reader; a test asks for an unknown ID | closed |
| T-09-92 | 09-19 | Denial of service | A long name from another computer pushes buttons out of the pane | low | mitigate | Names are cut with an ellipsis and keep a tooltip; line breaks become spaces as today | closed |
| T-09-93 | 09-19 | Repudiation | A warning that nobody could see is taken for a missed one | medium | mitigate | Plate and sign lie above the menu, and `WarningTests` proves each warning without sound | closed |
| T-09-94 | 09-19 | Tampering | A driver check is made weaker with the new numbers | medium | mitigate | `told` becomes an exact comparison with three samples that must fail | closed |
| T-09-95 | 09-19 | Elevation of privilege | A raised HUD part takes clicks that belong to the menu | low | mitigate | Plate and sign ignore the mouse; nothing with a button is raised | closed |
| T-09-96 | 09-20 | Tampering | `fixture` with a removed sound bank | medium | mitigate | The path must lie in the prepared copy (check of `fixture`), the original bytes come back in `finally`, and a self-test proves it after a failed step | closed |
| T-09-97 | 09-20 | Repudiation | expected values | medium | mitigate | Values are read from the authored files, literals are found in the source of the page, and the register comparison is exact | closed |
| T-09-98 | 09-20 | Repudiation | sound and interface scale | low | mitigate | The record says that nobody listened and that the scales are samples of the hub | closed |
| T-09-99 | 09-20 | Denial of service | one long hub session | medium | mitigate | Two groups, budgets as tests, few reads of menus; the limit of 256 MiB is known before the first run | closed |
| T-09-100 | 09-20 | Tampering | activation of owner 9 | low | mitigate | Exact tests for the groups of the other owners and for the release rows | closed |
| T-09-101 | 09-21 | Tampering | scaled mouse points at 1920x1080 | medium | mitigate | The script still checks the owner of the window under each point and the exact client size; points outside the given size are refused; the large window lives alone | closed |
| T-09-102 | 09-21 | Repudiation | list of observed layers | medium | mitigate | `DrawLayers` is compared with the node names of the outline and with the source of each screen | closed |
| T-09-103 | 09-21 | Repudiation | judges of the window rows | medium | mitigate | Each has a bad sample; a missing field is a violation; `says` reads the longer catalog | closed |
| T-09-104 | 09-21 | Information disclosure | texts for a guest, saves of the host | medium | mitigate | `paths` on each drawn text of the guest, `addresses` on the real save, both with a count above 0 | closed |
| T-09-105 | 09-21 | Denial of service | wanted kill of a process | low | mitigate | Only owned process IDs, only the named case, never in a production record | closed |
| T-09-106 | 09-22 | Information disclosure | The tracked save holds an address, a user name or a folder of this computer | high | mitigate | `addresses` and a search for computer name, user name and drive paths before the copy; names come from the row and not from a person | closed |
| T-09-107 | 09-22 | Repudiation | A review by the agent that wrote the code, or a verdict without a commit | high | mitigate | Fresh agents only; the check compares the reviewed commit with HEAD and fails for any later change outside `.planning/` | closed |
| T-09-108 | 09-22 | Tampering | A test made weaker to get a group green | high | mitigate | The table "Changed tests" is part of the brief; a weaker check without a decision is a finding of at least P2 | closed |
| T-09-109 | 09-22 | Tampering | The first save is written again by a later version and hides a broken load | high | mitigate | Pinned SHA-256 with the reason in its comment; `-text` in `.gitattributes` | closed |
| T-09-110 | 09-22 | Repudiation | A picture is described without having been looked at | medium | mitigate | One row for each file with what is seen, `not seen` as an allowed answer, and a second look by the orchestrator | closed after the audit |
| T-09-111 | 09-23 | Repudiation | Evidence with a number, a picture or a verdict that no run gave | high | mitigate | Fixed lines on the page; the checks of Tasks 2 to 5 compare them with the reports and their commits | closed |
| T-09-112 | 09-23 | Spoofing | A check of the creator or a merge done in the name of a person | high | mitigate | Both manual checks stay `open, for the creator`, checked by a command; no agent merges | closed |
| T-09-113 | 09-23 | Tampering | A limit, an expected value or the selection changed to get green | high | mitigate | A fresh agent reads each change; the full pass uses `--phase-end`, which selects by itself; the omitted rows are on the page | closed |
| T-09-114 | 09-23 | Information disclosure | Paths, computer names or player names of this computer in the pull request or in a comment | medium | mitigate | Texts are drafted locally and compared before they are sent; the names in pictures come from the rows | closed |
| T-09-115 | 09-23 | Denial of service | The run fills the disk or disturbs another session | medium | mitigate | 35 GB before the start, a yes of each session, no foreign process or lock is touched | closed after the audit |
| T-09-116 | 09-24 | Tampering | Notice row and name label | low | mitigate | The name is plain text in a label without markup, at most 256 characters on the wire, and goes through the display rule of the roster | closed |
| T-09-117 | 09-24 | Denial of service | `FoundationHostAdmission.Announce` | low | mitigate | A guest that joins and leaves again and again makes one short message per change for at most three others. The ledger shows three at most and keeps none after its time | closed |
| T-09-118 | 09-24 | Spoofing | Notice message | low | mitigate | Only the host can send it. From a guest it is counted and dropped. A number that does not rise is dropped too | closed |
| T-09-121 | 09-25 | Tampering | a needed field is removed | high | mitigate | Only fields that the effect test names can go; the nine fields of plan 11 are listed; after each table the loaded values and the hashes of a three-day run are compared with START | closed |
| T-09-122 | 09-25 | Elevation of privilege | participant limit above four | high | mitigate | The session reader allows 1 to 4; wire formats and snapshots keep their own limit of four | closed |
| T-09-123 | 09-25 | Denial of service | extreme values in `presentation.json` (width 0, no smoothing, thousands of voices) | medium | mitigate | Exact ranges in `PresentationSettings.Read`, both ends tested, a wrong file stops the start with its field | closed |
| T-09-124 | 09-25 | Tampering | buttons that lock a player out | medium | mitigate | `ControlDefaults` asks for all 15 actions, allowed buttons and no conflict; Escape is no setting | closed |
| T-09-125 | 09-25 | Repudiation | stale hashes and counts after a large edit | medium | mitigate | The chain of task 4 repeats over all levels until nothing changes, and the check "pairs" compares each stored hash with its file; `--pr` is not taken as a proof | closed |
| T-09-126 | 09-26 | Tampering | placeholders in names | medium | mitigate | `Substitute` reads the template once and never the inserted value; `Format_NameWithBraces_StaysAsTyped` | closed |
| T-09-127 | 09-26 | Denial of service | a missing key or an unknown kind stops a screen | medium | mitigate | All keys are in `RequiredIds`, so a wrong catalog fails at the start and in the build test. `persistenceRows` refuses other kinds, and the test formats every key through the reader of the game | closed |
| T-09-128 | 09-26 | Denial of service | a negative limit throws in the formatter | medium | mitigate | Text kinds for the numbers of `config.reason.*`; `Format_NegativeLimit_IsShown` | closed |
| T-09-129 | 09-26 | Information disclosure | a text invites a full path | low | mitigate | `{file}` is a file name without a folder by contract; `DefinitionFault` of plan 10 has no folder | closed |
| T-09-130 | 09-26 | Repudiation | stale hashes of the text pack | medium | mitigate | The chain of task 3 with its six steps; `--pr` is not taken as a proof | closed |
| T-09-SC | all | Tampering | package installs | high | mitigate in 19 plans, accept in 7 | No package is installed | closed |

## Evidence

Short forms of the folders: `C/` is `src/godot-game/core/`, `F/` is `src/godot-game/game/foundation/`, `V/` is `src/godot-game/tests/verification/`, `S/` is `src/godot-game/tests/scenarios/`, `L/` is `src/godot-game/tools/`. Pages that begin with `09-` are in this folder.

| Threat ID | Code or record | Test or proof | Status |
| --- | --- | --- | --- |
| T-09-01 | `L/lan-checks/run-start.cjs:65`, `:69` | `L/lan-checks/run-start.test.cjs:118`, `:174` | closed |
| T-09-02 | `F/session/FoundationFixtureEntry.cs:1`, `:14-17`, `:69-72`; `F/automation/FoundationAutomation.cs:39-49` | `V/CampaignFixtureTests.cs:680`, `:693`, `:699` | closed |
| T-09-03 | `F/automation/FoundationAutomation.cs:234`, `:311`, `:337` | `S/persistence-drivers.test.cjs:79` (good case). Refusal: only the manual probe in `09-01-SUMMARY.md:134` | closed |
| T-09-04 | `S/persistence-prohibitions.cjs:49`, `:64`, `:87` | `S/persistence-prohibitions.test.cjs:74`, `:87`, `:143`, `:152`, `:197` | closed |
| T-09-05 | `L/lan-checks/run-start.cjs:22`, `:37`, `:43` | `L/lan-checks/run-start.test.cjs:77`, `:85` | closed |
| T-09-06 | `C/content/SessionSettings.cs:52-56`; `L/asset-pipeline/cases/data-campaign.cjs:167`, `:169`; `L/asset-pipeline/campaign-limits.json:91` | `V/SessionSettingsTests.cs:57`; controls at `data-campaign.cjs:198`, `:199`, `:204` | closed |
| T-09-07 | `L/asset-pipeline/content-chain.cjs:86`, `:124`, `:136`, `:160`, `:216` | `L/asset-pipeline/content-chain.test.cjs:35-172`; result in `09-02-SUMMARY.md:160` | closed |
| T-09-08 | `L/asset-pipeline/cases/data-foundation.cjs:70`; `data-campaign.cjs:66` | Control at `data-campaign.cjs:109` | closed |
| T-09-09 | `C/content/SessionSettings.cs:53-54` | `V/SessionSettingsTests.cs:57` | closed |
| T-09-10 | `V/ReleaseVersionTests.cs:19` compares `project.godot` with `Directory.Build.props` | `V/ReleaseVersionTests.cs:19`, `:28` | closed |
| T-09-11 | `C/saves/SavedRun.cs:96-108`; `C/session/RunResume.cs:34` | `V/SavedRunFieldTests.cs:29` | closed |
| T-09-12 | `C/saves/SavedRun.cs:52-58`, `:79`; `C/session/RunResume.cs:44`, `:120`; `C/snapshot/RunSnapshotCodec.cs:122-124`; `C/snapshot/SnapshotHistoryValidation.cs:26-49` | `V/RunResumeTests.cs:298`, `:332`; `V/SavedCounterTests.cs:37` | closed |
| T-09-13 | Accepted, AR-01 | Fallback: `V/RunResumeTests.cs:196` | closed |
| T-09-14 | `C/session/RunPin.cs:42-47`; `C/session/SessionPersistence.cs:102` | `V/RunPinTests.cs:31`; `V/FrozenConfigurationTests.cs:30` | closed |
| T-09-15 | `C/session/RunResume.cs:33`, `:126` | `V/SavedRunTests.cs:50` | closed |
| T-09-16 | `F/saves/SaveFolder.cs:29-31`, `:36-58`, `:162`, `:175`, `:187`; `F/saves/SaveStore.cs:44-52`, `:242` | `V/SaveListTests.cs:208`, `:246`, `:276`; `V/SaveStoreTests.cs:470`, `:482` | closed |
| T-09-17 | `F/saves/SaveFolder.cs:135-139`; `C/saves/SaveContainer.cs:21`, `:24`, `:92`, `:122-138` | `V/SaveFileTests.cs:319` | closed |
| T-09-18 | `C/saves/SaveContainer.cs:153-210`; `C/saves/SaveHeaderText.cs:53-106`, `:136` | `V/SaveFileTests.cs:32`, `:52`, `:183` | closed |
| T-09-19 | `F/saves/SaveStore.cs:41-72`, `:192`, `:255`; `F/LocalFile.cs:23-52`, `:92` | `V/SaveStoreTests.cs:170`, `:224`, `:361` | closed |
| T-09-20 | `C/saves/SavedRun.cs:25-45` and `C/saves/SaveHeaderText.cs:20-50` write no field of a connection | `V/SaveFileTests.cs:436`; `V/SaveServiceTests.cs:486`; `V/DawnOnceTests.cs:199`; judge on real LAN saves, see N-01 | closed |
| T-09-21 | `C/session/RunPin.cs:42`; `F/saves/SaveService.cs:255-283` | `V/SaveServiceTests.cs:42` | closed |
| T-09-22 | `F/saves/SaveService.cs:318-345`, every exception is caught at `:331` | `V/SaveServiceTests.cs:97`; `V/SaveJobTests.cs:55` | closed |
| T-09-23 | `F/setup/RunFlow.cs:147`, `:200`; `F/saves/OpenRun.cs` has no address; `RunFlow.cs:447-462` gives the frame record no own address | `V/SaveServiceTests.cs:486`; `S/persistence-window.test.cjs:616` | closed |
| T-09-24 | `F/setup/RunFlow.cs:140-145`, `:369-371`; `F/session/FoundationCoordinator.cs:246`; `F/automation/FoundationAutomation.cs:39`, `:51-54` | `V/CampaignFixtureTests.cs:680`; release build in `09-REVIEW.md:34` | closed |
| T-09-25 | `C/session/RunPin.cs:42-47`; `F/setup/RunExit.cs:54`; `F/setup/RunFlow.cs:236-240` | `V/SaveServiceTests.cs:245`, `:394`; `S/persistence/host.cjs:47` | closed |
| T-09-26 | `F/saves/SaveStore.cs:91`, `:124`, `:332`; `F/setup/LoadVisit.cs:79-101` | `V/LoadModelTests.cs:97`; `S/persistence/list.cjs:387-389` | closed |
| T-09-27 | `F/saves/SaveStore.cs:307`, `:332` | `V/SaveListTests.cs:91` | closed |
| T-09-28 | `F/saves/SaveStore.cs:146`, `:242-247`; `F/setup/LoadVisit.cs:61` | `V/LoadModelTests.cs:240`; hashes in `S/persistence/list.cjs:216-218`, `:372-396` | closed |
| T-09-29 | `F/setup/SaveText.cs:112`, `:150`; fault goes to the log in `F/saves/SaveService.cs:340` | `V/LoadModelTests.cs:377`; `S/persistence/list.cjs:387` | closed |
| T-09-30 | `F/setup/LoadVisit.cs:32`, `:41`, `:49`, `:81`, `:117-127` | `V/LoadModelTests.cs:35`; `V/SetupVisitTests.cs:76` | closed |
| T-09-31 | `F/saves/SaveStore.cs:255-283` (same kind only, after the new file) | `V/DawnOnceTests.cs:173` | closed |
| T-09-32 | `F/saves/SaveService.cs:94-112`, `:204` | `V/SaveServiceTests.cs:191` | closed |
| T-09-33 | `F/setup/RunTurn.cs:48-76` (world first, save after it) | `V/DawnOnceTests.cs:32`, `:88` | closed |
| T-09-34 | `F/notices/SaveNotices.cs:33-64`, `:66` | `V/NoticeLedgerTests.cs:177`; `V/SaveNoticesTests.cs:24` | closed |
| T-09-35 | `F/notices/NoticePress.cs:15`, `:27` (in place of the planned `Route` and `Covers`) | `V/SaveNoticesTests.cs:226` | closed |
| T-09-36 | `F/setup/RunExit.cs:54`, `:65`, `:76`, `:139`; `F/saves/SaveStore.cs:255` | `V/RunExitTests.cs:196`, `:395`, `:531`; `S/persistence/exit.cjs` | closed |
| T-09-37 | `F/setup/RunExit.cs:97`, `:106`, `:115`; `F/saves/SaveService.cs:331`. Limit AR-09 | `V/RunExitTests.cs:196`; `V/SaveServiceTests.cs:97` | closed |
| T-09-38 | `F/session/FoundationConnectionLifetime.cs:165`, `:186-192`, `:206`, `:287`, `:321`. Limit AR-12 | `V/FoundationLanLifecycleTests.cs:91`, `:166` | closed |
| T-09-39 | `C/session/RunPin.cs:47`; `F/setup/RunExit.cs:127` | `V/SaveServiceTests.cs:394`; `V/RunExitTests.cs:425` | closed |
| T-09-40 | `F/session/FoundationConnectionLifetime.cs:330` (the message `end` has no reason) | `V/FoundationLanLifecycleTests.cs:120`; `S/persistence/exit.cjs:241` | closed |
| T-09-41 | `C/saves/SaveConversions.cs:28-74`; `C/saves/SaveContainer.cs:92-95` | `V/SaveConversionTests.cs:33`, `:57`, `:129` | closed |
| T-09-42 | `C/camp/CampDeposit.cs:25-50` | `V/OldLayoutTests.cs:32`, `:86` | closed |
| T-09-43 | `C/inventory/RunSavedLayout.cs:63`, `:88`, `:131`, `:209` | `V/OldLayoutItemTests.cs:39`, `:127`; `V/OldLayoutTests.cs:160` | closed |
| T-09-44 | `C/saves/SaveHeaderText.cs:53-73` before the body; `F/LocalFile.cs:32` (`CreateNew`) | `V/SaveConversionTests.cs:178`, `:188`, `:204`, `:246` | closed |
| T-09-45 | `C/saves/SaveContainer.cs:218-223` | `V/SaveConversionTests.cs:146` | closed |
| T-09-46 | **Gap.** `F/RootResources.cs:30-52` is right. `Packaged` at `F/RootResources.cs:78-89` reads the whole file and checks no length. Depth 16 is there (`C/content/DefinitionReader.cs:24`) | `V/ConfigurationErrorTests.cs:119` tests the core only, not this reader | closed after the audit |
| T-09-47 | `C/content/DefinitionReader.cs:47`, `:65`, `:78` | `V/ConfigurationExampleTests.cs:86`; `V/ConfigurationErrorTests.cs:213` | closed |
| T-09-48 | `C/content/DefinitionCause.cs:32-36`: the fault travels inside of the old exception, so its message stays | `V/ConfigurationErrorTests.cs:213`, `:224` | closed |
| T-09-49 | `C/content/DefinitionFault.cs:31-44`, `:87-104` | `V/ConfigurationErrorTests.cs:85` | closed |
| T-09-50 | Accepted, AR-02 | `V/ConfigurationErrorTests.cs:180` | closed |
| T-09-51 | `C/content/RunSettings.cs:70-75`, `:183-194` (`RunDocuments.Read`) | `V/RunSettingsTests.cs:165`; `V/SetupVisitTests.cs:93` | closed |
| T-09-52 | `F/setup/FaultText.cs:22-33` | `V/SetupModelTests.cs:370`; `S/persistence/settings.cjs:96`, `:464` | closed |
| T-09-53 | `F/setup/SetupRowPane.cs:123`; `F/setup/SetupForm.cs:18`, `:21`, `:57-60`; `F/RootResources.cs:40` | `V/SetupModelTests.cs:86`; `V/ConfigurationErrorTests.cs:119` | closed |
| T-09-54 | `F/saves/OpenRun.cs:24-31`; `C/saves/SaveHeaderText.cs:106`, `:123`; `F/saves/SaveFolder.cs:29` | `V/SetupModelTests.cs:86`; `V/SaveListTests.cs:208` | closed |
| T-09-55 | `F/setup/RunFlow.cs:464-477` (needs a hosted run in `Current`), `:414-426` (`Clear` stops the advert) | `S/persistence/settings.cjs:381`; `S/persistence-drivers.test.cjs:628` | closed |
| T-09-56 | `F/session/FoundationHostAdmission.cs:43`, `:62`, `:93`; `F/network/ProtocolFrame.cs:119`; `F/network/FoundationProtocol.cs:312` | `V/FoundationLanAuthorityTests.cs:48`; `S/persistence/host.cjs:86`, `:154` | closed |
| T-09-57 | `F/session/SessionRefusal.cs:35`, `:55`; `F/FoundationCopy.cs:10` | `V/FoundationLanProtocolTests.cs:187`, `:223`; `S/persistence-guests.cjs:141` | closed |
| T-09-58 | `F/network/ProtocolHead.cs:23-28`; `F/network/DiscoveryCodec.cs:34-60` | `V/FoundationLanProtocolTests.cs:108`; `V/FoundationLanServicesTests.cs:202`, `:236` | closed |
| T-09-59 | Accepted, AR-03 | No test is needed | closed |
| T-09-61 | `C/session/SessionLinks.cs:14`; `C/snapshot/SnapshotPopulationValidation.cs:69-76` | `V/SessionReturnTests.cs:218`; `V/FrozenConfigurationTests.cs:150` | closed |
| T-09-62 | Accepted, AR-04. Limit in code: `F/session/FoundationHostAdmission.cs:315` | `V/SessionReturnTests.cs:361`, `:588` | closed |
| T-09-63 | `F/session/FoundationConnectionLifetime.cs:21`, `:86`; `F/session/FoundationHostAdmission.cs:116-134`, `:315`, `:333` | `V/SessionReturnTests.cs:290`, `:361`, `:403` | closed |
| T-09-64 | `C/session/SessionLinks.cs:18-23`; `SnapshotLinkData` has `PlayerId` and `SurvivorId` only | `S/persistence/return.cjs:161` | closed |
| T-09-66 | `F/session/FoundationRunPublisher.cs:254-256` (one public world for all) | `V/LateJoinTests.cs:415`; `S/persistence-drivers.test.cjs:835` | closed |
| T-09-67 | `C/snapshot/SnapshotPopulationValidation.cs:250`; `C/snapshot/SnapshotHistoryValidation.cs:135` | `V/WatcherSaveTests.cs:125` | closed |
| T-09-68 | `C/session/SessionSeat.cs:26-29`, `:71-79` | `V/LanGuardTests.cs:62`; `V/LateJoinTests.cs:93` | closed |
| T-09-69 | Accepted, AR-05 | No test is needed | closed |
| T-09-71 | `F/network/DocumentParts.cs:20`, `:23`, `:128-142`, `:164`; `C/content/RunDocuments.cs:88`; `F/session/FoundationGuestReplica.cs:393` | `V/DocumentPartsTests.cs:146`, `:189`, `:219`, `:236` | closed |
| T-09-72 | `F/network/DocumentParts.cs:68` | `V/DocumentPartsTests.cs:85` | closed |
| T-09-73 | `F/session/FoundationHostAdmission.cs:207`, `:278`, `:397-402` | `V/LanGuardTests.cs:23`; `V/FoundationLanAdmissionTests.cs:19` | closed |
| T-09-74 | `F/session/FoundationGuestReplica.cs:71`, `:240-252` | `V/FoundationLanLifecycleTests.cs:589` (another attempt is counted and dropped) | closed |
| T-09-75 | `F/session/JoinedState.cs:80`, `:130-131`; `F/setup/LoadingScreen.cs:152` | `V/SessionReturnTests.cs:726`, `:766` | closed |
| T-09-76 | `F/menu/LocalProfileService.cs:61` | `V/ProfileSettingsTests.cs:166` | closed |
| T-09-77 | `F/saves/OpenRunRecord.cs:26`, `:101-118`, `:160-161` | `V/OpenRunRecordTests.cs:72` | closed |
| T-09-78 | `F/saves/OpenRunRecord.cs:78`, `:110-111`, `:140` | `V/OpenRunRecordTests.cs:56` | closed |
| T-09-79 | Accepted, AR-06 | No test is needed | closed |
| T-09-80 | `F/RootSettings.cs:35`; `F/sound/SoundSettings.cs:40` | `V/ProfileSettingsTests.cs:176` | closed |
| T-09-81 | `F/campaign/TargetChoice.cs:224-237` | `V/TargetChoiceTests.cs:384`, `:95` | closed |
| T-09-82 | `F/campaign/RallyPrompt.cs:201`; `F/campaign/TargetChoice.cs:239-242` | `V/TargetChoiceTests.cs:76`, `:346` | closed |
| T-09-83 | `F/campaign/TargetChoice.cs:66-70`, `:286-297` | `V/TargetChoiceTests.cs:213`, `:225` (counts). No test sends a wrong row | closed |
| T-09-84 | `F/campaign/TargetChoice.cs:138-155` | `V/TargetChoiceTests.cs:325` | closed |
| T-09-85 | No `RichTextLabel` and no markup call exists below `F/`; `F/campaign/surfaces/TargetPanel.cs:291` is a label | `V/SessionNoticeTests.cs:308` for names. No own test for the list | closed |
| T-09-86 | `F/camp/CampCopyFormat.cs:18`; `F/camp/FoundationCampCopy.cs:220-226` | `V/PlayerTextTests.cs:65`; `V/CampCopyTests.cs:231` | closed |
| T-09-87 | `F/camp/FoundationCampCopy.cs:163`, `:183-187`; `F/camp/PlayerCopyIds.cs:9`; `L/player-text/scan.cjs` | `V/PlayerTextTests.cs:25` | closed |
| T-09-88 | `F/session/SessionRefusal.cs:35`; `F/session/FoundationServices.cs:76-80` | `V/FoundationLanProtocolTests.cs:187`; `S/persistence-guests.cjs:141`; `S/persistence-drivers.test.cjs:872` | closed |
| T-09-89 | `L/verification/asset-bindings.cjs:145-152` | `valid=180` in `09-18-SUMMARY.md:181` and `09-26-SUMMARY.md:174` | closed |
| T-09-90 | Accepted, AR-07 | No test is needed | closed |
| T-09-91 | `F/inventory/InventoryTexts.cs:31-39` | `V/InventoryTextsTests.cs:30`, `:38` | closed |
| T-09-92 | `F/hud/FoundationSpectatorPanel.cs:308-310`; `F/FoundationDisplay.cs:17`, `:22` | `V/SessionNoticeTests.cs:308`; window rows `S/persistence-window.test.cjs:604` | closed |
| T-09-93 | `F/hud/HudPaneAlarm.cs:68`; `F/hud/HudPaneCover.cs:41`, `:167-170` | `V/WarningTests.cs:33`, `:58` | closed |
| T-09-94 | `S/survivors-solo.cjs:18`, `:22-23` | `S/survivors-drivers.test.cjs:421`; refused samples in `09-REVIEW.md` (table of changed tests) | closed |
| T-09-95 | `F/hud/HudRunScene.cs:223`, `:230-233`; used by `F/hud/HudPaneAlarm.cs:151` and `F/hud/HudPaneVitals.cs:40` | No own test for the mouse rule | closed |
| T-09-96 | `S/survivors-inspection.cjs:308-325`; `S/persistence-inspection.cjs:80`, `:399` | `S/persistence-inspection.test.cjs:185`, `:463` | closed |
| T-09-97 | `S/persistence-inspection.cjs:326`, `:363` | `S/persistence-inspection.test.cjs:224`, `:302`, `:327`, `:600`, `:643` | closed |
| T-09-98 | `S/persistence-inspection.cjs:386`, `:409`, `:498` | `S/persistence-inspection.test.cjs:358` | closed |
| T-09-99 | `S/persistence-inspection.cjs:38`, `:60` | `S/persistence-inspection.test.cjs:656` | closed |
| T-09-100 | `L/game-tests/catalog.cjs:335` | `S/persistence-inspection.test.cjs:643`; `L/game-tests/catalog.test.cjs:991` | closed |
| T-09-101 | `L/lan-checks/windows-input.ps1:200`, `:204-205`, `:225`; `L/lan-checks/network.cjs:78` | `S/persistence-window.test.cjs:259`, `:277`, `:309` | closed |
| T-09-102 | `F/automation/DrawLayers.cs:12-37` | `V/DrawObserverTests.cs:21`, `:29`, `:39`; `S/persistence-window.test.cjs:63`, `:71` | closed |
| T-09-103 | `S/persistence-window.cjs` | `S/persistence-window.test.cjs:87`, `:119`, `:168`, `:184`, `:204`, `:450` | closed |
| T-09-104 | `S/persistence-guests.cjs:133-145`; `S/persistence-lan.cjs:276` | `S/persistence-drivers.test.cjs:872`; `S/persistence-prohibitions.test.cjs:152`, `:197` | closed |
| T-09-105 | `L/lan-checks/terminal.cjs:16-32`, `:55`; `S/persistence-session.cjs:99` | `S/persistence-drivers.test.cjs:131`, `:146`, `:158` | closed |
| T-09-106 | `V/saves/first-format.kzsave`, `V/saves/first-format-fight.kzsave` | This audit unpacked both: no address, no drive path, no home folder, no computer name and no account name | closed |
| T-09-107 | `09-REVIEW.md:3-10`: clean, revision `f805504b`, ten rounds, fresh agents | Since that commit only `.planning/` changed (`git diff --name-only`) | closed |
| T-09-108 | `09-REVIEW.md:436-455`: five weaker checks, each one judged | Rounds 1 to 10 of `09-REVIEW.md` | closed |
| T-09-109 | `.gitattributes:5` (`*.kzsave -text`) | `V/FirstFormatTests.cs:25`; `V/FirstFormatFightTests.cs:27`. The sums match the files | closed |
| T-09-110 | **Gap.** The rows are there (`09-REVIEW.md`, "Pictures"). Its table "Open points" says that no second look at the 347 pictures is recorded | In plan 23 an agent opened the pictures of the window rows, which show most of the same screens | closed after the audit |
| T-09-111 | `09-RENDERED-EVIDENCE.md`, one fixed line for each of the 8 passes, and "Proof for each requirement" | This audit compared the 8 lines with their reports: each commit agrees, each tree was clean, and the newest result of all 278 rows is a pass | closed |
| T-09-112 | `09-VALIDATION.md`, "Manual-Only Verifications": both rows say `open, for the creator`, and the approval is pending | The commit is not part of `origin/dev` as this PC knows it | closed |
| T-09-113 | Report of run `65a68009`: mode `phase-end`, phase 9, clean tree, 118 omitted rows, as on the page | Later changes were read in round 10 of `09-REVIEW.md`. The limit of `basic.pure` stays (U-188). Rows that count only by content are named on the page (U-189, U-190, U-204, U-210) | closed |
| T-09-114 | On 2027-01-01 the orchestrator searched the text of pull request 61, the comments for the issues 39, 46, 47, 51 and 53 and the text of one new issue before the first was sent. It looked for drive paths, user folders, the names of the account and of the computer, e-mail addresses and IP addresses. Nothing was found. A later change of these texts needs the same search | Closed by hand, no code | closed |
| T-09-115 | **Gap.** The yes of the sessions is in U-175. The free space before the start of plan 23 is on no page. `09-REVIEW.md:52` has only the number of plan 22 | All runs ended, and no report names a full disk | closed after the audit |
| T-09-116 | `F/network/ProtocolNotice.cs:47`, `:64`; `F/notices/SessionNotices.cs:36`; `F/world/FoundationPresentation.cs:96` | `V/SessionNoticeTests.cs:308` | closed |
| T-09-117 | `F/session/FoundationHostAdmission.cs:149-175`; `F/notices/NoticeLedger.cs:104`, `:129` | `V/NoticeLedgerTests.cs:42` | closed |
| T-09-118 | `F/session/FoundationHostAdmission.cs:43`, `:62`; `F/session/JoinedState.cs:31` | `V/SessionNoticeTests.cs:226`, `:268`, `:290` | closed |
| T-09-121 | `V/ConfigurationFieldTests.cs:45` names each field with its effect; `.planning` page `09-25-FIELDS.md` | `V/ConfigurationFieldTests.cs:45`, `:67`, `:92`; `V/ConfigurationUnknownFieldTests.cs:45` | closed |
| T-09-122 | `C/content/SessionSettings.cs:52` | `V/SessionSettingsTests.cs:57`; `V/ConfigurationFieldTests.cs:111` | closed |
| T-09-123 | `F/hud/PresentationSettings.cs:36-66` | `V/ClientFileTests.cs:201`, `:216` | closed |
| T-09-124 | `F/controls/ControlDefaults.cs:71-74`, `:78-110` (19 actions today) | `V/ClientFileTests.cs:106`; `V/ControlBindingsTests.cs:23`, `:98` | closed |
| T-09-125 | `L/asset-pipeline/content-chain.cjs:160-210`, `:216-230` | `L/asset-pipeline/content-chain.test.cjs:50`; 225 pairs, 0 stale in `09-25-SUMMARY.md:113` | closed |
| T-09-126 | `F/camp/CampCopyFormat.cs:18` | `V/PersistenceCopyTests.cs:119` | closed |
| T-09-127 | `F/camp/FoundationCampCopy.cs:22`, `:183`; `L/asset-pipeline/cases/text-data.cjs:223` | `V/PersistenceCopyTests.cs:24`, `:59`; controls at `text-data.cjs:466` | closed |
| T-09-128 | `F/setup/FaultText.cs:86-103` | `V/PersistenceCopyTests.cs:134` | closed |
| T-09-129 | `C/content/DefinitionFault.cs:25-26`; `C/content/DefinitionReader.cs:47` | `V/ConfigurationExampleTests.cs:86` | closed |
| T-09-130 | `L/asset-pipeline/content-chain.cjs:136`, `:216` | `L/asset-pipeline/content-chain.test.cjs:172`; `09-26-SUMMARY.md:174` | closed |
| T-09-SC | The phase changes three `.csproj` files. None of the changes touches a package, and no lock file or `package.json` changed | `git diff eedd6bc7 f805504b` over all project, lock and package files | closed |

### Closed, but with a thin proof

The code of these threats is there. Their test does not reach the whole rule.

- **T-09-03:** no automatic test asks for a hidden or locked field. A manual probe did it once.
- **T-09-83:** no test gives the list of targets a wrong row.
- **T-09-85:** nothing but the search in the code shows that the list uses no markup.
- **T-09-110:** 17 of 347 pictures were compared with their rows. The rest has only the look of its author.
- **T-09-95:** no test checks that the plate and the sign ignore the mouse.
- **Older passes:** most rows with a window have an older pass that holds only by content. After the repair of the hosted checks the verifier judged this again, see [09-VERIFICATION](09-VERIFICATION.md). The evidence page gives the reason for each why a later change cannot reach it.

### Plans that the code follows in another way

- **T-09-35:** `NoticePress` takes the press. The methods `Route` and `Covers` of the plan do not exist.
- **T-09-37:** a disk that hangs still keeps the player waiting (U-144).
- **T-09-57, T-09-88:** codes instead of texts since U-79, U-80 and U-99.
- **T-09-87:** the list of texts is `PlayerCopyIds.All` (U-97).
- **T-09-44:** a save above the limits of this release counts as one of another release (U-136).
- **T-09-124:** the plan names 15 actions, and the game has 19 now. The check asks for all of them.

## Rules N-01 and N-02

**N-01, no save holds the network address of a player: holds.** The header and the body have no field for a connection. Three tests save a run with a guest (`V/SaveFileTests.cs:436`, `V/SaveServiceTests.cs:486`, `V/DawnOnceTests.cs:199`). The judge `addresses` reads the real saves of these rows: `battle.cjs:119`, `exit.cjs:187`, `host.cjs:109`, `join.cjs:191`, `killed.cjs:339`, `loss.cjs:226`, `return.cjs:161` and `settings.cjs:465` below `S/persistence/`, and `S/persistence-lan.cjs:276`. Both tracked saves have none.

**N-02, no message to a guest holds a path of the host: holds.** A refusal is one of five code words (`F/session/SessionRefusal.cs:35`), and each side makes its text from its own catalog. The goodbye has no reason. The judge `paths` reads the records and the log of the guests (`S/persistence-guests.cjs:141`, `S/persistence/exit.cjs:241`, `S/persistence/killed.cjs:367`). Errors of a save with a path go only to the log of the host.

## Accepted Risks Log

The creator has not looked at these risks yet. The orchestrator of the unattended run decided the ones with a U number, and the plans decided the others.

| Risk ID | Threat Ref | Rationale | Where it is written | Accepted By | Date |
| --- | --- | --- | --- | --- | --- |
| AR-01 | T-09-13 | A save belongs to the computer. Another profile gets its linked survivor, or the one of the host | U-12 and U-13 in [09-DECISIONS](09-DECISIONS.md) | Orchestrator, unattended | Logged 2027-01-01 |
| AR-02 | T-09-50 | The host may choose phases of up to 1,800 s for the own run | U-04; `docs/content/fields.md:782` | Orchestrator, unattended | Logged 2027-01-01 |
| AR-03 | T-09-59 | A changed game can claim any version. It fails at the first message that it does not know | U-12 | Orchestrator, unattended | Logged 2027-01-01 |
| AR-04 | T-09-62 | The ID of a player is no secret. A changed game can take the survivor of a player who is away or silent for more than 2 s. A player who answers never loses the survivor | U-12; `docs/architecture/boundaries.md:21` | Orchestrator, unattended | Logged 2027-01-01 |
| AR-05 | T-09-69 | A guest can move the draw by joining again. This only changes which free survivor comes next | Only the threat table of `09-14-PLAN.md`, and this log | Plan, unattended | Logged 2027-01-01 |
| AR-06 | T-09-79 | Profiles of one account can read the settings of each other | Only the threat table of `09-16-PLAN.md`, and this log. U-14 decides where the files are | Plan, unattended | Logged 2027-01-01 |
| AR-07 | T-09-90 | A name in another script can turn the words around it | The threat table of `09-18-PLAN.md`. U-164 repaired the texts that begin with a name | Plan, unattended | Logged 2027-01-01 |
| AR-08 | T-09-SC | Seven plans accept the risk of packages, because they install none. This is true | Threat tables of the plans 01, 02, 10, 20, 21, 25 and 26 | Plan, unattended | Logged 2027-01-01 |
| AR-09 | T-09-37 | When a call to the disk never returns, the player waits at the exit save | U-144 | Orchestrator, unattended | Logged 2027-01-01 |
| AR-10 | T-09-73 | There is no limit for the number of messages of one guest. One update reads at most 64. A program that floods the host can delay the others | U-145; `docs/architecture/boundaries.md:23` | Orchestrator, unattended | Logged 2027-01-01 |
| AR-11 | T-09-55 | A session that ended stays in the list for up to 3.5 s | U-146; `docs/architecture/boundaries.md:25` | Orchestrator, unattended | Logged 2027-01-01 |
| AR-12 | T-09-38 | A goodbye can get lost in a long frame of the host. The survivor then waits up to 10 s | U-147 | Orchestrator, unattended | Logged 2027-01-01 |
| AR-13 | T-09-18 | The check sums find damage, not forgery. Who changes a save and its sums gets it loaded when its content passes every check | `09-04-PLAN.md`, and this log | Plan, unattended | Logged 2027-01-01 |

## New surface that no threat covers

No summary of the phase has a part "Threat Flags", so this list comes from the code. None of the points blocks.

| ID | Surface | What can happen | What limits it | Severity |
| --- | --- | --- | --- | --- |
| NS-01 | Memory of a crafted save | 64 MB of JSON can take several hundred MB in memory when somebody loads a foreign save. By design no number of rows is limited (`docs/architecture/saves.md`) | 32 MB file, 64 MB body, depth 64, no double or unknown fields | low |
| NS-02 | List of saves | Every file is read whole for its check sum, and nobody limits the number of files. A folder with thousands of large files makes the list slow | It runs on the worker and the screen can be left | low |
| NS-03 | A save decides how many dawn saves stay | `autosavesPerRun` comes from the files inside of the save. A foreign save with the value 1 removes older dawn saves of the same run ID at the next dawn | Range 1 to 100, only dawn saves, only the same run (`F/saves/SaveStore.cs:72`, `:255`) | low |
| NS-04 | Forged adverts | A sender can fill the list with 256 sessions, or name a known session ID first and hold its address for up to 2 s | 32 datagrams in a frame, 4,096 bytes, rows go after 3.5 s, a typed address works (`F/network/LanDiscoveryService.cs:147-168`) | low |
| NS-05 | Question packets | Each question makes a host advertise in the next update, so a flood of questions makes a flood of adverts on the LAN | One advert for each update | low |
| NS-06 | Local folders in tracked files | `09-18-PLAN.md`, `09-19-PLAN.md`, `09-22-PLAN.md`, `09-23-PLAN.md` and `09-21-SUMMARY.md` hold a full folder of the development PC. `game/content/packs/scale-pilot.json` holds one too, and it is older than this phase. The export takes every JSON file (`game/export_presets.cfg:9`), so it is delivered | No password and no address is in them | low |
| NS-07 | Links | The check for a link and the opening of the file are two steps. `open-run.json` is opened without the check | Only somebody with the same account can use it | info |
| NS-08 | Log of the host | Errors of a save with a full path stand in the log. A player who sends the log to others shows the path | The log stays on the own computer | info |
| NS-09 | Records for tests | A release build still writes frame records when the variables of the test tools are set. Since this phase they hold run names and the addresses of found sessions | Only somebody who starts the game with these variables | info |

**Looked at and found safe:**

- Path names inside of a save. A path is made only from a checked run ID, a number and one of three kinds. The 17 names of the rule files are fixed.
- Resource paths. No value of a save or of a host becomes a path of a picture or a scene. They come from fixed tables and from the delivered packs.
- Numbers out of range. Counters above half of their range are refused, and so are item sizes, links and tickets outside of their limits.
- Replacement and deletion. A save is a new file, is read back and then gets its name. Deletion takes the entry of the list and makes the path again.
- Settings files. They are at most 65,536 bytes, and a wrong file gives the default values. The list of profiles is at most 1 MB with depth 8.
- Return with a token. There is no token. The ID of the profile is the identity, see AR-04.

## Security Audit Trail

| Audit Date | Threats Total | Closed | Open | Run By |
| --- | --- | --- | --- | --- |
| 2027-01-01 | 126 | 122 | 4, of these 0 blocking | gsd-security-auditor, a fresh agent |
| 2027-01-01, after the repairs | 126 | 125 | 1, of these 0 blocking | The agent of the repairs. No new audit |
| 2027-01-01, before the pull request text was sent | 126 | 126 | 0 | The orchestrator. No new audit |

## Sign-Off

- [x] All threats have a disposition (mitigate / accept / transfer)
- [x] Accepted risks documented in Accepted Risks Log
- [x] `threats_open: 0` confirmed
- [ ] `status: verified` set in frontmatter

**Approval:** verified on 2027-01-02. All 126 threats are closed. The text of the pull request, the comments and the issue were searched each time before they were sent, without a hit (T-09-114).
