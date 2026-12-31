# Controls, texts and saves

How the game reads the buttons, where its words come from, and which files it keeps for a profile and a run. [Godot integration reference](README.md)

## Controls

[ControlBindings](../foundation/controls/ControlBindings.cs) holds up to two keys or mouse buttons for each [ControlAction](../foundation/controls/ControlAction.cs) and their defaults. A button is one number: the physical keycode of a key, or the negative index of a mouse button ([ControlButton](../foundation/controls/ControlButton.cs)). An action works in the world, in the panels or in both. Two actions that work in the same place never share a button: a new assignment takes the button from the other one. Escape is fixed, and so are the keys inside menus and text fields.

Code that reads a gameplay button asks the bindings and never names a key. `FoundationInput` answers which actions are held, `FoundationWorldInput` gives a press its action in the world, and the inventory asks for the rotate, quick-move and split buttons. [ControlNames](../foundation/controls/ControlNames.cs) names the buttons for the controls page and for every hint, as the player's keyboard prints them.

[Hands](hands-and-items.md) explains the fight buttons, with the heavy blow (Ctrl) and the shove (F), and the page Picture. Its switches lie in `picture.json` in the folder of the profile.

The in-run menu and the start menu open the same controls page. [ControlsPageModel](../foundation/menu/ControlsPageModel.cs) decides it without the engine, and [RunMenuControlsPane](../foundation/menu/RunMenuControlsPane.cs) draws it. [ControlSettings](../foundation/controls/ControlSettings.cs) uses and saves each change at once in `controls.json` in the folder of the profile, with the same guarantees as `preferences.json`: [LocalSettingsFile](../foundation/LocalSettingsFile.cs) reads and writes them. Older releases had one `preferences.json` and one `controls.json` for all profiles, directly in the folder `profiles`. The game only reads such a file, at the first use of a profile without an own one, and never writes it. A test run starts with the default buttons, because its own profile folder has no such file.

## Player texts

The words that a player reads come from the [English catalog](../content/text/en.json). [FoundationCampCopy](../foundation/camp/FoundationCampCopy.cs) gives a text for its key and refuses a key without a row. The [player text tool](../../tools/player-text/README.md) finds a text that stands in code, names the places where one is still allowed, and says how to add a text to the catalog. A name in a script that the packaged fonts lack is shown with a font of the computer ([StyleFonts](../foundation/style/StyleFonts.cs)).

## Saves and the open run

The saves of a run lie in `saves/<run ID>/` beside the folder `profiles` ([RootPlaces](../foundation/RootPlaces.cs)). `open-run.json` in the folder of a profile says that a run is open ([OpenRunRecord](../foundation/saves/OpenRunRecord.cs)). The game deletes it at every end that the player chose and after a defeat, so a file that nobody holds means that the game or the computer stopped in the middle. The next start then offers to resume the run. [Saves of older releases](../../../../docs/architecture/saves.md) has the form of a file and the rule for later versions.
