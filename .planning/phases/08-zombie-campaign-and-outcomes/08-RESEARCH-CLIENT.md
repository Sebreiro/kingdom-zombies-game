# Phase 8 research appendix: client and LAN protocol

The open questions in section 16 are answered in [08-DECISIONS.md](08-DECISIONS.md). [08-RESEARCH.md](08-RESEARCH.md) is the summary, and its plan list replaces section 15.

Written 2026-12-22. Branch `feature/08-zombie-campaign-and-outcomes`, base commit `d48b9028`.

How to read this file:

- Paths are relative to `src/godot-game/`. `F/` means `game/foundation/`. Numbers after a colon are lines in the current code.
- Everything is read from the code or the documents unless it is marked `[ASSUMED]`. No build, test or game window was run for these notes.
- "Locked spec" is `08-SPEC.md` plus `08-CONTEXT.md` (D-01 to D-12). It wins over older texts.
- Size numbers come from two small Node models, one for zombie rows only and one for the whole world. They model the wire format of section 2 and do not run game code. They are not in the repository; the size test of the wire plan replaces them.
- Host cost numbers marked "core bench" come from the scratch benchmark in section 8 of [08-RESEARCH-CORE.md](08-RESEARCH-CORE.md). Projection times there are single samples, so treat them as rough.
- These notes were written without pull request #36. Where it changes a statement (Escape, protocol number, impact rows, zombie voices), [08-RESEARCH.md](08-RESEARCH.md) has the current answer.
- Area A is the core simulation ([08-RESEARCH-CORE.md](08-RESEARCH-CORE.md)). Area C is content data, tests, runner and tools ([08-RESEARCH-TESTS.md](08-RESEARCH-TESTS.md)). Seams to them are named, not solved.

## 0. The short version

1. Client and host already share one path: the host builds one public JSON world, draws from it, and sends the same world to guests. Keep that. It gives convergence for free.
2. The hard counts of the protocol (2048 parts, 262 144 rows, 32 768 B per message) hold even for 3000 zombies. The problem is delay and CPU, not the limits. A 300-zombie world with 300 corpses is 13 parts today and needs 64 ms to leave the host. Compact chunk rows bring it to 4 parts and 16 ms.
3. The host builds the whole public JSON world twice per frame (`FoundationCoordinator.cs:226`, `FoundationRunPublisher.cs:28`), also in solo with no guest. Fixture runs build it a third time for the log (`FoundationDiagnostics.cs:138`). The core bench shows about 7 to 25 ms per build at 400 rows. One cached build per revision is a must.
4. A hostile actor gets a random body from a hash of its ID (`F/rig/RigBodies.cs:18-26`). There is no archetype on the wire. This is the first thing the campaign needs from area A.
5. New rigs appear one per frame (`F/world/FoundationAppearance.cs:76`). Every rig in view costs about 75 µs per frame, and dead bodies in view keep costing it. Both need a budget before 300 zombies meet at one wall.
6. The live game has no backdrop at all: one flat dark `Sky` rectangle. Hills, forest, clouds, moon and light colours are authored but not drawn. No sun picture exists.
7. The HUD clock shows a countdown. The locked spec forbids it.
8. `FoundationRoot`, `FoundationWorldInput` and several camp classes are at their size limits. New work needs its own composition class (`RootCampaign`).
9. Escape with nothing open leaves the run at once. This matters for the map and the victory card.
10. All campaign sounds exist in the two packs that the player already loads. Only day and night are bound today. Several must stay unbound because the spec forbids the cue.

## 1. Client architecture map

### 1.1 Root and composition

| Class | File | What it owns |
| --- | --- | --- |
| `FoundationRoot` | `F/FoundationRoot.cs` (471 lines, 19 methods, 14 fields) | Engine entry. Input routing, frame order, session start and end, menu return. It cannot grow (limits 500 lines, 20 methods, 15 fields). |
| `RootScene` | `F/RootScene.cs` (187 lines, 10 fields) | Owns spectator, world input, inventory, camp window, audio, world cues, HUD and appearance. Best host for new campaign parts. |
| `FoundationCoordinator` | `F/session/FoundationCoordinator.cs` (348) | One run: host session or guest replica, link, publisher, requests, lifetime. |
| `FoundationMenu` | `F/menu/FoundationMenu.cs` (298) | Main menu, browser, Escape at the root level. |

- Scene tree of `F/Foundation.tscn`: root `Foundation` (74), then `Sky` (84, opaque flat colour, first child), `Hint` (92), `Menu` (104), `Browser`, `Roster`.
- `FoundationRoot.ShowWorld` adds `World` as child 1 (`FoundationRoot.cs:350-359`). `FoundationWorldInput.AttachWorld` adds the click surface as child 2 (`F/world/FoundationWorldInput.cs:42-43`). These indexes are fixed numbers. A new backdrop should therefore be a child of `Sky`, not a new sibling.

### 1.2 Frame order (`FoundationRoot._Process`, 129-175)

1. Time, then DEBUG `FoundationAutomation.Tick` (134).
2. `_scene.Refresh` decides who owns input (136), `PollKeys` releases lost keys (137), `_scene.Move` submits motion (141).
3. `_coordinator.Update(elapsed)` (142): receive, expire, step the host session, refresh private views, broadcast.
4. If the session finished: back to the menu with a message (145-161).
5. `ShowWorld` (164, 342-375): read the state once, project world, then cues, HUD, hint.
6. `_menu.Tick`, `_scene.Report` (diagnostics), `Observe` (test captures).

`RootScene.ProjectWorld` (106-135) order: spectator, inventory, camp window, target marker, aim, camera, appearance, roster markers. `RootScene.ProjectCues` (89-104) order: roster HUD, world cues, work sounds, interface sounds, HUD, event sounds.

### 1.3 How state reaches the views

| Role | Path |
| --- | --- |
| Solo and host | `ReadRunRender` (`FoundationCoordinator.cs:213-237`) calls `Access.ReadRunPublic()` and `Requests.ReadLocalRunViews()`. Both must have the same revision, else the frame draws the last state. |
| Guest | `ReadRunRender` returns `Replica.GuestRunReadback` (215-218). It is the last complete public world plus the private scopes. |
| Host to guest | `BroadcastState` (`F/session/FoundationRunPublisher.cs:20-35`) when an action is pending or 16 ms passed (`FoundationCoordinator.cs:143-148`). |

- All views read one `FoundationRunReadback` {Roster, World, Views, Feedback}. The world is a `JsonElement`.
- `BroadcastState` builds the public world on line 28 before it looks at the peers. So solo pays for it too, on top of the render build.
- `IsHost` (`FoundationCoordinator.cs:42`) is true in solo as well. Use `Link.Connection` or `FoundationRuntimeState.Hosting` to tell solo from LAN host.
- There is no interpolation of actors on guests. Actor nodes are placed at the published position. Only the camera is smoothed (0.15 s, `F/session/FoundationView.cs:114`).

### 1.4 View and presenter classes

| Area | Classes |
| --- | --- |
| Actors, corpses, arrows | `F/inventory/FoundationEquipmentProjection.cs` reads the world into `EquipmentProjectionFrame`; `F/world/FoundationAppearance.cs` owns one `FoundationActorArt` per actor and corpse; `F/rig/RigActor.cs` draws; `RigMotion`, `RigGait`, `RigStrike`, `RigBow` choose poses from state and game time. |
| Camp world | `F/camp/cues/FoundationCampWorld.cs` (446): sites, plants, portals, animals, carcasses, tower archers. Art from `CampArtReader` and `CampArtCatalog`. |
| World cues | `F/camp/cues/FoundationCampCues.cs`, `FoundationCampCueState.cs` (433). |
| HUD | `F/hud/HudRunScene.cs`, `HudPaneVitals.cs`, `HudPaneActions.cs`, `FoundationHudState.cs`, `FoundationHud.cs`. |
| Spectator | `F/hud/FoundationSpectator.cs` (395), `FoundationSpectatorPanel.cs` (323). |
| Camp window and site panel | `F/camp/tabs/FoundationCampWindow.cs` (483), `CampSiteFlow.cs`, `FoundationSitePanel.cs`, tabs. |
| Inventory | `F/inventory/FoundationInventoryWorkspace.cs` (471). |

Node layers in use (z): world art 0, `RunAppearance` 1, camp cues 10, `RunHud` 15, `SpectatorCard` 24, arrows 45, crosshair 48, inventory, camp window and site panel 50, camp notice 52, control-transfer notice 53, damage tint 58. Nothing uses z above 58.

### 1.5 One-shot events today

- Work, strike, aim, flinch and death are not events. They are a function of published fields (`StrikeAt`, `StrikeUntil`, `FlinchAt`, corpse `At`) and `Elapsed` (`F/rig/RigMotion.cs:20-73`). A late or repeated update cannot replay them. Use the same pattern for all campaign effects.
- Camp events are a short public list `CampEvents` {Id, Kind, At, Subject}. The sound ledger plays each once by (Id, Kind, At) when it is fresh (`F/camp/audio/CampAudioLedger.cs:24-72`). World cues use the same key (`FoundationCampCueState.cs:359-377`).
- Projectile impacts are not published. The core keeps `Combat.Impacts` only for the current step (`core/combat/RunProjectiles.cs:85`).

### 1.6 Camera, scale and spectator

- 16 world pixels per unit, zoom 2.5 (`F/hud/WorldCamera.cs:14`), so 40 screen pixels per unit and 32 u visible at 1280 px. Half width is 16 u.
- The reveal radius is 24 u. The own camera can therefore never show terrain that is not explored.
- Authored map art is 8 px per unit, drawn at ×2 (`FoundationSpectator.cs:21`).
- Ground line is y 540 on screen. Camera centre is limited to ±4864 px (`FoundationSpectator.cs:35-36`), so the full axis ±320 u is reachable and drawn.
- Spectator: follows living teammates only. The camera hand-over uses ranges the local player has seen (`RememberVisible`, 160-180). These are local, not shared exploration. D-10 says keep the spectator camera rules, so do not merge the two.
- The whole HUD hides for a spectator (`HudRunScene.cs:56-60`: no living control, no HUD). The clock goes with it. Minimap and clock need their own visibility rule if spectators should see them (initial spec line 843 allows shared map and status).

### 1.7 Input ownership

- `IInputWorkspace` (`F/IInputWorkspace.cs`): `CapturesWorld` and `Handle(command)`. Commands: Interact, Inventory, Escape (`F/InputWorkspaceCommand.cs`). There is no Map command.
- `FoundationRoot._Input` (67-126) order: raw route to the camp window (77), popup check, mouse, key record, `HandleKey` (103), root Escape (108-115), menu activation.
- `FoundationWorldInput.Refresh` (95-122): gameplay is on only when the player has a living survivor, the window has focus, no popup is open, no workspace captures input, and **no visible control has GUI focus** (110-112).
- When ownership changes, `FoundationInput.SetContext` clears held keys. Held keys stay blocked until released (`F/FoundationInput.cs:60-92`). This is the existing "no old input passes through" rule. New panels get it for free if they go through `CapturesWorld`.

## 2. LAN protocol

### 2.1 Current contract

