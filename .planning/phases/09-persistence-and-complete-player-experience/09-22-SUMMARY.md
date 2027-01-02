---
phase: 09-persistence-and-complete-player-experience
plan: "22"
subsystem: review-pictures-and-kept-saves
status: complete
tags: [review, rounds, pictures, long-texts, kept-saves, D-06, headless-runs]
requires: ["09-21: the window rows, the screens of the walk and quietPeer", "all other plans of the phase: their summaries"]
provides: [09-REVIEW.md with status clean, first-format.kzsave, first-format-fight.kzsave, FirstFormatTests, FirstFormatFightTests, KeptSave, ScreenClick, ViewPlaces rules for long texts, the picture script]
affects: ["plan 23: the reviewed commit, the pictures for the second look, and the window drivers that have never run", "every later release: both kept saves must open"]
tech-stack:
  added: []
  patterns: [a real save of a released format is a tracked file with a pinned checksum and pinned values, each repair of a finding is seen red first, pictures from a private copy of the game without focus]
key-files:
  created:
    - src/godot-game/tests/verification/saves/first-format.kzsave
    - src/godot-game/tests/verification/saves/first-format-fight.kzsave
    - src/godot-game/tests/verification/FirstFormatTests.cs
    - src/godot-game/tests/verification/FirstFormatFightTests.cs
    - src/godot-game/tests/verification/KeptSave.cs
    - src/godot-game/tests/verification/ (DeliveredPackTests, LanGuardTests, SavedRunShapeTests, ScreenClickTests, StartSceneTests, ViewOrderTests)
    - src/godot-game/game/foundation/setup/ScreenClick.cs
    - src/godot-game/game/foundation/menu/ (MenuCardPane.cs, RunMenuRoom.cs)
    - src/godot-game/game/foundation/hud/HudPaneHint.cs
    - src/godot-game/game/foundation/campaign/surfaces/HintSpace.cs
    - src/godot-game/game/foundation/style/StyleScroll.cs
    - src/godot-game/game/foundation/automation/ScreenRegression.cs
    - .planning/phases/09-persistence-and-complete-player-experience/09-REVIEW.md
  modified:
    - 276 more files outside of .planning, most of them by repairs of the review and of the pictures
    - .gitattributes (`*.kzsave -text`)
    - docs/architecture/saves.md
    - .planning/phases/09-persistence-and-complete-player-experience/09-DECISIONS.md
decisions:
  - "U-133 to U-135: two drivers and the pack reader after the first runs"
  - "U-136 to U-164: repairs and accepted limits of review rounds 1 to 4 and of the pictures"
  - "U-165 to U-171: the looks with long texts and the open list of targets"
  - "U-172, U-173: the first save comes from the host of a LAN run, made with the steps of a row"
  - "U-174: a second save of format 1 comes from a fight"
requirements-completed: []
metrics:
  duration: about 20 h from the first commit to the last, with the waits for reviewers and runs
  completed: 2027-01-01
actuals:
  tokens: 328658
  tasks: 4
  commits: 100
plan_head_before: 4b139fe07cd8577a4c58adfa290fc68e965c8386
plan_head_after: 80563514503d43de08141920e8a2b7179473e4bd
---

# Phase 9 Plan 22: Review, Pictures and the Kept Saves Summary

**Eight rounds of agents read all 786 changed files and the last one found nothing. Every new screen was looked at in four forms, and two real saves of format 1 must open in every later release. No row with a window has run yet.**

`requirements-completed` is empty on purpose. SAVE-06, SAVE-07 and SAVE-08 also need the window runs of plan 23.

The tokens are a quarter of the characters of the diff outside of `.planning/`. The commits are counted up to the closing of the review page. This summary is one more.

## What a player gets

- Faults that only an eye finds are gone: names and sentences that were cut, covered buttons, a focus that nobody could see.
- A save of this version opens in every later one. Two tests hold that promise.
- A full disk, a file that a scanner holds, or a second click at the wrong moment no longer costs a run.

## The four tasks

