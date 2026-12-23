---
phase: 261222-i0x
reviewed: 2026-12-23T01:46:24Z
reviewed_commit: efd9d8c2d135f907c49b93d20b49a38e313921bc
base: ef7ca704dafc663f47142f233a6d1dda8b29281a
previous_reviewed_commit: 01dbb83eb1f2e62ceeb41df4e6669f86bdfe6340
depth: standard
reviewer: AI (gsd-code-reviewer)
files_reviewed: 1
status: clean
findings:
  critical: 0
  warning: 0
  info: 0
  total: 0
  necessity: 0
severity:
  P0: 0
  P1: 0
  P2: 0
  P3: 0
files_reviewed_list:
  - src/godot-game/game/foundation/inventory/InventoryPaneMenu.cs
---

# Quick task 261222-i0x: code review

This file holds seven passes. The frontmatter gives the state after pass 7. The texts of passes 1 to 6 below are kept as
written, so their line numbers, section numbers and verdicts belong to `24312d37`, `b1025d9a`, `14555dce`, `dbbfe96f`,
`be2807cb` and `01dbb83e`. In
passes 1 to 3, "17.5" means our section, which is 17.6 since the merge. Pass 2 ended with status `clean` and no finding, pass 3 with one P3
(WR-04), and pass 4 with one P3 (WR-05). Both are fixed. Pass 5 ended with status `clean`, and pass 6 with one P3 (WR-06), which is fixed in `efd9d8c2`. The files of the earlier passes are listed at the end.

## Pass 7, 2026-12-23, final commit efd9d8c2

**Reviewed:** the one commit after pass 6, `efd9d8c2`. It changes only `RemovePopup` in `InventoryPaneMenu.cs`.
**Verdict:** clean. WR-06 is fixed, and I found no caller that needed the focus return without an open menu.

`RemovePopup` now reads the opener only when `_popup.Menu` is set, before it removes the menu. This covers both cases of WR-06:
the window loses focus, and the window changes its size.

| Caller of `RemovePopup` | Result by reading |
| --- | --- |
| `LoseFocus` (window focus, new size) | Without a menu the focus stays. With a menu, the menu closes and the focus returns to its item. |
| Escape and the "Close" option | They run only while a menu is open, so the focus returns as before. |
| Start of a drag, end of a drag, cancelled drag | None of them needs the focus return. The press already put the focus on the item. `CancelPreview` calls `RemovePopup` only while the split field exists. |
| Split field: open, confirm, cancel | The field and its menu are set and cleared together, so confirm and cancel find an open menu. When the split menu opens without an earlier menu, its field takes the focus. |
| Quick slot menu, "Drop", "Consume" | They start from an option of an open menu. The opener is kept, so the focus also returns after the second menu. |
| Opening a bag | Only the "Open" option calls it, so the menu is open. |
| Opening another item menu | With no earlier menu the old item no longer gets the focus for a moment. The first option takes the focus as before. |
| Item gone, nearby inventory left | Both run only while `PaneMenu.Item` is set, which means that a menu is open. |
| Closing the inventory | The opener is already empty, so nothing gets the focus. |

**Can `_popup.Menu` be set for a freed menu?** Not while the inventory is in use. The menu is a child of the layer, so a redraw of
the content does not free it. Only `RemovePopup` removes the menu itself, and it clears the property in the same call.
`RemoveLayer` calls `RemovePopup` before it removes the layer. If the engine had already freed the whole scene, the opener is empty
and `Retire` checks for freed nodes, so nothing would fail.

**Limits of pass 7:** I started no build, test or game. The author reports a strict build with 0 warnings, passing repository
checks and survivors driver tests, and a run of the real game without a window that showed the new behavior. I did not repeat
these. No saved test covers this fix. The questions for pictures in pass 6 are still open.

## Pass 6, 2026-12-23, final commit 01dbb83e

**Reviewed:** the four commits after pass 5: `c3c14271` (Linear filter), `cc307438` (font of "Orders"), `c1e49709` (list mark on
the heading of the third panel) and `01dbb83e` (no details while the inventory closes). For the question about `LoseFocus` I also
compared the focus code with `origin/dev` (`ef7ca704`).
**Verdict:** I found no defect in the four commits. The question about `LoseFocus` led to one P3 (WR-06). Its main part is older
than this branch, but the branch added a second way to reach it. The earlier passes missed that.

### WR-06 (P3): The focus jumps back to an old item when the game window changes its size or loses focus

**Status:** fixed in `efd9d8c2`, checked in pass 7.
**Classification:** WARNING
**File:** `src/godot-game/game/foundation/inventory/InventoryPaneMenu.cs:92-106` (cause);
`src/godot-game/game/foundation/inventory/FoundationInventoryWorkspace.cs:146-150` (the new caller) and `:213-220`
**Caused by:** the cause and the case "window loses focus" are the same in `origin/dev`. The case "window changes its size" is new
in this branch: `Observe` calls `LoseFocus` when `PaneScreen.Resized` is true. `origin/dev` does not react to a new size there.

**Issue:** `RemovePopup` gives the focus to `_opener` even when no menu is open. The opener is set when an item menu opens and
also when a drag starts (`InventoryPanePointer.cs:150`). Nothing clears it when the menu closes or the drag ends. It stays
until the next redraw of the inventory frees that button, or until the inventory closes.

**Failure scenario:**

1. Open the inventory. Open the menu of item A with Shift+F10 and close it with Escape.
2. Move the focus with the arrow keys to item B. This causes no redraw.
3. Switch to another program, or maximize the game window.
4. The focus is on A again, and the details of A appear beside it, unless the pointer is over A. The next Shift+F10 opens the
   menu of A, not of B.

A player with a mouse can see it too: close the menu of A, click B, switch to another program. The details of A then appear
without a reason. They stay until the pointer enters A or the focus moves. No item is moved or lost, and the menu shows the
name of its item. That is why this is P3.

**Fix:** give the focus back only if a menu was open. The callers that need the focus back all have an open menu.

```csharp
bool open = _popup.Menu is not null;
Control? previous = _opener;
// ... remove the menu as today ...
if (open && previous is not null && GodotObject.IsInstanceValid(instance: previous)
        && previous.IsVisibleInTree())
```

Do not clear the opener inside `RemovePopup`: `SplitMenu` and `AssignMenu` call it first and need the opener afterwards.

### What I checked

All results are from reading.

