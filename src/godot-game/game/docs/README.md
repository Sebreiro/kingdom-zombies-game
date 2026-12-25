# Godot integration reference

The existing Godot launch target composes Core and service ports. Its small native proof scene exercises engine-owned construction, resources, exported values, generated partials, signals, main-thread access and repeated teardown. These are development proofs; menus, movement and LAN remain later-phase work.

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

[SoundHands](../foundation/sound/characters/SoundHands.cs) says which hand strikes and when the blow lands. It must agree with the drawn strike in [RigStrike](../foundation/rig/RigStrike.cs).

[SoundBuses](../foundation/sound/SoundBuses.cs) creates the buses `Effects`, `Ambience` and `Music` under `Master`, applies the volumes from the sound settings and puts a limiter at the end of `Master`. The in-run menu and the start menu open the same sound page, [RunMenuModel](../foundation/menu/RunMenuModel.cs). [SoundPreferenceFile](../foundation/sound/SoundPreferenceFile.cs) saves the volumes in `preferences.json` beside the profiles. When the player changes a volume and that file comes from a newer game, a copy stays as `preferences.schema-<version>.json`.

The diagnostics of a test run have a `sounds` record: the last 32 character sounds as `cue:actor`, how many started and how many play, the wanted and the sounding pieces of music with their gains, and the sounding outdoor beds. It works in a headless run too.

## Controls

[ControlBindings](../foundation/controls/ControlBindings.cs) holds up to two keys or mouse buttons for each [ControlAction](../foundation/controls/ControlAction.cs) and their defaults. A button is one number: the physical keycode of a key, or the negative index of a mouse button ([ControlButton](../foundation/controls/ControlButton.cs)). An action works in the world, in the panels or in both. Two actions that work in the same place never share a button: a new assignment takes the button from the other one. Escape is fixed, and so are the keys inside menus and text fields.

Code that reads a gameplay button asks the bindings and never names a key. `FoundationInput` answers which actions are held, `FoundationWorldInput` gives a press its action in the world, and the inventory asks for the rotate, quick-move and split buttons. [ControlNames](../foundation/controls/ControlNames.cs) names the buttons for the controls page and for every hint, as the player's keyboard prints them.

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

The [scenario drivers](../../tests/scenarios/camp-headless.cjs) use them. The figures do not move and are not zombies.

## Reference declaration

The two direct production references implement composition. Godot SDK packages supply engine APIs. The separate analyzer build edge must retain both metadata values.

```project-policy
{"project":"src/godot-game/game/KingdomZombies.csproj","productionReferences":["src/godot-game/core/KingdomZombies.Core.csproj","src/godot-game/multiplayer-abstractions/KingdomZombies.Multiplayer.Abstractions.csproj"],"inspectionReferences":[],"analyzerReference":{"path":"src/godot-game/tools/code-rules/Sebreiro.CodeRules.Analyzers.csproj","OutputItemType":"Analyzer","ReferenceOutputAssembly":"false"}}
```