| Fact | Value | Where |
| --- | --- | --- |
| Protocol version | 3 | `F/network/FoundationProtocol.cs:22`; discovery text `KZ3?` in `LanDiscoveryService.cs:56,189`; advertised in `FoundationMenu.cs:294` |
| Message size | 32 768 B decoded, 8 B native header | `FoundationProtocol.cs:21,228`; Brotli "fastest" when smaller, `FoundationWireFrame.cs` |
| Private view limits | 4096 rows, 256 parts, 16 window selectors | `FoundationProtocol.cs:23-25` |
| Public world limits | 2048 parts, 262 144 rows | `F/session/FoundationPublicWorld.cs:16-17` |
| Kinds | hello, baseline, ack, state, ping, bye, end, end-ack, cancel, reject, action, action-result, view-part, view-revoke, world-part | `FoundationProtocol.cs:272-274` |
| Public rate | every step when an action is pending, else every 16 ms | `FoundationCoordinator.cs:143-148` |
| Private rate | 100 ms, or at once after an item change or action | `FoundationRunPublisher.cs:77` |
| Channel | one ENet channel, 64 packets per poll, 16 clients at most | `EnetConnectionService.cs` |
| Reliability | `state` is unreliable but ordered, all others reliable | `FoundationPeerLink.cs:39-46` |
| JSON depth | 16 | `FoundationProtocol.cs:76` |
| Strings | IDs up to 128 characters, label up to 256 runes | `FoundationProtocol.cs:275-278` |

How a public world is sent (`FoundationRunPublisher.cs:143-174`):

1. If the peer still has queued parts, send up to 4 of them and stop. No newer world starts before the queue is empty.
2. Else try one `state` message. If it is too large, an **exception** (`WIRE_SIZE`, line 157) switches to parts.
3. Parts are reliable. Each part repeats the full roster and the world header (about 1.8 KB).

So the age of a world on the guest is `ceil(parts / 4) × 16 ms` plus the network time.

Guest side (`FoundationPublicWorld.Offer` 36-67, `Complete` 141-165; `FoundationProtocol.ValidateWorld` 46-66):

- Parts must agree on header and roster. The world is installed only when complete.
- `Complete` serialises the world again and validates every row. `Shape` (180-193) uses LINQ for each row and each worn item. `FoundationEquipmentProjection.Read` runs once more for validation and again for drawing.
- A new world must have a higher revision, and actor time must not go back (`FoundationGuestReplica.cs:70-75`).

### 2.2 Public and private

| Public (same for all) | Private (per player) |
| --- | --- |
| Header: Elapsed, OriginX, Ground, CampLeft, CampRight, Clock | `status` (HUD, control, death state) |
| Actors, Corpses, Defenses, Loot, Arrows | `nearby` (targets in reach, paged) |
| Sites, Portals, Plants, Wildlife, People, Guards, CampEvents | `own`, `own.1..16`, `external`, `external.1..16` (inventories) |
| | `camp` (main-building presence, stash money, limits, eligibility rows with price and status) |

Built in `core/projections/RunProjections.cs:39-94` (public), `:96-140` (private), `CampProjections.cs:131-163` (camp scope). Rows of targets out of reach are left out of the camp scope (154).

### 2.3 What happens today with 100+ survivors

- Measured in Phase 7 (`07-32-SUMMARY.md:103-107`): 100 survivors give 2 parts, 306 rows, largest part 32 688 B. Camp scope 506 rows in 2 parts. Building the camp readback and roster took 7.6 ms (median, limit 16 ms).
- Core bench, one sample each, `ReadRunPublic` per call: 8.2 to 8.5 ms (100 survivors), 7.3 to 24.9 ms (plus 300 zombies), 10.8 ms (plus 100 corpses), 126.8 ms (plus 500 corpses, probably with a collection in it).
- The projection looks up worn gear by scanning all gear for every actor (`ViewProjections.cs:125-126`) and every corpse (165-167). Each corpse also scans all survivors (154). Cost grows with actors × items.

### 2.4 Size of zombie rows

Today a zombie row costs about 360 B with 2 worn items and about 550 B with 5 items (without compression). Zombies only, about 5 items each:

| Zombies | Format | Raw B | Parts | Compressed B | Mbit/s per guest at 60 Hz |
| --- | --- | --- | --- | --- | --- |
| 300 | today | 166 246 | 6 | 13 292 | 6.4 |
| 1000 | today | 554 752 | 19 | 43 348 | 20.8 |
| 3000 | today | 1 662 873 | 55 | 128 291 | 61.6 |
| 300 | compact chunks | 19 182 | 1 | 3 951 | 1.9 |
| 1000 | compact chunks | 63 885 | 3 | 12 843 | 6.2 |
| 3000 | compact chunks | 191 991 | 8 | 38 149 | 18.3 |

Whole world with 100 survivors (Actors, People), zombies, corpses and their loot rows. A new world starts when the last one has left. The model is a little high: it gives 3 parts for 100 survivors where the real game measured 2.

| World | Format | Raw KB | Parts | Age on guest | Compressed KB | Mbit/s per guest |
| --- | --- | --- | --- | --- | --- | --- |
| 300 zombies, 100 corpses | today | 274 | 10 | 48 ms | 20.1 | 3.4 |
| 300 zombies, 100 corpses | compact | 92 | 4 | 16 ms | 9.2 | 4.7 |
| 300 zombies, 300 corpses | today | 377 | 13 | 64 ms | 29.2 | 3.7 |
| 300 zombies, 300 corpses | compact | 103 | 4 | 16 ms | 11.2 | 5.8 |
| 600 zombies, 300 corpses | today | 525 | 18 | 80 ms | 39.3 | 4.0 |
| 600 zombies, 300 corpses | compact | 115 | 4 | 16 ms | 14.4 | 7.4 |
| 1000 zombies, 500 corpses | today | 826 | 28 | 112 ms | 62.1 | 4.5 |
| 1000 zombies, 500 corpses | compact | 141 | 5 | 32 ms | 20.4 | 5.2 |
| 3000 zombies, 1000 corpses | today | 2075 | 70 | 288 ms | 152.4 | 4.3 |
| 3000 zombies, 1000 corpses | compact | 249 | 10 | 48 ms | 45.8 | 7.8 |

Other new rows are small: a spit or arrow row is about 115 B, six portal rows about 0.7 KB, two rally rows about 0.5 KB, exploration under 0.2 KB, outcome under 0.2 KB.

Answer to "do the limits hold": yes by count in every case above. What fails first is the age of the world on guests (jerky zombies, since guests do not interpolate), then CPU: the build per frame, one encode and one compression per guest, and double validation on the guest.

### 2.5 Recommended design (next protocol version)

Keep: one revision is one complete world, and the host draws the same projection it sends. There is no living cap, so the format must degrade slowly and never hit a wall.

1. **New collection `Hostiles` in chunks.** Rows must stay JSON objects (`ProtocolFrame.cs:39-47`), so one row holds up to 128 zombies as columns:
   - `Id` (chunk ID), `Ids` (zombie IDs), `X` (steps of 10 subunits, that is 0.4 screen pixels), `Bits` (facing, movement word, archetype, arrow ready), `Looks` (worn items as a short code with a broken mark).
   - Sparse lists for the few that need them: `Strikes` [index, since, until, aimX, aimY], `Flinches` [index, since] only while the 250 ms flinch lasts, `Heights` [index, y] only when off the ground.
   - About 43 B per zombie with 2 to 3 items, 64 B with 5.
2. **Corpses the same way** (`Bodies` chunks: IDs, X, archetype or body, facing, death time, look). Corpses with items never expire (initial spec line 364), so they grow all run. Their `Loot` rows can be dropped: the reader can derive them from the corpse rows. `Loot` keeps the stash and ground piles.
3. **`Actors` keeps survivors.** DEBUG stand-ins of the camp fixtures (`fixture.camp.melee`, `fixture.camp.ranged`) have no archetype. Leave them as `Actors` rows with `Hostile: true`. That keeps about 25 existing test and driver lines valid (list in 2.8).
4. **Build once.** Cache the public projection per revision in the session, shared by render and broadcast. Skip the broadcast build when no peer is ready. Look up worn gear once per build in a dictionary by owner.
5. **Encode once.** Today each guest gets its own encode and compression because the attempt ID is inside the part (`FoundationRunPublisher.cs:160-161`). Move the attempt ID out of `world-part` so all guests share the same bytes. `[ASSUMED]` safe because a connection belongs to one attempt; the plan must check `FoundationGuestReplica`.
6. **Choose the path by size, not by exception.** Send the roster and header only in part 0.
7. **Validate once** on the guest: check the parts while they arrive, do not serialise the complete world again. Chunk columns are checked with plain loops: equal lengths, known codes, unique zombie IDs across chunks and against `Actors`.
8. **Only if a measurement asks for it:** split the world into a moving part and settled sections (corpses, loot, plants, portals) that are sent on change with a version number. Add guest interpolation of hostile X between the last two worlds. Do not start with this.

### 2.6 New public and private data

| Data | Where | Shape (proposal) | Notes |
| --- | --- | --- | --- |
| Stage | `Clock` header | `Stage` number | Authored stage 0 to 4 (`zombie-progression.json`). |
| Exploration | one row, collection `Explored` | `Spans` [from, to, …] in subunits | Living camp survivors reveal, also NPCs (AC-50). Merged list, exact 24 u edge. |
| Portals | `Portals` | {Id, X, Health, Maximum, DestroyedAt} | Only portals in explored terrain. Today all six are published (`CampProjections.cs:63-68`). |
| Rallies | `Rallies`, 2 rows | {Id, X, Stationed, Ready, Melee, Archers, FillIns, State, OnTheWay, Target} | `Target` is null when the next portal is not explored. |
| Spit | `Spits` | same fields as `Arrows` | Own collection, so arrow art and arrow tests stay as they are. |
| Impacts | `Impacts` | {Id, Kind, X, Y, At}, kept about 500 ms | Needs a small ring in the core. Core impacts live for one step only. Without it, a spit that starts and hits between two published worlds has no splash. |
| Outcome | header `Outcome` | {VictoryAt, VictoryDay, CardDismissed, DefeatAt, DefeatDay, MainDestroyed, NoSurvivors} or null | Two separate facts: award and card. |
| Rally eligibility | private `camp` scope | rows `camp-assault` (price 25) and `camp-recall` (price 0), `TargetId` = rally ID, `Status` = reason | Uses the existing eligibility rows, price check, receipts and driver access. |

Not published on purpose: queues, commitments, pending waves, release timers, defender delay, retaliation, unexplored portals. The spec forbids showing them. Tests read them through a host-only DEBUG audit (seam to A and C).

Bloater burst and stain need no wire data and no core state. The client derives them from the corpse row (archetype and death time). The corpse always outlives the 20 s stain: empty corpses stay 180 s.

### 2.7 Files that change with every new public field

