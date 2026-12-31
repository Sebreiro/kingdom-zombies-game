# Handover: 09-22, task 4, pictures

The sets `small` and `large` are done: 91 and 99 rows in `09-REVIEW.md`, section "Pictures". No fault is open. The sets `small-long` and `large-long` are still to do. The check of the plan for the picture table names only them.

## How to run the script

The script is in `.local/temp/pictures/` and is not tracked. Keep it, the folders `states/` and `copy/`, and all pictures.

```
cd .local/temp/pictures   # KZ_GODOT is the file that check.cjs uses too
KZ_GODOT=<engine file> node pictures.cjs large
KZ_GODOT=<engine file> node pictures.cjs large fight,glide
KZ_PART=clock,quit KZ_GODOT=<engine file> node pictures.cjs large alone
```

- The sessions are menus, recovery, alone, ends, many, left, right, host, names, guest, waiting, taken, fight, glide.
- One window opens at a time, from the private copy. It takes no focus. The log says "with our window 0" when that holds. Stop when it does not.
- The private copy is made again by itself when a file of the game changes. Do a strict build before.
- The session host has the additional part `four`: four players with the map and with the panel of a building open.
- `KZ_PART` with the session host always takes 7-four and 12-four again. Copy the ones with a row away before and back after.
- The parts of one session share one day. `5-clock` can slip into the night when the session is slow. Then run `KZ_PART=clock` with the session alone.
- The sessions fight and glide change the private copy: a slow wind-up and a wide view. The rows say so. The shove goes to the side of the real mouse, which the script never moves. It expects the mouse at the right of the survivor. When the shove goes away from the enemy, change the place to walk to in `fights.cjs`.
- `row.cjs` and `rows.cjs` write rows into the table, `crop.cjs` enlarges a piece of a picture.
- Delete `runs/` after a set. It grows to several GB.

## What the long texts have to show

Only in `small-long` and `large-long` can a message take the place of the hint, and only there does the hint give way to the rally prompt and to the victory card. The menu of a run is longer there, so look at its scroll bar again.

A notice of a stopped world cannot be made on request, and the launcher knows no wide window. Both have no picture.

## How to write a row

Open the picture with the reading tool, then write its row at once. The first draft of the rows of `small` came from notes, and some of its details were in no note. So all pictures were opened again before the rows were written.

## Questions for the creator, no faults

- With a silent host the bars, the slots, the clock and the own name label are gone (`small-7-host-silent.png`). This is the delivered rule: they hide when the player cannot act.
- The list of targets shows no sign for more than five rows (`small-9-seven.png`, U-165).
- The message of the bell lies for two seconds over the lower edge of the stamina bar (`large-5-clock.png`). The contract of phase 8 gives it this place.
- Two name labels, one above the other, overlap by 4 pixels (`large-12-four.png`). No letter is covered.
- The boxes of the slots at the bottom have only 4 pixels of room around their texts.

One fault is older than the phase and has a draft in `.local/temp/issues/map-line-over-markers.md`: on the map the line of a later player goes over the markers of the players above it.

## Code changed in this part

A new review round over these five commits is due.

| Commit | Files |
| --- | --- |
| `7b48c274` | `Foundation.tscn`, `MenuBrowserPane.cs`, `StartLook.cs`, `ScreenRegression.cs`, `FoundationNativeRegression.cs` |
| `7f6060d4` | `NoticePanel.cs`, `RunMenuPanel.cs`, `MenuBrowserPane.cs`, `StartLook.cs`, `FoundationSpectatorPanel.cs`, `Foundation.tscn`, `StartSceneTests.cs` |
| `12a7d4ce` | `ViewPlaces.cs`, `FoundationSpectatorPanel.cs`, `ViewPlacesTests.cs` |
| `c55dab79` | `StyleScroll.cs`, `StylePalette.cs`, `RunMenuMainPane.cs`, `RunMenuControlsPane.cs`, `ViewPlaces.cs`, `OutcomeCard.cs`, `RallyPanel.cs`, `NoticePanel.cs`, `HudRunScene.cs`, `Foundation.tscn`, `StartSceneTests.cs` |
| `140f1ee7` | `ViewPlaces.cs`, `FoundationHud.cs`, `RootScene.cs`, `ViewPlacesTests.cs` |
