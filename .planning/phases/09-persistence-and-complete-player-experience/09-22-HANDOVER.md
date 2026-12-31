# Handover: 09-22, task 4, pictures

The sets `small`, `large` and `small-long` have rows in `09-REVIEW.md`, section "Pictures": 91, 99 and 64. No fault is open. The set `large-long` is still to do. The check of the plan for the picture table fails and names only `large-long`, with all 12 points.

## What is still to do

1. `small` and `large` again. Their pictures are older than the nine commits from `f0c2553f` on, and nobody has compared them yet. Copy the pictures with a row aside, take the sets again, compare with `same.cjs`, open what changed and correct its row. Look first at 11-menu, 11-load, 5-controls, 5-clock, 7-map, 7-camp, 7-site, 8-taken, 9-seven, 10-victory-card, 0-bell and the glide.
2. `small` gets one row each for 7-map-four and 7-site-four, part 0 (`KZ_PART=four` with the session host). Then correct the sentence in `09-REVIEW.md` that says it has no such picture.
3. `large-long`: all sessions, look, rows for each of the 12 points. No picture of this set was taken yet.
4. The checks after the last code commit: strict build, the changed unit classes, the driver tests, the headless rows that the repairs reach, `asset-bindings.cjs --check` and the table check. The headless rows did not run after any of the nine commits.
5. Delete `runs/`, `copy/`, `copy.txt`, `seen/` and the logs. Keep the scripts and the pictures.

State at `5aaf5ee0`, the last code commit: strict build green, 244 tests of nine unit classes pass, 1025 driver tests pass.

Pictures of `small-long` without a row, only seen small on a sheet or not at all: 0-inventory, 0-run-menu, 0-settings, 0-page, 0-hint-count, 0-dusk, 0-main-tab, 7-inventory, 7-three-open, 7-host-silent, 8-list, 8-release, 8-content, 8-loading, 8-assigned, 4-many, 4-empty, 9-ends-right, 9-two, 11-load, 11-setup, 1-host-lost and the fight. The sheets showed no fault. The pictures of the sessions alone, menus, host, names and guest are from before the last repairs of the hint and the message.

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
- `row.cjs` and `rows.cjs` write rows into the table, `crop.cjs` enlarges a piece of a picture. `same.cjs a b` compares two pictures. `sheet.cjs out a b c d` puts four on one sheet, for a first look only. `seen/` holds the pictures of `small-long` as they were when their rows were written.
- A failed strict build deletes a library of the game. Then a picture run stops with ENOENT. Build again first.
- Delete `runs/` after a set. It grows to several GB.

## What the long texts have to show

Only in `small-long` and `large-long` can a message take the place of the hint, and only there does the hint give way to the rally prompt and to the victory card. In `small-long` 0-glide-5, 0-hint-rally and 10-victory-card show it. The menu of a run is longer there, so look at its scroll bar again.

A notice of a stopped world cannot be made on request, and the launcher knows no wide window. Both have no picture.

## How to write a row

Open the picture with the reading tool, then write its row at once. The first draft of the rows of `small` came from notes, and some of its details were in no note. So all pictures were opened again before the rows were written.

## Questions for the creator, no faults

- With a silent host the bars, the slots, the clock and the own name label are gone (`small-7-host-silent.png`). This is the delivered rule: they hide when the player cannot act.
- The list of targets shows no sign for more than five rows (`small-9-seven.png`, U-165).
- The message of the bell lies for two seconds over the lower edge of the stamina bar (`large-5-clock.png`). The contract of phase 8 gives it this place.
- Two name labels, one above the other, overlap by 4 pixels (`large-12-four.png`). No letter is covered.
- The boxes of the slots at the bottom have only 4 pixels of room around their texts.
- The notice of the camp covers a part of the heading of an open tab while it shows (`small-long-7-camp.png`).
- With long texts a row of the LAN list is higher than the list (`small-long-8-protocol.png`).

One fault is older than the phase and has a draft in `.local/temp/issues/map-line-over-markers.md`: on the map the line of a later player goes over the markers of the players above it.

## Code changed in this part

A new review round over all these commits is due.

| Commit | Files |
| --- | --- |
| `7b48c274` | `Foundation.tscn`, `MenuBrowserPane.cs`, `StartLook.cs`, `ScreenRegression.cs`, `FoundationNativeRegression.cs` |
| `7f6060d4` | `NoticePanel.cs`, `RunMenuPanel.cs`, `MenuBrowserPane.cs`, `StartLook.cs`, `FoundationSpectatorPanel.cs`, `Foundation.tscn`, `StartSceneTests.cs` |
| `12a7d4ce` | `ViewPlaces.cs`, `FoundationSpectatorPanel.cs`, `ViewPlacesTests.cs` |
| `c55dab79` | `StyleScroll.cs`, `StylePalette.cs`, `RunMenuMainPane.cs`, `RunMenuControlsPane.cs`, `ViewPlaces.cs`, `OutcomeCard.cs`, `RallyPanel.cs`, `NoticePanel.cs`, `HudRunScene.cs`, `Foundation.tscn`, `StartSceneTests.cs` |
| `140f1ee7` | `ViewPlaces.cs`, `FoundationHud.cs`, `RootScene.cs`, `ViewPlacesTests.cs` |
| `f0c2553f` | a driver and its test: a player row under the open map is a fault again |
| `7327f84f` | `Foundation.tscn`, `StartLook.cs`, `LongText.cs`, `MenuBrowserPane.cs`, `MenuProfilePane.cs`, `LoadScreen.cs`, `LoadingScreen.cs`, `SetupRowPane.cs`, `SetupScreen.cs`, `SetupSidePane.cs` |
| `17ad19c6` | `RunMenuRoom.cs`, `MenuCardPane.cs`, `RunMenuPanel.cs`, `RunMenuModel.cs`, `RunMenuMainPane.cs`, `RunMenuControlsPane.cs`, `RunMenuExitPane.cs`, `HudPaneAlarm.cs`, `RunMenuModelTests.cs` |
| `9b15cfd3` | `ViewPlaces.cs`, `HudPaneVitals.cs`, `HudPaneCover.cs`, `FoundationSpectatorPanel.cs`, `InventoryPaneStorage.cs`, `NoticePanel.cs`, `ViewPlacesTests.cs` |
| `740d33db` | `TargetPanel.cs`, `TargetLayout.cs`, `TargetChoiceTests.cs` |
| `bc644d70` | `FoundationCampLayout.cs`, `CampPeopleTab.cs`, `FoundationSitePanel.cs` |
| `71647e6e` | `MapLayout.cs`, `MapBody.cs`, `NoticeFrameTests.cs` |
| `d6b5c408` | `HintSpace.cs`, `ViewPlaces.cs`, `FoundationSpectatorPanel.cs`, `ViewPlacesTests.cs` |
| `5aaf5ee0` | `HudPaneHint.cs`, `HudRunScene.cs`, `HintSpace.cs`, `ViewPlaces.cs`, `ViewPlacesTests.cs` |
