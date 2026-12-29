# Godot integration reference

The existing Godot launch target composes Core and service ports. Its small native proof scene exercises engine-owned construction, resources, exported values, generated partials, signals, main-thread access and repeated teardown. These are development proofs. The game itself is in [foundation](../foundation/FoundationRoot.cs).

[Project](../KingdomZombies.csproj) · [Native fixture](../proofs/ProofScene.cs) · [Code index](../../../../docs/code/README.md)

## Resource inspection

The Godot project contains production resources and inspection fixtures. The ordinary project launch opens Foundation for solo and LAN. The Windows inspection export opens the resource hub through the `asset_inspection` feature.

For source inspection, run `inspection/Inspection.tscn` as the current scene. In a portable Windows folder, launch `KingdomZombies.exe` beside `KingdomZombies.pck` and `data_KingdomZombies_windows_x86_64`. Close the window and relaunch the same executable to repeat an inspection.

Use Characters, Items, Buildings/world, UI, Data/text or Audio. Register lists all 180 required IDs. The summary shows the current ID, name and status. Use **Show details** and **Copy details** to capture exact resource information. For a missing resource, record its ID, path, field and reason, open a valid sibling and use **Recheck resources** after restoring the missing bytes.

In Data/text, DT-18 opens the designer fields, DT-19–DT-23 open the production libraries, DT-26 lists the saved fixtures and DT-27 opens the Windows guides. TXT-01 provides the English catalog and TXT-02 provides expanded text for inspection. [Content index](../content/pack-index.json) · [English catalog](../content/text/en.json) · [Delivery crosswalk](../content/packs/delivery.json) · [Designer fields](../content/packs/text-data.json)

The camp samples (`content/ui/camp-panels.json`) show 40 states on five surfaces: people, food sale, site, rally, and the panels of the camp buildings.

The portability receipt records the headless package result. Phase 4's focused Windows review records the final appearance, input, readability and listening evidence. Linux execution follows separate platform verification.

## Sound

Two players share the `Effects` bus. [CampAudioPlayer](../foundation/camp/audio/CampAudioPlayer.cs) plays the recorded cues of the camp, the buildings and the interface. [GameSound](../foundation/sound/players/GameSound.cs) plays the generated sounds of the characters, the alarm bell, the saw, the workshop and the digging, the music and the outdoor beds, which the [character-audio tool](../../tools/character-audio/docs/README.md) makes.

1. `RootScene` gives each drawn frame to `GameSound`: the projected characters, the beats of the drawn motion (steps, take-offs, landings, turns), the public world and the middle of the view.
2. [CharacterSounds](../foundation/sound/characters/CharacterSounds.cs) compares the frame with the last one and decides which sounds start. It uses only public state, so every computer in a session hears the same actions. After a join, a resync or a jump in time it stays silent instead of playing what already happened.
3. [SoundVoices](../foundation/sound/characters/SoundVoices.cs) keeps the limits of specification section 13.4: 24 gameplay sounds at once, the camp cues included, and four of the same effect. Damage and shots come before attacks, attacks before steps, steps before cloth; the local survivor and near characters come first. When camp cues need room, the least important character sounds end.
4. [MusicDirector](../foundation/sound/music/MusicDirector.cs) chooses the piece of music (day, night or danger) and the outdoor bed (day or night) and cross-fades between them. The start menu plays the night piece without an outdoor bed.

The listener is the middle of the view. A sound fades with the distance and is silent one and a half screens away; [SoundSpace](../foundation/sound/characters/SoundSpace.cs) holds the curve. The local survivor's own sounds always play in the middle at full volume.

[SoundHands](../foundation/sound/characters/SoundHands.cs) says which hand strikes and when the blow lands. It must agree with the drawn strike in [RigStrike](../foundation/rig/RigStrike.cs). The public state names the hand of a player's strike. That hand is drawn and heard alone, with what it holds. When the state names both hands, both classes show one blow that began with the first hand: the right hand lands after 50 ms and the left one after 190 ms. A strike without a named hand is the attack of the whole body of a character without a player.

[SoundBuses](../foundation/sound/SoundBuses.cs) creates the buses `Effects`, `Ambience` and `Music` under `Master`, applies the volumes from the sound settings and puts a limiter at the end of `Master`. The in-run menu and the start menu open the same sound page, [RunMenuModel](../foundation/menu/RunMenuModel.cs). [SoundPreferenceFile](../foundation/sound/SoundPreferenceFile.cs) saves the volumes in `preferences.json` beside the profiles. When the player changes a volume and that file comes from a newer game, a copy stays as `preferences.schema-<version>.json`.