| Point | Result |
| --- | --- |
| Pictures under the Linear layers | None needed Nearest. Item icons, food icons, the survivor and the steel panels set `LinearWithMipmaps` themselves, and the backdrop sets `Linear`. They look as before. Everything else in these layers is text or drawn shapes. |
| Bleeding between atlas regions | Not changed by these commits, because no atlas picture inherits the filter of the layer. |
| "Orders" heading | `Heading` reads the font of the theme, and the label is in the column by then. The text is still set last. Only this line has 24 px, so no other line changes. |
| Order in `DrawTarget` | Theme type, then minimum size, then width limit. The minimum size includes the 16 px for the mark. |
| Long name | The text is cut with an ellipsis before the mark, because the right margin of the box is 26 px. |
| Place of the triangle | It is 10 px wide and ends 10 px before the right end. The text ends 6 px before it, and the torn end is at most 5 px deep. It is drawn after the tape and under the text and the focus ring. |
| Pale mark | `Disabled` is set after `TapeButton`, but the mark reads it only while drawing, so it is right. |
| Bag title bars | They still use `TapeButton` with the same margins as before. |
| Escape with an open item menu | `RemovePopup` runs with the opener still set, so the focus returns to the item as before. |
| Closing the inventory | The opener is empty before `CancelPreview` and `RemovePopup`, so neither can show details again. This also covers an open split dialog. |
| Camp tab change | The Stash layer is removed without a jump of the focus, then the new tab takes the focus. |
| Death with an open inventory | Better than before. The spectator panel takes the focus first and the inventory is removed after it. The old order could take the focus away from "Respawn" and then lose it. |
| Freed controls | `RemovePopup` checks that the opener is valid and visible. After closing it is empty. |
| Source test | It fails for Nearest, for `LinearWithMipmaps`, for a missing filter and for a second filter in the three files. It does not see a Nearest filter that another file sets on a text. No file does that today. |
| C# limits | No line over 120 characters in the changed C# files. `FoundationInventoryWorkspace.cs` has 475 of 500 lines. Changed bodies are far below 60 lines. |

### Limits of pass 6

- I started no build, test or game. How Godot handles focus and filters comes from the code, the engine documentation and my
  knowledge of the engine. I did not reproduce WR-06.
- Only pictures can show whether 11 px texts are clear at 1920x1080 and other sizes, whether they look too soft, whether the
  triangle and its pale form are easy to see on the tape, and whether the "Orders" heading looks like the others.
- The planning folder of this task is not committed yet, so it is not part of this verdict.

## Pass 5, 2026-12-23, final commit be2807cb

**Reviewed:** what is new since pass 4: `a2ddb6b6` (the fix of WR-05), `9b80e56a` (the last documents commit of pull request 36)
and `be2807cb` (the merge of dev, where pull request 36 is the squash commit `ef7ca704`).
**Verdict:** clean. WR-05 is resolved, nothing of dev is lost, and no file outside `.planning` changed since pass 4, so the code
results of pass 4 also hold for this commit. One line of pull request 36 is still wrong. It is listed below and not counted,
by the same rule as in pass 4.

### WR-05 is resolved

| New text in the note | Specification 17.5 | Code |
| --- | --- | --- |
| 06: the game shows the path of the player's own shot while the bow is drawn | "Falling arrows" says the same | `FoundationArrowPreview`, used by `FoundationCrosshair` |
| 06 and 07: the own inventory appears only after the survivor has opened the bag | "Opening the own inventory" | `BagOpening`: 550 ms after the published bag, at most 900 ms after the key |
| 06: Escape without an open panel opens the in-run menu | "In-run menu" | `RootScene.Route` and `FoundationRunMenu` |
| 07: moving, attacking or closing ends that | "Moving, attacking or being closed by the player ends it" | `FoundationBagWorkspace.Handle` and the deeds in `BagOpening.Advance` |
| 07: Open inventory is disabled meanwhile | Not named there | `RootScene` passes `_bag.Opening` as `browsing` |

Both notes now end with "All other behavior and wording ... stay in force". I searched both contracts for every rule on Escape, the
bow, aim, attack, facing, jump and I, and found no further one that 17.5 contradicts. A player's shot still starts
straight at the pointer, so "the bow posed toward it" is right. The links to 17.5 and 17.6 name existing headings.

### Was anything lost?

| Check (real run of git) | Result |
| --- | --- |
| `git diff dbbfe96f be2807cb -- ':!.planning'` | Empty. Seven files under `.planning` differ: two contracts, two scenario documents, `STATE.md` and two files of 261222-q4v. |
| `8f984cc7` against `ef7ca704` | The same tree, `fb3ece42`. `origin/dev` as this checkout knows it is `ef7ca704`. |
| `9b80e56a` against `be2807cb` | The same tree, `0bedee10`. This is correct for `merge -s ours`, because `8f984cc7` is already an ancestor of `9b80e56a`. |
| `git diff ef7ca704 be2807cb` | 82 files, all of the redesign. No file is deleted. `RigLayers.cs` is there for the shared broken tint. |
| `06-SCENARIOS.md`, `07-SCENARIOS.md` | Both sides are kept. The edits since `dbbfe96f` are word for word those of `9a747527..8f984cc7`, and the difference to dev is only our text on 17.6. |
| `STATE.md` and the folder of 261222-q4v | Equal to dev. |

Our change to `runner-fixture.cjs` and the visibility change in `RigActor.cs` are not in the difference to dev on purpose. The
version of pull request 36 already replaces every asset path, so it covers `last-camp.svg`. The tint now lives in `RigLayers.cs`.

### Only in pull request 36 (not counted here)

Its last commit corrected the four lines that pass 4 named. **P3, one line is left:** `07-SCENARIOS.md:40` still says "Escape
closes the list, then the panel, then leaves the run". Pass 4 missed this line. It contradicts row 8 in line 24 of the same
document and the driver `camp-headless.cjs`, where the third Escape opens the in-run menu. Someone who follows the text by hand
would report a correct game as wrong. The line is the same in dev. Fix: "then opens the in-run menu, whose Leave ends the run".

### Limits of pass 5

- I started no build, test or game. The strict build and the tests of pass 4 ran on `dbbfe96f`, whose content outside `.planning`
  is identical.
- The limits of pass 4 on pictures and on rendered, LAN, packaged and headless cases still apply.
- The planning folder of this task is not committed yet, so it is not part of this verdict.

## Pass 4, 2026-12-22, merge commit dbbfe96f

**Reviewed:** the combination of our branch (`7e10670b`) and pull request 36 (`9a747527`) in the merges `d35a814a` and
`dbbfe96f`, and the fix of WR-04 (`14555dce..7e10670b`). Merge base `4ddfe37e`. I did not review either side again.
**Verdict:** one P3 in two documents. No P0, P1 or P2. No code, test or behavior of either side was lost, and I found no defect
that a player can see. WR-04 is resolved.

### WR-05 (P3): The two UI contracts say that behavior is in force which section 17.5 replaces

**Classification:** WARNING
**File:** `.planning/phases/06-survivors-inventory-and-combat/06-UI-SPEC.md:13`, with line 110;
`.planning/phases/07-camp-economy-and-development/07-UI-SPEC.md:14`, with lines 133 and 187
**Caused by:** the merge. Our notes were true while only our change was in the tree. Pull request 36 changes the behavior in
17.5 and does not amend the two contracts. Together the notes are wrong.

**Issue:** both notes of 2026-12-22 name 17.6 and then say that the behavior below stays in force. Three statements below them
are wrong or incomplete now:

| Statement in the contract | What 17.5 and the code do |
| --- | --- |
| 06, line 110: "Use no aim line" while aiming with the bow | The game shows the path of the player's own shot while the bow is drawn (`FoundationArrowPreview`). |
| 07, line 133: without a panel, Open inventory "is enabled" | It is disabled while the bag opens, about 0.55 to 0.9 seconds (`RootScene.ProjectCues` passes `_bag.Opening` as `browsing`). |
| 07, line 187: I "keeps opening" the own inventory, with no word on the opening time or on what cancels it | The window follows the bag animation. Moving, attacking, I or Escape cancels it. |

**Failure scenario:** somebody checks a picture of the drawn bow, or a frame between I and the window, against the UI contract.
The note at the top says that the behavior is in force. The person reports the arrow path or the disabled button as a defect,
or "repairs" it and removes behavior that the creator asked for.

**Fix:** add one sentence to each note, for example in 06: "[Specification 17.5] also replaces parts of this contract: the game
shows the path of the player's own shot, the own inventory follows the opening of the bag, and Escape without an open panel
opens the in-run menu." In 07 name the opening time and the disabled Open inventory button. Change "The behavior ... below stay
in force" to "Everything else below stays in force".

### WR-04 is resolved

`survivor-07` now has the number 70 in the test row. Without the `People` lookup the code reads 7 from the id and returns
"Survivor 7", so the test fails. The other assertions still prove the fallback, and the new summary of the test is correct. The
class passes, 6 of 6.

### Defects only in pull request 36 (not counted here)

**P3, scenario documents still say that Escape leaves the run.** `06-SCENARIOS.md:23` and `:43`, `07-SCENARIOS.md:11` and `:24`.
Row `walls` in `07-SCENARIOS.md:24` expects "Escape closes the list, then the panel, then returns to the menu". Since pull
request 36 the third Escape opens the in-run menu, and only its Leave ends the run. Its driver (`camp-headless.cjs`) and its
catalog text are correct, so only a person who follows the document by hand is misled. Fix: write "opens the in-run menu, whose
Leave ends the run".

### Was anything lost?

| Check | Result | How |
| --- | --- | --- |
| File sets | 361 files of theirs, 83 of ours, 20 in both. The result has exactly the union of 424 files. | Real run |
| Files that only one side changed | Equal to that side, except six files that the merge changed on purpose: the 17.5 to 17.6 links, `InventoryPaneFigure.cs` and `RigLayers.cs` (the broken tint). | Real run |
| The 20 shared files | Every line that either side added is in the result, except section numbers, joined lines (exports, comments, the movement case) and the moved tint. | Real run and reading |
| `catalog.json` | A comparison by field against base and both sides gives three differences: the joined action and expected text of the movement case, and the section number in the camp window case. Impact lists are exact. | Real run |
| Number of tests | C# facts and theories: base 1451, theirs +190, ours +25, result 1666. Node tests: 687, +26, +37, result 750. | Real run |
| Conflict marks, machine paths, unused `_brokenTint` | None. | Search |

### Do the two behaviors fit together?

| Point | Result | How |
| --- | --- | --- |
| Order of the frame | The bag opens the window inside `ProjectWorld`, and the HUD looks for it in `ProjectCues`, which runs later in the same frame. So no frame shows the inventory with the uncovered HUD. Closing works the same way. | Reading |
| During the opening | No layer exists, so the HUD keeps its normal layout. Open inventory is disabled and gives up the focus. | Reading |
| Escape | `RootScene.Route` gives the key to the in-run menu, then to the camp window and the inventory. Item menu, target list, bag windows and the window close first. The menu opens only when nothing used the key. | Reading |
| Menu and panel together | Not possible. An open panel uses every Escape, the menu captures I and E, and Escape during the opening only cancels it. So item menu (70) and drag preview (62) never lie over the menu (57). | Reading |
| Mouse order | The menu moves itself to the end of the tree each time it is shown, so a later created layer cannot take its clicks. | Reading |
| Death with a panel, an opening or the menu | The control ends: inventory, camp window and opening close in the same frame. An open menu stays, takes the focus back from the spectator card, and returns it on closing. | Reading |
| Lost connection, waiting for the host, end of the run | The panels are released, and the menu can open while a guest waits. `Reset` closes menu, bag, camp window and inventory before the HUD. | Reading |
| Focus after closing | The controls of the window leave the tree, so no hidden control keeps the focus and blocks the world input. The menu returns the focus only to a control that is still visible. | Reading |
| Survivor figure and rig | The rest pose of the bones is unchanged. New bones and layers do not move the body. All new layers have a slot (`expression`, `tool`, `backpack-front`, arrows), so the figure removes them. The head has its own face. Several pieces of one item are all shown. | Reading and comparison of `ch01.tscn` |
| Lifetime of the shared rig scene | The rig library only drops the scene and never disposes it, so the figure can still use it in the next run. | Reading |
| Broken items | Characters and figure read the same colour. | Reading |

### Tests and scenarios

- The movement case does their backward walk first and then our inventory step. It waits for `inventoryOpen` after I, so it does
  not depend on an immediate opening. Its observations hold the values of both sides.
- Every other step that presses I either waits for the open inventory or closes the camp window, which has no delay. The packaged
  probe waits up to 3 seconds for the window and checks our theme name.
- No expectation became weaker. The limit of 12 seconds for a committed state is far above the 0.9 seconds of the opening.
- A change of the rig, the bag, the menu driver or the interface sheet selects the inventory, movement and camp window cases.

### Documents and C# rules

- 17.5 is theirs and 17.6 is ours. Every reference in tracked files names the right one. 17.6 names the in-run menu of 17.5
  among the screens that keep their look.
- The strict build has no analyzer message. In `InventoryPaneFigure` every method calls
  `RequireThread()` first; its constructor only stores the gateway. In `RigLayers` (pull request 36) the constructor, `Wear` and
  `Show` do, but the private helpers `Put` and `Reveal`, which set `Visible`, do not. Only guarded methods of the class reach
  them, so no wrong thread can get there. The merge did not touch them. I found no dead or doubled code from the merge.

### Checks that I ran on dbbfe96f

| Check | Result |
| --- | --- |
| `basic.strict-build` | PASS 1/1, 56 s. A first start stopped at once because `KZ_GODOT` was not set in my shell. |
| 14 test classes of both sides (labels, frames, bag opening, in-run menu, HUD state, appearance, inventory, camp, cues, input) | 158 of 158 pass. Two earlier starts failed 23 tests, because I had not set `KZ_PROOF_ROOT`, which the runner sets. |
| `survivors-drivers`, `camp-drivers`, `catalog`, `basic`, `interface-art/generate` | 182, 389, 44, 7 and 7 pass, 0 fail, one file at a time |
| `asset-bindings.cjs --check`, `interface-art/generate.cjs --check` | PASS with 180 valid; 2 files current |

### Limits of pass 4

- I started no game. The order of layers, focus and mouse comes from the code and from my knowledge of the engine.
- Nobody has seen the merged state in a picture. The rendered, LAN and packaged cases and `basic.pure`, `basic.repository` and
  `basic.headless` have no result for this commit.