`core/projections/RunProjections.cs`, `CampProjections.cs`; `F/session/FoundationPublicWorld.cs` (`_collections` 89-90, `Header` 128-139); `F/network/FoundationProtocol.cs` (`ValidateWorld` 48-49, `ValidatePublicRow` 203-212, `_publicCollections` 230-231, `Version`); `F/network/ProtocolFrame.cs` (`ValidPublicPart` 116-136); `F/camp/FoundationCampProtocol.cs` (field tables 19-69, `ValidateClock` 77-85, `ValidateRow` 88-126, `ActionKinds` 40-44); `core/projections/RunActionDispatch.cs:41-43` (explicit list of camp kinds); `LanDiscoveryService.cs:56,189`.

One plan must own these files for the whole phase, or the plans must run one after the other on them.

### 2.8 Readers of actors that must learn about `Hostiles`

- Game code: `F/inventory/FoundationEquipmentProjection.cs:22-26` (make this the only expander; all views use its typed frame), `F/camp/cues/FoundationCampWorld.cs:139` (tower archers aim at a target ID), `F/automation/FoundationDrawObserver.cs:126-131`, `F/inventory/InventoryPaneTarget.cs:194` (corpse targets), `F/world/FoundationAppearance.cs:105` (work poses, survivors only). `CampAudioProgress.cs:123` and `FoundationSpectator.cs:343` only need the own survivor.
- Tests and drivers that read hostile `Actors` rows: `survivors-headless.cjs:276,301,310`, `survivors-solo.cjs:25,37`, `survivors-lan.cjs:91,246,350`, `camp-headless.cjs:392-393,736,812,822,1006,1246,1332`, `camp-solo.cjs:801,1032,1067,1100,1109,1816,2067,2111`, `camp-drivers.test.cjs:1439`, `CampCoherenceTests.cs:1174`, `CampRecruitTests.cs:375`. With rule 3 above they stay valid.
- Tests that pin the format: `CampWireTests.cs:109-111,137,260,290-322,336`, `FoundationLanProtocolTests.cs:222`, `SurvivorsPublicationTests.cs:42,62,252,315-316,686,711,920`, `CampCoherenceTests.cs:68-90`, `CampConvergenceTests.cs:106-125`, `FoundationWireFrameTests.cs`, `survivors-headless.cjs:472,487`.
- Tests that expect all six portals in the public rows: `CampFixtureTests.cs:37-38,171-182,253`, `CampSeamTests.cs:263-276,377,896`, `camp-headless.cjs:172-206,1923`, `camp-solo.cjs:2052`, `camp-headless-lan.cjs:58-61`, `camp-lan.cjs:100-101`. They must read the audit or explore first.

### 2.9 Risks for host and guest agreement

| Risk | Today | What to do |
| --- | --- | --- |
| Public world and private scope arrive separately | Known in Phase 7 (`FoundationCampSites.cs:135-141`) | The rally prompt takes counts from the public row and price and status from the private row. The host checks again on commit. Never treat a mismatch as an error. |
| Guest shows an older world | Age grows with parts | Compact rows. Judge outcomes and card state only by the host's fields, never by arrival time (E135). |
| Slow link | `FlushPublicParts` sends without looking at the ENet queue (166-174) | Large reliable traffic can pile up inside ENet `[ASSUMED]`. Compact rows avoid it on a LAN. Record parts and age in the diagnostics. |
| Reliable parts block private answers | One channel | Fine at 4 parts. At 70 parts an action answer waits behind them. |
| Restore to an earlier time | Guests refuse it (`FoundationGuestReplica.cs:70-75`) | Keep the restore proof of R22 in the core. Do not restore inside a live LAN run in Phase 8. |
| Zombie enters explored terrain | Row appears | Not visible: the edge is 24 u away and the screen shows 16 u. |
| Rounding to 10 subunits | New | Host and guest draw the same rounded value, so they agree. Do not mix rounded and exact values in one view. |
| Old and new builds | Version check exists (`FoundationProtocol.cs:78,355-362`) | Raise `Version` and the discovery text once, in the contract plan. The number is 4, or 5 when #36 has landed, because that branch already uses 4 and keeps the text `KZ3?`. |

## 3. What exists per requirement (client half)

| Req | Exists now | Missing in the client |
| --- | --- | --- |
| R01 map and start | Sites, plants, animals, clearings, main and portals drawn from published rows (`FoundationCampWorld.cs:59-150`). Camera reaches ±320 u. | Backdrop (hills, forest, clouds, dressing) and map view. Portal rows filtered by exploration. |
| R02 portal barriers | Active portal art and ruin art (`FoundationCampWorld.cs:286-312`). | Nothing for movement (core). View must never go back from ruin to active. |
| R03 clock | `Clock` header {Day, Night, PhaseStartedAt, PhaseEndsAt}; HUD clock with countdown (`FoundationHudState.cs:106-127`); day and night sounds. | Stage, text without countdown, sun and moon, light colours. |
| R04 seven types | Seven zombie rigs CH-02 to CH-08 with all clips, including `spit`. Strike, bow, flinch and death poses. | Archetype on the wire, body from archetype, spit pose, crowd budgets. |
| R05 belongings | Worn items drawn from published equipment; corpse looting works. | Nothing beyond carrying looks for many zombies. |
| R06 ammo | Bow poses and HUD ammo count. Arrow in hand from `ArrowReady`. | Nothing new. Check fallback look (bow put away, fists). |
| R07 spit and acid | Authored spit, splash, burst and stain (`packs/effects-portals.json`), sounds AU-08 and AU-29. Used only in the inspection hub. | Spit rows, splash, burst, stain views, once-only rule, limits. |
| R08 progression | None needed. | Show nothing. Guests never send progression data. |
| R09 regular waves | None. | Zombies appear at portals. No portal warning effect. |
| R10 defenders | None. | Must show nothing special. Portal damage look is allowed. |
| R11 retaliation, destruction | Ruin art, destruction clip authored (7.571 s), sound AU-22. | Destruction effect, ruin after it, known marker update, no notice. |
| R12 queues | None. | Wire and drawing at any count. |
| R13 dawn retreat, exit | Actor node is freed when its row is gone. | No death effect on exit (comes from corpse rows only). |
| R14 warrior sides | Guards and warriors drawn, activities in the People tab. | Rally banner at the published position. |
| R15 rally order | Pattern: eligibility rows, receipts, one request in flight, money text. | Rally rows, prompt, two action kinds, E ranking. |
| R16 recall, return | None. | Recall and Returning states with the count on the way. |
| R17 defeat | Core succession status `Defeated`; spectator card says "Waiting for a survivor" (`FoundationSpectator.cs:46`). | Defeat screen, input stop, new run. |
| R18 victory | Texts `outcome.victory`, `outcome.continue`, `outcome.main-menu`; sound AU-23; sample panel in the inspection hub. | Victory card, passive input rules, warning. |
| R19 precedence | None. | Card and screen read the host result only; earlier victory line. |
| R20 exploration, maps | Authored markers for portals, camp, pointer; player shapes and colours; inspection map view. No live map. | Exploration row, minimap, expanded map, markers. |
| R21 presentation | Input ownership, notices, text catalog, muted-safe visuals. | All new surfaces, M key, strings. |
| R22 state | None in the client. | Views must be a pure function of state, so a restored card or ruin looks the same and no effect replays. |
| R23 proof | Drivers, automation, diagnostics for solo and host plus one guest. | Campaign observations, three-guest harness, compact frame logs. |

## 4. Map and minimap (D-10)

### 4.1 Art and data