| Task | Result |
| --- | --- |
| 1. Newest `dev` and quick checks | `origin/dev` stood on `eedd6bc7` and was merged before. All quick checks passed on `4b139fe0` |
| 2. Content rows and headless groups | All 123 required rows have a pass. Three faults were repaired: two of the tests, one of the game (U-133 to U-135) |
| 3. Review in rounds | 8 rounds, 37 texts, 190 findings: 1 P1, 20 P2, 169 P3. Each has an answer. Clean on `e1f75d0b` |
| 4. Pictures and the first save | 347 rows over four sets, each point and each named part seen. Two kept saves |

No row is open with an issue, and no limit, expected value or selection was changed to get a row green. U-149 raised two limits by the rule of 1.4 times the slowest pass.

## Runs

All without a window, on the development PC. The full tables stand in [09-REVIEW](09-REVIEW.md).

| What | Run | Commit | Result | Minutes |
| --- | --- | --- | --- | --- |
| `--pr` | `60f67cc7-9648-4ce5-ab76-fee208a1f6cf` | `4b139fe0` | pass, 4 of 4 | 6.6 |
| `survivors.packaged` | `72453a52-f796-4ff1-bfd6-8807ebf7c399` | `a77fdbab` | fail, repaired | 3.1 |
| `lan-checks.network` | `604bd73a-d887-43aa-bda4-decea238dd95` | `a77fdbab` | pass, 5 | 3.5 |
| `survivors.packaged` again | `105dd9e9-bec8-4796-b3fa-30aa6ddb6b33` | `4a01f418` | pass | 3.7 |
| `camp.headless` | `21544eeb-732c-49a4-b6fd-b8639903c434` | `4a01f418` | pass, 23 | 13.2 |
| content rows | `ec5ab020-90b3-40db-9be5-945f3d40365d` | `4a01f418` | 49 of 53, repaired | 26.7 |
| content rows again | `50de7509-001a-4743-b056-6981913d04be` | `95f51842` | pass, 11 | 14.2 |
| `persistence.headless` | `d20178e7-601c-43ea-942b-345966dd646b` | `95f51842` | pass, 11 | 7.5 |
| `survivors.headless` | `3285637e-d8d1-4e0b-a29a-1a54c8292d8f` | `95f51842` | pass, 12 | 2.3 |
| `campaign.headless` | `87c79568-dec1-4c45-9c0c-0dd70036c0c3` | `95f51842` | 17 of 18, repaired | 23.7 |
| `campaign.headless.nights` again | `8d365b9c-515d-4fc5-8edf-884d0017e4cb` | `214c270f` | pass | 3.3 |
| three rows with `basic.pure` | `0537227f-b069-4820-aafe-49259849823f` | `13a8f72f` | pass | 5.9 |

After round 4, `--pr` passed once more on `98a8c362` (run `5283198b-991d-423d-856a-b677b1bb70be`, 7.7 minutes).

After the last change of the game, `3c68935d`:

| What | Run | Result | Minutes |
| --- | --- | --- | --- |
| `campaign.headless` | `6638d799-e6bf-496f-81aa-c714fc558ac7` | pass, 18 | 24.5 |
| `persistence.headless` | `8e6d89f0-a48c-40cb-b2cd-8b744cf1663e` | pass, 11 | 7.8 |
| `survivors.headless` | `97ef36d6-a4d4-414b-89cc-58a7da03217b` | pass, 12 | 2.5 |
| `camp.headless` | `4395040a-5fe9-4366-b8fe-90bf574d8a0d` | pass, 23 | 13.1 |
| `lan-checks.network` | `d58605b4-d2a7-4c09-8946-12f077feb44c` | pass, 5 | 3.8 |
| `basic.pure` on `68c6e5c8` | `ac3f6a06-4bfb-423b-bfc1-b425d11371c2` | pass, 293.5 of 360 s | 6.0 |

The reports of the first five name commit `1be4e00b` and say that the tree was not clean. They do not say which files differed. The commits between `3c68935d` and `34234e0f` change only `.planning/`.

