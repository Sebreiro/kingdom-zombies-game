# Merge of `dev` with pull request #36

This page tells what the merge of `origin/dev` (`ef7ca704`) into the phase branch changed, and what in the plans 08-09 to 08-42 no longer fits the code. The decision for the merge is U-03 in [08-DECISIONS.md](08-DECISIONS.md). What #36 brought is in its [summary](../../quick/261222-q4v-living-characters/261222-q4v-SUMMARY.md) and in section 17.5 of the [specification](../../../specs/0.1/initial-spec.md).

| Commit | Content |
| --- | --- |
| `b467f4b4` | Merge commit, parents `20dca37d` and `ef7ca704` |
| `62758ee9` | New hashes of the bound sources, last step of the hash chain |

The later merge of pull request #38 has its own section, [number 10](#10-merge-of-dev-with-pull-request-38). It also corrects what is out of date above it. The merge of pull request #40 is [number 11](#11-merge-of-dev-with-pull-request-40). The merge of pull request #49 is [number 13](#13-merge-of-dev-with-pull-request-49-2026-12-26). The merge of pull request #54 is [number 14](#14-merge-of-dev-with-pull-request-54-2026-12-26).

Short names of paths: `core/` is `src/godot-game/core/`, `F/` is `src/godot-game/game/foundation/`, `V/` is `src/godot-game/tests/verification/`, `S/` is `src/godot-game/tests/scenarios/`, `T/` is `src/godot-game/tools/`.

## 1. Facts for every plan

- #36 is in the branch. Every sentence of a plan that begins with "if #36 has landed" is now true. Every sentence that begins with "if #36 has not landed" can go, and so can the step "fetch and merge #36".
- The protocol number is 5 and 4 is refused. The discovery text is `KZ5?`. No later plan raises the number.
- Section 17.5 belongs to #36, 17.6 to #38 and 17.7 to this phase.
- Arrows fall. Nobody shoots along the ground any more.
- `FoundationWorldInput` is full. A plan that wants to add a method there must put it into another type. `FoundationEquipmentProjection` has one free method since the merge of #38.
- `FoundationRoot.PollKeys` does not exist any more.
- Escape in a run opens the in-run menu. It never leaves the run.

## 2. The 23 conflicts

