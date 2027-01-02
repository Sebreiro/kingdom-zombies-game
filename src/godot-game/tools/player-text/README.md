# Player texts

A player text is every word that a player reads in the game: labels, buttons, notices, hints and what a screen reader says. All of them stand in the text catalog, `game/content/text/en.json`, so that one file can be translated and a missing text is found by a test. Names that players type, names of keys from the keyboard layout and names of saves are data and no texts.

`node src/godot-game/tools/player-text/scan.cjs` finds texts that stand in code or in a scene, and keys without a row. `basic.repository` runs it through `scan.test.cjs`.

## Rules

The scan reads the tracked files below `game/foundation/`, without `automation/` and without code for debug builds, and `core/`.

- `position`: a literal at a place that shows text, for example `Text =` or `label:`. In `core/` this is the only rule, and only for `label`.
- `sentence`: two words, or a word that ends with a full stop or "…".
- `copy`: any word in a file named `*Copy.cs`, `*Labels.cs`, `*Facts.cs` or `*Notices.cs`.
- `word`: one word that goes into a variable with the name of a text, for example `note` or `title`.
- `scene`: a property of a scene that shows text.
- `key`: a key that has no row in one of the two catalogs, or the start of a key that no row has.

Messages of exceptions and of the log, paths, codes, patterns and names of nodes are no texts. The keys in the folders of the sounds name sounds.

A single word at any other place can be a name or a text, and no rule can tell. `--words <file>` lists each of them that the file does not judge. The judgement of phase 9 is `09-18-words.json` in its planning folder.

## Names in other scripts

The packaged fonts have Latin and Cyrillic letters. A name in another script, for example Chinese or Arabic, needs a font of the computer. `StyleFonts.Allow` lets the engine ask for one. Two places call it, each after it loaded the shared theme: `FoundationInventoryArt` for the theme of the run screens and `RunMenuPanel` for the menu of a run. The start menu, the LAN list and the labels in the world use the default font of Godot, which asks the computer anyway.

The switch is not in the theme file, because the inspection hub uses the same file and must look the same on every computer. The game has no fonts for other scripts of its own: a computer without a font for a script still shows boxes.

## What to do with a finding

1. Write a row into `PLAYER_COPY` in `src/godot-game/tools/asset-pipeline/cases/text-data.cjs`.
2. Run `node src/godot-game/tools/asset-pipeline/cases/text-data.cjs --author`. It writes both catalogs. Never edit them by hand.
3. Use the key with `FoundationCampCopy.Text` or `Format`. Add it to `PlayerCopyIds.All` and to the table of its test.

`allow.json` can hold places that may have texts, each with its reason. It is empty since plan 09-19, and a test keeps it so. An entry that matches nothing is a finding too.
