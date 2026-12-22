# Merge of `dev` with pull request #36

This page tells what the merge of `origin/dev` (`ef7ca704`) into the phase branch changed, and what in the plans 08-09 to 08-42 no longer fits the code. The decision for the merge is U-03 in [08-DECISIONS.md](08-DECISIONS.md). What #36 brought is in its [summary](../../quick/261222-q4v-living-characters/261222-q4v-SUMMARY.md) and in section 17.5 of the [specification](../../../specs/0.1/initial-spec.md).

| Commit | Content |
| --- | --- |
| `b467f4b4` | Merge commit, parents `20dca37d` and `ef7ca704` |
| `62758ee9` | New hashes of the bound sources, last step of the hash chain |

Short names of paths: `core/` is `src/godot-game/core/`, `F/` is `src/godot-game/game/foundation/`, `V/` is `src/godot-game/tests/verification/`, `S/` is `src/godot-game/tests/scenarios/`, `T/` is `src/godot-game/tools/`.

## 1. Facts for every plan

- #36 is in the branch. Every sentence of a plan that begins with "if #36 has landed" is now true. Every sentence that begins with "if #36 has not landed" can go, and so can the step "fetch and merge #36".
- The protocol number is 5 and 4 is refused. The discovery text is `KZ5?`. No later plan raises the number.
- Section 17.5 belongs to #36 and 17.7 to this phase. 17.6 is free.
- Arrows fall. Nobody shoots along the ground any more.
- `FoundationWorldInput` and `FoundationEquipmentProjection` are full. A plan that wants to add a method there must put it into another type.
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
