# Handover: 09-22, task 4, pictures

The set `small` is done: 91 rows for 85 pictures in `09-REVIEW.md`, section "Pictures". No fault is open. The sets `large`, `small-long` and `large-long` are still to do.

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
- The large size is proved once with `proof.cjs`. No whole session ran in it.
- Delete `runs/` after a set. It grows to several GB.

## What the next set should do better

1. **Glide.** `small-0-glide-1.png` is from before the glide and `small-0-glide-2.png` from after it. No picture shows the glide itself. Slow the glide down in the private copy, or take the picture sooner. The launcher knows only 1280x720 and 1920x1080, so there is no wide view.
2. **Wind-up.** No picture shows it clearly. Start the pictures before `fixture-attack` has its effect.
3. **Shove.** The survivor kicks to the right while the enemy stands at his left. Turn him to the enemy first.
4. **Long texts.** Only in `small-long` and `large-long` can a message take the place of the hint, and only there does the hint give way to the rally prompt and to the victory card.

A notice of a stopped world cannot be made on request.

## How to write a row

Open the picture with the reading tool, then write its row at once. The first draft of the rows of `small` came from notes, and some of its details were in no note. So all pictures were opened again before the rows were written.

## Questions for the creator, no faults

- With a silent host the bars, the slots, the clock and the own name label are gone (`small-7-host-silent.png`). This is the delivered rule: they hide when the player cannot act.
- The list of targets shows no sign for more than five rows (`small-9-seven.png`, U-165).

## Code changed in this part

A new review round over these three commits is due.

| Commit | Files |
| --- | --- |
| `7b48c274` | `Foundation.tscn`, `MenuBrowserPane.cs`, `StartLook.cs`, `ScreenRegression.cs`, `FoundationNativeRegression.cs` |
| `7f6060d4` | `NoticePanel.cs`, `RunMenuPanel.cs`, `MenuBrowserPane.cs`, `StartLook.cs`, `FoundationSpectatorPanel.cs`, `Foundation.tscn`, `StartSceneTests.cs` |
| `12a7d4ce` | `ViewPlaces.cs`, `FoundationSpectatorPanel.cs`, `ViewPlacesTests.cs` |