The diagnostics of a test run have a `sounds` record: the last 32 character sounds as `cue:actor`, how many started and how many play, the wanted and the sounding pieces of music with their gains, and the sounding outdoor beds. It works in a headless run too.

## Ground

[Ground](ground.md) describes the seven kinds of ground, how the game draws them, their steps and the ground line at screen row 624.

## Hands and shields

Specification section 17.14 has the rules. [RunHands](../../core/combat/RunHands.cs) holds them for one hand: its name in a request and in the public state, its own interval, the reason of a refusal, and the join of two melee strikes that begin at most 50 ms apart. An attack without a named hand is the attack of the whole body; only characters without a player make it.

- **Interval.** The host keeps the last strike of each hand. The private HUD header sends the start and the end of each interval, and [FoundationHudState](../foundation/hud/FoundationHudState.cs) turns them into the shade of each hand tile. It also holds the notices of a refused attack.
- **Shield.** [ShieldDefinition](../../core/combat/ShieldDefinition.cs) has the stamina and the durability that a stop costs and the distance at which a character without a player raises a shield. The values come from `shields` in `content/config/combat.json`. The host decides whether a shield is up and whether it stops an arrow or a spit. A raised shield is not saved.
- **Guard pose.** [RigGuard](../foundation/rig/RigGuard.cs) moves the shield of each hand up in 0.12 s and down in 0.18 s. The rig lays the pose over that arm only, so the legs and the other arm go on. The [character-rig tool](../../tools/character-rig/docs/README.md) makes the pose and the pictures of the shield.

## Inventory facts

- [InventoryItemFacts](../foundation/inventory/InventoryItemFacts.cs) writes the details of an item for the detail card and for the HUD tooltip of a held item. It takes the damage, the stamina cost and the armor from `content/config/combat.json` and the health and stamina of food from the food document, so a changed number needs no changed text.
- [InventoryItemLabels](../foundation/inventory/InventoryItemLabels.cs) holds the short names, the colour groups and the text of the plate on a filled container. [InventoryPaneTiles](../foundation/inventory/InventoryPaneTiles.cs) draws the plate in the lower left corner of the icon. The host sends the count of the items directly inside; a client never counts them.
- A player reads "Durability". The code, the content files, the saves and the network rows keep the name `Condition`.

## Inside of the main building

The picture of the hall has no back wall. [CampArtInside](../foundation/camp/cues/CampArtInside.cs) finds the openings of a picture: every empty cell that the empty space around the picture does not reach from above or from a side. It paints them dark, with a deeper shade under the upper edge and a lighter floor in a doorway. `AddInside` in [FoundationAppearanceAssets](../foundation/world/FoundationAppearanceAssets.cs) makes this picture once for each part and draws it behind the hall, so a new picture of the hall or of its damage needs no new data. [CampArtLayout](../foundation/camp/cues/CampArtLayout.cs) marks the halls of tier 2 and tier 3 in their intact and damaged states. The crates of tier 1, frames, rubble and the scaffold have no inside.

## Falling bodies and dropped items

`foundation/physics/` holds a small solver in plain C# ([FallingBodies](../foundation/physics/FallingBodies.cs)). It moves on in fixed steps of the game clock, so it stands still in a pause, and the same start gives the same fall. A dropped item starts in the same way on every computer. A body starts from the pose in which each player saw it last, so its fall can differ a little between players. Bodies and items meet only the ground. When everything is slow, or at the latest four seconds after the first touch, the fall stops for good. A cloak settles for up to three seconds more.

| What falls | Physics | Drawing |
| --- | --- | --- |
| A dead character | [Ragdoll](../foundation/physics/Ragdoll.cs) from the bones and joint limits in [RagdollBone](../foundation/physics/RagdollBone.cs) | [RigRagdoll](../foundation/rig/RigRagdoll.cs) turns the bones of the rig |
| What it held | [FallingThing](../foundation/physics/FallingThing.cs) | [RigDrops](../foundation/rig/RigDrops.cs) |
| The cloak it wears | [ClothSheet](../foundation/cloth/ClothSheet.cs), held by the shoulders of the body | [RigCloak](../foundation/rig/RigCloak.cs) |
| An item that lies in a loot pile | [FallingThing](../foundation/physics/FallingThing.cs) | [FoundationGroundItems](../foundation/world/FoundationGroundItems.cs) |

