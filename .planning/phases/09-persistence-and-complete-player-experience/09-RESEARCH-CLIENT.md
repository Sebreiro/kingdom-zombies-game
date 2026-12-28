# Phase 9 research appendix: client and LAN

Written 2026-12-29. Branch `feature/09-persistence-and-complete-player-experience`, base commit `3f8e155d`.

How to read this file:

- Paths are relative to `src/godot-game/`. `F/` means `game/foundation/`. Numbers after a colon are lines in the current code.
- Everything is read from the code or the documents unless it is marked `[ASSUMED]`. No build, test or game window was run for these notes.
- "Locked spec" is `09-SPEC.md` plus `09-CONTEXT.md` (D-01 to D-16). R9 means requirement 9 of the spec, E-08 an edge row of it. The context wins where it differs.
- Size numbers (lines, methods, fields) come from a small counting script. The limits are 500 lines, 20 methods and 15 instance fields per type. Treat a value one below a limit as full.
- Counts of player-facing texts come from a scan script plus sorting by hand. They are approximate.
- New type, file and folder names are proposals. Existing names are exact.
- `09-UI-SPEC.md` was written at the same time as these notes (its approval is pending). For looks, places, texts and screen behaviour it wins. Section 22 lists where it differs from a suggestion here and what it still leaves open.
- Area A is the core and save part, area C is tests, runner and tools. Seams to them are named, not solved.

## 0. The short version

1. There is no main-menu screen between "Start" and a running world. `FoundationRoot.Enter` commits the profile, reads the files and starts the run in one call. The settings, Load and loading screens need a flow class of their own, because `FoundationRoot`, `RootScene`, `FoundationMenu`, `FoundationRunMenu`, `RunMenuPanel` and `HudRunScene` are at their size limits.
2. Five paths end a run today and none of them saves. Window close has no handler at all. Put all of them through one gate that saves first and disconnects guests after.
3. `Quit` closes the connection without the "end" message, so guests can only see a lost connection. Quit must drain first (at most 1.5 s).
4. A refused guest never sees which part differs. Its own decoder rejects the refusal, because every message is checked against the reader's own version first.
5. No release number exists anywhere: not in `project.godot`, not in a project file, not on the wire. R8, R17 and E-39 need one. The content identity on the wire is a fixed fixture string and says nothing about the real content.
6. The host allows a join only while a free living survivor exists. "Joined as a spectator without a death" does not exist in the core, the snapshot rules, the wire rules or the spectator screen. This is the largest hidden piece of work.
7. A join takes the free survivor with the lowest ID, not a random one. The random draw of the succession can be reused.
8. Guests read their own configuration files for damage, armor, prices, tower and building facts. With frozen or changed settings those texts become wrong. The host client has the same fault after a load. All 16 files are 73 KB as compact JSON and 13 KB after Brotli, so sending all of them once is cheap.
9. No text channel from the host to all peers exists. Joined, left and lost connection need a new reliable message.
10. Sound volumes and key bindings are stored per computer. R23 and E-50 ask for them per profile.
11. The map after a load and for late joiners works with the present design. It needs proof, not code.
12. About 330 player-facing texts in about 37 files are outside the catalog. The camp and campaign folders are clean.
13. The spec lists a retaliation warning. Phase 8 removed it by a creator decision, and the 0.1 specification says so in section 17.7 and A-46. See section 13 and open question 1.
14. An overlapping-target selector (R21, E-46, E-48) does not exist across kinds of targets. Today the game silently takes the nearer of a rally and a site, and either hides a body beside it.

## 1. Start path today

### 1.1 Types and steps

| Step | Where | What happens |
| --- | --- | --- |
| Wiring | `F/FoundationRoot.cs` `_Ready` 30-63 | Connects `Menu/Start`, `Menu/Host`, `Menu/Join`, `Menu/Quit`, `Menu/Sound`, `Menu/Controls`, `Browser/JoinAddress`. Builds `FoundationServices` and `FoundationMenu`. Ends in `ReturnToMenu` |
| Solo and hosted | `Start` 226, `Host` 232, `Enter(host)` 241-292 | Needs no running coordinator and a valid profile name (`_menu.CommitName()`). A host first closes the old connection, because the port must be free. Then `_services.Create`, `RootResources.Load`, `_coordinator.Start(...)`, `ShowWorld` |
| Files | `F/RootResources.cs` with `FoundationSession.RequiredRunResources` | Reads 16 files, at most 65 536 bytes each. A missing file is skipped without a message, so the core reports it later |
| Session | `F/session/FoundationCoordinator.cs` `Start` 78-99 | New session ID, actor ID and secret. `FoundationSession.CreateFromResources`, then `Connection.Host(port)` |
| Errors | `Enter` catch 283-291 | One general text on screen. The real reason goes only to `GD.Print("Recoverable scene entry: ...")` |
| Guest | `Browse` 294, `JoinAddress` 308-344 | `FoundationEndpoint.TryParse` (numeric IPv4 with an optional port, default 47778), `_coordinator.Join`, text "Connecting to X…", `_menu.Attempt` |
| World appears | `ShowWorld` 352-395 | The menu or browser stays until `readback.World` exists. Then `FoundationWorld.tscn` becomes child 1 |
| End | `_Process` 122-172, `ReturnToMenu` 422-444, `Quit` 446-454 | See section 2 |

`FoundationSession.CreateFromResources` goes through `SessionOpening.CreateFromResources` to `RunDefinitions.Load(read)`. That is where the settings screen and a save must inject other documents: the `read` delegate is the natural seam. The settings screen gives a delegate that returns changed documents, a loaded save gives one that returns the frozen documents.

DEBUG hooks at the same place: `FoundationAutomation.TakeFixture` (reads `fixture.request`) and `ShouldFailEntry`. Both must stay in the step that really starts the run, not in the step that opens the settings screen.

### 1.2 Room under the size limits

| Type | Lines / methods / fields | Room |
| --- | --- | --- |
| `FoundationRoot` | 485 / 18 / 15 | none |
| `RootScene` | 310 / 20 / 15 | none |
| `FoundationMenu` | 302 / 20 / 14 | none for methods |
| `FoundationRunMenu` | 351 / 20 / 14 | none for methods |
| `RunMenuPanel` | 411 / 20 / 14 | none for methods |
| `RunMenuModel` | 274 / 16 / 3 | small |
| `FoundationCoordinator` | 370 / 16 / 15 | none for fields |
| `HudRunScene` | 373 / 20 / 10 | none for methods |
| `FoundationSpectatorPanel` | 340 / 20 / 14 | none for methods |
| `FoundationSpectator` | 389 / 19 / 11 | one method |
| `FoundationProtocol` | 392 / 19 / 0 | one method |
| `FoundationHostAdmission` | 233 / 9 / 2 | good |
| `FoundationConnectionLifetime` | 265 / 10 / 9 | good |
| `FoundationGuestReplica` | 299 / 14 / 11 | some |
| `FoundationRunPublisher` | 269 / 13 / 4 | some |
| `FoundationRunRouter` | 309 / 15 / 2 | some |
| `RootCampaign` | 176 / 8 / 10 | good, but it is for campaign parts |
| `MenuBrowserPane`, `MenuProfilePane` | 183, 106 | good |
| `OutcomeState`, `OutcomeCard`, `DefeatScreen`, `OutcomeChoice` | 144, 170, 159, 66 | good |

The inspection and automation files (`FoundationAutomation` 329, `FoundationDiagnostics` 349, `FoundationDrawObserver` 428, `FoundationNativeRegression` 408) also read the menu.

### 1.3 Where the new screens go