- The two driver tests that failed once for the author did not fail in my single run. That does not prove their cause.
- I did not look for defects in the code of pull request 36 beyond the places where it meets ours.
- This AI review does not mark any human qualitative component as passed.

## Pass 3, 2026-12-22, commit 14555dce

**Reviewed:** `b1025d9a..14555dce`, five commits, 19 files, and the code around them.
**Verdict:** one P3. No P0, P1 or P2. I found no defect that a player can see. The finding is a gap in a test.

### WR-04 (P3): The test for the survivor number passes without the code it names

**Classification:** WARNING
**File:** `src/godot-game/tests/verification/InventoryTargetLabelsTests.cs:27-38`, for
`src/godot-game/game/foundation/inventory/InventoryTargetLabels.cs:67-81`

**Trigger:** somebody removes or breaks the lookup in the `People` rows of the world (`Ordinal`, the `if` block).

**Consequence:** `Survivor_WorldRow_HasThePeopleTabNumber` and the other five tests still pass. Every survivor row in the tests
has an `Ordinal` equal to the number at the end of its id (`survivor-02` and 2, `survivor-07` and 7, `survivor-12` and 12), so
the fallback that reads the id gives the same result. The test says it proves the number of the People tab, but it proves only
the fallback. If the numbers of the People tab ever stop following the id, the nearby name can differ from the People tab
and no test fails. Today both are always equal, so no player sees anything.

**Requirement:** `code-review.md`, step 3 (tests must not pass by mistake); specification 17.5, "A survivor has the number of the
People tab".

**Fix:** use one row where the two numbers differ, for example `Readback(people: [("survivor-07", 70)])`, and expect
`Survivor 70`. Or remove the lookup and read the id only: the core makes `Ordinal` from the same id
(`CampProjections.SurvivorOrdinal`), so one source is enough.

### What I checked

| Point | Result | How |
| --- | --- | --- |
| `inTooltip` exempts only engine tooltips | Yes. The path must end in an unnamed `PopupPanel` and an unnamed label, directly or below `Details`, and the entry must not be interactive. No code under `game/foundation` makes a `PopupPanel`. Bag windows, item menu and focused details have other paths. | Reading, search |
| New driver tests can fail | Yes. I changed the rule in memory in six ways (never true, too loose, buttons included, and the filter removed from `bandsKept`, `control` and `visible`). At least one new test failed each time. | Real run |
| Replay of the failed run `d075c547` | `bandsKept`, `clamped` and `actionRowUncovered` hold in 955 of 955 full-screen draws. Without the exemption they hold in 208. The tab tooltip is in draws 404 to 1127, the item tooltip in 202 to 224. | Real run |
| Other position rules with the same mistake | None found. `overlapping`, `escaping` and the LAN check `inert` look at buttons and fields only. The other rules find a control by its exact path or a path end that no tooltip label has. | Reading |
| Two targets with one label | Not possible in one session. Numbers are kept per kind and never given twice. | Reading, test |
| A label that changes | Not in one session. It survives respawn, closing, a scope change and a reconnect to the same session. A new run has a new session id, and the numbers start again. No load of a saved run exists in the game yet. | Reading |
| Growth in a long session | One small entry for each target whose name was shown. Cleared with the next session. | Reading |
| Survivor number and People tab | Equal. A nearby survivor is always a living, not hostile one, and the core accepts only ids of the form `survivor-NN` for these. Both places write the number without grouping. An id of another form gets the lowest free number and is never shown. | Reading |
| Messages after a target is gone | They keep the right name, because the number stays in the table. | Reading |
| Culture and accessibility | Invariant numbers and capitals. The accessible name has the normal letter case. | Reading |
| Old texts in tests and automation | No scenario selects a target by its text. The headless and window cases use control names, which did not change. The two checks of the stash title were updated. Two old recorded samples in `survivors-drivers.test.cjs` keep the old text on purpose. | Search |
| Specification on numbers per player | Honest: it says that two players can have different numbers for the same pile. | Reading |
| Tape buttons | Hover is brighter; normal, pressed and disabled look alike, as before. The strip ignores the mouse and has the size of the button, so the press area is the same. The focus ring is drawn over it. A redraw of the button causes one redraw of the strip and no loop. | Reading |
| Long titles at 720p | The longest realistic target name needs about 150 of 290 px. The longest bag name fits the narrowest bag window (352 px). | Calculation |
| People row | See below. | Calculation |
| Analyzer and thread rules | Every new method that touches the engine calls `RequireThread()` first. `InventoryTargetLabels` touches no engine object. | Reading |

**Width of the People row.** I read the character widths from `LiberationSans.ttf`. They agree with the widths recorded in run
`d075c547` ("Fireside 7 / 8" 116 px, "Population 8 / 100" 162 px).

| Values | Width with 24 px gaps, limit 1200 px |
| --- | --- |
| Price 100, fireside 12 / 12, population 100 / 100, money 113 | about 739 px |
| Price 9999, fireside and population 999 / 999, money 9999999 | about 816 px |
| Price 1000000, fireside and population 1000 / 1000, the largest 64-bit money | about 1020 px |

The captions do not wrap, and no realistic value comes near the limit.

### Checks that I ran

| Check | Result |
| --- | --- |
| `node --test` for `camp-drivers.test.cjs` and `survivors-drivers.test.cjs` | 389 and 176 pass, 0 fail |
| Test class `InventoryTargetLabelsTests`, from the existing build of 22:41 | 6 of 6 pass |

### Points that are not findings

1. When an open survivor dies, the message says "Survivor 7 is out of reach. Move closer to reopen." Only corpses and piles
   get "no longer available". This is older behavior.
2. The list is ordered by kind and id. A new pile can appear between older ones, so the numbers in the list are not always in
   order. The specification does not promise an order.

### Limits of pass 3

- I started no build, window, LAN or headless game case. The strict build and the 166 tests are the executor's statements.
- Nobody has seen the new names, the opaque details, the torn edges or the wider gaps in a picture yet. How Godot redraws and
  layers the strip comes from my knowledge of the engine.
- The replay proves the position rules on recorded draws of the older commit `b1025d9a`. `camp.solo.window` has no pass yet.
- This AI review does not mark any human qualitative component as passed.

## Pass 2, 2026-12-22, commit b1025d9a

**Reviewed:** `24312d37..b1025d9a`: the scenario, specification and document changes (`24312d37..1d7faa03`) and the six
fixes (`1d7faa03..b1025d9a`).
**Verdict:** clean. The three findings of pass 1 are resolved, and I found no new actionable one. I read code only: no build,
test, game or picture.

### State of the earlier findings