- [DeathBlow](../foundation/world/DeathBlow.cs) finds the push of a death: the arrow that hit, the nearest attacker, or weakness.
- The shape of a body and the outline of an item come from the drawn pictures ([RagdollShape](../foundation/physics/RagdollShape.cs), [RigOutlines](../foundation/rig/RigOutlines.cs)), so a new picture needs no new numbers.
- A character that was dead before it was first drawn lies at once in one of twelve poses of its body and its pack ([RestingPoses](../foundation/physics/RestingPoses.cs)). A body that leaves the view and comes back lies as before, and so does its cloak. When somebody takes the pack of a body or puts one on it, the body falls once more, without a push.
- The host publishes the kinds of the items in a pile in the `Items` of a `Loot` row ([LootProjections](../../core/projections/LootProjections.cs)), at most 24 and without the meat of a dead animal. [LyingItems](../foundation/world/LyingItems.cs) compares two states: an item that is new has just been dropped and falls. In the first state of a run everything lies still, and so does an item that moves up in the list of a full pile.

## Zombie campaign on the screen

[RootCampaign](../foundation/RootCampaign.cs) creates every view of the campaign and shows it the state of each frame. A view is a function of the public world and the time. It keeps no history that a guest who joins late would miss.

- `foundation/campaign/` holds the logic without the engine: readers, layouts, texts, states. The tests compile it.
- `foundation/campaign/surfaces/` holds the views that touch Godot.

| Surface | View | Logic |
| --- | --- | --- |
| Sky, sun, moon and night light | [BackdropView](../foundation/campaign/surfaces/BackdropView.cs) | [SkyCycle](../foundation/campaign/SkyCycle.cs) |
| Portals, their damage steps, destruction and ruin | [PortalView](../foundation/campaign/surfaces/PortalView.cs) | [PortalStage](../foundation/campaign/PortalStage.cs) |
| Spit, splash, acid burst and stain | [SplashView](../foundation/campaign/surfaces/SplashView.cs) | [EffectLedger](../foundation/campaign/EffectLedger.cs) |
| Rally flag and prompt | [RallyBanner](../foundation/campaign/surfaces/RallyBanner.cs), [RallyPanel](../foundation/campaign/surfaces/RallyPanel.cs) | [RallyPrompt](../foundation/campaign/RallyPrompt.cs) |
| Strip at the bottom and the map (action `Map`, shipped as M) | [MapStrip](../foundation/campaign/surfaces/MapStrip.cs), [MapWindow](../foundation/campaign/surfaces/MapWindow.cs) | [MapModel](../foundation/campaign/MapModel.cs) |
| Victory card and defeat screen | [OutcomeCard](../foundation/campaign/surfaces/OutcomeCard.cs), [DefeatScreen](../foundation/campaign/surfaces/DefeatScreen.cs) | [OutcomeState](../foundation/campaign/OutcomeState.cs) |

The rally prompt stands at the top of the playfield, from row 140, or 4 px below a lower hint, notice or roster ([RallyLayout](../foundation/campaign/RallyLayout.cs)).

The layouts are made for a view of 1280 by 720 px. [ViewPlaces](../foundation/campaign/ViewPlaces.cs) moves the surfaces to their places in a window that is not 16:9.

[CampaignWorkspace](../foundation/campaign/CampaignWorkspace.cs) decides who gets a key: a lost run first, then the open map, then an open panel, then the world. The in-run menu stands before all of them.

**Figures.** Only characters near the camera have a rig: it is built within 28 units and kept up to 30 ([CrowdBudget](../foundation/campaign/CrowdBudget.cs)). [FoundationAppearanceCrowd](../foundation/world/FoundationAppearanceCrowd.cs) builds the nearest first and, above 60 rigs, moves them in turns. Characters without a rig are still heard: no sound reaches farther than 48 units, and the step of a zombie ends at about 38. [CrowdSteps](../foundation/campaign/CrowdSteps.cs) moves only their legs. [RigBodies](../foundation/rig/RigBodies.cs) gives each kind of zombie its body, and all bodies load while a run is prepared.

**Network.** Zombies and their corpses travel in chunks of at most 128 (`Hostiles`, `Bodies`). The host builds them in [HostileProjections](../../core/projections/HostileProjections.cs), which leaves out what stands on unexplored ground. [HostileRows](../foundation/network/HostileRows.cs) checks and reads them. The other rows of the campaign are `Explored`, `Portals`, `Rallies`, `Outcome` and the stage in `Clock`. Spit has rows of its own (`Spits`) in the form of the arrows. The host builds and encodes the public world once for each revision and sends the same bytes to every guest ([FoundationRunPublisher](../foundation/session/FoundationRunPublisher.cs)). A guest cannot change stage, waves or the victory card: no message exists for it.

**Sounds.** [CampaignSounds](../foundation/campaign/CampaignSounds.cs) plays three cues: a portal that falls within hearing range, the victory with its card, and the defeat. Spit and splash belong to the character sounds above. Defenders and a retaliation have no sound, no notice and no marker, on purpose.