## Commands of the plan at the end

Each automated command under "verify" was run again at the end, except one that is a long run. The commands 1 to 4, 6 and 12 ran on `619d6807`, the others on `80563514`. Between the two only `.planning/` changed.

| Task | Command | Result |
| --- | --- | --- |
| 1 | `dev` is merged | pass |
| 1 | choice of rows | pass: 861 files, 278 rows, 53 content rows, no file without a tag |
| 1 | stored checksums | pass: 225 pairs, 0 stale |
| 1 | bindings and `edge-check.cjs 09` | pass: `valid=180`, exit 0. 06, 07 and 08 too |
| 1 | `check.cjs --pr` | **not run again**, it is a long run. Last pass on `98a8c362`, before the repairs of the pictures. Of its four rows, `basic.strict-build` and `basic.repository` passed again as named below, and `basic.pure` passed on `68c6e5c8`. `basic.headless` did not run again |
| 1 | Release build and debug switches | pass: 0 warnings, `no debug switch` |
| 2 | results of all required rows | pass: 123 required, 127 ran, 0 open |
| 2, 4 | `basic.strict-build,basic.repository` | pass: 2 of 2, run `e032426b-f85f-4e04-90d2-71a21fbae286` |
| 3 | the page is clean and nothing is newer | pass: `clean 8 e1f75d0b...` |
| 4 | `FirstFormatTests` | pass: 5 of 5 |
| 4 | private data in the first save, `git check-attr` | pass: 21,883 bytes, 12,540 texts, `text: unset` |
| 4 | the table of pictures | pass: 347 rows, every point and part seen |

The two closing commands of the text scan print `texts=0` and `open=0`. The second one printed `open=5` at first: the repairs of the pictures had brought five new names of nodes and styles (`RallyPanel`, `CampNotice`, `RallyNotice`, `scroll`, `grabber`). No player sees them. They have their judgement now in `a5aacb5d`.

## The review

| Round | Commit | Texts | Findings |
| --- | --- | --- | --- |
| 1 | `a77fdbab` | 22 | 1 P1, 16 P2, 121 P3 |
| 2 | `085f70cf` | 8 | 2 P2, 30 P3 |
| 3 | `3276581f` | 2 | 2 P2, 3 P3 |
| 4 | `08869c2a` | 1 | 3 P3 |
| 5 | `3e4a9847` | 1 | 3 P3 |
| 6 | `68c6e5c8` | 1 | 5 P3 |
| 7 | `8f62066e` | 1 | 4 P3 |
| 8 | `e1f75d0b` | 1 | none |

The one P1 was a button "Back" without a text on the page Sound. Round 8 seems to come from the reader of round 7, because its text lists the files of both. That agent wrote no part of the phase.

## Repairs

42 commits of this plan have the type `fix`, 22 `test`, 3 `chore` and 1 `refactor`. Each finding names its commit and its test in "Rounds" of [09-REVIEW](09-REVIEW.md), and each fault of a picture its commit in "Pictures". The largest groups:

| Group | Commits |
| --- | --- |
| Saves: full disk, held file, larger save, temporary files | `cc406d02`, `88e144e1`, `80845ecb`, `368a904d` |
| LAN: lost guests, own things after a respawn, names, a stopped world | `a89ff923`, `d9399f18`, `34173dfe`, `84325214`, `771a32da`, `8ce03a8a` |
| A second click on a screen that the first one brought | `2863ddb9`, `a84230e5`, `99353bad` |
| Look of the start screens, the menu and the HUD | `7b48c274`, `7f6060d4`, `12a7d4ce`, `c55dab79`, `140f1ee7`, `7811f552`, `3c68935d` |
| Long texts | `1eac3c09`, `7327f84f`, `17ad19c6`, `9b15cfd3`, `740d33db`, `bc644d70`, `71647e6e`, `d6b5c408`, `5aaf5ee0`, `af793813` |
| Pack reader, content chain, text scan | `95f51842`, `4fa574c6`, `7e4dfe36` |