| File | Solution |
| --- | --- |
| `core/combat/CombatState.cs` | Holds the marks of #36 and our `PortalHits`. Every `With...` method keeps both |
| `core/content/CombatDefinitionsReader.cs` | Our `ReadSpit` stands beside `ReadArrow` with gravity and `ReadDraw` |
| `core/session/SessionCommands.cs` | `PublishCamp` publishes the population of the candidate (#36) and its campaign (ours) |
| `core/session/SessionRevisions.cs` | Order at each publication: `RunSuccession.Settle`, `AssaultProgress.ReleaseControlled`, `RunPosture.Settle`, `RunCamp.Reconcile` |
| `core/world/RunLocomotion.cs` | `WalkingSpeed` and `Turn` of #36, and our `Bound` with the survivor. Walking no longer sets the facing; `Turn` does it at the start of `Advance` |
| `F/inventory/EquipmentProjectionSubject.cs` | All members of #36 and our `Archetype`. The name for the survivor is `Survivor` (#36). Our `SurvivorId` is gone |
| `F/inventory/FoundationEquipmentProjection.cs` | Corpses set `Survivor`. Our zombie rows also set `Archetype`, `Survivor` and `Strike` |
| `F/network/FoundationProtocol.cs` | Version 5. Order: `Actors`, `Hostiles`, `Corpses`, `Bodies`, `Defenses`, `Loot`, `Arrows`, `Impacts`, then the camp |
| `F/session/FoundationPublicWorld.cs` | The same order, with our cached encoding |
| `V/CampWireTests.cs`, `V/FoundationLanProtocolTests.cs`, `V/SurvivorsPublicationTests.cs` | Pins 5, and 4 is refused. All other changes of both sides stay |
| `specs/0.1/initial-spec.md` | 17.5 of #36, then our 17.7 |
| `.planning/STATE.md` | Our position in the phase, the activity and the quick task row of `dev` |
| `T/asset-pipeline/cases/data-campaign.cjs` | Our map key `M` and the music volume 50 of #36. Remaining fields 1278 |
| `T/asset-pipeline/cases/text-data.cjs` | Field total 4711 |
| `schema/fields-foundation.json`, `schema/fields-items-combat.json` | Only the hash of the specification differed. It is the hash of the merged file |
| `docs/content/fields.md`, `packs/text-data.json`, `packs/compatibility.json`, `packs/delivery.json`, `pack-index.json` | Version of `dev`, then generated again by the hash chain of 08-03 and 08-05 |

Files that merged without a conflict and were read on both sides, without a fault: `RunProjectiles`, `RunCombat`, `RunBowDraw`, `RunPosture`, `SessionPostures`, the snapshot types, `RunProjections`, `ViewProjections`, `FoundationAppearance`, `AppearanceAuthority`.

No scan over all items, people or corpses came back. `RunPosture.Settle` walks once over the survivors and does work only for a draw or an open bag. `PickUp` and `RunBowDraw` ask the item index of 08-01.

### Zombie rows on the wire (U-33)

The picture of a zombie needs two more values than before, and both are in the merge commit:

- `Strikes` rows have six values: index, since, until, aim X, aim Y, and the number of the strike. The client reads the number as `HostileEntry.Blow` and draws with it the left or the right arm. It is 0 while no strike shows.
- `FlinchMilliseconds` is 300, because #36 draws a flinch for 300 ms.

Zombies do not need the values for the bow draw, the bag, eating and reaching. The rig draws every hostile as rested.

## 3. Names that later plans meet

### Core

| Area | Names and meaning |
| --- | --- |
| Facing | `RunLocomotion.Turn(survivor, side)`. `FoundationHeldIntent(sequence, direction, sprint, look)` has `Facing` (the look, else the direction), `Backward` and `Sprinting`. `LocomotionSettings.BackwardSpeed`. `WalkingSpeed(tuning, intent)` is the only place for walking and backward speed |
| Attack | `RunCombat.Prepare(current, attacker, aim)` turns the attacker to the aim before it picks a target. The private `Pay(current, attacker, cost, interval, aim)` sets `StrikeAt`, `StrikeAim` and `AttackAvailableAt`, ends a draw and closes the bag. It raises `Strikes` only without an aim |
| Bow draw | `RunBowDraw` (`Held`, `Readiness`, `Ready`, `Pull`, `SpeedShare`), `BowDraw`, `BowDrawDefinition`, `RunCombatDefinitions.Draw`, action `draw` |
| Bag and gestures | `SessionPostures` (`Draw`, `Bag`, `Reach`, `Rest`, `Look`), `RunPosture`, action `bag`. `RunSurvivor` has `Strikes`, `Draw`, `BagAt`, `BagOpen`, `EatAt`, `ReachAt` |
| Flight | `Trajectory` (`At`, `VelocityAt`, `Enters`), `ArrowLaunch.Straight` and `ArrowLaunch.Arc`, `ProjectileArrow.Path`, `ProjectileDefinition(speed, lifetime, gravity)`. The arrow has gravity 11.2 and the spit 0 |
| Projectiles | `RunProjectiles.Launch(current, shooter, aim, damage, drawn)`: a controlled survivor shoots straight at the aim with the share of his draw; everybody else shoots at full speed on the low arc. `LaunchFrom` serves towers and guards. The ground is a target with `GroundId` |
| Impacts | `ProjectileMark(contact)` in `CombatState.Marks`: 3,000 ms on the ground, 1,000 ms elsewhere, at most 24. Public as `Impacts` with `Id`, `X`, `Y`, `VelocityX`, `VelocityY`, `Kind`, `TargetId`, `At` |
| Snapshot | New fields `Gravity`, `Look`, `Strikes`, `EatAt`, `ReachAt`. Marks, draw and open bag are not saved |

### Client

| Area | Names and meaning |
| --- | --- |
| Input chain | `FoundationRunMenu`, then `FoundationBagWorkspace`, then `FoundationCampWindow`, then the inventory. `RootScene.Workspace` is the menu |
| Keys | `FoundationRoot._Input`: `_scene.Route`, `_scene.HandleKey`, then an unused fresh Escape calls `_scene.OpenMenu()`. `_input.Release` asks for the keys that were recorded, so there is no list of keys to extend |
| In-run menu | `FoundationRunMenu` (`TryOpen`, `OpenSound`, `Route`, `Observe`, `Describe`, `Reset`), `RunMenuModel`, `RunMenuPanel`. Node `RunMenu`, z 57. It opens only on the page `Main` |
| Bag | `FoundationBagWorkspace.Opening`: for 0.55 s the bag opens and the world keeps its input. Then `Observe` opens the inventory by itself |
| Attack | `FoundationAttackInput` (`Hold`, `Press`, `Cancel`, `Fighting`). The attack is held, not clicked |
| Aim picture | `FoundationCrosshair.Show(visible, draw, frame)`, `FoundationArrowPreview`, `LocalDraw`. `SetAimVisible` is gone |
| Characters | `AppearanceTimeline` (a guest sees characters about 30 ms late), `AppearanceCast` (one new figure for each frame, hands the living figure to the corpse), `StuckArrows`. `FoundationAppearance.Frame` is the newest state and `Drawn` the shown one |
| Rig | `RigMotion`, `RigHands`, `RigStrike`, `RigLegs`, `RigTurn`, `RigBow` and more. `RigFrame.Rests` stops a lying body after 0.3 s. `RigActor` skips figures outside the view |
| Sound | `GameSound` is a second player beside `CampAudioPlayer`. `SoundStrikes`, `SoundBows`, `SoundTerrain`, `MusicDirector`, `MusicDanger` |

New children of the node `World`: the stuck arrows (z 1) and the arrow preview (z 14). The crosshair (`Aim`, z 48) is a child of the input surface.

### Drivers and test helpers

- `S/survivors-headless.cjs` exports `endRun(state, peer)` among its helpers. It closes every open panel with Escape and then leaves the run through the in-run menu. The headless drivers use it for their reset.
- `T/gameplay-checks/run-menu.cjs` exports `leaveRun({keys, tap, confirm, seen})` and the key tables. It needs a run without an open panel. `endRun` calls it through `leave` in `T/lan-checks/network.cjs`.
- The frame record has `runMenu` (`Open`, `Page`, `Focused`), `sounds` (`Started`, `Played`, `Piece`, `Music`, `Ambience`) and `runActions`, the last receipts. `runAction` is only the newest of them.
- `move` in the headless drivers waits until the stop is sent. A request in the same frame as a released key would lose its receipt.
- `V/BowShots.cs` finds an aim for a falling arrow. `V/RigSamples.cs` and `V/SoundStage.cs` build frames for figures and sounds.

## 4. Sizes near a limit

Limits: 500 lines, 20 methods with constructors, 15 fields. The old value is the one in the plans.

| Type | Lines / methods / fields now | In the plans |
| --- | --- | --- |
| `FoundationWorldInput` | 376 / 20 / 15, full | 344 / 18 / 15 |
| `FoundationEquipmentProjection` | 270 / 20 / 0, full | 203 / 16 / 0 |
| `FoundationInventoryWorkspace` | 471 / 20 / 14, full | same |
| `FoundationMenu` | 299 / 20 / 14, full | same |
| `CampArtCatalog` | 397 / 20, full | same |
| `CampPeopleTab` | 494 / 19 / 13 | same |
| `FoundationCampWindow` | 483 / 18 / 15 | same |
| `FoundationRoot` | 471 / 18 / 14 | 471 / 19 / 14 |
| `UpkeepDuty` | 451 / 19 | same |
| `RunCampPolicy` | 443 / 19 | same |
| `FoundationDrawObserver` | 443 / 19 / 14 | 436 / 19 / 13 |
| `RunActionDispatch` | 384 / 18 | 352 lines before the merge |
| `FoundationProtocol` | 369 / 18 / 1 | 363 / 18 / 0 |
| `CampAudioPlayer` | 368 / 15 / 13 | 364 / 15 / 13 |
| `RunProjectiles` | 346 / 12 | 355 lines before the merge |
| `HostileRows` | 328 / 18 / 2 | 326 lines before the merge |
| `RunLocomotion` | 323 / 14 | 305 lines before the merge |
| `SessionCommands` | 372 / 15 / 6 | 342 lines before the merge |
| `RunCombat` | 246 / 10 | 245 lines before the merge |
| `FoundationDiagnostics` | 324 / 17 / 4 | 319 / 17 / 4 |
| `RunMenuPanel` | 361 / 18 / 12 | new |
| `FoundationRunMenu` | 254 / 17 / 12 | new |
| `RunProjections` | 190 / 6 | 149 / 4 |
| `RootScene` | 245 / 16 / 13 | 187 / 13 / 10 |
| `FoundationSession` | 241 / 17 / 4 | 239 lines before the merge |
| `FoundationPublicWorld` | 234 / 11 / 7 | 166 / 8 / 7 |
| `RigMotion` | 226 / 9 / 14 | 140 / 6 / 8 |
| `RigActor` | 217 / 9 / 13 | 156 / 7 / 7 |
| `FoundationAppearance` | 203 / 8 / 13 | 202 / 7 / 10 |
| `SnapshotCombatRecords` | 193 / 18 | 192 lines before the merge |
| `FoundationActorArt` | 83 / 4 / 6 | 67 / 3 / 6 |

`RunSnapshotCodec.Decode` uses 40 other types, which is the limit.

## 5. What no longer fits in the plans

Each point says what the plan expects, what the code does now, and what the plan should do. A plan that is not named here, or is named under "No change found", was only searched and not read line by line.

### 08-09: map, input owners, views

1. **Keys.** The plan adds `Key.M` to a list in `FoundationRoot.PollKeys`. This method is gone, and no list replaced it. Leave `FoundationRoot` untouched. The M key needs only the two places in `FoundationWorldInput` (`HandleKey`, and the command in `HandleWorkspace`). The acceptance check that looks for `Key.M` in `FoundationRoot.cs` must go.
2. **`FoundationWorldInput` is full** (20 methods, 15 fields). Change conditions only.
3. **Place of `CampaignWorkspace`.** The chain is menu, bag, camp window, inventory. Put `CampaignWorkspace` between `FoundationRunMenu` and `FoundationBagWorkspace`. The menu must stay the outermost, because it takes all keys itself in `Route`. `RootScene.Workspace` stays the menu.
4. **Danger: the bag and the map.** While the bag opens (0.55 s), `CapturesWorld` is false. M would open the map, and then `FoundationBagWorkspace.Observe` would open the inventory by itself, past `CampaignWorkspace`. So opening the map must end the opening, and the bag must not show its window while the map or the defeat screen holds the input. This needs a test: press I, press M within 0.55 s, and only the map is open.
5. **HUD.** The `open` call of the HUD goes to `_bag.Handle` today, and "browsing" is `_bag.Opening || CapturesWorld`.
6. **Table of owners (E144).** With only the card open, `CampaignWorkspace` does not use Escape, so the in-run menu opens. "In-run menu open" is one more state: the menu takes M, E, I and Escape.
7. **Controls line (Task 4).** The case "#36 is in `dev`" holds: one line for all roles, `Move: A / D or arrows. M: Map. Esc: Menu.`. Today the text is `Move: A / D or Left / Right arrows. Esc: Menu.`, and there is one text, not two. It stands in `F/hud/FoundationHud.cs` line 55 and `F/Foundation.tscn` line 102, and is pinned in `T/game-tests/headless.cjs` line 32 and `S/camp-drivers.test.cjs` line 1306. Acceptance counts of 2 must be 1.
8. **`KeepInFront`.** The node of the in-run menu is `RunMenu` with z 57.
9. **`RootScene`** has 245 lines, 16 methods and 13 fields: room for one or two fields and four methods.
10. `FoundationDrawObserver` has 14 of 15 fields. New layers go into the list, not into a field.

### 08-10: numbers for each archetype

- `WalkingSpeed(tuning, intent)` is the one place for walking and backward speed. `SprintSpeed` is still used in `Trace` and `Sprint`. A zombie has look 0 and never walks backward.

### 08-13: figures and corpses of many zombies

1. `SurvivorId` is now `Survivor` (lines 93 and 150 of the plan).
2. **Task 1 is mostly done by #36.** `AppearanceCast` keeps one figure for each character, hands the living figure to the corpse and renames it. A lying body stops after 0.3 s (`RigFrame.Rests`). `FoundationAppearance` has no two dictionaries and no `ProjectActors` any more. `FoundationAppearanceCrowd` must build on `AppearanceCast` or replace it. `AppearanceCastTests` pin the handover and "one new figure for each frame"; they must stay green.
3. **Still needed:** the budget and the visibility. The world stays hidden until every figure exists, and only one is made in a frame. With 300 zombies the picture would stay hidden for more than 300 frames.
4. **The spit pose exists.** `RigHands.Strike` plays the spit for a hostile strike with an aim and without a raised bow. The clip starts near its middle and lasts 700 ms, not the whole interval. The tests are `RigFightTests.Spit_ShowsANaturalShot` and `Spit_NotForAnArcherThatPutsTheBowAway`. The plan's test `Spit_AimWithoutBow_PlaysTheSpitClip`, the new name in `RigNames`, `RigMotion.Upper` and the search in `RigMotion.cs` are obsolete.
5. `RigMotionTests` has other helpers now (`Actor`, `Motion`, `Play`). `Strike_FollowsTheAttackInterval` and `Death_CollapsesOverTheCollapseTime` are gone; look at `RigFightTests` and at `Death_FallsFromTheLastPose`. `Bodies_MapActorsToRigs` is still there. The rule for `RetiredLocal` is gone too: the figure of a dead survivor stands until the drawn state has the body.
6. When figures take turns, the step sounds must not get lost: `FoundationActorArt.Beats` gives them, and a figure accepts at most 0.25 s in one step.
7. The search for the word `remaining` in `FoundationAppearance` finds nothing already, so it proves nothing. The nested loop in `ProjectArrows` is still there.
8. **`AppearanceTimeline`** finds a character by its index and searches the whole list when the indexes move. With 300 zombies and many deaths this costs the square of the count. Look at it in this plan or in 08-42.
9. **Phantom steps.** The position on the wire is rounded to 0.01 u. The rig takes a moving character that did not move in a frame as blocked and turns its legs. For the slowest zombies (1 u/s) this can happen above about 100 frames for each second, not at 60.

### 08-14: portals as targets

1. Add the portals in `RunProjectiles.Boxes`, not in `Trace`. `CanApply` needs an arm for the portal, because its default is "true". `Apply` needs one too, or a portal hit is taken for a survivor.
2. **Danger: the public world becomes invalid.** Every contact also makes a mark, and a mark is public at once in `Impacts`. `FoundationEquipmentProjection.ImpactFrom` accepts only `Terrain`, `Defense`, `Survivor` and `Wildlife`. The first arrow in a portal would stop the picture of the host and of all guests. So this plan must also add `Portal` there, with a test. The file is not in its list.
3. `SoundBows` plays flesh for an unknown kind. A portal should sound like metal. `StuckArrows` ignores the kind, which is fine.
4. Arrows fall. Tests need an aim from `BowShots`. An uncontrolled survivor shoots at full speed on the arc; a player with an undrawn bow shoots weakly.
5. `Prepare` turns the attacker to the aim. "Facing left it does not hit" needs an aim to the left, or no aim.

### 08-16: zombie movement

- `ZombieMovement.Control` returns `new FoundationHeldIntent(sequence, direction)` with look 0. The facing follows from the direction. `Bound` is called from `Advance` and from `Trace`.

### 08-18: zombie strikes

1. `StrikeAt` must pay through `Pay` without an aim. Then `Strikes` rises and `StrikeAim` stays empty. A zombie strike with an aim and without a bow is drawn and heard as a spit.
2. Turn a zombie with `RunLocomotion.Turn`.
3. A strike on a wall or on the main building makes no hit sound today: `SoundStrikes` looks for a victim that flinches. See section 6.

### 08-19: squads at the portal

1. `Prepare` turns the attacker, so the extra turn can go.
2. Arrows at the portal fly on the low arc.
3. `ArcherSight` raises the bow before a shot only for prey. An archer at a portal shows no raised bow before the shot. This is only a picture.

### 08-20: end of the run

1. The table of refused actions needs `draw` and `bag`.
2. **`SessionPostures.Rest`** checks only `Active` and a living control. It is called when a player's movement stops and would publish after the end of the run. It needs the same check for the end as the others. `core/session/SessionPostures.cs` is not in the file list.

### 08-21: spitters and archers

1. Variant A holds. Remove variant B and the copy of the end rows (step 1).
2. `ProjectileMark` is made from the contact, so `Type` comes from the arrow of the contact. The velocity comes from `Path.VelocityAt`.
3. A spit is `ArrowLaunch.Straight` with gravity 0. `SpitSettings` has no gravity member and needs none.
4. `PrepareSpit` must give `Pay` the aim. Then `Strikes` stays and the picture shows a spit.
5. The early return of `Advance` already looks at the marks.
6. Zombie archers shoot on the low arc at full speed, because only a controlled survivor has a draw. Every arrow ends at the ground, so "ends by its lifetime" is a case of the spit only.
7. Until 08-24 a spit is a row in `Arrows` and `Impacts`: it would leave a stuck arrow and make the sound of an arrow. Either 08-24 follows at once, or this plan keeps spits out of the two collections.

### 08-23: retreat

- Marks are not saved, so an exit has to look only at arrows, impacts and hits. A saved arrow now has `Gravity`. No other meeting was found.

### 08-24: public campaign rows

1. **`Impacts` exists already**, on the wire (`RunProjections.Impact`), in `FoundationProtocol` and typed (`EquipmentProjectionImpact`, `EquipmentProjectionFrame.Impacts`). Add only `Type`. Do not build a second reader.
2. `FoundationEquipmentProjection` is full (20 methods). `TargetPoints` needs another type.
3. Add `Spits` between `Arrows` and `Impacts`. `StuckArrows` and `SoundBows` (`Fly`, `Leave`) must skip the type `Spit`.
4. The kinds include `Portal` since 08-14.
5. `FoundationPublicWorld` has 234 lines and 11 methods, `RunProjections` 190 and 6.

### 08-25: splashes

- A guest sees characters about 30 ms late (`FoundationAppearance.Drawn`), but spits from `CampaignWorld` are the newest state. The plan must say which of the two `CampaignViewFrame.Equipment` is. Recommendation: `Drawn`, and spits are placed with the same shown time.

### 08-26: portal pictures

- The stuck arrows lie under `World` with z 1, like the back of a portal. No conflict, because an arrow does not stay in a portal.

### 08-27: sky and tint

- The rule for "the other children of `World`" must name the stuck arrows and the arrow preview. `FoundationDiagnostics` has 324 lines.

### 08-28: map

- No meeting in the views. A held attack and a bow draw must end when the map opens. `FoundationAttackInput.Cancel` runs when `_input.Gameplay` becomes false, so `CapturesWorld` is enough.

### 08-29: rally prompt

- The bag, not the camp window, gets the E key after `CampaignWorkspace.Interact`. While the bag opens, E closes it and then goes on. The hook of the rally must end the opening too, or leave E alone while `Opening` is true.

### 08-30: card, defeat screen

1. **Escape with only the card open opens the in-run menu.** The test `Hint_OnlyTheCard_LeavesOutEscape` no longer fits: the hint keeps `Esc: Menu.`.
2. **Main menu on the card** should open the question "leave the run". `RunMenuModel` can only open its page `Main`. The plan needs one new entry there and in `FoundationRunMenu`, called through `RootScene`. These files are not in the list.
3. The menu has z 57, the card 56, the damage picture 58 and the defeat screen 59. So the menu lies above the card and below the defeat screen. The plan must say what happens to an open menu on a defeat. Recommendation: it closes.
4. `SetAimVisible` is gone. Use the condition of `_crosshair.Show` in `FoundationWorldInput.Point`.
5. The attack is held, not clicked. A hold that begins on the card must not reach the world.
6. `FoundationWorldInput` is full: conditions only.

### 08-31: fixtures and audit

- Works as planned. `RunActionDispatch` has 384 lines and 18 methods.

### 08-32: sounds and record

1. **Double sounds.** #36 plays `spit.release` for every hostile strike with an aim and without a bow, `zombie.burst` at the death of the body `CH-08` (the bloater), and `spit.gather` for its blow. Take `spit-release` and `bloater-burst` out of `CampaignSounds`.
2. **The hit of a spit is silent.** #36 plays `spit.hit` only when the victim flinches in the moment of the strike. A flying spit arrives later. Play this sound once for each `Impacts` row with the type `Spit`.
3. "Its combat sounds use the same player" is not true: `GameSound` is a second player. The test for silence must look at `GameSound` and `MusicDanger` too.
4. `FoundationDiagnostics`, `FoundationAutomation`, `FoundationDrawObserver` and `CampAudioPlayer` grew a little, see section 4.

### 08-33: saved state

- A restore loses marks, a bow draw and an open bag. Do not compare them. New fields of the snapshot are `Gravity`, `Look`, `Strikes`, `EatAt` and `ReachAt`.

### 08-34 to 08-39: drivers

1. The step "fetch `dev` and merge #36 if it landed" is done, in all six plans.
2. `resetRun` should use `endRun` of `S/survivors-headless.cjs`. It closes panels and leaves through the menu, so the plan's own Escape loop is not needed for the states `panel` and `play`. The campaign adds three cases: the map, the card and the defeat screen. `endRun` does not know the map, so `resetRun` must close it first. With only the card open, `endRun` works, because Escape opens the menu; the card's own button is a second way. On the defeat screen only the button works. Window drivers use `leaveRun` with `WINDOWS_KEYS` or `LINUX_KEYS`.
3. 08-34: the states of the loop (`menu`, `panel`, `card`, `screen`, `play`) need the in-run menu as one more state, because Escape in play opens it.
4. 08-35: `arrowsFall` still holds. Arrows of archers fly on arcs.
5. 08-36: an arrow of a stand-in no longer ends after 50 u (line 247). It lives 4 s and falls, and its greatest range is about 57 u. At 40 u it needs about 1,750 ms and passes about 4 u above the release point. It flies over people in the middle and can meet only those within about 5 u before the target. The rule "nobody stands between" is stricter than needed and stays safe. The times of flight in the plan (about 600 ms at 18 u) become a little longer.
6. 08-38: with only the card open, Escape opens the in-run menu. The row must close the menu again. The place of the menu above the card needs a picture.
7. The attack is held: a click in a driver is a press and a later release. The rows `survivors.headless.bow-draw` and its neighbors in `S/survivors-headless.cjs` show how to draw, shoot and let the string down.

### 08-40, 08-41, 08-42

- 08-40: rows that wait for #36 (protocol number, controls line, end rows, Escape, `resetRun`) are done or belong to the plans above.
- 08-41: the merge of #36 is done, with the hash chain and the content gates. This plan merges only what `dev` got after `ef7ca704`.
- 08-42: measure the crowd at a high frame rate because of the phantom steps (08-13, point 9).

### Outline and contracts

- Outline 2.6: rows of `Strikes` have six values.
- Outline 2.9: `resetRun` uses `endRun`, and window drivers `leaveRun`.
- Outline section 4: the table "Landed after" is now a list of facts. Its row for 08-08 is done.

### No change found

08-11, 08-12, 08-15, 08-17, 08-22.

## 6. Open points

None of them was decided here.

| Point | Recommendation |
| --- | --- |
| Section 17.7 says that defenders and retaliation come without a sound or a cue. The danger music of 17.5 reacts to zombies | No contradiction: the music reacts only to a zombie that is near in the drawn picture, not to a wave. Keep both |
| Neither 17.5 nor 17.7 says what Escape does with only the victory card open, or on the defeat screen | Card: the in-run menu opens, as the outline says. Defeat screen: nothing happens, as 08-38 says |
| 17.5 removes "no music in 0.1", but `presentation.json` still has `musicRequired` false | Leave it, because `dev` left it |
| A zombie that hits a wall, the main building or a portal makes no hit sound | Add it in 08-32 from the `Strikes` rows, or leave it |

## 7. Measured numbers

Release build, high priority, no load of our own. The processor load of the computer before each run was between 1 and 29 percent.

| Scene of `CampaignCostTests` | Median ms | Worst ms | Processor ms | Memory for each step |
| --- | --- | --- | --- | --- |
| `night` | 4.54 | 7.17 | 8.07 | 0.88 MB |
| `night-corpses` | 5.25 | 7.34 | 10.16 | 1.01 MB |
| `morning` | 8.34 | 12.54 | 12.24 | 1.91 MB |

The limit of a step is 16 ms. All 36 tests passed.

| Public world | Result |
| --- | --- |
| 300 zombies, 100 survivors, 500 corpses: build | Median 5.89 and 6.86 ms in two runs, worst 9.35 and 9.72. The target is 8 ms (U-14) |
| The same: encode, and check on the guest | 2.44 and 2.61 ms, 9.53 and 9.78 ms |
| The same: size | 4 parts, 109,668 bytes (98,568 before the merge) |
| 300 zombies, 300 corpses | 3 parts, 92,310 bytes, 9,131 compressed |
| 600 zombies, 300 corpses | 4 parts, 103,267 bytes, 10,665 compressed (3 parts before the merge) |

## 8. Digests

The four scenes ran with the same test class on the code of `dev` alone and on the merged tree, both in Release. Without the section `Campaign` of the snapshot, all 20 digests are equal. A fifth scene for this check only, with 36 zombies, archers and 12 arrows over 300 steps, was equal in all five samples. So our branch did not change the behavior of `dev`. The same five scenes needed 46.5 s on `dev` and 5.6 s here.

The list of 08-01 is out of date, because #36 changed the snapshot. The new list of the full documents:

```text
dusk-small 1 5783fae41ff48844e64f2a2d42a509d60acc010582024f3ac2ec84bbf27ad18f
dusk-small 50 1f57a473757e4cb4b66809fcc9b8c197a825d7c0d24d633918a4277814af4e28
dusk-small 100 6cda00e4598865cbcad58ca18dddce75b12fca362a20dfa366b89031a57cef80
dusk-small 150 0e1d4c77560e3407181b759066c8663fa8781017801164f4aa7cca089b0e2796
dusk-small 200 52f3f76f5bb66a81fe2b4ef94590f309653f568fe022ed988eb4b5eba4f45308
morning-small 1 a9f8657ab3988e46e64b8ab2b0f089c480d91dbbcbfff5c9e29f817e9a5e2b1e
morning-small 50 058e3b10eef19fe1c909c6fb89c34c5547e934926d2383c4672c17ff2004563e
morning-small 100 ba673f8c702ba521e1a2e3676bf274dfdc95df0cf293ab5a373beda30b345a2b
morning-small 150 2f03122ce135f87dcdb7f6759f14610c4238a68e061c795f9e358f3e7fc96174
morning-small 200 f6ecf4233399668c54e9d2dc9077e9155ebab0f602e5a40b746d0dc45c000e5a
night 1 98d412bcf0d434a52139297a19a047568b83c4bc8755e681d11c9d0e360c7dc6
night 15 3cbad1df8224dd1534f2c18444ff16b8fb9634b37576de556be3a7d0d3f6d4a7
night 30 585a32d0fc3a96ca2b6a87c7591ae7c88cb438f844d5be52f5eb0e0d960c678b
night 45 cde81245fadba245f7ed702302cfacef4a83aee1a0528f377e4d6599802a20b7
night 60 9acf5a3dac84eb2499d916b2f08e0e19eaaaa5318cffa26def07255d8a88bbc0
night-corpses 1 20fc7d881ce5035ecccfa06cf9c076182a5d2581f7ebb50d0b92cb131553eba9
night-corpses 5 24c70108b896239eb1fd5c7f4718a813cb4aa744fc56d600828ebf0429042280
night-corpses 10 b2c94d3c1150d67b48b4f8f3105bcae4122984d563a34124e3cca63758b2af02
night-corpses 15 338d93fac4930ea7f9cc6ad6b3a1a80e07daad76aa8d651000df74a5e4cc7e8e
night-corpses 20 61569776c8d94a37ee841dbd0d201968520991d90267893746cf296a90214c52
```

## 9. Checks of the merge

| Check | Result |
| --- | --- |
| `check.cjs --pr` on `b0621628` | 4 of 4 passed: strict build, repository, pure, headless |
| `asset-bindings.cjs --check` | Passed, 180 bindings |
| 57 changed test classes of both sides, Debug | 794 passed, none failed |
| Five rules of the zombie rows and corpses, each broken once | A test failed each time. The code is restored |
| 13 content cases on `62758ee9` | Open. All 13 programs passed, but the runner refused the run, because this page was written while it ran. It has to run again |
| `survivors.headless`, `camp.headless`, `camp.headless.lan` | Open. Another session used the computer for window tests |

## 10. Merge of `dev` with pull request #38

The merge of `origin/dev` (`8c05fd5b`) brought the inventory task #38. What it did is in its [summary](../../quick/261222-i0x-redesign-inventory-ui-with-a-modern-tark/261222-i0x-SUMMARY.md) and in section 17.6 of the [specification](../../../specs/0.1/initial-spec.md). Sections 1 to 9 describe the older merge. Where they differ from this section, this section is right.

| Commit | Content |
| --- | --- |
| `05035722` | Merge commit, parents `22627f5a` and `8c05fd5b` |
| `ee0452d8` | New hashes of the bound sources, last step of the hash chain |
| `b425e6ae` | Repair of an error at the exit of the game, see below |
| `b8f8cac5` | Shorter test argument from 08-23, so that `basic.pure` accepts the name |

#38 changed nothing under `core/`, no wire format and no text row.

### 10.1 Conflicts and repairs

| File | Solution |
| --- | --- |
| `.planning/STATE.md` | The position of this phase stays. The activity line and the task row of #38 stand beside ours |
| `specs/0.1/initial-spec.md` | 17.6 (#38) stands before 17.7 (this phase), both whole |
| `F/inventory/InventoryPaneTarget.cs` | The names, the layer and the colour of #38, and our place for zombie corpses from `HostileRows.Place` |

Four things merged without a text conflict and were still wrong:

| What | Repair |
| --- | --- |
| `FoundationEquipmentProjection` had 21 methods | The zombie part is now in `F/inventory/EquipmentProjectionZombies.cs` (`Read(world, collection)`) |
| `FoundationSpectatorPanel` had 16 fields | The code that hides the card and keeps the focus is now in `F/hud/SpectatorCardCover.cs` (`Reveal(card, spectating, covered)`). `Covered` is still a property of the panel. The first version asked the card for its viewport and failed at the exit of the game, because the card leaves the tree before the scene root. It asks the root now (`b425e6ae`) |
| `sourceSha256` in `schema/fields-foundation.json` and `schema/fields-items-combat.json` named an older text of the specification | Set to the merged specification. `dev` at `8c05fd5b` has this fault too: its two files do not hold the hash of its own specification. #40 reports that the two content cases fail there. They were not run on `dev` for this page |
| Generated content | Version of `dev` taken, then the whole hash chain again |

### 10.2 Facts for every client plan

- **One look.** The screens inside a run use the style "Last camp" from `F/style/`: rusted steel, tape, an orange accent. 17.6 names the inventory, the camp window, the construction site panel, the HUD and the spectator panel. The start menu, the lobby and the in-run menu keep the old look. 17.6 does not name the campaign surfaces. Recommendation: they are screens inside a run, so they take the new look.
- **Theme.** `new FoundationInventoryArt(gateway).Theme` gives it; dispose the art object. A plan that loads `InspectionTheme.tres` for a surface gets old buttons on new steel.
- **Colours** come from `StylePalette`: `Panel`, `PanelLine`, `Text`, `TextQuiet`, `TextDisabled`, `WarningTint`, `Accent`, `Good`, `Bad`, `Health`, `Stamina`, `Load`, `BackdropCentre`, `BackdropEdge`.
- **Theme variations:** `AccentButton`, `CurrentButton`, `SelectedButton`, `TabButton`, `QuietLabel`, `Heading`.
- **Decoration:** `StyleDecor` (`AddSteel`, `AddTape`, `AddHazard`, `AddBackdrop`, `TapeButton`, static `Notice`) and `StylePainter` (call it only inside `Draw`). The drawings are in `game/assets/ui/camp/last-camp.svg`, made by `T/interface-art/generate.cjs`.
- **`FoundationCampLayout.Surface`** draws steel now, with a blood mark from 400 px width on. `Heading` needs a label that is already in the tree. `Flow` takes an optional `gap`. `Bounds` still returns (24, 112, 1232, 528), but the inventory and the camp window do not use it any more.
- **The inventory and the camp window fill the whole screen.** They have a dark backdrop and z 50. The site panel stays at (808, 112, 448, 528).
- **`HudPaneCover`** changes the HUD while one of the two is open. The HUD goes from z 15 to z 51. Health, stamina and load move to the top row, and the clock moves to the bottom row. The action row, rest, money, load text, load effects and the movement notice are hidden. `Hint` and `Roster` become transparent, but stay `Visible`.
- **Layers now:** HUD 15, target marker and aim cross under 50, panels 50, covered HUD 51, notices 52, control transfer 53, card 56, in-run menu 57, damage tint 58, defeat screen 59.
- **A new item ID** needs a row in `InventoryItemLabels`. This phase adds no item, so nothing is missing.
- **Names of nearby inventories** come from `InventoryTargetLabels`: "Camp stash", "Survivor 7", "Corpse 1", "Loot pile 1". A zombie corpse is a "Corpse".

### 10.3 Places on the screen at 1280×720

The source is `InventoryScreenFrames`, a pure record. It gives other values for other window sizes.

| Part of the inventory and the camp window | Place |
| --- | --- |
| Top row: tabs or title, health, stamina, load, Close | y 16 to 50, x 24 to 1256 |
| Hazard line | y 56 to 62 |
| Panels | y 68 to 644. Equipment x 24 to 396, carried x 408 to 780 (to 1256 without a third panel), stash or nearby x 792 to 1256 |
| Panel headings | y 80 to 104 |
| Content of a camp tab | y 112 to 592 |
| Bottom row: quick slots, key hints, clock | y 652 to 702. Clock (966, 662, 290, 24) |
| Storage cell | 44 px |

The HUD without a full screen kept its places: vitals from (24, 24), clock (636, 8, 290, 24), hint (636, 36, 290, 97), roster from (936, 4), action row (24, 648, 1232, 48).

### 10.4 Sizes near a limit

Counted like section 4.

| Type | Lines / methods / fields now | Before |
| --- | --- | --- |
| `FoundationCampWindow` | 497 / 18 / 15. Three lines are free | 483 / 18 / 15 |
| `CampPeopleTab` | 499 / 19 / 13. One line is free | 494 / 19 / 13 |
| `FoundationInventoryWorkspace` | 475 / 20 / 13 | 471 / 20 / 14 |
| `InventoryPanePointer` | 308 / 11 / 15, fields full | 298 / 11 / 13 |
| `FoundationSpectatorPanel` | 330 / 18 / 15, fields full | 358 / 19 / 15 |
| `FoundationEquipmentProjection` | 270 / 19 / 0. One method is free | 270 / 20 / 0 |
| `HudRunScene` | 324 / 19 / 11. One method is free | 245 / 13 / 10 |
| `FoundationHudState` | 231 / 14 / 0 | 218 / 13 / 0 |
| `HudPaneVitals` | 144 / 5 / 12 | 137 / 5 / 12 |
| `HudPaneActions` | 225 / 8 / 11 | 205 / 7 / 10 |
| `HudPaneCover` | 277 / 13 / 13 | new |
| `CampTabLayer` | 240 / 11 / 13 | 216 / 10 / 11 |
| `InventoryPaneStorage` | 355 / 15 / 8 | 269 / 10 / 6 |

### 10.5 What no longer fits in the open plans

The plans were searched for the changed files, names, places and colours. They were not read line by line.

#### Contract 08-UI-SPEC

1. The theme and colour tables name `InspectionTheme.tres`, `#18252B`, `#35433F`, `#F0C46A` and `#F4F2E8`. The HUD and the panels beside the new surfaces do not use them any more. See the recommendation in 10.2. The yellow of player 1 is a map colour and can stay.
2. The table of screen bands: the row "Panels: inventory, camp" at (24, 112, 1232, 528) is wrong. "Panels end y 640" and "panel header ends y 160" are wrong too.
3. "The strip shows under every panel" does not hold. The strip has the layer of the HUD, so the backdrop of a full screen lies over it. If it goes above, its first 2 px (y 700 to 702) meet the quick slots. Recommendation: the strip is hidden or covered while the inventory or the camp window is open, and stays with the site panel. UA-1 and UA-2 give "visible under panels" as a reason, so this needs a decision.
4. "Map: same frame as the camp window" does not hold. Recommendation: the map keeps (24, 112, 1232, 528). Then the HUD around it stays as it is, and `HudPaneCover` needs no change.
5. The victory card (y 160 to 376) lies over the middle of the full-screen panels. It is still clear of the tabs, Close and the vitals (y 16 to 50).
6. The notice slot (24, 76, 580, 36) lies over the top of the full-screen panels and their headings.
7. The remark that the roster can lie under a panel header holds only for the map and the site panel.

#### 08-13

1. `FoundationEquipmentProjection` is not full any more: 270 / 19 / 0. It has two calls of `RigBodies.For`, not three, in the lines 133 and 157 (before: 111, 135 and 155).
2. The third call is in `EquipmentProjectionZombies.cs`, line 23. This file must join the file list and the key links.

#### 08-24

1. The same type has one free method.
2. The acceptance check for `HostileRows.Read(` must name `EquipmentProjectionZombies.cs`. The check for `"Impacts"` still gives the same three files.
3. `S/camp-solo.cjs` lines 2045 to 2062 are now 2052 to 2069.

#### 08-27

This plan meets #38 the most.

1. "No other class changes the visibility of these children today" is wrong. `HudPaneCover` hides and shows `RestState`, `CarriedMoney`, `CarriedLoad`, `LoadModifiers`, `MovementNotice`, the action row and a new child `Load`. `ShowsPart` must not show `Load` in the ordinary HUD, and must not undo the covered layout.
2. `HudPaneCover` reads the place of the clock once, when the HUD is built, and puts the clock back there. A clock plate that grows must change this stored place too. In the covered layout the clock has one line of 24 px in the bottom row, with the key hints 16 px to its left, so a second line needs a rule there.
3. `Hint` is placed in `HudRunScene.DressHint`, once. The new top must be set there or after it.
4. The clock for a spectator needs `HudPaneCover.Restore` or `Follow` in the new branch of `Observe`. Today only the ordinary path calls `Follow`.
5. The table of sizes is out of date, see 10.4. `FoundationHudState` ends with 16 methods, not 15. "`HudRunScene` has at most 14 methods and 10 fields" must become 20 and 11. `Observe` uses about 40 of 60 lines and `Build` about 25.
6. The judges of the old window drivers read `RunHud/ClockBackplate/Clock` in the bottom row now (`bandsKept`). The path is the same.

#### 08-28

1. `MapWindow` of 08-09 loads `InspectionTheme.tres` and calls `Surface`. The result is a mix of both looks. Give it the theme of `FoundationInventoryArt`.
2. The strip "shows for spectators and under panels": see points 3 and 4 of the contract.
3. `CampPeopleTab` is still a model for a header that stays while the body scrolls. `InventoryPaneScroll` is a second one.

#### 08-29

1. `FoundationCampWindow` has 497 lines. The check "at most 485 lines" must become 498. The one changed line fits. There is no room for more.
2. `CampNotice` gets its look from `StyleDecor.Notice(gateway, label, theme)`. The notice of the rally should call it too.
3. "Secondary fill with accent edge" and the warning colour should come from `StylePalette`.
4. The prompt is hidden under every panel, so the new full screens change nothing for it.

#### 08-30

1. "`FoundationInventoryWorkspace` 471 / 20 / 14" is now 475 / 20 / 13. The limit of 490 lines in the plan still holds. `Input` is unchanged, and so are `PointerMove`, `PointerRelease`, `PaintSlots` and the reason `Outside`.
2. `InventoryPanePointer` has no free field. The plan needs none.
3. The code that hides the spectator card is in `SpectatorCardCover`. A view that is reset while the game exits must read the focus from the root, not from its own node. `basic.headless` finds such an error.
4. The cover of the defeat screen (`#18252B` at 88 %) should use `StylePalette.BackdropEdge` or `StyleDecor.AddBackdrop`.
5. Card and screen are built with `Surface`, `Heading` and `ButtonAt`. With the new theme their texts and buttons have other widths, so measure them again.

#### 08-34 to 08-37

- `impact.campaign` should also name `src/godot-game/game/assets/ui/camp/` and `src/godot-game/tools/interface-art/`, as the areas `camp`, `survivors` and `foundation` do since #38. No other meeting: these rows have no window.

#### 08-38 and 08-39

1. "If the inventory task is in it, check the slots, item cells and panels that the judges name" is now a fact. `S/survivors-rendered.cjs` exports `bandsKept`, `vitalsKept`, `settledView` and `inTooltip`. `S/camp-solo.cjs` exports `actionRowUncovered`, `campHeader` and `clamped`. Use them.
2. `uncovered(draw)`: with a full screen open, the action row must be hidden and the vitals must be in the top row. A judge that asks for a free action row in every picture is wrong. The sample for the strip needs the decision from point 3 of the contract.
3. `textLayers` in `S/survivors-rendered.cjs` lists the layers whose texts and buttons are judged. The campaign surfaces (`MapStrip`, `CampaignMap`, `RallyPanel`, `OutcomeCard`, `DefeatScreen`) are not in it. Without them `settledView` does not look at the new controls.
4. The drawn text of the tabs and of tape headings is in capitals (`STASH`, `PEOPLE`). Tooltip and accessibility name are written normally.
5. `cardAbove`: a bag window can lie anywhere between y 68 and 644.
6. `rosterFits`: the roster is transparent under a full screen, but the draw record still lists it as visible.
7. Line numbers. `S/camp-solo.cjs`: `withdrawMoney` 394, `restStepTo` 438, `order` 1017, `structureAttack` 1058, `peopleCase` 1231, `nightCase` 1979. `S/survivors-rendered.cjs`: `open` 245, `escapeOrder` 436, `menu` 460. `S/survivors-solo.cjs`: `combat` 294. `S/camp-drivers.test.cjs`: 812 is now 1038, 1057 is 1283, 1257 is 1483, 1661 is 1887.

#### 08-41

1. "For example #38" and the list of what comes later: #38 is merged here. This plan merges only what `dev` got after `8c05fd5b`. The next known one is #40.
2. "17.6 is free for the next one from `dev`" is wrong. 17.5 is #36, 17.6 is #38, 17.7 is this phase. The next free number is 17.8.
3. Task 2 sets both `sourceSha256` values again. That is right, because #38 did not do it on `dev`. After #40 look at them again.

#### No change found

08-25, 08-26, 08-31, 08-32, 08-33, 08-40, 08-42.

### 10.6 Open points

None of them was decided here.

| Point | Recommendation |
| --- | --- |
| Do the campaign surfaces take the look of 17.6? | Yes, with the theme and the palette of `F/style/` |
| Does the strip show while a full screen is open? | No. The expanded map and the strip show again when it closes |
| Does the expanded map become a full screen too? | No. It keeps its frame, so the HUD around it stays |
| `presentation.json` of `dev` still lists the old font sizes (16, 20, 24, 32) and colours | A matter of `dev`. No case fails because of it. Not repaired here |

### 10.7 Checks of this merge

| Check | Commit | Result |
| --- | --- | --- |
| `check.cjs --pr` | `b8f8cac5` | 4 of 4 passed: strict build, repository, pure (2,019 tests), headless |
| Strict build and `basic.repository` alone | `ee0452d8` | Passed |
| 46 test classes of everything the merge touched, Debug | `ee0452d8` | 728 passed, none failed |
| The classes of the two repairs (`ZombieRetreatTests`, `SurvivorsUiStateTests`, `CampaignHudTests`) | `b8f8cac5` | 73 passed |
| `asset-bindings.cjs --check` | `b8f8cac5` | Passed, 180 bindings |
| 13 content cases, with `data.foundation` and `data.items-combat` | `ee0452d8` | 13 of 13 passed. The later commits change no content |
| `CampaignCostTests`, short and long form | `b8f8cac5` | 41 passed in both. All 23 digests equal the list of [08-23-SUMMARY.md](08-23-SUMMARY.md) with the two new values of [08-11-SUMMARY.md](08-11-SUMMARY.md) |
| Self-tests of all drivers, the catalog, the runner and the drawing generator | `b8f8cac5` | 687 passed. Two tests of the runner need `KZ_GODOT`; they failed without it and passed in a second run with it |
| `survivors.headless.inventory`, `survivors.headless.lifecycle`, `camp.headless.sales`, `camp.headless.lan.spectator` | `b8f8cac5` | 4 of 4 passed |

The first push (`ee0452d8`) failed on the hosted machines: `basic.pure` because of the long test name from 08-23, and `basic.headless` because of the error at the exit. `b425e6ae` and `b8f8cac5` repair both.

Not checked: every row with a game window, so nobody has looked at the merged screens yet, and the map window with its two looks was only opened without a window. The other rows of `survivors.headless`, `camp.headless` and `camp.headless.lan` did not run either.

## 11. Merge of `dev` with pull request #40

The merge of `origin/dev` (`da159fd9`) brought small visual repairs and the sound of blows on walls. What #40 did is in its [summary](../../quick/261223-0ji-visual-fixes/261223-0ji-SUMMARY.md). The plans 08-13, 08-24, 08-25, 08-26, 08-30 and 08-32 were corrected for it before the merge. This section says only what they do not say.

| Commit | Content |
| --- | --- |
| `13eff00b` | Merge commit, parents `1459ec1f` and `da159fd9` |
| `32d66d86` | New hashes of the bound sources, last step of the hash chain |

#40 changed nothing under `core/`, no wire format and no text row.

### 11.1 Conflicts

| File | Solution |
| --- | --- |
| `.planning/STATE.md` | The position of this phase stays. The activity and the task row of #40 stand beside ours, and the row of #38 now says "Verified" |
| `F/RootScene.cs`, `ProjectWorld` | First the appearance of #40, then our `_campaign.Observe(...)`, then the names over the drawn figures of #40 |
| `F/inventory/EquipmentProjectionSubject.cs` | `Binding` of #40 and our `Archetype`; `Moved` copies both. The comment of `Survivor` is ours, because a zombie has a body too |
| `schema/fields-foundation.json`, `schema/fields-items-combat.json` | `sourceSha256` is the hash of our specification (17.5, 17.6 and 17.7). #40 repaired this value on `dev` for the specification of `dev` |
| `pack-index.json`, `packs/compatibility.json`, `packs/delivery.json`, `packs/text-data.json` | Version of `dev` taken, then the whole hash chain again |

Nothing had to be repaired after the merge. These files changed on both sides without a text conflict and were read: `FoundationDrawObserver`, `FoundationSpectatorPanel`, `FoundationEquipmentProjection`, `FoundationAppearance`, `S/camp-drivers.test.cjs`, `S/survivors-packaged.cjs`, `T/asset-pipeline/cases/data-campaign.cjs` and `T/game-tests/headless.cjs`.

### 11.2 Zombies of the campaign and the code of #40

- **Layers.** Living and dead zombies have `Hostile: true`, so they are drawn at 5 and survivors at 7.
- **First figure.** The own figure comes first, then one figure for each frame. So `Drawn` can name a zombie that has no figure yet. A view takes places from `Drawn`, never from the nodes under `RunAppearance`.
- **Blows on walls.** A strike of 08-18 has a time and no aim, as `SoundWalls` expects. Spit and arrows have an aim and are left out. This was read, not heard and not tested with real zombies; 08-32 has the test.
- **Zombies that left.** The figure goes away, `SoundWalls` forgets the strike after 800 ms, and no code looks up an ID that must exist.
- **Cost.** `SoundWalls.Wound` looks through all characters and bodies for each zombie that struck in the last 800 ms. 08-32 measures it with 300 zombies.

### 11.3 Facts for the client plans

- `CampaignViewFrame.Equipment` is filled from the first frame with a world on. It was empty in that frame before.
- `EquipmentProjectionSubject.Moved` copies every property by hand. A plan that adds a property must add it there too, or a character on a guest loses it between two states.
- `FoundationView.ProjectRoster` takes `drawn:` and puts the names over the figures. The draw record has `nameX` and `facing` for each player.
- Two runs of `check.cjs` at the same time that build the same folder break each other. Run them one after another. The runner also refuses a run when a tracked file changes while it works.

### 11.4 Sizes near a limit

Counted like section 4: lines / methods / fields.

| Type | Now | Before the merge |
| --- | --- | --- |
| `FoundationRoot` | 477 / 18 / 14. 23 lines are free | 471 / 18 / 14 |
| `FoundationSpectatorPanel` | 340 / 19 / 15, fields full, one method free | 330 / 18 / 15 |
| `FoundationDrawObserver` | 446 / 19 / 13. The body of `ObserveControl` has 60 of 60 lines | 444 / 19 / 13 |
| `RootScene` | 293 / 19 / 14 | 299 / 19 / 14 |
| `FoundationNativeRegression` | 407 / 14 / 0 | 371 / 13 / 0 |
| `FoundationAppearance` | 219 / 8 / 13 | 207 / 8 / 13 |
| `SoundTerrain`, `SoundWalls` | 141 / 6 / 1 and 150 / 7 / 4 | 115 / 6 / 2 and new |

### 11.5 The corrected plans against the merged code

Corrected in the plans:

| Plan | Correction |
| --- | --- |
| 08-13 | `probe` in `animation.cjs` is in the lines 559 to 583 |
| 08-24 | `const portalX` is in line 2065. `FoundationProtocol` has no field that counts |
| 08-30 | `RootScene` has exactly 293 lines. `CampaignArt` is 163 / 9 / 5 |
| 08-32 | `HostileRows` is 328 / 18 / 0, `SoundTerrain` 141 / 6 / 1 and `SoundWalls` 150 / 7 / 4. #40 has seven wall tests, not six |

The file names, line ranges, counts, sizes and layers that the six plans name were compared with the code. No other difference was found, so 08-25 and 08-26 needed no change. In 08-27 the table still gives `FoundationDiagnostics` 17 methods. It has 18. This one was not corrected.

### 11.6 Checks of this merge

| Check | Result |
| --- | --- |
| `check.cjs --pr` | 4 of 4 passed: strict build, repository, pure, headless |
| 101 test classes of everything the merge touched, Debug | 1,551 passed, none failed |
| `asset-bindings.cjs --check` | Passed, 180 bindings |
| 13 content cases, with `data.foundation` and `data.items-combat` | 13 of 13 passed |
| `CampaignCostTests`, short and long form | 43 passed in both. All 23 digests equal the list of [08-23-SUMMARY.md](08-23-SUMMARY.md) with the two new values of [08-11-SUMMARY.md](08-11-SUMMARY.md). The short form writes no digest of the fixed scenes in full size, so the long form was compared |
| Self-tests of all drivers, the catalog, the runner, the sound generator and the drawing generator | 710 passed |
| 12 cases of the asset pipeline for rigs, bodies, sounds and the hub, which #40 changed too | 12 of 12 passed |
| `survivors.headless` | 7 of 7 passed |
| `camp.headless`, which includes the three LAN cases | 15 of 15 passed, with `safety` and `guards` |
| `camp.headless.lan` alone | 3 of 3 passed |
| `survivors.packaged` | 1 of 1 passed |
| `ArchitectureRuleTests` and `NamespaceRuleTests` alone | 18 passed |
| Hosted "Basic game checks", Windows and Ubuntu | Passed |

Every run used the commit `32d66d86`, and no check had to be repeated. Later commits change only documents.

Not checked: every row with a game window, so nobody has seen the merged pictures or heard the blows on walls.

## 12. Pull requests #41 and #42 (2026-12-23)

- **#41** (`8493bbcb`, merged as `5468384e`) adds `.idea/` to `.gitignore`. Nothing for this phase.
- **#42** (`1e9532ba`) draws walls and towers on the left side as the mirror image of the right ones, and the idle archers there look away from the camp. No text conflict. `CampArtCatalog.Portal` and the portals of `PortalView` are untouched by it: only `CampArtCatalog.Structure` and `Post` set `Mirrored`.
- Checked after the merge: `basic.strict-build` and `basic.repository`; `WorldProportionTests`, `CampWorldCueTests`, `PortalStageTests`, `CampaignHudTests`, `CampaignWireTests`, `CampWireTests`, `CampaignSurfaceTests`, `EffectLedgerTests`, `CampFixtureTests` and `HostileRowsTests`, 265 of 265.
- **08-42:** #42 was merged without a look at the picture. Look at the left wall, the left tower and its archer in the window run.

## 13. Merge of `dev` with pull request #49 (2026-12-26)

The merge of `origin/dev` (`cf1eecf0`) brought clicks in the inventory and changeable controls. The merge base is `3efe6510`. What #49 did is in the specification, section 17.10. U-103 decides the place of the map key.

| Commit | Content |
| --- | --- |
| `16168868` | Merge commit, parents `10fdcb73` and `cf1eecf0` |
| `1b76ff88` | The map key as an action of the controls page |
| `b4cb0540` | Its tests |
| `3dc269d3` | Content generated again |
| `0d65cccf` | New hashes of the bound sources, last step of the hash chain |

At `16168868` alone, `ControlBindingsTests` has one red test: the texts with "(M)" get their button with the next commit. #49 changed no save and no network data. The protocol number, the refused older number and the discovery text are ours, unchanged.

### 13.1 Conflicts

| File | Solution |
| --- | --- |
| `specs/0.1/initial-spec.md` | Section 17.7 (ours), then 17.10 (`dev`) |
| `game/docs/README.md` | Our section about the campaign, then "Controls" of `dev` |
| `F/FoundationRoot.cs` | Every mouse button goes to the input (`dev`), and the victory card still covers what is below it (ours) |
| `F/RootScene.cs` | `RootCampaign` stays. The HUD, the in-run menu and the capture reason get the button names of `dev` |
| `F/automation/FoundationDiagnostics.cs` | Our short and complete records, with the item click of `dev` |
| `F/hud/FoundationHud.cs`, `F/hud/HudPaneActions.cs` | The hint comes from the bindings (`dev`); usings of both |
| `F/inventory/FoundationInventoryWorkspace.cs` | The rotate button asks the bindings, with our pointer that respects the victory card |
| `F/inventory/InventoryPanePointer.cs` | Our slot marks and card rules, and the press and click rules of `dev` |
| `F/menu/FoundationRunMenu.cs`, `F/menu/RunMenuModel.cs` | The leave question of the victory card and the controls page, both opened alone |
| `F/world/FoundationWorldInput.cs` | Structure of `dev`. The map opens without a survivor too (ours) |
| `T/game-tests/headless.cjs` | Constants of both |
| `schema/fields-foundation.json`, `schema/fields-items-combat.json` | `sourceSha256` is the hash of the merged specification |
| `pack-index.json`, `packs/compatibility.json`, `packs/delivery.json`, `packs/text-data.json` | Version of `dev` taken, then generated again |

One file merged without a conflict and was wrong: `core/inventory/RunStash.cs` had 21 methods, because each side had added some.

### 13.2 Code that moved because of the size limits

No behaviour changed with these moves.

| From | To |
| --- | --- |
| `RunStash` | `CarriedPlacement`: the places on a survivor for an item from outside |
| `FoundationDiagnostics` | `PressRecord`: the last item press and the last item click |
| `FoundationRoot` | `RootPlaces`: the profile folder and the port |
| `RootScene.ViewFrame` | `RootCampaign.Before` |
| `FoundationInventoryWorkspace.Input` | `InventoryPanePointer.Route`: rotating, motion and release |
| `FoundationRunMenu.OpenLeave` | `OpenAlone(page: RunMenuPage.Leave)` |

### 13.3 The map key

- `ControlAction.Map` is the last action, shipped as M, in the context `Both`. A controls file without it gets M when M is free. Otherwise the page says "Not set: Expand / close map."
- A mouse button of the map opens it from the world, also for a player who watches the others. Under the open map a mouse button of the world does nothing. Escape stays fixed.
- These texts name the button in use, or no button: the world hint, `campaign.hud.close-map-first`, `campaign.map.unavailable`, `campaign.rally.send` and `campaign.rally.recall`. The catalog still holds the shipped keys. A new text with "E: " at its start, "(E)", "(I)", "(M)", "press E" or "press M" goes through `ControlNames.InText` before it is shown.
- `MapBody` writes its rows again when the note names another button than before.

### 13.4 Tests of `dev` that changed

| File | Change |
| --- | --- |
| `ControlBindingsTests` | The map in the list of all actions; "M: Map. " in the five whole hints; the button of the map in the loop over the catalog texts |
| `ControlSettingsTests` | `"Map":[77,null]` at the end of the stored file |
| `T/gameplay-checks/run-menu.cjs` | `Map` in the list of the actions |
| `T/game-tests/headless.cjs` | "M: Map. " in the hint; the last row of the page is `Map`; new steps for the map with another key and with the left mouse button, alive and as a spectator |

### 13.5 Checks of this merge

| Check | Result |
| --- | --- |
| `basic.strict-build`, `basic.headless`, `campaign.headless.defeat`, `camp.headless.clock`, `survivors.headless.inventory` | 5 of 5 passed, run `ac07bdc3` |
| `basic.pure` | Passed, 2,854 tests, run `ba9c62a2` |
| 13 content cases | 13 of 13 passed, run `f403a114` |
| `asset-bindings.cjs --check` | Passed, 180 bindings |
| Self-tests of the drivers, the catalog and the runner | 994 passed |
| `edge-check.cjs` 06, 07 and 08 | 132, 168 and 164 |
| `ArchitectureRuleTests` and `NamespaceRuleTests` alone | 18 passed |
| The main rules of the map key broken on purpose | All six tests of `MapControlTests` failed, and `basic.headless` failed at the mouse button of the spectator (run `53b7bd52`) |

The runs used the commit `0d65cccf`. The self-tests and the edge check ran there too; the broken rules were a changed copy of it.

The world hint keeps its two lines at the shipped buttons. That was measured with the default font of the engine and a width of 290 px. With long button names in every place it has three lines instead of two.

Not checked: every row with a game window. Nobody has looked at the controls page with 15 rows, at the new hint or at the rally prompt with a long button name.

## 14. Merge of `dev` with pull request #54 (2026-12-26)

The merge of `origin/dev` (`31d43a0a`) brought the double click: it opens a container and eats carried food, and a single left click on an item does nothing. The merge base is `cf1eecf0`. The rule is in the specification, section 17.10. No save, no network data and no controls file changed.

| Commit | Content |
| --- | --- |
| `09eff3db` | Merge commit, parents `1817e42b` and `31d43a0a` |
| `02b4f955` | New hashes of the bound sources, last step of the hash chain |

### 14.1 Conflicts

| File | Solution |
| --- | --- |
| `F/automation/FoundationAutomation.cs` | Our shared method `Mouse` for `click-world` and `click-control` stays. It takes the mark of the second press, which `click-world` reads from the optional field `double` |
| `F/inventory/InventoryPanePointer.cs` | Our `Here` and `Route` for the victory card and `StartClick` of `dev`, one after the other |
| `T/verification/ControlBindingsTests.cs` | The hint of the world with the map (ours) and the new hints of the inventory (`dev`) |
| `schema/fields-foundation.json`, `schema/fields-items-combat.json` | `sourceSha256` is the hash of the merged specification |
| `packs/text-data.json`, `packs/compatibility.json`, `packs/delivery.json` | Our version, then the new hashes carried through. `text-data.cjs --author` changed nothing more |
| `pack-index.json` | Our version, then written by `asset-bindings.cjs --write` |

Six more files were changed by both sides and merged without a conflict. All were read. The specification keeps 17.7 (ours) and 17.10 (`dev`), and no number occurs twice.

The double click and the victory card fit together. The card counts as outside the inventory at the release, so a click that ends on the card is no first half. A new single press on the card or under the open map also forgets the first half.

### 14.2 Search for single clicks in the drivers

No driver opened a bag or ate food with one left click. No driver had to change after the merge.

| Place | What it does |
| --- | --- |
| `survivors-rendered.cjs`, `bagWindow`, the shared helper of the window rows | Right click, then "Open" in the menu |
| `survivors-solo.cjs`, `inventory` | Backpack and pouch with `bagWindow`. Food with the key 1 |
| `camp-solo.cjs`, `windowCase` | Backpack with `bagWindow`, twice. Food with the key 1 |
| `campaign-solo.cjs`, `cardOverPanels` | Right click on the backpack, then Enter on "Open" |
| `campaign-solo.cjs`, `mapCase` and `rallyCase`; `campaign-window.cjs`, `foodInSlot` | Food with the item menu or with the key 1 |
| `survivors-headless.cjs`, `openByDoubleClick` | New from #54: one click does nothing, the double click opens the backpack |

Every other left click on an item in a window row is a Ctrl + click (`quickWithdraw` and `depositMoney` of the camp and campaign rows, `stash` of `survivors-solo.cjs`, `withdraw` of `survivors-lan.cjs`) or a drag (`dragItem`, `drag`). Both keep their meaning. The LAN rows of the camp and the campaign, `gameplay-checks`, `lan-checks`, `hub-smoke.cjs` and the inspection recipes click only buttons, lists, scroll bars or the world. `survivors-packaged.cjs` makes no click.

No row and no picture recipe expects a text of the hint row. The recorded draws in `campaign-window/draws.json` hold hints that are older than #49. They are samples for the judges, which do not read these texts.

### 14.3 The hint row

It has the same three keys as on `dev`: quick move, split and rotate. The map is not in it. The font, the text size and the width of 632 px are the same as on `dev`, so the 11 px that the author of #54 calculated are still free. The row was not measured again.

### 14.4 Checks of this merge

| Check | Result |
| --- | --- |
| `basic.strict-build`, `basic.repository` | 2 of 2 passed, run `3d1631f8` |
| `asset-bindings.cjs --check` | Passed, 180 bindings |
| Self-tests of the drivers, the catalog, the runner, the LAN checks, the asset pipeline and the bindings | 1,076 passed |
| Nine test classes of the controls, the inventory pointer, the map key and the victory card | 68 passed |
| `basic.headless`, `survivors.headless.inventory`, `survivors.headless.combat`, `survivors.headless.bow-draw`, `campaign.headless.defeat`, `camp.headless.clock` | 6 of 6 passed, run `d97d572a` |
| `asset-pipeline.data.foundation`, `.data.items-combat`, `.text.catalog`, `.text.compatibility` | 4 of 4 passed, run `49b7ae34` |
| `edge-check.cjs` 06, 07 and 08 | 132, 168 and 164 |
| `ArchitectureRuleTests` and `NamespaceRuleTests` alone | 18 passed |

The runs used the commit `02b4f955`.

Not checked: every row with a game window, and `basic.pure` as a whole. No window row makes a double click with the real mouse. `survivors.headless.inventory` sends the mark of the second press itself, so that Godot sets this mark for two real presses is not proven by a test. Eating with a double click and opening a container in the other inventory have unit tests of the rule only.

## For the merge with pull request #44

#44 moves the authored rocks of the six portals two rows down (`y` from -70 to -68 in `map.json` and `Top` in `WorldPortalScene.cs`). Whoever merges second does this too:

- `PortalStage.Rocks`: -70 becomes -68 in both rows. `Flash_Copies_LieOnTheAuthoredRocks` is red until then. Loop, clip, ruin and stones follow by themselves.
- `asset-pipeline/cases/world.cjs`, check `portal-clip-place`: -69.97 becomes -67.97, and the bottom of the loop 0 becomes 2.
- Both branches give the tower archer the same layer (4). Keep one constant (`CampArcherArt`, `CampArcher`).
- Animals and carcasses come to layer 4 there. The stones of a living, damaged portal then lie behind them too.