**Helpers for tests.** Three of them exist only in debug builds. The modes `camp-siege` and `camp-last-portal` start a run from a [prepared camp](#debug-camps). `fixture-portal-attack` ([FoundationFixtureEntry](../foundation/session/FoundationFixtureEntry.cs)) puts a hit with a chosen damage on a living portal. It needs no weapon and no reach, so it proves neither; what follows the hit comes from the normal rules. The host writes the hidden facts to `campaign-audit.ndjson` ([CampaignAuditFile](../foundation/automation/CampaignAuditFile.cs)). The fourth helper, `proofs/NoticeProof.tscn`, measures all notices in the engine. A release holds it too, but nothing in the game opens it.

## Controls

[ControlBindings](../foundation/controls/ControlBindings.cs) holds up to two keys or mouse buttons for each [ControlAction](../foundation/controls/ControlAction.cs) and their defaults. A button is one number: the physical keycode of a key, or the negative index of a mouse button ([ControlButton](../foundation/controls/ControlButton.cs)). An action works in the world, in the panels or in both. Two actions that work in the same place never share a button: a new assignment takes the button from the other one. Escape is fixed, and so are the keys inside menus and text fields.

Code that reads a gameplay button asks the bindings and never names a key. `FoundationInput` answers which actions are held, `FoundationWorldInput` gives a press its action in the world, and the inventory asks for the rotate, quick-move and split buttons. [ControlNames](../foundation/controls/ControlNames.cs) names the buttons for the controls page and for every hint, as the player's keyboard prints them.

The actions `RightHand` (left mouse button) and `LeftHand` (right mouse button) use what each hand holds, and `CancelShot` (Q) lets a drawn bow down. [FoundationHandInput](../foundation/world/FoundationHandInput.cs) turns the button of one hand into requests; [HandUse](../foundation/world/HandUse.cs) says what the button does with the held thing. [FoundationHandsInput](../foundation/world/FoundationHandsInput.cs) joins both hands: while one hand draws the bow, a press of the other button lets the string down. After that the bow button draws again only when it is pressed anew. [ControlBindingFile](../foundation/controls/ControlBindingFile.cs) reads a stored button of the former action `Attack` as `RightHand`.

The in-run menu and the start menu open the same controls page. [ControlsPageModel](../foundation/menu/ControlsPageModel.cs) decides it without the engine, and [RunMenuControlsPane](../foundation/menu/RunMenuControlsPane.cs) draws it. [ControlSettings](../foundation/controls/ControlSettings.cs) uses and saves each change at once in `controls.json` beside the profiles, with the same guarantees as `preferences.json`: [LocalSettingsFile](../foundation/LocalSettingsFile.cs) reads and writes both. A test run starts with the default buttons, because its own profile folder has no such file.

## Debug camps

The scenario runner can start a Debug build from a prepared camp. When the runner owns the game process, the game reads the name of the camp once from the file `fixture.request` in the output folder of the test role and deletes the file. An ordinary start never looks for it, and Release builds have no such code. The camps come from [CampCombatFixture](../../core/combat/CampCombatFixture.cs):

| Name | Camp |
| --- | --- |
| `camp` | A new camp with two standing hostile figures outside, on the left side |
| `camp-breach` | The two figures stand inside the camp |
| `camp-portal` | The first left portal is destroyed and the figures stand on the right side |
| `camp-works` | All portals stand, the figures are on the right side and the stash holds more money |
| `camp-jobs` | A full camp of 40 people on 40 places: main building and barracks on level 3, sawmill and workshop on level 1, and people in the jobs of both buildings ([CampJobsFixture](../../core/combat/CampJobsFixture.cs)) |
| `camp-last-portal` | The camp of `camp` with one living portal, the first on the right side |
| `camp-siege` | No figures; walls, a tower, a barracks on level 3, eight people, six of them armed warriors, and a full stash |

The [scenario drivers](../../tests/scenarios/camp-headless.cjs) use them. The figures do not move and are not zombies.

## Reference declaration

The two direct production references implement composition. Godot SDK packages supply engine APIs. The separate analyzer build edge must retain both metadata values.

```project-policy
{"project":"src/godot-game/game/KingdomZombies.csproj","productionReferences":["src/godot-game/core/KingdomZombies.Core.csproj","src/godot-game/multiplayer-abstractions/KingdomZombies.Multiplayer.Abstractions.csproj"],"inspectionReferences":[],"analyzerReference":{"path":"src/godot-game/tools/code-rules/Sebreiro.CodeRules.Analyzers.csproj","OutputItemType":"Analyzer","ReferenceOutputAssembly":"false"}}
```