New text key: `notice.world-stopped`. New debug switches and catalog rows: none. `RunFlow` has 476 lines, 18 methods and 11 written fields, `RootScene` 353 lines, 17 methods and 15 written fields. I counted them by hand from the source. Nobody measured their coupled types again. The strict build, which holds the limits, passes.

## The two kept saves

| File | Where it comes from | SHA-256 |
| --- | --- | --- |
| `first-format.kzsave` | First dawn of the host of a LAN run with changed settings, run `0e7a93fc-7e42-47d2-afb6-e524c8ff7af6` on `34234e0f` | `38dc578c...` |
| `first-format-fight.kzsave` | A fight on day 3 of a LAN run with the shipped settings, run `fc7c849f-955a-40dc-a81d-f22932710980` on `68c6e5c8` | `6ba8c573...` |

The game wrote both. Scripts of their own played these two runs, so they have no report of the runner. **Never write them again.** Only when a change before the release touches the save format or a fact in it, a new one is made. [saves.md](../../../docs/architecture/saves.md) names the lists and values that both files lack. A step that touches one of those needs a test of its own.

## Lines of "Highest risk" that wait for 09-23

| What | State |
| --- | --- |
| `survivors-lan.cjs`, rows `survivors.lan.*` | Never ran since its change |
| `Setup/Start` in a window: `scenarios.cjs`, `survivors-rendered.cjs`, `gameplay-checks/rendered.cjs`, `persistence-window.cjs` | The pictures went through the same screen by request. No real mouse or key pressed Start |
| The request `text` in a game with a window | Worked in the picture script. Not in a row |
| 1920x1080 with numbers in 1280x720 | The picture is right: 1920 by 1080 pixels while the game counts in 1280 by 720. The mouse is open |
| The input driver after a window of its group was killed | `persistence.lan.loss` |
| All rows `persistence.solo.*`, `persistence.lan.*` and the 29 inspection rows | Never ran in a window |
| The older window drivers of the hand-off list | Never ran since their change. 09-21-SUMMARY names a good order |

The other lines are done: `survivors.packaged`, `lan-checks.network` and `camp.headless` ran here.

## Pictures

347 rows: `small` 94, `large` 100, `small-long` 66, `large-long` 87. The executors opened each picture with a row. The pictures and the script stay in `.local/temp/pictures/` for the second look, which is Task 1 of 09-23.

Look at these of `large-long` first: 9-victory-seven, 9-victory, 5-clock, 5-failed, 6-failed, 7-map-four, 7-site-four and 8-taken.

**Without a row.** Of the two long sets these were seen only small on a sheet or not at all: most single moments of the fight and the glide, the errors of the setup screen beside those with a row, 0-page-picture, 0-page-sound-back, 0-dusk, 0-hint-count, 1-wide-name, 11-load, 11-setup, 2-new-solo, 4-many, 5-saved, 6-leave, 8-address-empty and 9-victory-closed. `small-long` has some more, because `large-long` shows the same layout larger: the names in the inventory and in the run menu, 7-inventory, 8-list, 8-release, 8-content and 8-loading. The sheets showed no fault.

**Without a picture.** The notice of a stopped world, because nothing can stop the world on request, and a wide view, because the launcher knows no wide window. The entry notice about a dead survivor has the verdict `not seen, persistence.lan.return`.

**Only with long texts** a message can take the place of the hint, and the hint gives way to the rally prompt and to the victory card. See 0-glide-5, 0-hint-rally and 10-victory-card of `small-long`.

### The script and its traps

The script is not tracked. Keep the folder with `states/` until 09-23 is done.

```
cd .local/temp/pictures   # KZ_GODOT is the file that check.cjs uses too
KZ_GODOT=<engine file> node pictures.cjs large
KZ_GODOT=<engine file> node pictures.cjs large fight,glide
KZ_PART=clock,quit KZ_GODOT=<engine file> node pictures.cjs large alone
```