| Finding | State | Evidence in the code |
| --- | --- | --- |
| WR-01 (P2), camp tabs | Resolved | `CampWindowChrome.Layout` takes `tabRight`, and `FoundationCampWindow.DrawHeader` passes `frames.Health.X - Gap` (508). `Share` keeps every width when the tabs fit and cuts only the widest when they do not. A cut tab gets an ellipsis. `CampHeader_WideTabs_EndBeforeTheHealthMeter` has fixed numbers for an exact fit, 1 px too much and four wider cases, and requires the last tab to end at 508. The old case that accepted x 588 is gone. |
| WR-02 (P3), generator test | Resolved | `basic.cjs:21` has `interface-art/generate.test.cjs` in `repositoryControls`, which `basic.repository` runs. The test reads the `Rect2` values of `StylePainter.cs` and compares them with `REGIONS`. |
| WR-03 (P3), comments | Resolved | The four comments match the code. The `spectatorCard` sample uses 36 px rows, an 8 px gap and a 400 px card; its numbers (card top 358, last row ending at 688) follow from `FoundationSpectatorPanel.Arrange`. The 42 px sample stays only for the recorded old run. |
| Older behavior 1, item menu after a redraw | Fixed in `b1025d9a` | New panels go to index `_backing.Length`. The order is backdrop, panels with the bags, then menu and drag preview. |
| Older behavior 2, drop on a bag frame | Unchanged | Still a candidate for its own issue. |
| Older behavior 3, scroll position | Fixed in `0961b6f1` | See below. |

### What I tried to break

| Point | Result by reading |
| --- | --- |
| Position after a target or page change | The view name holds the token, `Page` and `ItemPage`. The core gives a new token for each selection, each stash page and a deposit that moves to another page, so these start at the top. The wire check requires both page fields for every kind, so reading them cannot fail. |
| Clamping | The kept position is set again after each layout pass until the first input, so an early pass with too little height does not lose it. Shorter contents limit it. |
| Drop in the first frame after a redraw | The redraw runs in `_Process`, and the layout follows in the same frame, before the next input. Hit tests read the live rectangles. |
| Focus against wheel and mouse | Following the focus is on only for events that do not come from the mouse. It acts when the focus changes, so the wheel is free. A mouse press on a cut tile does not move it. New areas start with it off, so the restored focus does not scroll. |
| State that outlives its nodes | `Remember` drops the control before the old panels are freed, and `RemoveLayer` calls `Forget`. The focus details are hidden before both. |
| Item gone or changed while the menu is open | `InspectSurfaces` closes the menu when the id or stamp is no longer in the view. The split dialog closes with its drag. "Open" uses the place saved when the menu opened, not the removed button. |
| Loosened scenario rules | The old rule "nothing covers the action row" still holds beside the site panel. Under a full screen it is replaced by: row hidden, health and stamina in the top row, every control in its band. An unknown control name must stay in the panel area. |
| New rules that could never fail | None found. The driver tests spoil each rule (missing, clipped, moved, old number, outside its band) and expect a rejection. |
| Specification 17.5 | I found no sentence that the code contradicts. |

### "Parent node is busy"

This is older behavior. In `origin/dev`, `FocusExited` already calls `ClearFocusDetails`, which calls `HideFocusDetails`,
which removes the details panel from the layer. When the scene is freed, the layer is in the middle of leaving the tree and
refuses that. Both methods and the subscription are the same today. The new details content and the custom tooltip are not in
this path. The panel is a child of the layer and is freed with it, so I see only the log line as a consequence.

### Open points, not findings

1. **Danger cue under the camp window.** `camp.solo.danger` takes the picture `danger-cue` with People open. The rule checks
   that the cue is in the draw record and in its place, not that a player can see it. The cue layer (10) was under the window
   (50) before this change too, behind a panel of 88% opacity. A person should look at this picture.
2. **Focus after a menu closes.** When a redraw happened while the menu was open, the button that opened it is gone, so the
   focus goes nowhere until the next redraw. `origin/dev` has the same code.
3. **Wheel during a drag.** The preview is painted only on mouse movement. After a wheel step it shows the old cell until the
   mouse moves, while a release uses the cell under the pointer. `origin/dev` paints it at the same moments.
4. **No saved test for the two behavior fixes** (scroll position, menu after a redraw). The executor's summary says so as
   well. Both need the engine, so a later change can break them unnoticed.

### Limits of pass 2

- The passing runs in the summary of plan 05 are the executor's statements. By that summary, no rendered case ran on this
  commit, so the new scenario rules have not judged a real picture yet.
- How Godot orders layout, input and focus comes from my knowledge of the engine, not from a run.
- This AI review does not mark any human qualitative component as passed.

## Pass 1, commit 24312d37

**Reviewed:** the diff `origin/dev...24312d37` (67 files), without the test, spec and document work of plan 05.
**Verdict:** no P0 or P1. One P2 and two P3. By reading, the change stays a presentation change: I found no change of item
rules, transfers, network messages or saves, and no filtering.

I read code only. I ran no build, test, generator or game, and I saw no picture of the new screens.

In the frontmatter, `critical` stands for P0 and P1, and `warning` for P2 and P3.

## Findings

### WR-01 (P2): The camp tabs have no right limit, and a test accepts tabs that lie on the health meter

**Classification:** WARNING
**File:** `src/godot-game/game/foundation/camp/CampWindowChrome.cs:36-53`, used at
`src/godot-game/game/foundation/camp/tabs/FoundationCampWindow.cs:362-368`; test
`src/godot-game/tests/verification/CampInteractionTests.cs:243-248`

**Trigger:** the camp window is open and the four tab texts are about 10% wider than today: a longer text in the catalog,
a translation, or a larger font. At 1280x720 the Health meter starts at x 516 (`InventoryScreenFrames.cs:39`). The tabs start
at x 24 and end at x 472 with today's English texts (measured in the plan 02 summary).

**Consequence:** `Layout` adds the widths from the left and compares them with nothing. The last tab, "Main building", then
lies under Health and Stamina. The HUD is drawn above the window (layer 51 over 50), so the health text and bar cover the tab
text, and both are hard to read. The English texts of today fit, so no player sees this now.

The old layout had this case covered: the tabs grew to the left and the "Carried storage" heading was cut 16 px before them
(`CarriedLimit`). The change removed that guard and put nothing in its place. The new test uses widths 100, 120, 150 and 170.
It expects the last tab at x 418, so that tab ends at x 588, which is 72 px inside the Health frame. The test passes and
checks only the distance between Close camp and Load.

**Requirement:** specification A-46 (longer catalog text must not hide controls or critical warnings);
`07-UI-SPEC.md` line 386 (long tab labels are a covered case); plan 02 geometry table (tabs "must end at or before x 508").

**Fix:** give `Layout` the limit of the tab strip, for example `frames.Health.X - Gap`. When the measured strip is wider,
share the available width between the tabs, set `TrimEllipsis` on them and keep the full text in the tooltip, which is
already set. Change the wide test so it expects the last tab to end at or before the limit.

### WR-02 (P3): No automatic check runs the generator test or `--check`, and nothing ties the sheet to `StylePainter`

**Classification:** WARNING
**File:** `src/godot-game/tools/interface-art/generate.test.cjs:53-61`,
`src/godot-game/game/foundation/style/StylePainter.cs` (`_rust`, `_splash`); the list that leaves the test out is
`src/godot-game/tools/game-tests/basic.cjs:16-20`

