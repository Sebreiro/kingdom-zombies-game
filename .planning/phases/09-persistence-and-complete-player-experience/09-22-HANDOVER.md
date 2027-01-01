# Handover: 09-22, task 4

All four sets have rows in `09-REVIEW.md`, section "Pictures": `small` 94, `large` 100, `small-long` 66 and `large-long` 87. Every one of the 12 points has a row in every set. No fault is open, and the check of the plan for the picture table passes.

The last commit that changed the game is `3c68935d`. `large` and `large-long` were taken on it as a whole. Of `small` and `small-long` the sessions that the last three repairs reach were taken again on it.

## What is still to do

A short review of the two commits after `68c6e5c8`. Nobody has read them yet. `37b2f95d` has the second save and its tests, `7a004d8a` only changes sentences in comments and documents. Round 6 has read everything before them, and its five findings are repaired. After that the head and the verdict of `09-REVIEW.md` are still to be set.

The pictures of `large-long` that a second person should see first: 9-victory-seven, 9-victory, 5-clock, 5-failed, 6-failed, 7-map-four, 7-site-four and 8-taken.

## The two saves are done

`first-format.kzsave` and `FirstFormatTests` are in the repository. The section "The first save" of `09-REVIEW.md` says where the file comes from and what it holds, U-172 and U-173 say why. Never write the file again. Only when the review changes the save format or a fact in it, a new one is made before the release.

`first-format-fight.kzsave` and `FirstFormatFightTests` are the second save of the same format, from a fight on day 3. The section "The second save" of `09-REVIEW.md` says where it comes from, U-174 says why. The same rule counts: never write it again.

## Checks after round 6

All on commit `7a004d8a` with a clean tree, all passed:

- `basic.strict-build` and `basic.repository`, 2 of 2, run 881b1ada
- 124 tests of nine unit classes: `FirstFormatTests`, `FirstFormatFightTests`, `SaveFileTests`, `SavedRunShapeTests`, `SavedDaysTests`, `OldLayoutTests`, `OldLayoutItemTests`, `HandSaveTests` and `RunMenuModelTests`
- the search for private data in both saves, and `git check-attr text` with `unset` for both
- the choice of rows of the plan: 861 files, 278 rows, 53 content rows, no file without a tag
- `asset-bindings.cjs --check` with 180 bindings

No headless row ran again, because the two commits change only comments in the code of the game. `basic.pure` as a whole did not run again either.

## Checks after the last change of the game

All on the code of `3c68935d`, all passed:

- `basic.strict-build` and `basic.repository`, run 2aede580
- 223 tests of seven unit classes, among them `TargetChoiceTests`, `RunMenuModelTests` and `StartSceneTests`
- every driver test file, and `asset-bindings.cjs --check` with 180 bindings
- 18 of 18 `campaign.headless.*`, run 6638d799
- 11 of 11 `persistence.headless.*`, run 8e6d89f0
- 12 of 12 `survivors.headless.*`, run 97ef36d6
- 23 of 23 `camp.headless.*`, run 4395040a
- 5 of 5 `lan-checks.network.*`, run d58605b4
- the check of the plan for the picture table

## Pictures without a row

Of `small-long` and `large-long` these pictures were only seen small on a sheet or not at all: most of the single moments of the fight and the glide, the errors of the setup screen beside those with a row, 0-page-picture, 0-page-sound-back, 0-dusk, 0-hint-count, 1-wide-name, 11-load, 11-setup, 2-new-solo, 4-many, 5-saved, 6-leave, 8-address-empty and 9-victory-closed. The sheets showed no fault. `small-long` has some more, because `large-long` shows the same layout larger: the names in the inventory and in the run menu, 7-inventory, 8-list, 8-release, 8-content and 8-loading.

## How to run the script

The script is in `.local/temp/pictures/` and is not tracked. Keep it, the folder `states/` and all pictures. The private copy is not there any more. The script makes it again.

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
- `row.cjs` and `rows.cjs` write rows into the table, `crop.cjs` enlarges a piece of a picture. `same.cjs a b` compares two pictures. `sheet.cjs out a b c d` puts four on one sheet, for a first look only.
- A failed strict build deletes a library of the game. Then a picture run stops with ENOENT. Build again first.
- The first frames after an entry are no settled picture: with long texts the hint still grows. `8-assigned` waits 600 ms for that reason.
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
- With long texts a row of the LAN list is higher than the list (`small-long-8-protocol.png`). Accepted in U-171, together with the notice over the heading.
- With long texts the message about a survivor who was taken ends at the heads of the figures (`large-long-8-taken.png`). The shipped text is far shorter.

One fault is older than the phase and has a draft in `.local/temp/issues/map-line-over-markers.md`: on the map the line of a later player goes over the markers of the players above it.

## Code changed in this part

Round 5 of the review read all commits up to `3e4a9847`, and round 6 read the three from `af793813` to `3c68935d` and the first save. `7a004d8a` only changes comments of the game.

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
| `af793813` | `TargetLayout.cs`, `TargetPanel.cs`, `TargetChoiceTests.cs` |
| `7811f552` | `MenuCardPane.cs`, `RunMenuRoom.cs`, `RunMenuModelTests.cs` |
| `3c68935d` | `HudPaneAlarm.cs`, `MenuBrowserPane.cs`, `RunMenuControlsPane.cs` |