- `F/Foundation.tscn` `Menu` is a 640 px column from y 24 to 696 and it is full: title, profile, name, New profile, Start 280, Host 344, Join 408, Quit 472, Sound and Controls 536, Error 592 to 664. `Load`, `Settings` and the recovery line (D-16) do not fit without a new layout.
- The focus neighbours are set by hand in the scene and are tested by `tools/gameplay-checks/menu-navigation.cjs`.
- The menu uses its own small theme with the default Godot font. That font falls back to system fonts, so names in any script show. `res://assets/ui/InspectionTheme.tres` does not (issue #51).

Recommended:

| Screen | Node | Owner | Opened by |
| --- | --- | --- | --- |
| Main menu, new layout | `Menu` (keep `Menu/Start`, `Menu/Host`, `Menu/Join`, `Menu/Quit`, add `Menu/Load`, `Menu/Settings`, `Menu/Recovery`) | `FoundationMenu` | start, return |
| Run settings | new node `Setup` with a stable `Setup/Start` | new `SetupScreen` | New run solo or hosted, a chosen save, defeat "New run" |
| Load | new node `Saves` | new `LoadScreen` | `Menu/Load`, defeat "Load save" |
| Loading | new node `Loading` | new `LoadingScreen` | a join, and also a local start if it is slow |
| Browser | `Browser` (exists) | `MenuBrowserPane` | `Menu/Join` |

Build the new screens in code with containers, like `RunMenuPanel`, so longer catalog text makes the card grow (R24). The start menu keeps its own older look. Rusted steel belongs only to a run (specification 17.1, 08-UI-SPEC).

R22 asks for Settings with Sound and Controls. Today both are direct buttons. Either keep both visible under a "Settings" entry that opens a small page, or keep the buttons and move them behind Settings. Recommended: one `Menu/Settings` button that opens the present pages of the run menu (`RunMenuModel` pages Sound and Controls already open alone from the main menu), with a first page that offers both.

## 2. Ending a run

### 2.1 Every path today

| Path | Today | Exit save in Phase 9 |
| --- | --- | --- |
| In-run menu, Leave | `RunMenuAction.LeaveRun` through `FoundationRunMenu.Apply` 287-302 to `ReturnToMenu` | host and solo: yes |
| In-run menu, Quit | `RunMenuAction.QuitGame` to `FoundationRoot.Quit` | host and solo: yes |
| Victory card, Main menu | `OutcomeChoice.AsksFirst`, then the leave question of the run menu | host and solo: yes, result "victory" |
| Window close, Alt+F4 | No handler. Godot quits at once | host and solo: yes, same page as Quit (E-08) |
| Defeat, Main menu | `ReturnToMenu` at once | no (D-08) |
| Defeat, New run | `OutcomeChoice` waits until the old session is closed, then `Enter(host)` | no. It must open the settings screen, not start |
| Defeat, Load save | does not exist. The row `outcome.load` exists | no. Opens the Load screen |
| Guest leaves or quits | `ReturnToMenu` or `Quit`, sends "bye" on leave | never (R15) |
| Host loss or host end on a guest | `_Process` 140-157 | never |
| Tree exit, crash, kill | `_ExitTree` closes everything | no. This is the D-16 case |

### 2.2 One gate

Add an engine-free state machine `RunExit` and send every row above through it.

| State | Leaves to | Shown |
| --- | --- | --- |
| Idle | Saving, or Leaving for a guest or after a defeat | nothing |
| Saving | Leaving on success, Failed on an error | "Saving…", input blocked, world keeps running |
| Failed | Saving (Retry), Idle (Return to play), Leaving (Leave without saving) | reason and three buttons |
| Leaving | Done | guests are told and drained |
| Done | the target | main menu, process exit, settings screen or Load screen |

The target (menu, quit, new run, load) is stored when the exit starts. A second close request while Saving or Failed changes nothing except that it may raise a menu target to quit.

Order towards guests (E-08). `RequestClose` starts `FoundationConnectionLifetime.BeginClose(drain: true)`, and that calls `Session.Close()` first. So the capture must happen before `RequestClose`, and `RequestClose` must wait until the file is written:

1. Capture the snapshot on the main thread. This is one step of the core.
2. Write, replace the old exit save, prune. Guests are still connected and the run goes on.
3. On success or on "Leave without saving": `RequestClose`. Each guest gets "end" and has up to 1500 ms to answer "end-ack".
4. When the coordinator is closed: go to the target.

If the host chooses Return to play, guests never noticed anything.

A question for the plan: progress made between the capture and the close is lost. Recommended: stop accepting host input while Saving, and do not pause the world. The write takes milliseconds [ASSUMED, area A measures it].

### 2.3 Quit and window close

- `Quit` calls `_coordinator.Close()` without a drain and then `GetTree().Quit()`. Guests then wait for the response timeout or see a transport disconnect. Change: `RequestClose`, keep `_Process` running until `Closed` or 1.5 s, then quit.
- Window close: set `GetTree().AutoAcceptQuit = false` once, and handle `NotificationWMCloseRequest` in `_Notification` of `FoundationRoot` (one new method, so room must be freed first).
- Outside a run a close request quits at once. On the settings, Load and loading screens it also quits at once. A pending join is cancelled first.
- Inside a run: with the run menu closed, window close opens the exit page. It does not ask "are you sure" again, because closing the window is the answer. It saves and quits, and shows the page only when the save fails.
- The inspection hub is another main scene (`run/main_scene.asset_inspection`). Its close behaviour must not change. Set `AutoAcceptQuit` in `FoundationRoot`, never in the project file.
- Automation that ends the process with `GetTree().Quit()` or a kill is not affected. A driver that closes the window by a window message would now start an exit save [ASSUMED that some driver does this; area C checks].

### 2.4 Texts that become wrong

`F/menu/RunMenuCopy.cs` `Note` 28-49 says that progress is lost, for every page and role. `RunMenuModelTests` (268) fixes that text. `campaign.defeat.next` ("Start a new run or return to the main menu.") and `campaign.defeat.host-note` also change, because Load is added.

### 2.5 Defeat screen

`OutcomeState.Defeat` gives the host `NewRun` and `MainMenu` and a guest `MainMenu`. Add `LoadSave` to `OutcomeButton` and `CampaignRequest`, and a text ID in `OutcomeCard`. `OutcomeLayout.Row` puts two buttons at half width. Three need a new row rule. With no save on the disk the button stays visible and disabled, or opens the empty Load screen. Recommended: open the Load screen, because E-49 already gives it an empty text and "disabled without a reason" is worse.

## 3. Notices

### 3.1 What exists

| Notice | Owner | Place and layer | Time |
| --- | --- | --- | --- |
| Move and action notes | `HudPaneVitals`, `HudPaneActions` through `HudRunScene` 367-372 | (24, 84), 274x26, z15 | 2 s |
| Camp notice and alarm | `F/camp/tabs/CampNotice.cs` | (24, 76), up to 580x36, z52. One label, a new text replaces the old | default, alarm 4 s |
| Inventory notice | `InventoryPanePopup` 88 | z52 | short |
| Rally message | `RallyPanel` 288 | z52 | short |
| Control transferred | `FoundationSpectatorPanel` 147-153 | below the hint, 432x42, z53 | 2 s |
| Main building damaged sign | `HudPaneAlarm` | (24, 113), z15, or 51 over panels | steady |
| Waiting for host | `Roster` | top right, (936, 4), z15 | steady |

There is no queue. Two texts in the same slot replace each other. `CampAlarmWatch` is the pattern for "once per start, and the first state of a connection is no news".

### 3.2 What to build

One new stack `F/notices/`: `NoticeLedger` (engine free: rows, order, times, IDs already shown) and `NoticePanel` (thin).

| Notice | Who sees it | Life | Source |
| --- | --- | --- | --- |
| "Saving…" | host | until the result | save service (area A) |
| "Saved", "Autosaved" | host | about 3 s | save service |
| Save failed + reason | host | until dismissed (D-11) | save service |
| "You are back as X", "You now control X" + reason, "No free survivor, you are spectating" (D-14 wording) | the player who joined, also the host after a load | about 6 s | entry kind, section 5.4 |
| "X joined", "X left", "X lost connection" | all (D-15) | about 4 s | new host message |

- Place: top right, under the roster in a LAN run. This corner is free of the slots above. The UI contract has the exact places for each open panel, and at most three rows.
- Layer: 58 or 60. It must lie above the run menu (57), because a host can open the menu while an autosave fails. `DamageTint` is at 58 and only a red border. `DefeatScreen` is at 59. 58 puts it under the defeat screen. It must be a later child than the damage tint.
- The dismiss button of a failed save must work with the mouse and must not take keyboard focus from the world. A focused control stops movement (`FoundationWorldInput`). Give it no focus mode, like the victory card buttons, and offer the same message on the Save page of the run menu for keyboard players.
- "Control transferred · survivor-07" shows an internal ID (issue #53). Replace it by the entry notice with the survivor name, in the same place (UI contract).

### 3.3 How a message reaches all peers

- The public world goes to every peer, but a single payload is sent unreliably, and it carries state, not events. A guest sees that a row left the roster and cannot know why.
- The reason exists only on the host as a string argument of `RemovePeer`: "left" for a "bye", "cancelled", "response-timeout", "connection-replaced", transport disconnect.
- Recommended: a new reliable envelope kind `notice` with an ID, a kind code (joined, left, lost) and the player label. The guest keeps the highest ID per session, so each shows once. The host puts the same row into its own ledger.
- Send "joined" only when a participant becomes ready, and "left" or "lost" only for one that was ready. Refused and cancelled joins send nothing.
- When the host ends the run, no "left" notices: `RequestClose` also removes peers.

## 4. LAN discovery and the list

### 4.1 Today

| Piece | Facts |
| --- | --- |
| `F/network/DiscoveryCodec.cs` | JSON with schema 1: id, name, host, port, occupied, availability, protocol, content. At most 4096 bytes. Name and host at most 1024 characters. `Decode` drops a datagram that is wrong in any part, without a message |
| `F/network/LanDiscoveryService.cs` | Multicast 239.255.77.77:47777. Query text "KZ8?" in two places (56, 189), tied to the protocol number by hand. One advert per second, a row expires after 3.5 s, at most 256 sessions. The address comes from the sender |
| `FoundationMenu.Advertise` 284-301 | Runs each tick while hosting. Name = profile name + "'s camp" |
| `F/menu/FoundationBrowser.cs` | One row per session ID, ordered by name and then session ID (ordinal). The order is stable (E-31) |
| `MenuBrowserPane.AddRow` 184-207 | Row of 64 px: name, host label (the address only when the label is empty), "n/4", availability. Text is cut with an ellipsis |
| Join button | Enabled only for `Available` and fewer than four. Protocol and content are never compared on the client |

### 4.2 What changes

| Need | Change |
| --- | --- |
| R9: the run name is the session name | `Advertise` takes the name from the run, not from the profile |
| R12: in progress | Every session is a running run, because Phase 9 has no lobby. The list still has to say it. The text "In progress" needs no new field. A defeated run is `Unavailable` |
| R12: compatibility and join status | One status per row, by priority: other version (which part), Full, Unavailable, Joinable |
| E-27 | "4/4 Full" and "3/4 Joinable" from `occupied` |
| E-28 | Show the host address in every row, next to the host name |
| E-30 | 40 characters in a script with 4 UTF-8 bytes are 160 bytes, so the datagram is no problem. The row is: the name label is cut. Give the name the full width and let it wrap to two lines |
| E-29 | The empty text exists but says "enter a host address below" while the field is not below (issue #53) |
| R12: manual address feedback | `FoundationRoot.JoinAddress` 308-344. After Join, the same loading screen and the same refusal page as for a row |
| Protocol | Add `release` and compare protocol, release and content. Keep schema 1 and read unknown newer adverts leniently: a row of another version must show as incompatible, not vanish. That needs `Decode` to accept missing new fields |

The query text "KZ8?" must not depend on the protocol number any more, or a host of another version never appears and E-39 cannot show in the list. Recommended: a fixed query text "KZ?" and the version only in the reply. The older version 8 does not answer that, which is fine, because it was never released.

`Availability` in `FoundationHostAdmission` 24-29 is `Available` only while `HasPlace` is true (free slot and free living survivor). With R13 a session without a free survivor still takes a spectator. It becomes: `Full` at four, `Unavailable` after a defeat, else `Available`.

## 5. Join, message by message

### 5.1 Today

| # | Message | Sender | Handling |
| --- | --- | --- | --- |
| 1 | `hello` (player ID, label, attempt ID, expected session ID) | guest, on connect | `FoundationHostAdmission.Admit` 127-179 |
| 2 | `reject` with a text | host | guest `Fail` |
| 3 | `baseline` (roster only) | host, after `Reserve` 181-204 and `Session.AddParticipant` | guest `InstallBaseline`, `FoundationGuestReplica` 269-298 |
| 4 | `ack` | guest | host `MarkReady`, private views, `BroadcastState` |
| 5 | `state` or `world-part`, `view-part` | host | the guest's first world. The world node appears |
| 6 | `ping` each 500 ms, `bye`, `cancel`, `end`, `end-ack` | both | lifetime |

Limits: join 30 s, response 10 s, in `FoundationConnectionLifetime`. The host admission window is a second literal of 30 000 ms in two places (`FoundationHostAdmission` 101, 225). `session-save.json` has the same numbers (`connectionLossSeconds` 10, `joinTimeoutSeconds` 30) and the code does not read them. The guest needs them before it knows the host, so it can only use its own file.

### 5.2 Refusal with the part named (E-39)

`FoundationProtocol.Decode` calls `Compatible` first for every message. When the versions differ:

1. The host cannot read `hello`. It answers `reject("Incompatible protocol or content.")`.
2. That reject carries the host's version. The guest's `Decode` throws the same error.
3. The guest shows its own general text. The host's reason is lost.

Fix: before `Compatible`, read a small fixed header that never changes shape: `ProtocolVersion`, `Release`, `ContentId`, `Kind`. When it differs, the reader builds `Incompatible(part)` from its own values and the header, and ends the join with that. The host does the same, to refuse. No reason text is needed on the wire, and both sides name the same part. Order: protocol, then release, then content.

- **Release:** nothing in the repository holds a game version: no `config/version` in `project.godot`, no `<Version>` in a project file. Create one place. Recommended: `config/version="0.1.0"` in `project.godot`, read once at start. AGENTS and engine-defects notes ask for care with `project.godot` changes [ASSUMED that a version line needs no separate approval; it changes no engine behaviour]. Area A needs the same value for saves.
- **Content:** `FoundationProtocol.Content` is a fixed string of fixture names. It is also checked inside each actor. Leave the actor check. Compute the real content identity once: a hash over the pack hashes. `game/content/pack-index.json` has hashes per pack [ASSUMED to be enough]. Leave out the 16 rule files (the index lists all configuration files), because the host sends its own (section 8) and a guest with other rule files must be able to join. Leave out `docs/content/fields.md` and `local-preferences.json` too, they change nothing in a run.
- **Wording:** give "yours" and "the host's" values for protocol and release. For content only "different game content", because a hash helps nobody. No path (N-02).

### 5.3 Reason codes

`F/FoundationCopy.cs` `Error` maps reasons by the first words of a text ("Full", "Ended", "Duplicate profile", "Incompatible", "Join timed out", "Connection lost", "The host ended"). `OutcomeState.Farewell` also compares a text. Replace the texts with an enum `SessionReason` and optional values. Only the screen turns a code into a catalog text. This is needed for R24 as well, and it should be an early plan, because most later plans add a reason.

### 5.4 Which survivor (R13, R14)

Today `RunPopulation.Reserve` takes `Candidates().FirstOrDefault()`, so the lowest ID. It returns null without a candidate and `AddParticipant` then refuses.

Recommended decision on the host, inside the lock of `SessionRoster.AddParticipant`:

| Case | Result | Entry kind |
| --- | --- | --- |
| Known player, last survivor alive and free | the same survivor, role untouched | `Returned` |
| Known player, last survivor dead | random free one | `AssignedDead` |
| Known player, last survivor controlled by somebody | random free one | `AssignedTaken` |
| New player | random free one | `Assigned` |
| No free survivor | no lease | `Spectating` |

- Random source: `RunSuccession.Choose` 223-241 with `SuccessionState` (seed and draw position, saved in the snapshot). It is private and draws nothing when only one candidate exists. Reuse it for joins. It is a stream of its own, so loot and waves do not move. Tests that compare a succession after a join with stored numbers change.
- `Session.AddParticipant` runs on one thread and under a lock. Two joins in one frame are handled in the order of the poll. So E-32 and E-34 hold by construction, and only need tests. The reservation is made at `hello`, not at `ack`, so a joiner that never finishes holds a survivor for up to 30 s. That is acceptable. On cancel or timeout the lease goes back.
- The guest must be told the kind. Add it to `baseline`. The survivor name is in the public actor row [ASSUMED that every actor row carries the name; the map legend and camp rows do].

### 5.5 Spectator without a death

This needs work in five places. Area A owns the first two.

| Place | Today | Needed |
| --- | --- | --- |
| `SessionRoster.AddParticipant`, `RunPopulation.Reserve` | no lease means no join | a participant without a lease, with a camera place at the main building |
| `core/snapshot/SnapshotPopulationValidation.cs` 60-70 | each participant has a lease or a retired death lease, else "PARTICIPATION" | a third allowed state, or the autosave during such a session fails |
| `RunSuccession` `Read`, `Check`, `Settle`, `AssignSuccessor` | a ticket needs a death. Without one it returns `StaleDeath` | a request without a death |
| `ProtocolFrame` (`ValidAction`, `ResultFrame`, `MatchesActionControl`) | "respawn" needs `Epoch > 0` equal to the death generation | generation 0 allowed for a player who never had a survivor |
| `F/hud/FoundationSpectator.cs` | `CanRespawn` needs `_deathEpoch > 0`. `Status` is empty. `StartDeath` takes the camera from `DeathX` | a "never controlled" state with its own text |

Recommended: place such a player in the waiting queue at the join. A join is an explicit request for a survivor, so the next free survivor, for example a recruit, completes it. Then the wire rule for "respawn" needs no change, because the guest never sends one, and only the status view and the camera need the new state. Specification 10.2 says "a player who has not requested Respawn remains unassigned". That sentence is about a player after a death. Record the reading in `09-DECISIONS.md`.

The existing status text "Waiting for a survivor" fits. Previous, Next and the teammate list work without a death [ASSUMED, `UpdateFollow` and `ReadTeammates` have no death rule].

### 5.6 Loading screen (D-13)

| Stage | Shown when |
| --- | --- |
| Connecting | after Join until the transport connects and `hello` is sent |
| Receiving the world | from `baseline` until documents, first complete world and private status view are there |
| Ready | for a moment, then the world |

- Shown: session name (from the row, or the address for a manual join until the host's name arrives), stage, Cancel. Cancel sends `cancel` before the baseline and `bye` after it, as today.
- "The world appears only when control or the spectator view is granted": today the world appears with the first public world. Add the condition that the "status" view is installed. `FoundationSpectator.Observe` already holds until it exists.
- Error: back to the LAN sessions screen with the reason in its feedback line (UI contract UA-18). A lost or ended host goes to the main menu.
- `Roster` `Ready` becomes true at `ack`, before the guest has a world. The host then already lets it act, and its survivor stands in the world without a player. That is short and safe today. With documents to send it gets longer. Send the documents before `ack`.

## 6. Leaving and coming back

- A guest sends the `PlayerId` of its local profile (a GUID per profile, `LocalProfileService`, stored in `profiles.json`) and the display name as `label`. So the stable identity of specification 10.3 exists and it is per profile.
- A second client with the same profile gets "Duplicate profile is already connected.". This also hits a player who comes back quickly after a crash: the old connection counts until the 10 s response timeout. `RetireReplacedConnection` helps only for the same transport sender. Recommended: allow the newcomer when the old connection has been silent for more than 2 s, and otherwise say "This profile is still connected. Try again in a few seconds." [ASSUMED values].
- On leave, `RunPopulation.Release` drops the lease. The survivor keeps `RunSurvivor.Role`. The camp policy skips a survivor only while it is leased, so R14 "works again under its remembered role" already holds. It needs a test.
- No memory from player to survivor exists after the lease is gone. The host must keep `PlayerId` to last survivor ID in the run state and in the save (seam to area A). Update it at join, at a succession and at a leave.
- After a load, all guest participants, leases and waiting tickets must be released, and only the links stay. Else a loaded run has "ghost" players in 4 slots.
- `FoundationSnapshot` requires the host as binding "local", slot 1, ready. A save loaded by another profile on the same computer needs a rule. Recommended: the loading profile takes the host's seat and the host's survivor, and the links of other players stay.

**Trust.** The full roster with each `PlayerId` is public in each state message. A guest could read another player's ID and join with it after that player left. It would get that survivor. The specification asks only that nobody steals a controlled survivor, and it excludes accounts. The game is for a trusted LAN. Recommended: accept it and write it down. If a cheap step is wanted: stop publishing `PlayerId` of others and publish the binding ID only.

## 7. Host-only controls

- A guest action goes through `FoundationProtocol.Decode`, `ProtocolFrame.KnownAction`, `FoundationHostAdmission.ReceiveHost` and `FoundationRunRouter.ReceiveRunAction` 25-73. An unknown action kind or envelope kind fails in `Decode`. The host counts it in `Link.RejectedPackets`, records "packet-rejected:invalid" and sends no answer.
- No message kind for save, load or settings exists. **Do not add one.** A request that has no kind cannot be granted. `DismissVictory` shows the local pattern: the coordinator does nothing when `_session` is null.
- The guest's run menu shows no Save entry (R15). `RunMenuModel.EntriesOf` 34-46 already differs by role.
- Proof for the crafted request: a test peer sends raw envelopes with the kinds `save`, `load`, `settings`, and `action` frames with the same kinds, twice (E-35). Checks: `RejectedPackets` grows each time, the run snapshot before and after is equal, the save folder is empty, and a normal camp action of the same guest still works. `tests/verification` has the harness for raw packets (`FoundationHarnessConnection`, `FoundationTestConnection`).
- R15 says "rejected". Is a silent drop enough? Recommended: yes, because the test can see the counter.

## 8. Where guests get the rules of the run

### 8.1 Who reads which file on the client

| File | Reader | Shows |
| --- | --- | --- |
| `items.json`, `combat.json` | `F/inventory/InventoryDocuments.cs`, `InventoryItemFacts` | weight, damage, armor |
| `buildings.json` | `CampBuildingLoader`, `CampBuildingFacts`, `GameSound` | cost, tiers, build facts |
| `structures.json`, `towers.json`, `inventory.json`, `buildings.json` | `F/world/FoundationAppearanceAssets.cs` 97-101, 150 (`CampArt`) | art places by tier |
| `zombies.json` | `F/campaign/surfaces/SplashView.cs` | spit radius |
| `local-preferences.json` | `SoundVolumes` | sound defaults, a personal preference |

The host client reads the same packaged files. So the fault is not only on guests: after a load of a save with other frozen values, the host sees wrong facts as well. These readers are cached for the whole process, not per run.

### 8.2 Size

| Set | Compact JSON | Brotli |
| --- | --- | --- |
| all 16 files of `RunDefinitions.DocumentPaths` | 72 948 B | 13 381 B |
| largest file, `items.json` | 12 997 B | 1035 B |
| `structures.json` | 10 293 B | 1927 B |

One message is at most 32 768 bytes. So the documents need parts, like `world-part`, over the reliable channel. Three parts uncompressed, or one if packed as a compressed block.

### 8.3 Recommendation

- Send all 16, once per join, between `baseline` and `ack`. Do not send only the few that a screen reads today: the next screen would need another one, and one complete set is also what the save keeps.
- New type `RunDocuments` on the client: path to bytes, for one run. Filled from the coordinator (host: the documents of the session, guest: the received ones). Every reader of the table takes it instead of `res://`. It is dropped with the run.
- The receiver checks: exactly the 16 known paths, each at most 65 536 bytes, valid JSON. A wrong set ends the join with the reason "incompatible content".
- The host serves the exact text that its session uses. Area A must offer it: a read-only property of the session with path and bytes.
- `local-preferences.json` and `presentation.json` are not in the 16 and must never be in a save or on the wire (R23).

## 9. Losing the host

- Today: `ReceiveHostEnd` gives "The host ended the session. Host or join another session.". `Expire` gives "Connection lost: the host stopped responding…" for a ready guest, else "Join timed out after 30 seconds…". `Fail` closes once, so the text shows once (E-37 holds).
- Gap for E-38: a guest that still joins gets the join timeout text when the host dies, and an "end" before the baseline is ignored, because `IsCurrentHostMessage` needs the accepted host. Fix: after the transport connected once, a lost transport or an "end" is `HostLost` or `HostEnded`, not a timeout.
- Where it shows: `_Process` 140-157 puts it in the browser when that is visible, else in `Menu/Error`. With the loading screen: a lost or ended host always shows in the main menu (E-38), a refusal or a timeout in the LAN sessions screen.
- The day of a defeat stays in the text (`OutcomeState.Farewell`). Keep that with a code instead of the text comparison.

### Recovery line (D-16)

- Needs a small file outside the saves, for example `open-run.json` per profile: run ID, mode (solo or hosted), start time. Written when a host or solo run starts, removed on every orderly end, also after a defeat.
- At the start of the program: file exists and the run has at least one save, so show one line with one button. File exists and no save: remove it, no line (E-36).
- The button opens the locked settings screen for the newest save of that run.
- It disappears when the player starts that run again, starts another run, presses Dismiss, or deletes the last loadable save of the run. It stays across program starts until then.
- Two copies of the game on one computer (common in our LAN tests) share the file. Store the process ID and start time, and ignore a record whose process still runs [ASSUMED necessary].
- "Last save" is the newest loadable save of all kinds.

## 10. Map knowledge

- `core/projections/CampaignProjections.cs` builds one public world. It is equal for the host, guests, spectators and late joiners. `Explored` holds all span borders. Portals appear only on explored ground. Hostile actors, bodies and loot are filtered to what living survivors see. The next known portal at a rally is null while it is unexplored.
- `F/campaign/MapModel.cs` reads only public rows, keeps markers inside explored ground and never shows zombies.
- `CampaignWorkspace.Observe` lets a spectator open the map.
- The snapshot has `Campaign.Explored`. So a load restores the map.

So R19 needs no new code for late joiners and spectators. Needed proofs: equal `Explored` rows on host and late guest; save, load, equal rows; a spectator's bytes never contain an unexplored portal; nothing about hidden zombies on the wire. The bytes test matters more than the picture, because a leak could sit in a row that no screen draws.

One gap: with everybody dead or spectating there is no living viewer, so visibility comes from nobody. That is the defeat case and correct.

## 11. Panel rules

### 11.1 How input ownership works

- Chain of `IInputWorkspace` with `CapturesWorld` and `Handle(command)`: run menu, `CampaignWorkspace`, `FoundationBagWorkspace`, `FoundationCampWindow`, `FoundationInventoryWorkspace`.
- `FoundationWorldInput.Refresh` sets the input context. A change clears held keys, and a key counts again only after it was released.
- World input also stops while any control has GUI focus.
- Escape order: the innermost panel steps back first (menu, drag, list), then the panel closes, then Escape opens the run menu (E-47). Not while a text field is being edited.
- Panels close when their access is lost (`CampWindowClosing`).
- A drag that is released outside a grid keeps the item (specification 13.2). Covered by existing Survivors tests [ASSUMED complete for Phase 9 screens, which have no drag].

### 11.2 What a new surface must do

| Surface | Rule |
| --- | --- |
| Save page, exit-failed page | A page of the run menu, so it inherits context, focus, Escape and layer. Needs the model and panel split first, because both are full |
| Settings, Load, loading, delete question | Outside a run. They need a small screen stack: only the top one is visible and gets Escape, `Menu` is hidden below, focus goes in at open and back to the opener at close |
| Text and number fields | `IsEditing` must cover them, or M, I, E and Escape act while typing. Escape in a field ends editing first |
| Enter and Space | `PressFocused` presses the focused button only while the coordinator is not ready. That fits the menu screens |
| Notices | Take no focus, ignore the mouse except the dismiss button |

### 11.3 Overlapping targets (R21, E-46, E-48)

What E does today, in this order:

1. The main building wins over everything. `RallyReach` offers no rally there, and `DecideSite` needs `AtMainBuilding: false`. E opens the camp window.
2. Else the nearer one of a rally and a site, at the same distance the smaller ID (`F/campaign/RallyReach.cs` 30-98). A rally sends or recalls at once. A site opens its panel (`FoundationCampInteraction.DecideSite` 210-226), and the open panel lists the other sites in reach.
3. Else nearby inventories. Exactly one opens. With more, the inventory shows its own list "Choose a nearby inventory" (`InventoryPaneNearby`).

So a body beside a rally or a site cannot be reached with E, and of a rally and a tower only the nearer one can. The rally point is 5 u inside the outer wall and the tower 4 u, both with 3 u reach, so they always overlap.

Build one engine-free `TargetChoice` after the UI contract: E with one target acts as today, E with two or more opens the selector. The order is by kind and place, not by distance, so rows do not jump. `RallyReach.Winner` then no longer picks between a rally and a site, but it stays for the case of one target. The prompt and the camp window ask it both, so change them in one plan.

Risk: this changes E at every rally point beside a tower. About three test files and several drivers press E there. A driver step "choose the rally row" belongs in the same plan.

## 12. Text catalog

### 12.1 How it works

- Files: `game/content/text/en.json` and `expanded.json`, loaded by `F/camp/CampCopyLoader.cs` in `RootScene` as `RootScene.Copy`. `FoundationCampCopy.Text(id)` and `Format(id, args)`. A missing ID throws `CAMP_COPY_MISSING`. So E-51 holds in a run, but only when the text is drawn.
- **Generated.** `tools/asset-pipeline/cases/text-data.cjs` writes `en.json`, `expanded.json`, `packs/text-data.json`, the pack hashes and `docs/content/fields.md`. New rows go into that script. Phase 9 needs a new block (for example `SESSION_COPY`, source 09-UI-SPEC) and an entry in `TYPES` for each new placeholder name.
- `expanded.json` holds the text, a dash, "Extended inspection label:" and the text again, so about twice the length. It is the layout test of R24.
- The menu, the connection code and the profile code have no copy object today. The loader must run in `FoundationRoot` before the menu is built, and `RootScene` gets the same object.
- If the catalog itself is damaged, the start menu cannot show a catalog text. One fixed English line stays allowed for this case only.

### 12.2 Rows that exist and are unused or partly used

`save.*` (confirm-unsaved, end-unsaved, failure, incompatible, missing-definition, retry, saving, success), `session.*` (guest-leave, host-exit, leave, return, save-end, stay), `warning.*` (damage, disconnect, equipment, full, money, muted, night, target), `outcome.load`, `controls.*` (conflict, reset, confirm-reset, keep, prompt, unbound). Use them first. Check their wording against D-11 to D-16.

### 12.3 Texts outside the catalog

| Group | Files with approximate counts |
| --- | --- |
| Menus and settings | `ControlCopy` 55, `RunMenuCopy` 37, `Foundation.tscn` 22, `FoundationCopy` 8, `FoundationBrowser` 5, `FoundationRoot` 5, `FoundationMenu` 4, `MenuProfilePane` 4, `LocalProfileService` 4 |
| Connection | `FoundationHostAdmission` 7, `FoundationCoordinator` 7, `FoundationConnectionLifetime` 3, `FoundationGuestReplica` 2, `LanDiscoveryService` 1 |
| HUD and spectator | `FoundationHudState` 14, `HudPaneActions` 10, `FoundationSpectatorPanel` 7, `FoundationSpectator` 5, `HudPaneVitals` 5, `FoundationHud` 4, `HudPaneCover` 1, `FoundationView` 1 |
| Inventory | `InventoryPaneStorage` 18, `InventoryPaneSend` 17, `InventoryPaneMenu` 16, `InventoryPaneStash` 11, `InventoryPaneNearby` 11, `InventoryItemFacts` 8, `InventoryPaneBags` 8, `InventoryTargetLabels` 3, `InventoryPaneTarget` 3, `InventoryPaneScreen` 2, `InventoryPaneExternal` 2, and one each in `FoundationInventoryWorkspace`, `InventoryPaneTiles`, `InventoryPaneGround`, `InventoryPaneDetails` |
| Total | about 330 in about 37 files |

- Configuration errors: `RunDefinitions.Read` throws `RUN_DEFINITION_INVALID <path>: <message>` with English messages written for developers. For R10 the core must give file, field, value and a reason code. The screen builds the sentence from the catalog. File names, field names and values are data, not catalog text.
- `HudPaneVitals.Emphasize` colours a text by its first words ("Too much", "Not enough"). That must become a code before the text moves.
- The HUD shows two values as sent by the host: rest and load state. They are codes and need a catalog mapping.
- "Player N", the default profile name, is a text that is then stored. Take it from the catalog once, at creation.

### 12.4 A test that finds a literal

- Parse `F/**/*.cs` with Roslyn. Take string literals and interpolated strings that contain a letter and that are (a) assigned to `Text`, `TooltipText`, `PlaceholderText`, `AccessibilityName` or `Title`, or passed as a parameter named `text`, or (b) contain a space and a lower-case word. Leave out exception arguments, `message:` arguments, `GD.Print`, event names, node paths and the `automation` folder.
- Read `text`, `placeholder_text` and `tooltip_text` lines in `.tscn` files.
- Keep a short allow-list with a reason per row (product name, "·", units inside formats).
- The literal test should start with a list of the known files and shrink it plan by plan. It passes with an empty list at the end.
- A second test formats every row ID used in code against both catalogs (E-51).
- `F/inspection` is not the game screen. The hub is out of scope [ASSUMED, the hub is a developer view].

## 13. Critical warnings (R25)

| Warning | Exists | Where | Hidden by |
| --- | --- | --- | --- |
| Damage to yourself | yes | red border and health pulse, `DamageTint` z58, works muted | only the defeat screen |
| Main building damaged | yes | `HudPaneAlarm`, moves to z51 over full screens. Notice 4 s, z52 | the run menu (57) dims it |
| Approaching night | yes | the clock plate, last 30 s: "Night is close", "!" and colour, `FoundationHudState.NightWarningMilliseconds`. At (636, 8, 290x24), z15, or z51 over the inventory and the camp window | the run menu dims it. The map window starts at y 112 and does not cover it |
| Disconnection, own | yes | `Roster` "Waiting for host…", then the main menu message | z15. The inventory closes by itself. The run menu has its own page state |
| Disconnection, others | no | D-15 notice | new |
| Retaliation | no, on purpose | see below | |

R25 says "when a panel is open". The one real gap is the run menu: its dim layer covers the clock and the alarm sign at 62 percent. Recommended: raise the clock plate, the alarm sign and the roster line above 57 while the run menu is open, as `HudPaneCover` already does for full screens. Then check at the Controls page, the widest one, that nothing overlaps.

There is no message when night begins. `warning.night` ("Nightfall: civilians return to safe reachable work.") is unused. The spec asks for "approaching night", which exists.

**Retaliation.** 09-SPEC R25, its acceptance line 242 and E-53 name four warnings with retaliation. Against that stand:

- Creator decision D-08 of Phase 8, and ZOMB-06 in `REQUIREMENTS.md`: "without a warning".
- Specification 17.7 replaces the sentences of 13.1 and 13.4. A-46 says "critical warnings, which do not include retaliation".
- `tests/scenarios/campaign-prohibitions` proves that nothing announces it.

Sections 13.1, 13.4 and 12.2 of the specification still have the old words, and 09-SPEC took them from there. Nothing in the Phase 9 discussion says that the creator wants the warning back. See open question 1.

## 14. Player preferences

- `preferences.json` (sound) and `controls.json` (keys) are both a `LocalSettingsFile` with schema 1, written atomically, and a newer file is kept. Both lie directly in `RootPlaces.ProfileDirectory()`. `RootScene.Restore(directory)` reads them once at start (`FoundationRoot.cs:48`).
- So they are per computer. R23 and E-50 want them per profile. Specification 17.5 and 17.10 and one text in `RunMenuCopy` say "on this computer". Those sentences change with R27.
- Recommended: `profiles/<player id>/preferences.json` and `controls.json`. On a profile change call `SoundSettings.Restore(file)` and `ControlSettings.Restore(file)` again. Both already replace the file object. A pending sound save (500 ms settle time) of the old profile must be written before the switch.
- Migration: a profile without its own files reads the old shared file once. Do not delete the shared file.
- A profile can change only in the main menu, so nothing switches during a run.
- What a loaded save could overwrite: nothing today, because the snapshot has no preference. The danger is the frozen configuration. It may hold the 16 rule files only. Test: change volume and one key, load an older save, both unchanged, and the save file contains neither.

## 15. The table of specification 13.1

| Surface | Exists | Missing |
| --- | --- | --- |
| Main menu | new solo run, hosted run, LAN list, manual address, sound, controls, exit | load, one settings entry, settings screen before a start, recovery line |
| Host/lobby | session address, participants, capacity in the roster panel | session name, resume through the locked screen, join and compatibility status. There is no lobby. The settings screen plus the roster serve the row. Record this reading |
| HUD | health, stamina, money, weight state, equipment, arrows, quick slots, day, day or night, stage, warnings | session and save notices. Health shows decimals, "1/4 player" is wrong grammar (issue #53) |
| People menu | complete (Phase 7) | nothing found |
| Food sale | complete (Phase 7) | nothing found |
| Inventory | complete (Phase 6) | texts in the catalog. Tooltips repeat the label (issue #53) |
| Shared stash | complete (Phase 6) | texts in the catalog |
| Nearby NPC, corpse, loot | target, contents, gear, distance feedback | selector across kinds (section 11.3) |
| Site, structure | complete (Phase 7) | selector across kinds |
| Rally point | complete (Phase 8) | selector across kinds |
| Minimap | strip and map with discoveries, teammates | names on the strip are slot numbers, the legend has the names |
| Spectator | Respawn after the delay, status, Previous, Next, teammate list, automatic completion | the state without a death (section 5.5), transfer notice without an internal ID |
| Save/load | nothing | the whole row |
| Victory/defeat | card and defeat screen | Load on the defeat screen |

"Complete" is judged from the code and the Phase 6 to 8 contracts, not from pictures. R22 asks for the check at 1280x720 and at the second size, with the expanded catalog. Plan it as real captures with a look at each.

Issue #51 (no fallback font in `InspectionTheme`) touches this row by row: non-Latin player and run names show as boxes in the run menu, the HUD roster and any new screen with that theme. E-30 and E-52 fail without a fix. Set a system font fallback, or ship a font with more scripts. Recommended: `SystemFont` as the last fallback in both the theme file and `StyleTheme`.

## 16. Recommended architecture

```
Main menu ── New run / a save / defeat New run ──> SetupScreen ── Start ──┐
    │  └─ Load ──> LoadScreen ── chosen save ──────────┘                  │
    └─ Join ──> Browser or address ──> LoadingScreen                      │
                                            │                             v
                                            └──────────────────> RunFlow.Enter ──> world
in-run menu, window close, victory, defeat ──> RunExit ──> save (area A) ──> RequestClose ──> target
```

| New piece | Kind | Job |
| --- | --- | --- |
| `F/setup/RunFlow` | thin, holds engine objects | takes `Enter`, `JoinAddress`, `ReturnToMenu`, `Quit` out of `FoundationRoot`. The only place that creates and retires a coordinator |
| `F/setup/RunExit` | engine free | section 2.2 |
| `F/setup/SetupModel`, `SetupRow` | engine free | rows, steps, typed value, range, changed mark, reset, locked mode, run name rule (1 to 40 after trim) |
| `F/setup/SetupScreen` | thin | D-02, D-04, D-09, D-10 |
| `F/setup/LoadModel`, `LoadScreen` | engine free, thin | two panes, six facts, delete question, damaged rows |
| `F/setup/LoadingScreen` | thin | D-13 and refusals |
| `F/notices/NoticeLedger`, `NoticePanel` | engine free, thin | section 3.2 |
| `F/session/SessionReason` | enum with values | section 5.3 |
| `F/session/RunDocuments` | engine free | section 8.3 |
| `F/campaign/TargetChoice` with a panel | engine free, thin | section 11.3 |

Rules: a model per screen with no engine type (the test project compiles all of `F/`, so models are unit testable), thin panels, no new method in a full class except one call. Folder names must be one lower-case word and must not repeat an engine or project type name. `setup` and `notices` look free [ASSUMED, the style check decides].

Seams to area A (core and saves):

| Name | What the client needs |
| --- | --- |
| Start | a session from given documents, run name and optional snapshot |
| Documents | the 16 documents of the session, read-only |
| Settings | apply the changed values to documents, with ranges, and errors with file, field, value and reason code. `firstScheduledNight` with `openingWaveFreeDays`, and `intervalDays` with `escalationIntervalDays`, must stay consistent |
| Saves | list with six facts and damaged rows, save with a kind, delete, load, all with reason codes. No path in the message for guests (N-02) |
| Participants | the join result with an entry kind, participants without a lease, player to survivor links |
| Release | one constant for saves and the wire |

Seams to area C (tests): the drivers press `Menu/Start` or `Menu/Host` and expect a world. Keep the node names, add `Setup/Start`, and add one helper that presses both. `fixture.request` stays valid at the second press.

## 17. Recommended decomposition

| ID | Piece | Tasks | Creates | Changes | Needs |
| --- | --- | --- | --- | --- | --- |
| B1 | Reason codes and the catalog for all | 3 | `SessionReason`, `SESSION_COPY` block, the literal test with a start list | `FoundationCopy`, `FoundationConnectionLifetime`, `FoundationHostAdmission`, `FoundationGuestReplica`, `OutcomeState`, `text-data.cjs` | UI contract |
| B2 | Room in the root, one exit gate | 3 | `RunFlow`, `RunExit` | `FoundationRoot`, `FoundationRuntimeState`, `OutcomeChoice` | B1 |
| B3 | Protocol 9: header, release, content identity, refusal | 3 | header reader | `FoundationProtocol`, `FoundationEnvelope`, `FoundationHostAdmission`, `DiscoveryCodec`, `LanDiscoveryService`, `SessionAdvertisement` | B1, A: release |
| B4 | LAN list | 3 | row status model | `FoundationBrowser`, `MenuBrowserPane`, `FoundationMenu.Advertise` | B3 |
| B5 | Join and return on the client | 3 | entry kind on `baseline`, spectator without a death | `FoundationHostAdmission`, `FoundationGuestReplica`, `FoundationSpectator`, `FoundationSpectatorPanel`, `ProtocolFrame` | B3, A: participants |
| B6 | Rules of the run to every client | 3 | `RunDocuments`, `document-part` | the readers of section 8.1, `FoundationRunPublisher`, `FoundationGuestReplica` | B3, A: documents |
| B7 | Loading screen, host loss | 3 | `LoadingScreen` | `RunFlow`, `FoundationConnectionLifetime`, `FoundationMenu` | B2, B5, B6 |
| B8 | Notices | 3 | `NoticeLedger`, `NoticePanel`, envelope `notice` | `RootCampaign` or a new composition class, `FoundationHostAdmission` | B5 |
| B9 | Main menu layout and settings screen | 4 | `SetupModel`, `SetupRow`, `SetupScreen` | `Foundation.tscn`, `FoundationMenu`, `RunFlow`, the shared driver helper | B2, A: settings and start |
| B10 | Load screen, delete, defeat Load | 3 | `LoadModel`, `LoadScreen` | `OutcomeState`, `OutcomeCard`, `DefeatScreen`, `OutcomeChoice` | B9, A: saves |
| B11 | Save page, exit save, window close, quit | 4 | exit page | `RunMenuModel`, `RunMenuPanel` (split first), `FoundationRunMenu`, `RunFlow`, `FoundationRoot` | B2, B8, A: saves |
| B12 | Recovery line | 2 | open-run record per profile | `RunFlow`, `FoundationMenu` | B10, B11, B13 |
| B13 | Preferences per profile | 2 | none | `RootScene.Restore`, `MenuProfilePane`, `LocalProfileService`, `SoundPreferenceFile`, `ControlBindingFile` | B9 |
| B14 | Target selector | 3 | `TargetChoice`, panel | `CampaignWorkspace`, `RallyPanel`, `FoundationCampInteraction`, `FoundationNearbyInput` | UI contract |
| B15 | Texts: menus, controls, HUD, spectator | 3 | rows | files of section 12.3 | B9, B11 |
| B16 | Texts: inventory; fonts (issue #51) | 3 | rows | files of section 12.3, `InspectionTheme.tres`, `StyleTheme` | B1 |
| B17 | Warnings, map proofs, 13.1 check at both sizes with the expanded catalog, issue #53 | 4 | captures, tests | `HudPaneCover`, `HudPaneAlarm`, `HudPaneVitals` | all |

Order:

1. B1, then B2 and B3 side by side. B14 and B16 can start after B1 beside everything else.
2. B4, B5, B6 after B3. B5 and B6 both change `FoundationGuestReplica`, so one after the other.
3. B9 as soon as area A gives settings and start. B7, B8 beside it.
4. B10, B11, B13, then B12.
5. B15, B17 last.

Files with one writer at a time: `FoundationRoot.cs`, `RunFlow`, `FoundationMenu.cs`, `Foundation.tscn`, `FoundationProtocol.cs`, `FoundationHostAdmission.cs`, `FoundationGuestReplica.cs`, `text-data.cjs` with its generated files, `RunMenuModel.cs`, `RunMenuPanel.cs`, `RootScene.cs`. `text-data.cjs` is touched by almost every plan. Put all new Phase 9 rows into B1, taken from the UI contract, so later plans only use them.

The protocol number changes once, in B3. B5, B6 and B8 add messages on the same branch under the same number 9.

## 18. Pitfalls

| # | Pitfall | Avoid it by |
| --- | --- | --- |
| 1 | The exit save runs after `RequestClose` and captures a closed session | only `RunExit` calls `RequestClose` |
| 2 | Quit exits before "end" leaves the computer | wait for `Closed`, at most 1.5 s |
| 3 | Window close during Saving quits anyway | `AutoAcceptQuit = false` for the whole program, and one handler |
| 4 | A host exit shows three "left" notices | no notices while closing |
| 5 | "X joined" for a refused or cancelled join | send at ready only |
| 6 | A refusal that needs a decoded message of another version | the fixed header, section 5.2 |
| 7 | The discovery query contains the protocol number, so an incompatible host is invisible | fixed query text |
| 8 | An autosave fails because one player joined without a survivor | the snapshot rule of section 5.5, test: autosave with such a spectator |
| 9 | Guests of the saved run take slots after a load | release them on load |
| 10 | Item facts are right in tests and wrong in a loaded run, because readers are cached for the process | `RunDocuments` per run, test: two runs with different damage in one process |
| 11 | `fixture.request` is used up when the settings screen opens | take it at Start |
| 12 | Keys M, I or E act while the run name is typed | `IsEditing` for the new fields |
| 13 | A dismiss button takes focus and the character stops | no focus mode |
| 14 | A run name with trailing spaces or 41 characters after trimming | one rule in the model. Count text elements, not UTF-16 units [ASSUMED meaning of "characters", E-25] |
| 15 | Hand edits in `en.json` are lost with the next generation | change `text-data.cjs` only |
| 16 | A new placeholder name without a `TYPES` entry | add it in the same task |
| 17 | Checksums of the specification or of `game/docs/README.md` go stale | pin again in the same plan |
| 18 | Expanded text pushes buttons out of the menu | containers, and a layout test with both catalogs |
| 19 | The settings screen shows file values of the packaged files while a save is chosen | locked mode reads the frozen documents |
| 20 | "Default 2" in locked mode compares with today's file and marks rows as changed | no marks in locked mode |
| 21 | Pull request 62 is open and touches `FoundationInput`, `RootScene`, `FoundationWorld.tscn`, `RallyPanel` | merge `dev` before B9 and B14 |
| 22 | The survivor name label must follow its controller (D-15). The world marker shows only "P2" today (`FoundationView.ProjectRoster`) | decide in the UI contract whether the marker or the hover name is meant |

## 19. Tests that change on purpose

| Test | Why |
| --- | --- |
| `HostileRowsTests.cs:309` | protocol number 8 becomes 9 |
| `FoundationLanAdmissionTests` (36, 45, 60-63) | reason codes; "no free survivor" is now joinable |
| `FoundationLanProtocolTests`, `FoundationLanLifecycleTests`, `FoundationLanServicesTests:158`, `FoundationServiceSubstitutionProof:177` | header, new kinds, advert fields, reasons |
| `FoundationLanAuthorityTests`, `SurvivorsPopulationTests`, `SurvivorsSuccessionTests` | a join picks a random survivor, not the lowest ID |
| `SnapshotTests`, `SurvivorsSnapshotTests` | a participant without a survivor is valid |
| `OutcomeCardTests` (82, 381, 504, 592-637) | Load on the defeat screen, New run opens the settings, codes instead of texts |
| `CampaignSurfaceTests` 32-35, `CampaignHudTests` | texts come from the catalog |
| `RunMenuModelTests` (21, 53, 268) | Save page, exit page, "progress is lost" |
| `ControlsPageModelTests`, `ControlSettingsTests`, `ControlBindingsTests`, `SoundSettingsTests` | texts, and files per profile |
| `CampCopyTests` | more rows |
| `InventoryItemFactsTests`, `InventoryTargetLabelsTests`, `SurvivorsUiStateTests` | texts from the catalog |
| `RallyPromptTests`, `CampInteractionTests`, `CampSitePanelTests` | the selector |
| `SessionLayoutTests` | the inspection samples of `session-save-outcomes.json`, if D-09 and D-13 change them |

Drivers that press `Menu/Start` or `Menu/Host` and need the second press: `tests/scenarios/survivors-headless.cjs:102`, `camp-headless.cjs:277`, `camp-solo.cjs`, `campaign-headless-lan.cjs`, the rendered and packaged survivor drivers, `tools/game-tests/headless.cjs:289,618`, `tools/lan-checks/network.cjs`, `scenarios.cjs`, `evidence.cjs`, `tools/gameplay-checks/menu-navigation.cjs`. In the game: `FoundationDrawObserver` 71-73, `FoundationNativeRegression`, `RootObservation`.

## 20. Open questions with a recommendation

| # | Question | Recommendation | Reason |
| --- | --- | --- | --- |
| 1 | R25 and E-53 ask for a retaliation warning. Phase 8 forbids it | Keep the prohibition. Read R25 as damage, approaching night and disconnection. Correct 09-SPEC lines 151 and 242 and E-53, and the old words in 13.1, 12.2 and 13.4. Record it | A creator decision, A-46 and a passing test say so. The Phase 9 text copied an outdated sentence |
| 2 | Is a joiner without a survivor in the waiting queue at once? | Yes | R13 says "or spectate". A join is a request to play, and a player who never died has no Respawn |
| 3 | Where does the release number live? | `config/version` in `project.godot`, "0.1.0" | the exported game can read it, one place for saves and wire |
| 4 | What is the content identity? | a hash of the pack hashes, without the 16 rule files | the host sends the rules |
| 5 | Can a guest claim another player's identity? | Accept on a trusted LAN, write it in the docs | no accounts in 0.1, and a controlled survivor stays safe |
| 6 | Quick return while the old connection still counts | replace a connection that is silent for more than 2 s, else a clear text | else a crash means 10 s of "duplicate" |
| 7 | Loading a save with another host profile | the loader takes the host seat and survivor | the save belongs to the computer |
| 8 | Lobby row of 13.1 | no lobby. Settings screen and roster serve it | 09-SPEC has no lobby, and a host starts at once (D-10) |
| 9 | Selector at a rally point beside a tower? | Yes, whenever more than one target is in reach (UI contract UA-21, UA-22) | specification 13.2 forbids silent choice |
| 10 | Does "characters" mean text elements? | Yes, `StringInfo` text elements | a player counts what is visible |
| 11 | When does the recovery line go away? | after loading that run, starting another run, or closing the line | D-16 leaves it open |
| 12 | Does a crafted guest request need an answer? | No. Count and drop | there is no kind for it, and an answer adds one |
| 13 | Session notices while the defeat screen is open | not shown | the screen is the last word of the run |
| 14 | Do timeouts come from `session-save.json`? | Yes, from the own file of each side | R27 wants the file to be true. The guest has no host value before it joins |

## 21. Not checked

- No window was opened. All statements about covering, overlap and room come from rectangles and layers in the code.
- `InventoryPanePointer` and `InventoryPaneHold` (drag safety) were not read again.
- Whether each public actor row carries the survivor name.
- Whether any driver closes the game window by a window message.
- The exact order of a "bye" and a transport disconnect on a slow network, which decides "left" or "lost connection".
- `NotificationWMCloseRequest` behaviour on Linux and in headless runs. The Godot names are from memory.
- Whether pack hashes in the pack index cover every file that changes what a guest sees.
- The Phase 9 case list in `tools/asset-pipeline/handoff.json` was found (29 IDs: held-out H19, H20, H22 to H26 and the text status, text inspector and audio audition states). Area C owns it.

## 22. Against the UI contract

`09-UI-SPEC.md` agrees with these notes on the exit page, the order towards guests, three warnings without retaliation, no lobby, Settings with Sound and Controls, and the Load button after a defeat. Points for the planner:

| Point | UI contract | Effect on the plans |
| --- | --- | --- |
| Save game | One button on the main page of the run menu with a state line, no page of its own | B11 is smaller. The failed-save text is there for keyboard players |
| Notices over full screens | A strip instead of the stack, one at a time | B8 needs the state "which panel is open". `HudPaneCover` already knows it |
| Silent host | "The host does not answer. Waiting…" in the stack | B8 or B7. The roster text "Waiting for host…" stays or goes, one of them is enough. Recommended: the stack replaces it |
| Clock plate above the run menu | only the clock is named | also raise the main building alarm sign, or its state is only dimmed. It is not one of the three warnings, so this is optional |
| Guest closes the window | closes at once | send "bye" first and flush the connection, else the others read "lost connection" instead of "left" |
| Day in the list | "In progress" only | no `day` field in the advert |
| Recovery line | needs the mode of the run and one record per profile | in B12, after B13 |
| Leaving pages when the camp falls | they close, nothing is saved | `RunExit` needs the event "defeated" in the states Saving and Failed. A save already in the writer must finish and is then a normal exit save of a moment before the defeat. Recommended: allow it |
| Second close request while Failed | not said | recommended: keep the page and do nothing. It must not count as "Leave without saving" |
| "Input is held" while Saving | the world keeps running | the host's survivor stands without a player for that moment |
| A player without a survivor who joins | `entry.spectate` with the spectator card | the Respawn button of the card must show the waiting state, not "Respawn" (section 5.5) |