**Trigger:** somebody edits `generate.cjs` or `last-camp.svg` without the other, or moves a region in `REGIONS` without the
same change in `StylePainter`.

**Consequence:**
- `basic.repository` runs five named node tests, and this test is not one of them. I found no other caller. After a normal
  refresh of `pack-index.json` the hash is right again, so a sheet that differs from its generator passes every pull request
  check.
- A moved region draws the wrong part of the sheet on each panel. The generator test compares the regions only with its own
  copy of the numbers. The tool's README says "Change both together", but no check does it.

The older `character-rig` tool also has its test outside that list, so the first part follows an existing habit.

**Requirement:** `code-review.md`, step 3 (checks must not pass by mistake); `tools/README.md` says that `--check` proves the
game holds the current output, which is true only when it runs.

**Fix:** add `interface-art/generate.test.cjs` to `repositoryControls`; it needs no Godot. In that test, read
`StylePainter.cs` and compare the `_rust` and `_splash` rectangles with `REGIONS.rust` and `REGIONS['blood-a']`.

### WR-03 (P3): Four comments still describe the old theme and layout

**Classification:** WARNING
**Files:**
- `src/godot-game/game/foundation/hud/FoundationSpectatorPanel.cs:142-143`: "42 px with the packaged theme; a 30 px minimum
  still draws at the themed 42 px". With the new theme a row is 36 px, the minimum in `Arrange`. The plan 04 summary gives
  the card as y 358 to 696, which is the height with 36 px rows.
- `src/godot-game/game/foundation/camp/FoundationCampLayout.cs:86` and
  `src/godot-game/game/foundation/inventory/InventoryPaneLayout.cs:47`: "instead of the theme's 16 px". The new side margin
  is 14 px (`StyleTheme.cs:43`).
- `src/godot-game/game/foundation/hud/FoundationHudState.cs:155`: "Open inventory" "keeps its delivered focus behaviour" in
  the own inventory. The button is now hidden there.

**Trigger:** somebody changes these layouts and trusts the comment.
**Consequence:** wrong sizes in the next layout change. It has already happened in a test: `spectatorCard` in
`survivors-drivers.test.cjs` uses 42 px rows and says they come from the packaged theme.
**Requirement:** qualitative checklist, comments must explain the actual intent and invariants.
**Fix:** write the current values, or name the constant in place of a number. Tell the owner of plan 05 about the 42 px rows
in `survivors-drivers.test.cjs`.

## Open questions and points that are not findings

### Older behavior, not caused by this change

I confirmed each of these in the code of `origin/dev` as well. They are candidates for separate issues.

1. **An open item menu can lose the mouse after a redraw.** The menu is a child of the layer. A redraw adds the new
   `InventoryPanels` after it (`InventoryPaneScreen.cs:59`), and Godot sends mouse input by tree order, not by `z_index`. So
   when another player changes the shared stash while the menu is open, the menu should stay visible while clicks reach the
   tiles under it. The keyboard still works. This comes from reading and from the Godot documentation; I did not run it. A
   small fix is to move the menu to the end of the layer after `Begin`.
2. **A drop on the frame or title of a bag window reaches the cells under it.** Only cells, slots and quick slots are drop
   targets (`InventoryPanePointer.cs:232-271`), and a bag window is none.
3. **Scroll areas go back to the top after each redraw.** The scroll containers are new each time and no position is kept. A
   survivor with a full pack must scroll down again after each move in the carried panel.

### Questions for a rendered check

4. Contrast, wear of the texture, tile names at 11 px, the disabled colours and the notices need a person who looks at
   pictures. The plan 04 summary lists the states that nobody has seen.
5. The new theme makes the layout of texts depend on measured widths of the bold font. I calculated the regular font only,
   from the font file: the four key hints need about 591 of 632 px, and "Load · Overloaded" with "134.95 / 35 kg" about 232 of
   248 px. Bold texts were not calculated.

### Optional

6. The game draws `rust` and `blood-a` only. `blood-b` and `smear` are in the packaged sheet and no code uses them.
7. `Body`, `ControlLabel`, `ToastPanel`, `PopupMenu` and `OptionButton` have a style, and no run screen uses them. The
   context asks for a style that the in-run menu can adopt, so I do not count this as dead code.
8. `CampCueStyle` repeats five colours of `StylePalette` as text, for a good reason that its comment gives. No check keeps
   them equal.

## What I checked and found correct

| Area | Result by reading |
| --- | --- |
| Hit tests | Drawing, drop cells, preview and bag size all use `InventoryScreenFrames.Pitch`. Every board and nearby slot passes its scroll area as `clip`. Rotated items use the same area for tile and drop. |
| Resize | A drag, menu, split and bag move are cancelled, open bags move back inside, and the backing is rebuilt. |
| Redraw by a transaction | Targets are cleared and filled again, a drag stays, and a menu closes when its item is no longer current. |
| Lifetimes | Old content, backing, preview, popup and the figure are removed and freed. `Retire` checks for freed nodes. The figure is built without its animation nodes. The engine owns the custom tooltip. |
| HUD cover mode | The layout is derived each frame from the open layer after the windows were updated, and `Hide` restores it. This covers closing by key and button, death, leaving the run, a tab change and a wait for the host. All its parts ignore the mouse. |
| Load | Limits, text and fraction come from the live state. `Overloaded` is always full. Numbers use the invariant culture. |
| Data edges | An unknown item in a grid or slot shows its id without an icon. Broken items, a zero maximum and empty storages are handled. |
| Key hint "Ctrl + click" | Correct: an item of any open nearby inventory can be taken that way. Only depositing needs the stash. |
| Dependencies | `foundation/style` uses no inventory, camp or HUD type. `inventory` now uses `hud` types and `hud` already used `inventory`; no rule forbids this inside the game project. |
| Limits of the code rules | No changed foundation file has more than 500 lines or a line over 120 characters. |
| Tests | The new tests use fixed expected numbers, not values from the same code, so wrong geometry, load, bands or worn layers would fail. The exception is the wide header case in WR-01. |
| Generated sheet | Size and SHA-256 of `last-camp.svg` equal the `pack-index.json` entry. The generator uses fixed seeds and rounded numbers, and `--check` fails for a missing or changed file. |

## What I read

- All 67 changed files as files or diffs. For the camp tabs, the site panel, the camp cues and `RigActor` I read the diff and
  the code around it. Of `last-camp.svg` I checked the size and hash, not the shapes.
- Callers and rules around them: `RootScene`, parts of `FoundationRoot`, `Foundation.tscn`, `FoundationWorldInput`,
  `InventoryPaneSend`, `InventoryReadback`, `InventoryInputRules`, `FoundationRunRequests`, `CampCopyLoader`, `items.json`.
- `code-review.md`, the code index, the qualitative checklist, `review.md`, `boundaries.md`, the task context, the main plan,
  plans 02 and 03, and the summaries 02 to 04.