- Markers in `packs/world.json` (`assets/world/environment.png`): `portal-map` 15×12, `portal-map-ruin` 15×12, `camp-map` 13×11, `pointer-map` 18×32, `tree-mark`. No wall or tower marker: draw simple shapes in code (K25 allows generated defence icons).
- Teammates: use `packs/player-identities.json` (`players`, `shapePolygons`): P1 square #F0C46A, P2 triangle #74BDE0, P3 diamond #DB91B8, P4 cross #A3CC83. `ui/map-spectator-warnings.json` has the same values. `world/map.json` `reveal.samples` has other shapes and colours. Ignore those.
- Inspection reference: `game/inspection/camp/CampMapView.cs` (terrain 85-133: 640 u strip, unexplored #151C20, explored #59714C; marker shapes 170-202), `game/inspection/world/WorldMapScene.cs:84-128`. Copy the idea, not the class. The hub stays as it is.
- Data that is already public: own and teammate positions (Actors with `BindingId`, roster slots), `Sites` and `Defenses`, `CampLeft`, `CampRight`. New: `Explored`, filtered `Portals`.

### 4.2 Shared display model

One pure class builds the marker list for both maps from one readback: explored spans, camp borders, known portals (living or ruin), living walls and towers in explored terrain, own position, teammates with number, shape and colour. Both maps use the same fixed frame −320 to +320 u. Neither map draws zombies. That is the safest reading of "no live enemies in unexplored terrain".

A teammate without a living survivor gets no marker. A spectator sees the same shared map; watching a teammate changes nothing.

### 4.3 Minimap place

Free space at 1280×720 is small. Top band: vitals x 24–628, clock and hint x 636–926, roster x 936–1256. Panels use y 112–640. HUD actions use y 648–696.

Recommendation: the bottom strip (24, 698, 1232, 20). It gives 1.9 px per unit, stays visible under every panel, and hides nothing. A stacked label row does not fit, so draw a 16 px shape with the digit inside. When teammates stand close, spread the shapes to 18 px steps in slot order and keep a small tick at the true place. `[ASSUMED]` until the UI contract and a rendered check confirm it. The damage tint also flashes at y 706–720 for a moment.

Fallback: 290 px wide under the clock (0.45 px per unit). The camp would be 22 px wide there. Too coarse for four players.

### 4.4 Expanded map

- Full-width panel in the panel band (24, 112, 1232, 528), z between 53 and 58, same palette as the camp window. The 640 u axis fits at about 1.85 px per unit, so the gain is height: names, legend, portal names, borders.
- Content: legend, `P2 · Name` labels, "Left portal 2" only for known portals, "Unexplored" shading. Long names are cut with an ellipsis (names go up to 256 runes).

### 4.5 Input rules and how the map plugs in

Today's owners: camp window and site panel first (`FoundationCampWindow.Handle`, 28-68), then the inventory. `RootScene.Workspace` returns the camp window (61). `RootScene.Route` gives it the raw events first (172-175).

Plan:

1. Add `InputWorkspaceCommand.Map`. Add `Key.M` to the poll list (`FoundationRoot.cs:380-381`), to `FoundationWorldInput.HandleKey` (149) and to the command map in `HandleWorkspace` (221-223).
2. Add a small composite workspace in front of the camp window. `CapturesWorld` is true when the map is open or the camp workspace captures. `RootScene.Workspace` returns the composite.
3. Rules of the composite while the map is open: M and Escape close it, E and I are eaten, everything else is blocked by `CapturesWorld`.
4. M while the inventory, camp window or site panel is open: do nothing. This follows "the map follows the inventory and camp input rules": one panel at a time.
5. M while a text field is edited: the field gets it (`HandleWorkspace` 214-218 already returns early).
6. Escape must reach the map before `_menu.Escape()` (`FoundationRoot.cs:108-115`). It does, because `HandleKey` runs first and returns true while `CapturesWorld` is true (239).
7. A spectator has no living identity, so `HandleWorkspace` 224 ignores every command unless something already captures. Allow Map without an identity. E and I stay blocked.
8. The Open inventory button in the HUD calls the camp window directly (`RootScene.cs:47-54`). It must go through the composite, and `CaptureReason` needs a text for the map ("Close the map first").

Focus loss: `FoundationWorldInput.LoseFocus` (85-93) clears held keys and sends a stop. Leave the map open. When the window gets focus again the map still owns input.

Held keys: opening the map changes ownership, so `FoundationInput` clears held keys, sends a stop, and blocks each key until it is released (`FoundationInput.cs:60-92`). Closing works the same way. A held movement key does not move the survivor after the close until it is pressed again. This is the existing camp behaviour.

The map must not keep GUI focus. A visible focus owner blocks gameplay (`FoundationWorldInput.cs:110-112`). If it has a Close button, release focus on close.

## 5. Clock, sky and HUD (D-10)

### 5.1 Clock text

- Now: `camp.clock.day` "Day {day} · Night in {remaining}", `camp.clock.night` "Day {day} · Dawn in {remaining}". Drawn in `HudPaneVitals.cs:36-45,76-83` on the plate (636, 8, 290, 24). A "!" and a warm colour appear in the last 30 s of daylight (`FoundationHudState.cs:15,121`).
- New: "Day {day} · Daylight · Stage {stage}" and "Day {day} · Night · Stage {stage}". The countdown must go.
- The initial spec (13.1) still wants visible feedback for the coming night. Keep the 30 s rule, the "!" and the colour. Recommended third text for that time: "Day {day} · Night is close · Stage {stage}". It has no number.
- Stage: show the authored number 0 to 4. Longest text "Day 100 · Night is close · Stage 4" must fit 290 px at 16 px font. Check the expanded catalog too.
- Pinned by: `CampClockTests.cs:41-69,347`, `CampCopyTests.cs:91-93,162-164,191`, `camp-drivers.test.cjs:772-773`, `camp-headless.cjs:445,485-487,514`, `camp-solo.cjs:666-668`. Keep `RemainingMilliseconds` in the diagnostics record (`FoundationDiagnostics.cs:245-255`), because drivers use it.

### 5.2 Sky resources

| Part | Source | State |
| --- | --- | --- |
| Moon 42×42, cloud 64×32 | `packs/world.json` | Ready, not drawn |
| Sun | none in the packs | Missing. Draw a soft disc in code (K03 allows generated sky parts). |
| Hills (7 nodes), forest (34 tree pairs), clearing trees, clouds (16) | `world/map.json` `native.nodes` | Ready, not drawn. Authored z −90 to −20. |
| Parallax | `map.json` `layers`: hills .12, middle forest .35, near forest .7 | Ready |
| Light colours | `map.json` `lighting`: dawn 0, day .25, dusk .65, night .8, next dawn 1 (part of the 900 s cycle), sky and tint colours | Ready |
| Fire light | `map.json` `firelight` radius 70 px | Ready, cosmetic, optional |

### 5.3 How to drive it

Pure function of the published clock, same code on host and guest:

- `t = Elapsed − PhaseStartedAt`, `length = PhaseEndsAt − PhaseStartedAt`.
- Daylight: sun visible, `p = t / length`, moves from left edge to right edge, arc height `sin(π p)`. Night: the same for the moon. Exactly one of them is visible.
- Cycle part for colours: daylight `p × 2/3`, night `2/3 + p × 1/3`. Interpolate between the five colour keys. Nightfall is at 0.6667, right after the dusk key 0.65.
- Use the lengths from the clock, not 600 and 300, so changed settings still work.
- Because it is only a function of state, nothing replays after a jump over several boundaries, after a restore or for a late observer.
- When `PhaseEndsAt` is missing (old fixture worlds without a clock) draw the day state.

### 5.4 Where to draw

- The `Sky` rectangle is opaque and is the first child of the root. Anything in `World` with a negative z is hidden behind it. Build the backdrop as children of `Sky`: drawn after the flat colour, before `World`, no child index changes, no change to `FoundationWorld.tscn` (its node count is pinned in `F/automation/FoundationNativeRegression.cs:73-120`).
- Replace the authored negative z values by tree order: clouds, sun and moon, hills, middle forest, near forest.
- Parallax: layer x = −camera × factor. Repeat or extend the tree rows so that no gap shows at ±320 u.
- Tint: set `Modulate` on `World` and on the backdrop layers. Nothing sets it on `World` today. The night tint (.48, .56, .72) also darkens the name labels and target markers inside `World`. Give those labels the inverse colour or move them to an overlay, and check that zombies and arrows stay readable at night.
- Panels, HUD and prompts live outside `World`, so they keep full brightness.

## 6. Zombies on screen

### 6.1 Resources

- Rigs `assets/characters/rig/ch01.tscn` to `ch08.tscn` (each about 0.5 MB, built by `tools/character-rig`). All share the same clips: idle, walk, jog, run, jump, 15 strike clips (punch, thrust, swing for each hand pair), bow hold and draw, hammer, chop, carry, reach, eat, **spit** (1 s), sit, gather, death, flinch. There is no claw, bite or burst clip.
- Worn items are layers inside each rig (metadata `slot` and `item`), so any legal combination can be shown (`RigActor.Wear`, 59-83).
- Effects in `packs/effects-portals.json`: spit projectile (8 frames), spit splash 0.24 s, bloater burst 0.6 s, bloater stain 20 s with a 3 s fade, radius 3 u, half transparent. Limits in the pack: 24 effects in total, 4 per effect, 12 particles, **0 blood particles**. So no blood.
- Arrow: one picture, drawn at z 45.

### 6.2 What each archetype needs

| Archetype | Body (DT-12) | Exists | Missing |
| --- | --- | --- | --- |
| Shambler | CH-02 | rig, walk, punch and weapon strikes | body from archetype |
| Runner | CH-03 | rig, run clip | body; movement word must be the fast one |
| Brute | CH-04 | wide rig | body; check that it fits portal and wall depth |
| Armored | CH-05 | rig, armour layers | body; layers come from real worn armour |
| Spitter | CH-06 | rig, `spit` clip | body; pose rule: a strike with an aim and no bow plays `spit`; add the name to `RigNames.cs`; branch in `RigMotion.Upper` (88-111) |
| Zombie archer | CH-07 | rig, bow poses, arrows | body; bow stage already works from the same fields |
| Acid bloater | CH-08 | rig, death clip | body; burst and stain at death |

`RigBodies.For(id, hostile)` (18-26) must become `For(archetype)`. `RigMotionTests.cs:281-288` pins the hash rule. The corpse keeps the body: `FoundationEquipmentProjection.Dead` (103-111) hashes the survivor ID today and must read the archetype from the corpse row.

Unarmed zombies use the punch clips. That is enough. No new clips.

### 6.3 Cost with hundreds of rigs

| Fact | Source |
| --- | --- |
| One rig costs about 75 µs per frame when animated | `.planning/quick/261219-m5e-skeletal-character-rig/261219-m5e-PLAN.md:188` |
| Rigs more than 240 px outside the view are not animated | `F/rig/RigActor.cs:87-93` |
| A corpse in view keeps running its animation every frame (no settled check) | `RigActor.cs:85-109`, `RigMotion.cs:26-36` |
| Only one new rig is built per frame | `F/world/FoundationAppearance.cs:76,136-149` |
| At the first composition the whole actor layer stays hidden until every actor and corpse has a rig | `FoundationAppearance.cs:82-85`. After that it stays visible. |
| An actor that dies gets a new rig for its corpse; the old one is thrown away | `FoundationAppearance.cs:77-80,156-160` |
| Work poses are looked up for every actor, each time through the People rows | `FoundationAppearance.cs:100-119` |
| Arrow removal compares every node with every arrow | `FoundationAppearance.cs:186-187` |

So 100 animated rigs in view cost about 7.5 ms and 300 about 22.5 ms. 200 bodies on the ground in front of a wall cost another 15 ms today for nothing. No number exists for building a rig; the plan should measure it first.

Recommended rules, in this order:

1. **Settled bodies stop.** When a corpse has played its death clip, stop advancing its animation. Biggest win, smallest change.
2. **Build only what is near.** A rig exists only for actors within about 28 u of the camera (16 u half view plus margin). Far actors are data only. With 300 zombies along 640 u this keeps the node count low.
3. **Build by time, not by count.** For example up to 3 ms per frame, nearest to the camera first. At entry show what is ready; do not hide the whole layer once the own survivor exists.
4. **Hand the rig over at death.** Move the living rig to the corpse entry by `SurvivorId`. No gap and no rebuild.
5. **Keep a small pool per body** (8 bodies). A rig that leaves the view range goes back to the pool; `Wear` resets the look.
6. **Animate crowds in turns.** Up to about 60 rigs every frame, above that every second or third frame in rotation; positions update every frame. The local survivor, teammates and rigs in a strike are always animated.
7. Work poses only for survivors.

Draw cost on the graphics card was not measured anywhere for many rigs `[ASSUMED]` acceptable. Phase 10 owns the reference test (100 survivors, 300 zombies, 30 FPS). Phase 8 should still record one crowd number early, before the wave content is built on top.

### 6.4 Effects

- **Spit in flight**: one sprite per `Spits` row, 8-frame clip by game time, rotated along the velocity.
- **Splash**: from an `Impacts` row, once per ID, 0.24 s. Without impact rows the fallback is the last seen spit position, which can be off by up to 1 u and can miss a very short spit.
- **Bloater burst and stain**: from the corpse row (body CH-08, `At`). Burst while age < 0.6 s, stain while age < 20 s, fade in the last 3 s. Pure function of time, so late observers see the correct rest and nothing replays (E047, E049).
- **Hits on a portal or structure**: short flash when `Health` drops between two worlds. Ordinary damage feedback is allowed (R10).
- Keep the pack limits: 24 effects at once, 4 per kind. Drop the oldest, or the farthest from the camera.
- Effects never touch input, health, items or collision. They read the world and write nothing (AC-16).

## 7. Portals

- Now: `Active` true draws the authored back and front, else the ruin sprite (last frame of the destruction clip, `common.s0.16752`). The catalog checks the `Active` field in `CampArtCatalog.cs:216-232`. No damaged look, no destruction effect.
- Authored states (`world/portal-assemblies.json`): closed, idle, warning, spawning, damaged, destroying, ruins. Damage steps at 75 % and 40 % health. Ruins are permanent.
- Clips (`packs/effects-portals.json`): `portal_idle` 2 s loop, `portal_destroy` 1.7 s (can serve as damage flicker), `portal_permanent_destroy` 7.571 s with 53 frames, portal shader. The inspection class `game/inspection/world/WorldPortalScene.cs` shows frame choice by time (148-186), debris (106-122) and the change to ruins (92-98).

Live states:

| State | Rule | Shows |
| --- | --- | --- |
| Intact | living, health above 75 % | back, front, idle loop |
| Damaged 1, 2 | living, health at or below 75 %, 40 % | cracks or flicker, more debris |
| Destroying | `DestroyedAt` set, age below 7.571 s | clip frame by age, debris |
| Ruin | age at or above 7.571 s | ruin sprite, for ever |

- The effect is a function of `Elapsed − DestroyedAt`. A repeated message, a late guest or a restore shows the correct frame or the ruin. Nothing replays (E077).
- The barrier opens in the core at once. The view may still play the clip while people walk through. That is fine.
- Never draw: warning state, spawning state, open or spawn effect. They would announce defenders or retaliation (R10, R11).
- Map: a known living portal has the portal icon, a known destroyed portal the ruin icon. Update silently, no toast.
- Unknown portals: not in the public rows at all, so no view, log or driver can leak them. In the world view this is invisible anyway (reveal 24 u, view 16 u).
- A squad reveals terrain while it walks (living camp survivors reveal). So the target portal becomes known at 24 u, before the fight starts.

## 8. Rally prompt (D-11)

### 8.1 Interaction today

- E goes to `FoundationCampWindow.Handle` (28-68). Order of the choice: open panel first, then the main building (`FoundationCampInteraction.Decide`, 181-199), then the nearest site (`DecideSite`, 207-222), then the single nearby target (`FoundationWorldInput.SelectNearby`, 275-290, only when exactly one is in reach).
- Reach is decided by the host. The private `camp` scope has one row per action and target in reach: {Kind, TargetId, Price, Status}. Rows out of reach are not sent (`CampProjections.cs:153-161`). The client sorts sites by distance, then by ID (`FoundationCampSites.cs:143-164`).
- The client asks for the camp scope once per living control (`FoundationCampInteraction.cs:275-279`) and keeps it open. So rally rows can use the same scope without a new request.
- The world hint shows what E does: "Main building in reach (E)." or "{site} in reach (E)." (`RootScene.ReachHint`, `FoundationCampWindow.cs:110-115`).

### 8.2 Command path today

1. Button press: `FoundationCampWindow.Submit` (253-273) sends the visible terms.
2. `FoundationRunRequests.SubmitRunAction` (53-94): the host runs it at once; a guest sends `action` and gets "Pending".
3. Host: `FoundationRunRouter.ReceiveRunAction`, then `RunActionDispatch.Dispatch` (22-59), then `RunCampActions.Submit`. Answer: `action-result` {Action, Epoch, Survivor, Status, Replayed}.
4. The result lands in `CampActionFeedback` (239-246) for kinds listed in `FoundationCampProtocol.ActionKinds` (40-44).
5. `CampWindowRequests` (86 lines) keeps one request in flight, shows a success for 2 s and a rejection until it is dismissed.
6. Texts: `CampOrderLines.Reason` (172-196) turns a status into a reason. "InsufficientMoney" gives "Need {price} carried money; you carry {money}."

The status list is fixed on both sides (`core/camp/CampActionStatus.cs`, `FoundationCampProtocol.cs:63-69`). Usable now: Accepted, InsufficientMoney, OrderInProgress, OutOfReach, StaleQuote, Unavailable. New: too few ready, no target, returning.

### 8.3 How the rally fits

- **Data**: public `Rallies` row for counts and state, private eligibility row for price and reason (2.6). The public row is in the world all the time, so the banner can stand at the right place for everybody.
- **Banner**: `banner-pole` and `banner-0..5` from `packs/world.json`, at the published `X`. It moves when the border moves.
- **Prompt**: small panel, `MouseFilter` Ignore, no focus, no buttons. It shows while the rally is the current E target. Suggested place: above the action row on the side of the banner, or fixed at the bottom centre inside y 560–640. Fix it in the UI contract.
- **Lines**: title with the side; "Stationed 9 · Ready 8"; "4 melee · 4 archers · 1 fists only"; "Next: Left portal 1"; then the action line.
- **Action line by state**:

| State | Line | E |
| --- | --- | --- |
| Can send | "E: Send squad · 25 money" | sends |
| Cannot send | reason, for example "Only 7 of 8 warriors ready." | shows the reason again, sends nothing |
| Order active | "E: Recall squad · free" | recalls |
| Returning | "Returning · 5 on the way" (dimmed) | nothing |
| In flight | "Sending…" or "Recalling…" | nothing |

- **Request**: `camp-assault` {Rally, Price, Target} and `camp-recall` {Rally}. The host compares price and target with the current ones and answers `StaleQuote` when they changed. So the prompt and the order always mean the same rally and portal.
- **One press, one command**: use the fresh-press rule (`FoundationInput.FreshPress`) and the one-in-flight rule. A held E, an echo or a double press sends nothing more. The core receipt handles repeats on the wire (AC-38, E106).
- **Money**: carried money of the acting player only. The prompt must not mention the stash.

### 8.4 E order with overlaps

Rally and tower always overlap: the rally stands 5 u inside the outer wall, the tower 4 u inside, both with 3 u reach. Recommended order:

1. Main building (as today).
2. The nearest of {rally, site}, equal distance decided by ID.
3. The single nearby target.

Only the winner shows its prompt or hint. So the prompt always names what E will do. The player reaches the other one by taking a step. Loot near the rally stays reachable with I and by stepping away.

Implementation: extend `FoundationCampInteraction.DecideSite` with the rally as a third kind of target. `FoundationCampInteraction.cs` has 316 lines, `FoundationCampWindow.cs` 483, so put the rally logic in its own classes and let the composite workspace ask them first.

### 8.5 Refuge position

`map.json` `rallySamples` puts the refuge rallies at ±9 u. The same file has a fallback border ±12 and an offset of 5, which would give ±7. Use ±9 (the sample is explicit). With 3 u reach it covers 6 to 12 u and does not touch the main building reach (4 u). The core publishes X; the client never computes it.

## 9. Outcome cards (D-12)

### 9.1 What exists

- No in-run menu exists. Escape with nothing open calls `_back()` and leaves the run at once (`F/menu/FoundationMenu.cs:196-215`). The hint says so ("Esc: Main menu").
- Leave paths: solo `ReturnToMenu` (`FoundationRoot.cs:408-430`); host the same, `FoundationConnectionLifetime.BeginClose` (96-136) tells the guests and waits up to 250 ms; guest sends `bye` and its survivor goes back to the camp. A guest whose host left sees the menu with "The host ended the session. Host or join another session."
- New run: `FoundationRoot.Enter(host)` (238-283) works only when no coordinator exists. So "New run" is `ReturnToMenu()` and then `Enter()` with the same mode.
- Texts and sample panel exist (`ui/session-save-outcomes.json`, `game/inspection/session/SessionPanels.cs:262-276`).

### 9.2 Victory card

- Passive layer above everything: z 60 (nothing is above 58). Only the card itself stops the mouse. `CapturesWorld` stays as it is, so an open panel keeps its input and gameplay continues when no panel is open.
- The buttons must have `FocusMode` None. A visible focus owner blocks movement (`FoundationWorldInput.cs:110-112`), and the inventory takes focus back on every redraw (`FoundationInventoryWorkspace.cs:307-385`). So the card works with the mouse. Keyboard use: none. Escape keeps its normal meaning.
- Click-through: `WorldInput` is a full-screen control under the card. A click on the card must be handled by the card and must not reach it. A press that starts on the card and ends outside does nothing.
- Place: about 432×176 at the top centre of the panel band, for example (424, 144). It covers a part of an open panel. That is what D-12 asks. Keep the panel's own close button free if possible.
- Content: "Victory", the warning that living zombies are still dangerous, day of the victory, Continue, Main menu.

### 9.3 Continue

- **Do not send Continue as a run action.** `SubmitRunAction` returns nothing without a living survivor (`FoundationRunRequests.cs:60-64`). A host who is dead at the moment of victory could never close the card.
- Recommended: a direct host call on the coordinator, which sets a flag in the authoritative state (`CardDismissed`). Solo uses the same call. Guests have no message for it at all, so they cannot dismiss the shared card (AC-49).
- The flag travels in the public header. All peers hide the card with the same world.
- Guests see the same card with "Only the host can continue." in place of the button, and Main menu.
- The award and the flag are two facts. A repeated world or a restore shows exactly the same state (AC-47, AC-55).

### 9.4 Defeat screen

- Full screen, takes all input (`CapturesWorld` true), closes map, camp window, site panel, inventory and spectator card.
- Shows: "The camp has fallen", the day, the cause or both causes ("The main building was destroyed." / "No survivors are left."), and "Victory on day {day}" when one was awarded before.
- Buttons: New run and Main menu (solo, host). Guests: Main menu only. A guest cannot restart the host's run.
- The core stops play. The host keeps broadcasting, so guests get the result.
- The existing text `outcome.defeat` offers "Load a save", which Phase 8 does not have. Change it: "The camp has fallen. Start a new run or return to the main menu."
- If the host leaves right after the defeat, guests are thrown to the menu with "The host ended the session." They would never see why. Keep the received result and show it there: "The camp fell on day {day}. The host ended the session."
- Late worlds after a defeat must not bring play back (AC-45). The screen follows `DefeatAt`, and that never becomes empty again in a run.
- The spectator card must not cover it. Its text "Waiting for a survivor" for `Defeated` (`FoundationSpectator.cs:46`) is wrong once the screen exists.

### 9.5 Order of layers and keys

| Open | Escape | E, I, M | World click |
| --- | --- | --- | --- |
| Nothing | leaves the run (today) | normal | attack |
| Victory card only | leaves the run (today) | normal | attack outside the card |
| Victory card and a panel | panel step or close | panel rules | nothing |
| Map | closes the map | M closes, E and I eaten | nothing |
| Defeat | nothing | nothing | nothing |

Risk: a player who sees the victory card presses Escape to close it and leaves the run instead. Recommended: while the card is visible and nothing else is open, Escape does nothing in solo and on the host, and the card says how to go on. This is a change of the root Escape rule for one state only. Question 7 at the end.

## 10. Audio

- One player exists: `F/camp/audio/CampAudioPlayer.cs` (364). It loads both packs and checks each used region. The cue table is `FoundationCampAudio.Cues` (32-52). A new cue needs one row there, a trigger, and an entry in `BoundKeys` or `TriggerKeys`.
- Events play once by (Id, Kind, At) and only when fresh (`CampAudioLedger.cs:24-72`). Distance rule pattern: `CampAudioProgress.cs:17,26-69` (20 u).
- **All campaign samples exist** in `assets/audio/actions.wav` (44 samples) and `assets/audio/interface-ambience.wav` (27 samples). I checked every route below against the two packs. No new audio file is needed.

| Category | Routes | Phase 8 |
| --- | --- | --- |
| AU-08 spit | windup, release, direct-hit | bind release and direct-hit |
| AU-09 zombie | movement, attack, hit (2), death (3) | bind attack, hit, death with distance and overlap limits |
| AU-29 bloater | cosmetic-death-burst | bind to the burst |
| AU-22 | permanent-destruction | bind only as part of the world effect, with a hearing range. No camp-wide sound (D-09). |
| AU-23 | victory, defeat | bind, once per (kind, At) |
| AU-20 day, night | bound today | keep |
| AU-20 retaliation, assault, recall | three routes | **never bind** retaliation. Do not bind assault and recall either: other players could read them as an alert. |
| AU-21 portal | active-loop, open, spawn | **do not bind** open and spawn (would announce defenders and waves). The loop carries 40 u, more than the 24 u reveal, so it would betray an unknown portal. Leave it out. |
| AU-03, 04, 06, 07, 10, 15 | melee, bow, arrows, survivor, structure hits | Not bound in live play today. Phase 9 owns the complete sound set (UX-06). Optional here. |
| AU-24, 27, 28 | sessions, forest, fire and wind | Phase 9. |

- With hundreds of zombies the limits matter: 24 sounds at once, 4 of the same kind, 100 ms cooldown per route (`audio/events.json`). The player must drop the farthest first.
- Everything a sound says must also be visible (muted play, AC-52, AC-53).

## 11. Text

### 11.1 The chain

1. Source tables: `COPY` and `CAMP_COPY` in `tools/asset-pipeline/cases/text-data.cjs` (`CAMP_COPY` at 44). Placeholder types are listed in `TYPES`; new names (stage, stationed, ready, needed, melee, archers, portal, …) must be added. The rows name their source document, today `07-UI-SPEC.md`.
2. `node … text-data.cjs --author` writes `content/text/en.json` (522 rows) and `expanded.json`. `--author-documentation` writes the field documentation and `packs/text-data.json`.
3. Commit the content. Then `tools/verification/asset-bindings.cjs --write` refreshes hashes and the pack index. It refuses a dirty tree. Commit the result.
4. `FoundationCampCopy.RequiredIds` (`F/camp/FoundationCampCopy.cs:22-67`) lists every ID the live game needs. `CampCopyTests.cs:44` pins the count (177).
5. `Copy.Format` accepts integer, nonnegative number, text and countdown (`CampCopyFormat.cs`).

This is slow and touches generated files. Do it in one early plan with all strings of the phase, from an approved UI contract (`08-UI-SPEC.md`).

Still hard-coded English in the client: `FoundationCopy.cs:8-37` (errors), `FoundationHud.Project` (hint, roster), `FoundationSpectatorPanel.cs:195-205`, `FoundationHudState.BlockedNotice`. Phase 9 owns the complete catalog (UX-07). New Phase 8 text goes to the catalog.

### 11.2 New string groups

| Group | Strings |
| --- | --- |
| Clock | day, night close, night, each with day and stage (replace `camp.clock.day`, `camp.clock.night`) |
| Map | title, close, legend: you, teammate, portal, destroyed portal, wall, tower, camp border, unexplored; "M: Map" hint; "Close the map first (M)." |
| Portal names | "{side} portal {number}" (`camp.side.left`, `camp.side.right` exist) |
| Rally | title with side, stationed and ready, squad mix, fists only, next portal, send with price, recall free, returning with count, sending, recalling, sent, recalled |
| Rally reasons | too few ready (count and needed), no known portal on this side, squad already out, squad still returning, not enough carried money (`camp.money.need` exists), changed offer, too far away |
| Action names | "Send squad", "Recall squad" for `camp.error.not-completed` ("{action} not completed: {reason}. No money was spent.") |
| Victory | title, `outcome.victory` (exists), day, `outcome.continue`, `outcome.main-menu` (exist), host-only note |
| Defeat | title, day, both causes, earlier victory, `outcome.new` (exists), changed `outcome.defeat`, guest note, "camp fell" line for the menu |

No string for: defender warning, retaliation, portal destroyed, wave incoming. The old texts for those in `ui/map-spectator-warnings.json` must stay unused.

### 11.3 Key binding

`config/local-preferences.json` has the map binding "Tab", `binding.map` is generated from it, and `tools/asset-pipeline/cases/data-campaign.cjs:139,158` authors and checks it. D-10 says M. Change it at the source in the text plan. The live game does not read this file yet; keys are fixed in code (Phase 9 owns remapping).

## 12. Automation and fixtures

### 12.1 Today

- Request files in the observation folder, DEBUG only and guarded by a nonce: `fixture.request` (fixture mode, 1 to 16 characters, `FoundationAutomation.cs:34-58`) and `input.request` (one action per frame, 67-103).
- Actions: focus, address, regression-browser, key, click-world, spectator-proof-lethal, fixture-attack, fixture-step (1 to 180 000 ms), fixture-structure-attack, survivors-focused, survivors-action, survivors-workspace.
- `survivors-action` accepts every kind in `FoundationCampProtocol.ActionKinds` (222-226). New rally kinds work at once in headless runs.
- `key` sends any key code (137-147), so M needs no change here.
- Outputs: `frames.ndjson` (one full record per frame, with the complete public world in `survivors.World`), `draws.ndjson` (visible controls and nodes, checks for clipping and overlap), `observe.request` captures.
- Fixture modes (`core/combat/RunCombatFixture.cs`): field, bow, life, far, wire, camp, camp-breach, camp-portal, camp-works.

### 12.2 What Phase 8 scenarios need

| Need | Why | Owner |
| --- | --- | --- |
| Campaign fixture modes with short names | Start near night, with few portals left, with a ready squad, with an acid bloater, before the last portal | A (core), C (drivers) |
| Longer or repeated `fixture-step` | A day is 600 000 ms. Four steps of 180 000 are enough. | none, works today |
| Host-only audit record | Sources, queues, commitments, all six portals, exploration, order members. Not public, so not in the world record. | A (DEBUG read), B (writes it to a separate file) |
| Direct continue request | `Continue` is no run action (9.3). Headless runs need a DEBUG action, rendered runs click. | B |
| Campaign block in the frame record | map open, markers drawn (kind, ID, x), rally prompt (ID, state, reason), card and screen state, sun and moon position, portal stage, effects alive, rigs built, animated and pooled, wire parts and age | B |
| Smaller frame log | With 300 zombies and 300 bodies one record is 100 to 380 KB. At 60 frames per second that is 6 to 22 MB per second. | B with C |
| New layers in `FoundationDrawObserver` | Its top-level list is fixed (208-209) and the clipping rules expect known parents (238-364) | B |
| Three guests in the LAN harness | Drivers use one host and one guest today | C |

Rules for the smaller log: write the full world only when it is asked for or every 100 ms; else write counts and the own survivor. Existing scenarios must keep their record, so switch it by fixture mode or by actor count.

`FoundationDiagnostics.Observe` already has 22 parameters (60-127). Pass one campaign observation object, do not add more parameters.

## 13. Edge and acceptance mapping

Names used for the client owner (details in section 15): **Wire** (projection and protocol), **Clock** (HUD clock), **Sky** (backdrop, sun, moon, tint), **Actors** (bodies, poses, crowd), **Effects** (spit, splash, burst, stain), **Portals** (portal view), **Map** (both maps), **Input** (workspace chain, M key), **Rally** (banner, prompt, commands), **Card** (victory card), **Defeat** (defeat screen), **Audio** (cue table), **Log** (diagnostics, automation).

"core*" means the rule is in the core and the client only shows the result with code that exists already.

### 13.1 Acceptance checks

| Check | Side | Client owner and part |
| --- | --- | --- |
| AC-01 | both | Wire: start state equal on all peers. Six portals are read from the host audit, not from public rows. |
| AC-02 | both | Sky, Actors: whole axis drawn to ±320 u. Walkability is core. |
| AC-03 | core* | Site panel already words "trees" and "portal" reasons. |
| AC-04 | core* | Portals: living portal is drawn. |
| AC-05 | both | Portals: ruin stays after dawn, repeat and restore. |
| AC-06 | both | Clock: day, phase, stage. Sky: sun and moon from the host clock. |
| AC-07 | both | Sky: continuous after a jump or restore. Audio: day and night cues once. |
| AC-08 | both | Map, Card, Rally never pause. Defeat stops play. |
| AC-09 | both | Actors: body and speed word per archetype. |
| AC-10 | core* | Actors: strike, bow and spit poses. |
| AC-11 | core* | Existing corpse inventory view. |
| AC-12 | core | None. |
| AC-13 | core* | Actors: hand items and arrow follow the real items. |
| AC-14 | core | None. |
| AC-15 | both | Effects: spit flight and one splash at the first hit. |
| AC-16 | both | Effects: burst, 3 u splash, 20 s stain, no input or collision. |
| AC-17 | core | None. |
| AC-18 | core | None. Host data only. |
| AC-19 | core | None. |
| AC-20 | core | Log: audit shows sources and counts. |
| AC-21 | core | Log: audit. |
| AC-22 | core | Log: audit. |
| AC-23 | both | Audio, Portals: prove that no defender cue exists. |
| AC-24 | core* | Portals: damage look by health. |
| AC-25 | both | Audio, Card, Log: prove that no banner, sound or countdown exists, solo and LAN. |
| AC-26 | both | Portals: effect, ruin. Map: known marker changes, unknown stays hidden, no notice. |
| AC-27 | core | None. |
| AC-28 | both | Wire, Actors: more than 300 living zombies keep working. |
| AC-29 | core | None. |
| AC-30 | core* | Actors: walk poses. |
| AC-31 | both | Actors: zombie disappears at the portal without corpse or death effect. |
| AC-32 | core* | Actors. |
| AC-33 | core | None. |
| AC-34 | core | None. |
| AC-35 | core | None. |
| AC-36 | both | Rally: banner and prompt follow the published position. |
| AC-37 | both | Rally: one press sends this side's squad. |
| AC-38 | both | Rally: reason on approach, no charge text, stale offer refused. |
| AC-39 | core* | Rally: next portal line. |
| AC-40 | both | Rally: squad mix line with fists-only fill-in. |
| AC-41 | core* | Rally: count goes down. |
| AC-42 | core* | Rally: state changes to Returning. |
| AC-43 | both | Rally: one press recalls, dimmed Returning with count. |
| AC-44 | both | Defeat: day and real cause, shown once. |
| AC-45 | both | Defeat: no second screen. Spectator card and respawn stay as today while the run lives. |
| AC-46 | both | Card: on the sixth portal, with the warning. |
| AC-47 | both | Card, Audio: no replay after dismiss or repeated worlds. |
| AC-48 | both | Card, Defeat: read the host result only, both causes, earlier victory line. |
| AC-49 | both | Card: host Continue closes it for all, guest cannot. |
| AC-50 | both | Map: fixed frame, spans, known objects, numbered teammates. |
| AC-51 | both | Wire, Map: 24 u edge, no unknown portal, no zombie on the map. |
| AC-52 | client | Clock, Sky, Map, Input, Rally. Data from core. |
| AC-53 | client | Input, Card, Defeat, Rally: real keyboard and mouse at 1280×720. |
| AC-54 | core* | Views are functions of state. |
| AC-55 | core* | Card keeps its state after a restore. |
| AC-56 | tests | Log: campaign record, three guests. |
| AC-57 | tests | None. Area C. |

### 13.2 Edges

The spec gives one shared text to several edges of a requirement. The short text here is my reading of the edge category for the client part. The spec row stays the authority.

| Edge | Side | Client owner and part |
| --- | --- | --- |
| E001 | both | Sky, Map: edges at exactly ±320 u |
| E002 | both | Map: overlapping zones do not hide markers |
| E003 | both | Map: no known object gives an empty but valid map |
| E004 | core | None |
| E005 | both | Map, Sky: exact anchors, no rounding drift |
| E006 | core | None |
| E007 | core | None |
| E008 | both | Map: markers keyed by portal ID, names only for display |
| E009 | core | None |
| E010 | core | None |
| E011 | core | None |
| E012 | both | Portals: destroyed never becomes active again |
| E013 | core | None |
| E014 | both | Portals: repeated destruction changes nothing |
| E015 | core | None |
| E016 | both | Clock, Sky: right phase one tick before, at and after the edge |
| E017 | both | Clock, Sky: same, neighbour phases |
| E018 | both | Clock, Sky: no scheduled phase gives the day state |
| E019 | core* | Audio: dawn cue once |
| E020 | both | Clock, Sky: position from exact milliseconds |
| E021 | core* | Audio: no replay |
| E022 | core | None |
| E023 | both | Actors: all seven bodies, broken item tint |
| E024 | core* | Actors: strike pose follows the published strike |
| E025 | both | Actors: zombie without items is drawn with fists |
| E026 | core | None (held-out test) |
| E027 | core | None |
| E028 | core | None |
| E029 | core | None |
| E030 | core | None |
| E031 | core | None |
| E032 | core | None |
| E033 | core | None |
| E034 | core | None |
| E035 | core | None |
| E036 | core | None |
| E037 | core* | Actors: last arrow leaves the hand |
| E038 | core* | HUD ammo count, exists |
| E039 | core* | Actors: fists after the last weapon broke |
| E040 | core | None |
| E041 | core* | HUD ammo count, exists |
| E042 | core | None |
| E043 | core | None |
| E044 | both | Effects: spit ends at the first hit |
| E045 | both | Effects: spit ends at earlier terrain |
| E046 | both | Effects: a miss ends at range or ground |
| E047 | both | Effects: one splash per impact ID |
| E048 | both | Effects: splash at the published impact point |
| E049 | both | Effects: repeated world does not repeat burst or splash |
| E050 | core* | Effects: two spits give two IDs |
| E051 | core | None |
| E052 | core | None |
| E053 | core | None |
| E054 | core | None |
| E055 | core | None |
| E056 | core | None |
| E057 | both | Wire: no message carries progression data from a guest (held-out test) |
| E058 | core | None |
| E059 | core | None |
| E060 | core | None |
| E061 | core | None |
| E062 | core | None |
| E063 | core | None |
| E064 | core | None |
| E065 | core | None |
| E066 | core | None |
| E067 | core | None |
| E068 | both | Audio, Portals: no defender cue |
| E069 | core | None |
| E070 | both | Audio, Portals: no defender cue on repeat |
| E071 | both | Audio, Portals: no defender cue when hits arrive together |
| E072 | core | None |
| E073 | core | None |
| E074 | both | Portals: last site becomes a ruin |
| E075 | core | None |
| E076 | core | None |
| E077 | both | Portals: effect is a function of time, no replay |
| E078 | core | None |
| E079 | both | Map: only known markers change, same on all peers |
| E080 | both | Wire, Actors: counts above the old limits |
| E081 | core | None |
| E082 | core | None |
| E083 | both | Wire, Actors: no zombie or item vanishes from the view |
| E084 | core | None |
| E085 | core | None |
| E086 | core | None |
| E087 | core | None |
| E088 | core | None |
| E089 | core | None |
| E090 | both | Actors: exit without death effect; retreat turns back into attack |
| E091 | core | None |
| E092 | both | Actors: an exited zombie does not come back |
| E093 | core | None |
| E094 | core* | Rally: counts |
| E095 | core* | Rally: counts |
| E096 | core* | Rally: refuge position with no wall |
| E097 | core* | Actors: ordinary walking |
| E098 | core* | Rally: position after a border change |
| E099 | core | None (held-out test) |
| E100 | core* | Rally: counts |
| E101 | both | Rally: seven or eight ready, no known target |
| E102 | both | Rally: overlap with the other rally. With the authored walls the two are at least 18 u apart (±9 at the refuge), so their 3 u zones never meet. The ID tie rule still covers it. Tower and loot do overlap (8.4). |
| E103 | both | Rally: nobody stationed |
| E104 | both | Rally: stale offer refused, new terms shown |
| E105 | both | Rally: exact price against carried money |
| E106 | both | Rally: double press sends one command |
| E107 | both | Rally: two players press at once, loser sees the reason |
| E108 | both | Rally: no returnees frees the side at once |
| E109 | both | Rally: count while they walk |
| E110 | both | Rally: empty squad |
| E111 | both | Rally: state leaves Returning once |
| E112 | both | Rally: last returnee |
| E113 | both | Rally: repeated recall does nothing |
| E114 | both | Rally: recall and target loss at the same time |
| E115 | both | Defeat: only the host result opens the screen |
| E116 | both | Defeat: one living recruit keeps the run |
| E117 | both | Defeat: nobody left |
| E118 | both | Defeat: shown once |
| E119 | both | Defeat: main health 0 against a rounded bar |
| E120 | both | Defeat: repeated worlds |
| E121 | both | Defeat: death and destruction together |
| E122 | both | Card: not on the fifth portal |
| E123 | both | Card: warning text with zero and with many zombies |
| E124 | both | Card: no living zombies |
| E125 | both | Card: Continue changes nothing else |
| E126 | both | Card: next dawn |
| E127 | both | Card, Audio: no second award |
| E128 | both | Card: Continue while the state changes |
| E129 | both | Card, Defeat: consecutive or same moment |
| E130 | both | Card, Defeat: no result, nothing shown |
| E131 | both | Defeat: earlier victory line |
| E132 | both | Card, Defeat: repeated result |
| E133 | both | Card, Defeat: both in one world gives only defeat |
| E134 | both | Card, Defeat: one moment apart |
| E135 | both | Card, Defeat: arrival time on the guest does not matter |
| E136 | both | Wire, Map: inside, on and outside 24 u |
| E137 | both | Map: touching spans join |
| E138 | both | Map: nothing explored |
| E139 | both | Map: names with other scripts, same names |
| E140 | both | Map: spans only from the host |
| E141 | both | Map: spans exact in subunits, drawn rounded |
| E142 | both | Map: repeated worlds |
| E143 | both | Map: two players reveal at once |
| E144 | client | Input, Map, Card: empty and open panels |
| E145 | client | Input, Rally: overlapping targets |
| E146 | client | Rally, Map: nothing to show |
| E147 | client | Text: expanded catalog fits |
| E148 | client | Input, Card: owner and permission |
| E149 | client | Card, Map: click on the border pixel |
| E150 | client | Input: repeated keys and echoes |
| E151 | client | Input: result, panel and prompt change in one frame |
| E152 | core | None |
| E153 | core | None |
| E154 | core | None |
| E155 | core* | Portals, Effects, Card: no replay after restore |
| E156 | core* | Sky: fraction kept |
| E157 | core* | Card, Portals: same picture after a second restore |
| E158 | core | None |
| E159 | tests | None |
| E160 | tests | None |
| E161 | both | Log, Map, Actors: node names and markers from IDs, never from labels (held-out test) |
| E162 | tests | None |
| E163 | tests | None |
| E164 | tests | None |

## 14. Pitfalls and conflicts

The locked spec wins in every row.

| # | Conflict | Where | Resolution |
| --- | --- | --- | --- |
| 1 | Clock shows a countdown | `camp.clock.day/night`, `FoundationHudState.cs:106-127`, Phase 7 UI contract | Remove it (D-10, AC-52). Update the pinned tests in the same plan, with the reason. |
| 2 | Map key is Tab | initial spec 13.2; `config/local-preferences.json:133-137`; `data-campaign.cjs:139,158`; `binding.map` | M. Change at the source and regenerate. |
| 3 | All six portals are public from the start | `CampProjections.cs:63-68`, tests in 2.8 | Publish only explored ones (AC-26, AC-51). Tests read the host audit. |
| 4 | Retaliation warning, banner and sound | initial spec 9.5, 13.1, 13.3, 13.4 and line 896, A-34; FX-05, FX-12, UI-26, AU-20; `presentation.json:87-90`; `map-spectator-warnings.json` | Do not build or bind any of it (D-08, D-09, AC-25). |
| 5 | Defender warning state and cue | initial spec 9.5 "two-second warning"; portal states `warning`, `spawning`; AU-21 open, spawn | Delay stays silent (AC-23). Do not draw or play them. |
| 6 | Cap of 300 and per-portal caps | initial spec 9.6; DT-15 | No cap (AC-28). Wire and drawing must work at any count and get slower, not fail. |
| 7 | Every surviving portal attacks | initial spec 9.4, 9.5 | Nearest living portal per side. No effect on the client. |
| 8 | Rally panel | UI-19, `ui/camp-panels.json` | One prompt with one E action (D-11). Use the panel data only for field ideas. |
| 9 | Body from a hash of the ID | `RigBodies.cs:18-26`, `RigMotionTests.cs:281-288` | Archetype from the host. |
| 10 | Continue as a normal run action | `FoundationRunRequests.cs:60-64` needs a living survivor | Direct host call (9.3). |
| 11 | "Load a save" in the defeat text | `outcome.defeat` | New text without it. Phase 9 adds it back. |
| 12 | Escape leaves the run at once | `FoundationMenu.cs:196-215`; the initial spec expects an in-run menu (UI-25, Phase 9) | Keep it, except while the victory card is the only thing open (9.5). |
| 13 | No sun picture | `packs/world.json` | Draw it in code. |
| 14 | Authored z −90 to −20 | `map.json`, opaque `Sky` | Children of `Sky`, tree order instead of z. |
| 15 | Two sets of player shapes and colours | `map.json` `reveal.samples` against `player-identities.json` | Use `player-identities.json`. |
| 16 | Camera shows 80 u | initial spec 13.2, `presentation.json:5` | 32 u since the 2026-12-19 amendment (17.1). Nothing reads the old value. |
| 17 | HUD is hidden for spectators | `HudRunScene.cs:56-60` | Clock and minimap get their own rule: visible while the run is on. |
| 18 | Refuge rally at ±7 or ±9 | `map.json` formula against its sample | ±9 (8.5). Area A publishes it. |
| 19 | Portal loop sound reaches 40 u, reveal is 24 u | AU-21 | Do not bind it. |
| 20 | Host exit "saves" | initial spec 2.3 | Phase 9. |
| 21 | Restore inside a LAN run | `FoundationGuestReplica.cs:70-75` refuses earlier time | R22 proof stays in the core. |
| 22 | Night warning needs visible feedback, but no countdown | initial spec 13.1 against D-10 | "Night is close", glyph and colour (5.1). |

More pitfalls:

- **Limits of the code rules.** 500 lines per file and type, 20 methods, 15 fields. At or near the limit: `FoundationRoot` (471, 19 methods), `FoundationWorldInput` (15 fields), `FoundationCampWindow` 483, `CampPeopleTab` 494, `FoundationInventoryWorkspace` 471, `CampArtReader` 447, `FoundationCampWorld` 446, `FoundationDrawObserver` 436, `FoundationCampCueState` 433. Add new classes instead.
- **Engine-touching files.** A new file under `game/foundation` that uses Godot types breaks the strict build until a `Compile Remove` pattern in `tests/verification/KingdomZombies.Verification.Tests.csproj:14-24` names it. Existing patterns that already fit new files: `Root*.cs`, `hud/HudPane*.cs`, `world/FoundationAppearance*.cs`, `inventory/InventoryPane*.cs`. Add one folder pattern `campaign/surfaces/**` once.
- **A malformed row hides the whole camp layer** (`FoundationCampWorld.cs:84-90`). A new portal field that the art catalog does not know would blank the camp. Change protocol and catalog in the same plan.
- **Textures.** Reuse atlas parts through `FoundationAppearanceAssets`. Do not make `AtlasTexture` or `ImageTexture` per frame (`docs/workflow/engine-defects.md`).
- **Thread rule.** Every method that touches the engine starts with `_gateway.RequireThread()`.
- **Label text as key.** Names may repeat and may be in any script. Keys are IDs only (E139, E161).
- **The inspection hub stays.** Do not move or delete its portal, map and effect scenes.

## 15. Recommended decomposition

New code goes to `F/campaign/` (pure logic, testable without the engine) and `F/campaign/surfaces/` (Godot views). One composition class `F/RootCampaign.cs` is owned by `RootScene`. No type may be named `Campaign`, `Surfaces` or like a Godot type.

### 15.1 Pieces

| ID | Piece | Tasks | Creates | Changes | Needs |
| --- | --- | --- | --- | --- | --- |
| B1 | Wire format, next version | (1) one cached public build per revision, gear lookup once, no build without peers; (2) `Hostiles` and `Bodies` chunks with writer, checker, reader; (3) send by size, encode once for all guests, roster only in part 0, check once; (4) size test at 300, 1000, 3000 | `core/projections/HostileProjections.cs`, `F/network/HostileRows.cs` | `RunProjections`, `ViewProjections`, `SessionAuthority`, `FoundationProtocol`, `ProtocolFrame`, `FoundationPublicWorld`, `FoundationRunPublisher`, `FoundationGuestReplica`, `FoundationEquipmentProjection`, `LanDiscoveryService`, wire tests | A: archetype on the survivor row, final ID form |
| B2 | Campaign facts and commands | (1) stage, exploration, filtered portals with health, outcome header; (2) rallies, spits, impacts; (3) rally action kinds and statuses, host-only Continue call; (4) host audit read | `F/campaign/CampaignWorld.cs` (typed reader) | `CampProjections`, `RunProjections`, `RunActionDispatch`, `FoundationCampProtocol`, `FoundationPublicWorld`, `FoundationProtocol`, `ProtocolFrame`, `CampArtCatalog.Portal`, `FoundationCoordinator` | B1; A: clock stage, exploration, portal health, rally, outcome, impact ring |
| B3 | Text and key data | (1) all strings of 11.2; (2) map key M; (3) regenerate and refresh hashes | none | `text-data.cjs`, `data-campaign.cjs`, `en.json`, `expanded.json`, `local-preferences.json`, `FoundationCampCopy`, `CampCopyTests`, generated packs | UI contract |
| B4 | Client frame for the campaign | (1) `RootCampaign`, composite workspace, M key; (2) effect and marker art loader; (3) test-project pattern, draw-observer layers, one observation object | `F/RootCampaign.cs`, `F/campaign/CampaignWorkspace.cs`, `F/campaign/surfaces/CampaignArt.cs`, `F/campaign/CampaignObservation.cs` | `RootScene`, `FoundationRoot`, `InputWorkspaceCommand`, `FoundationWorldInput`, `FoundationDrawObserver`, `FoundationDiagnostics`, test project file | none; can start first with sample JSON |
| B5 | Many actors | (1) body by archetype, spit pose; (2) settled bodies, build by time, near only, hand-over at death, pool; (3) crowd rotation, work poses only for survivors; (4) measure build and frame cost | `F/world/FoundationAppearanceCrowd.cs`, `F/campaign/CrowdBudget.cs` | `FoundationAppearance`, `FoundationActorArt`, `RigActor`, `RigBodies`, `RigMotion`, `RigNames` | B1 |
| B6 | Spit and acid effects | (1) flight; (2) splash once; (3) burst and stain; (4) limits | `F/campaign/EffectLedger.cs`, `F/campaign/surfaces/SplashView.cs` | none | B2, B4 |
| B7 | Portal view | (1) health steps, hit flash; (2) destruction clip and ruin by time; (3) proof that no warning state is drawn | `F/campaign/PortalStage.cs`, `F/campaign/surfaces/PortalView.cs` | `FoundationCampWorld` (give up portal drawing) | B2, B4 |
| B8 | Sky and clock | (1) backdrop with parallax; (2) sun, moon, colours, tint; (3) clock text | `F/campaign/SkyCycle.cs`, `F/campaign/surfaces/BackdropView.cs` | `FoundationHudState`, `HudPaneVitals`, `HudStateClockView`, clock tests | B2, B3, B4 |
| B9 | Maps | (1) shared marker model; (2) minimap; (3) expanded map with input rules | `F/campaign/MapModel.cs`, `F/campaign/surfaces/MapStrip.cs`, `MapWindow.cs` | none | B2, B3, B4 |
| B10 | Rally | (1) prompt state and E order; (2) prompt and banner; (3) send, recall, reasons | `F/campaign/RallyPrompt.cs`, `F/campaign/surfaces/RallyPanel.cs`, `RallyBanner.cs` | `FoundationCampInteraction` | B2, B3, B4 |
| B11 | Outcomes | (1) state machine from the host result; (2) victory card and Continue; (3) defeat screen, new run, guest message | `F/campaign/OutcomeState.cs`, `F/campaign/surfaces/OutcomeCard.cs`, `DefeatScreen.cs` | `FoundationRoot`, `FoundationMenu`, `FoundationSpectator` (small) | B2, B3, B4 |
| B12 | Campaign sounds | (1) cue rows; (2) triggers with distance and limits; (3) test that the forbidden routes are not in the table | `F/campaign/CampaignSounds.cs` | `FoundationCampAudio`, `CampAudioPlayer` | B2; best after B6, B7, B11 |
| B13 | Logs, fixtures, drivers | (1) campaign block and smaller frame log; (2) audit file and Continue request; (3) solo, one-guest and three-guest runs | driver files of area C | `FoundationAutomation`, `FoundationDiagnostics`, drivers | all; with C |
| B14 | Measurement | Record frame time, parts, world age at 100 survivors and 300, 600, 1000 zombies, host and guest | none | none | B1, B5 |

### 15.2 Order and parallel work

1. First: B3 (after the UI contract), B4 and B1. B4 and B1 do not share files. B3 is alone on the text files.
2. Then B2. It uses the same protocol files as B1, so never at the same time.
3. Then in parallel: B5, B6, B7, B8, B9, B10, B11. They touch different files. Each adds one line in `RootCampaign`; merge these lines one after the other. B11 is the only one that touches `FoundationRoot`.
4. Then B12, B13, B14.

Do B5 (3 and 4) and the first number of B14 early, before wave content depends on them. If the crowd is too slow, it changes B5, not the rules.

### 15.3 Files with a single writer

`FoundationProtocol`, `ProtocolFrame`, `FoundationPublicWorld`, `FoundationRunPublisher`, `RunProjections`, `CampProjections`, `RunActionDispatch`, `FoundationCampProtocol` (B1, then B2) · `RootScene`, `RootCampaign`, `FoundationRoot`, `FoundationWorldInput`, `InputWorkspaceCommand` (B4, then B11) · `FoundationAppearance`, `RigActor`, `RigMotion`, `RigBodies` (B5) · `FoundationEquipmentProjection` (B1, then B5) · `FoundationCampWorld`, `CampArtCatalog` (B2, then B7) · `FoundationCampInteraction` (B10) · `FoundationCampAudio`, `CampAudioPlayer` (B12) · `text-data.cjs`, `en.json`, `expanded.json`, `FoundationCampCopy` (B3) · `FoundationDiagnostics`, `FoundationDrawObserver`, `FoundationAutomation` (B4, then B13) · the test project file (B4) · scenario drivers and `tools/game-tests/catalog.json` (area C).

### 15.4 What B needs from A

| Need | For |
| --- | --- |
| Archetype on every generated zombie and on its corpse | B1, B5 |
| Short stable zombie IDs, never reused | B1 |
| Stage in the clock header | B2, B8 |
| Merged exploration spans, revealed by every living camp survivor | B2, B9 |
| Portal health, maximum, destroyed time | B2, B7 |
| Rally position, counts, squad mix, state, on-the-way count, target | B2, B10 |
| Eligibility and price for send and recall in the existing camp action rows | B2, B10 |
| Spit as its own projectile kind; impacts kept about 500 ms with ID, kind, place, time | B2, B6 |
| Outcome record with first victory, defeat, both causes, card flag, and a host-only dismiss call | B2, B11 |
| Play stops after defeat while the host still publishes | B11 |
| Exit removes the actor without a corpse | B5 |
| Host-only DEBUG audit of sources, queues, commitments, all portals | B13 |

The core bench shows a second problem that decides the client frame rate on the host: one step with 300 walking zombies takes 84 ms (median), and 488 ms with 500 corpses. Area A owns it. Without a fix no client work helps, because the step runs in the same frame.

## 16. Open questions with a recommendation

1. **Next living portal not explored yet.** Block Send with "No known portal on this side". E101 names "no known target", and the prompt must not betray an unknown site.
2. **Refuge rally place.** ±9 u.
3. **Destruction sound AU-22.** Allow it as part of the world effect inside hearing range. If the reviewer reads D-09 more strictly, drop it. Nothing else depends on it.
4. **Stage number.** Show the authored number 0 to 4.
5. **New run after a defeat.** Solo and host only. Guests go to the main menu.
6. **Night warning.** Keep the last 30 s with "Night is close", glyph and colour, no number.
7. **Escape with only the victory card open.** Do nothing in that state. Today it would leave the run.
8. **Unknown portals and zombies on the wire.** The host leaves them out. Tests use the audit.
9. **Minimap place.** Bottom strip (24, 698, 1232, 20). Decide in the UI contract and check it in a rendered run.
10. **How many combat sounds.** Only spit, zombie attack, hit, death, bloater burst, victory and defeat. The rest belongs to Phase 9.
11. **Four-player runs.** The harness needs three guests. Do it headless first (area C).
12. **Do maps ever show zombies?** No. Not even in explored terrain.
13. **Main building health while it is attacked.** The spec has no check for a HUD warning. The texts `warning.damage` and AU-15 exist. Leave it out unless the UI contract asks for it.

## 17. Not checked

- No build, no test, no game window. Layout numbers are calculated, not seen.
- Cost of building one rig, draw cost of many rigs, guest cost of reading a large world: no numbers exist. B5 and B14 must measure them.
- ENet behaviour with large reliable queues is from general knowledge.
- Whether removing the attempt ID from `world-part` breaks a guard in `FoundationGuestReplica`: to be checked in B1.
- Expanded text lengths for the new strings: they do not exist yet.
- All file and line references were checked by a script: every file exists and every line number is inside it. The content was compared by hand only for the references that carry a decision.