- The sets are `small`, `large`, `small-long` and `large-long`. The sessions are menus, recovery, alone, ends, many, left, right, host, names, guest, waiting, taken, fight and glide.
- One window opens at a time, from a private copy of the game. It takes no focus. The log says "with our window 0" when that holds. Stop when it does not.
- Do a strict build first. The script makes its copy again when a file of the game changes. A failed strict build deletes a library of the game, and then a run stops with ENOENT.
- The session host has the additional part `four`: four players with the map and with the panel of a building open. `KZ_PART` with this session always takes 7-four and 12-four again. Copy the ones with a row away before and back after.
- The parts of one session share one day. `5-clock` can slip into the night when the session is slow. Then run `KZ_PART=clock` with the session alone.
- The sessions fight and glide change the private copy: a slow wind-up and a wide view. Their rows say so. The shove goes to the side of the real mouse, which the script never moves. It expects the mouse at the right of the survivor. When the shove goes away from the enemy, change the place to walk to in `fights.cjs`.
- The first frames after an entry are no settled picture: with long texts the hint still grows. `8-assigned` waits 600 ms for that reason.
- `row.cjs` and `rows.cjs` write rows into the table, `crop.cjs` enlarges a piece, `same.cjs a b` compares two pictures, `sheet.cjs out a b c d` puts four on one sheet for a first look only.
- Open a picture and write its row at once. The first rows came from notes and had details that stood in no note, so all pictures were opened again.
- Delete `runs/` after a set. It grows to several GB.

## Questions for the creator

None of these is a fault by the contract. They need an eye and a taste.

1. With a silent host the bars, the slots, the clock and the own name label are gone (`small-7-host-silent.png`). They hide when the player cannot act. Is that wanted here?
2. The list of targets shows no sign for more than five rows (`small-9-seven.png`, U-165).
3. The message of the bell lies for two seconds over the lower edge of the stamina bar (`large-5-clock.png`). The contract of phase 8 gives it this place.
4. Two name labels, one above the other, overlap by 4 pixels (`large-12-four.png`). No letter is covered.
5. The boxes of the slots at the bottom have only 4 pixels of room around their texts.
6. The notice of the camp covers a part of the heading of an open tab while it shows (`small-long-7-camp.png`).
7. With long texts a row of the LAN list is higher than the list (`small-long-8-protocol.png`). Accepted in U-171, together with the notice over the heading.
8. With long texts the message about a survivor who was taken ends at the heads of the figures (`large-long-8-taken.png`). The shipped text is far shorter.

## Deviations from the plan

- The plan asked for a dawn save of the row `persistence.headless.lan.return`. The row writes none, so a run with the same steps went on to the dawn (U-172, U-173).
- A second kept save and its test class came after round 6, because the first save has no fight (U-174).
- Round 4 was the first without P0, P1 or P2. The pictures then changed 59 files, so rounds 5 to 8 followed.
- The plan gives `FirstFormat_Read_OpensTheRun` a number of links. The test compares the pairs of player and survivor, because the number alone could not fail (6-01).
- The reviewers used 22 lanes and not five, so that no list has more than 40 files. "Run screens" is a lane that the plan does not name.
- No file with the start commit was written for this plan. `plan_head_before` is the parent of its first commit, `a77fdbab`.

## Not proven

- Every row with a window, and real clicks, keys and drags.
- The 53 content rows, `basic.headless` and `survivors.packaged` after the repairs of the pictures. 09-23 runs all of them on one commit.
- `basic.pure` as a whole with `FirstFormatFightTests`. The class passes alone and adds about 2 s.
- A later step that changes a value outside of the pinned ones of the fight save. Its own test must check that.
- Linux, two computers, real Wi-Fi, a power cut.

One fault is older than the phase and is issue 65: on the map the line of a later player goes over the markers of others. The draft `portability-same-process-number.md` needs no issue, because U-160 repaired it.

## Known Stubs

None.

## Self-Check: PASSED

All commits named above are in the branch. Each named run of the runner has its report, and each named file exists.