**Only searched, not read in full:** plans 01, 04 and 05, summary 01, `07-UI-SPEC.md`, the specification, the scenario
drivers. **Not opened:** the mockup picture, so I did not compare the screens with it.

## Limits

- No check was executed by me. The build, headless and test results in the summaries are the executors' statements.
  They also state that `basic.pure` stopped at its 240 s limit and has not passed in the runner.
- No rendered, LAN, second-peer or exported-game evidence exists for this commit in what I read.
- This AI review does not mark any human qualitative component as passed.

---

_Reviewer: Claude (gsd-code-reviewer), depth: standard_

## Files of passes 1 and 2

- `.planning/ROADMAP.md`
- `.planning/phases/06-survivors-inventory-and-combat/06-SCENARIOS.md`
- `.planning/phases/06-survivors-inventory-and-combat/06-UI-SPEC.md`
- `.planning/phases/07-camp-economy-and-development/07-SCENARIOS.md`
- `.planning/phases/07-camp-economy-and-development/07-UI-SPEC.md`
- `specs/0.1/assets-and-resources.md`
- `specs/0.1/initial-spec.md`
- `src/godot-game/game/assets/ui/camp/last-camp.svg`
- `src/godot-game/game/assets/ui/camp/last-camp.svg.import`
- `src/godot-game/game/content/pack-index.json`
- `src/godot-game/game/foundation/camp/CampWindowChrome.cs`
- `src/godot-game/game/foundation/camp/CampWindowHeader.cs`
- `src/godot-game/game/foundation/camp/FoundationCampLayout.cs`
- `src/godot-game/game/foundation/camp/cues/CampCueStyle.cs`
- `src/godot-game/game/foundation/camp/cues/FoundationCampCues.cs`
- `src/godot-game/game/foundation/camp/tabs/CampFoodTab.cs`
- `src/godot-game/game/foundation/camp/tabs/CampMainTab.cs`
- `src/godot-game/game/foundation/camp/tabs/CampNotice.cs`
- `src/godot-game/game/foundation/camp/tabs/CampPeopleTab.cs`
- `src/godot-game/game/foundation/camp/tabs/CampTabLayer.cs`
- `src/godot-game/game/foundation/camp/tabs/FoundationCampWindow.cs`
- `src/godot-game/game/foundation/camp/tabs/FoundationSitePanel.cs`
- `src/godot-game/game/foundation/hud/FoundationHudState.cs`
- `src/godot-game/game/foundation/hud/FoundationSpectatorPanel.cs`
- `src/godot-game/game/foundation/hud/HudPaneActions.cs`
- `src/godot-game/game/foundation/hud/HudPaneCover.cs`
- `src/godot-game/game/foundation/hud/HudPaneVitals.cs`
- `src/godot-game/game/foundation/hud/HudRunScene.cs`
- `src/godot-game/game/foundation/inventory/FoundationEquipmentProjection.cs`
- `src/godot-game/game/foundation/inventory/FoundationInventoryArt.cs`
- `src/godot-game/game/foundation/inventory/FoundationInventoryGrid.cs`
- `src/godot-game/game/foundation/inventory/FoundationInventoryInteraction.cs`
- `src/godot-game/game/foundation/inventory/FoundationInventoryWorkspace.cs`
- `src/godot-game/game/foundation/inventory/InventoryItemBand.cs`
- `src/godot-game/game/foundation/inventory/InventoryItemLabels.cs`
- `src/godot-game/game/foundation/inventory/InventoryItemTint.cs`
- `src/godot-game/game/foundation/inventory/InventoryPaneBags.cs`
- `src/godot-game/game/foundation/inventory/InventoryPaneDetails.cs`
- `src/godot-game/game/foundation/inventory/InventoryPaneFigure.cs`
- `src/godot-game/game/foundation/inventory/InventoryPaneItemButton.cs`
- `src/godot-game/game/foundation/inventory/InventoryPaneLayout.cs`
- `src/godot-game/game/foundation/inventory/InventoryPaneMenu.cs`
- `src/godot-game/game/foundation/inventory/InventoryPaneNearby.cs`
- `src/godot-game/game/foundation/inventory/InventoryPanePointer.cs`
- `src/godot-game/game/foundation/inventory/InventoryPanePopup.cs`
- `src/godot-game/game/foundation/inventory/InventoryPaneScreen.cs`
- `src/godot-game/game/foundation/inventory/InventoryPaneScroll.cs`
- `src/godot-game/game/foundation/inventory/InventoryPaneStash.cs`
- `src/godot-game/game/foundation/inventory/InventoryPaneStorage.cs`
- `src/godot-game/game/foundation/inventory/InventoryPaneTarget.cs`
- `src/godot-game/game/foundation/inventory/InventoryPaneTiles.cs`
- `src/godot-game/game/foundation/inventory/InventoryScreenFrames.cs`
- `src/godot-game/game/foundation/rig/RigActor.cs`
- `src/godot-game/game/foundation/style/StyleDecor.cs`
- `src/godot-game/game/foundation/style/StylePainter.cs`
- `src/godot-game/game/foundation/style/StylePalette.cs`
- `src/godot-game/game/foundation/style/StyleTheme.cs`
- `src/godot-game/tests/scenarios/camp-drivers.test.cjs`
- `src/godot-game/tests/scenarios/camp-solo.cjs`
- `src/godot-game/tests/scenarios/survivors-drivers.test.cjs`
- `src/godot-game/tests/scenarios/survivors-packaged.cjs`
- `src/godot-game/tests/scenarios/survivors-rendered.cjs`
- `src/godot-game/tests/scenarios/survivors-solo.cjs`
- `src/godot-game/tests/verification/CampInteractionTests.cs`
- `src/godot-game/tests/verification/CampWorldCueTests.cs`
- `src/godot-game/tests/verification/InventoryItemLabelsTests.cs`
- `src/godot-game/tests/verification/InventoryScreenFramesTests.cs`
- `src/godot-game/tests/verification/KingdomZombies.Verification.Tests.csproj`
- `src/godot-game/tests/verification/SurvivorsAppearanceTests.cs`
- `src/godot-game/tests/verification/SurvivorsExternalInteractionTests.cs`
- `src/godot-game/tests/verification/SurvivorsInventoryInteractionTests.cs`
- `src/godot-game/tests/verification/SurvivorsUiStateTests.cs`
- `src/godot-game/tools/README.md`
- `src/godot-game/tools/game-tests/basic.cjs`
- `src/godot-game/tools/game-tests/catalog.json`
- `src/godot-game/tools/game-tests/catalog.test.cjs`
- `src/godot-game/tools/gameplay-checks/rendered.cjs`
- `src/godot-game/tools/gameplay-checks/runner-fixture.cjs`
- `src/godot-game/tools/interface-art/docs/README.md`
- `src/godot-game/tools/interface-art/generate.cjs`
- `src/godot-game/tools/interface-art/generate.test.cjs`

### Files of pass 6

- `src/godot-game/game/foundation/camp/tabs/CampTabLayer.cs`
- `src/godot-game/game/foundation/camp/tabs/FoundationSitePanel.cs`
- `src/godot-game/game/foundation/inventory/FoundationInventoryWorkspace.cs`
- `src/godot-game/game/foundation/inventory/InventoryPaneMenu.cs`
- `src/godot-game/game/foundation/inventory/InventoryPaneNearby.cs`
- `src/godot-game/game/foundation/inventory/InventoryPaneScreen.cs`
- `src/godot-game/game/foundation/style/StyleDecor.cs`
- `src/godot-game/game/foundation/style/StylePainter.cs`
- `src/godot-game/game/foundation/style/StyleTheme.cs`
- `src/godot-game/tests/scenarios/survivors-drivers.test.cjs`

### Files of pass 5

- `.planning/STATE.md`
- `.planning/phases/06-survivors-inventory-and-combat/06-SCENARIOS.md`
- `.planning/phases/06-survivors-inventory-and-combat/06-UI-SPEC.md`
- `.planning/phases/07-camp-economy-and-development/07-SCENARIOS.md`
- `.planning/phases/07-camp-economy-and-development/07-UI-SPEC.md`
- `.planning/quick/261222-q4v-living-characters/261222-q4v-PLAN.md`
- `.planning/quick/261222-q4v-living-characters/261222-q4v-SUMMARY.md`

### Files of pass 4

- `.planning/ROADMAP.md`
- `.planning/phases/06-survivors-inventory-and-combat/06-SCENARIOS.md`
- `.planning/phases/06-survivors-inventory-and-combat/06-UI-SPEC.md`
- `.planning/phases/07-camp-economy-and-development/07-SCENARIOS.md`
- `.planning/phases/07-camp-economy-and-development/07-UI-SPEC.md`
- `specs/0.1/assets-and-resources.md`
- `specs/0.1/initial-spec.md`
- `src/godot-game/game/assets/characters/rig/ch01.tscn`
- `src/godot-game/game/content/pack-index.json`
- `src/godot-game/game/foundation/FoundationInput.cs`
- `src/godot-game/game/foundation/FoundationRoot.cs`
- `src/godot-game/game/foundation/RootScene.cs`
- `src/godot-game/game/foundation/camp/tabs/FoundationCampWindow.cs`
- `src/godot-game/game/foundation/hud/FoundationHud.cs`
- `src/godot-game/game/foundation/hud/FoundationSpectatorPanel.cs`
- `src/godot-game/game/foundation/hud/HudPaneActions.cs`
- `src/godot-game/game/foundation/hud/HudPaneCover.cs`
- `src/godot-game/game/foundation/hud/HudRunScene.cs`
- `src/godot-game/game/foundation/inventory/BagOpening.cs`
- `src/godot-game/game/foundation/inventory/BagPhase.cs`
- `src/godot-game/game/foundation/inventory/FoundationBagWorkspace.cs`
- `src/godot-game/game/foundation/inventory/FoundationEquipmentProjection.cs`
- `src/godot-game/game/foundation/inventory/FoundationInventoryWorkspace.cs`
- `src/godot-game/game/foundation/inventory/InventoryPaneFigure.cs`
- `src/godot-game/game/foundation/inventory/InventoryPanePopup.cs`
- `src/godot-game/game/foundation/inventory/InventoryPaneScreen.cs`
- `src/godot-game/game/foundation/inventory/InventoryPaneScroll.cs`
- `src/godot-game/game/foundation/menu/FoundationRunMenu.cs`
- `src/godot-game/game/foundation/menu/RunMenuModel.cs`
- `src/godot-game/game/foundation/menu/RunMenuPanel.cs`
- `src/godot-game/game/foundation/rig/RigActor.cs`
- `src/godot-game/game/foundation/rig/RigLayers.cs`
- `src/godot-game/game/foundation/rig/RigLibrary.cs`
- `src/godot-game/game/foundation/world/FoundationWorldInput.cs`
- `src/godot-game/tests/scenarios/camp-drivers.test.cjs`
- `src/godot-game/tests/scenarios/camp-solo.cjs`
- `src/godot-game/tests/scenarios/survivors-drivers.test.cjs`
- `src/godot-game/tests/scenarios/survivors-packaged.cjs`
- `src/godot-game/tests/scenarios/survivors-rendered.cjs`
- `src/godot-game/tests/scenarios/survivors-solo.cjs`
- `src/godot-game/tests/verification/InventoryTargetLabelsTests.cs`
- `src/godot-game/tests/verification/KingdomZombies.Verification.Tests.csproj`
- `src/godot-game/tests/verification/SurvivorsUiStateTests.cs`
- `src/godot-game/tools/README.md`
- `src/godot-game/tools/game-tests/basic.cjs`
- `src/godot-game/tools/game-tests/catalog.json`
- `src/godot-game/tools/game-tests/catalog.test.cjs`
- `src/godot-game/tools/gameplay-checks/rendered.cjs`
- `src/godot-game/tools/gameplay-checks/runner-fixture.cjs`

### Files of pass 3

- `.planning/phases/06-survivors-inventory-and-combat/06-UI-SPEC.md`
- `.planning/phases/07-camp-economy-and-development/07-UI-SPEC.md`
- `specs/0.1/initial-spec.md`
- `src/godot-game/game/foundation/camp/FoundationCampLayout.cs`
- `src/godot-game/game/foundation/camp/tabs/CampPeopleTab.cs`
- `src/godot-game/game/foundation/inventory/InventoryPaneBags.cs`
- `src/godot-game/game/foundation/inventory/InventoryPaneNearby.cs`
- `src/godot-game/game/foundation/inventory/InventoryPaneScreen.cs`
- `src/godot-game/game/foundation/inventory/InventoryPaneTarget.cs`
- `src/godot-game/game/foundation/inventory/InventoryTargetLabels.cs`
- `src/godot-game/game/foundation/style/StyleDecor.cs`
- `src/godot-game/game/foundation/style/StylePainter.cs`
- `src/godot-game/game/foundation/style/StyleTheme.cs`
- `src/godot-game/tests/scenarios/camp-drivers.test.cjs`
- `src/godot-game/tests/scenarios/camp-solo.cjs`
- `src/godot-game/tests/scenarios/survivors-drivers.test.cjs`
- `src/godot-game/tests/scenarios/survivors-rendered.cjs`
- `src/godot-game/tests/scenarios/survivors-solo.cjs`
- `src/godot-game/tests/verification/InventoryTargetLabelsTests.cs`

### After pass 3

WR-04 is fixed in `7e10670b`: the test row now has the number 70 for `survivor-07`. With the `People` lookup broken on purpose the
test fails ("Survivor 7" instead of "Survivor 70"), with the lookup restored 6 of 6 pass. This commit has no verdict of its
own yet; the review of the merged commit covers it.

### After pass 4

WR-05 is fixed in `a2ddb6b6` (documents only): both notes now name the rules that 17.5 replaces. The two `Check=repository` tests
pass. The commit that goes into the final window run still needs a verdict of its own.
