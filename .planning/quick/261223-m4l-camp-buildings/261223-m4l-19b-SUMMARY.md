---
phase: 261223-m4l-camp-buildings
plan: 19b
subsystem: camp-client
status: complete
tags: [people-tab, job-change, workshop-bench, bell, alarm-sign, hud, wire]
requires: [261223-m4l-14, 261223-m4l-15b, 261223-m4l-18, 261223-m4l-19]
provides:
  - "camp-role request with the member From; status word JobChanged (last in both lists)"
  - "CampWindowRequests.Accepted(kind): the last accepted request of a kind, apart from the notice"
  - "Works row member StashWood (thirteenth, last); CampWorksRow.StashWood; CampBenchView.StashWood"
  - "HudPaneAlarm: the lasting alarm sign, node AlarmSign"
affects: [rows 20, 21, 22, 24 to 33, 35, 38, the merge with Phase 8]
decisions:
  - "The refusal text is 'The job of {name} changed a moment ago.', because a person that another player made unemployed was not given another job."
  - "The guard of the job list ends after 10 seconds at the latest; the host check protects the money in any case."
  - "The bench says 'Waiting for wood' only while the master stands at it, because the last wood of the stash can be in his hands."
  - "A ring during an alarm is counted as done on the client; the host still answers AlarmActive."
  - "Point 7 changes nothing: no player can ever see the tooltip of a HUD hand tile."
metrics:
  tasks: 7 of 7 (one of them ends without a change)
  commits: 9
  plan_head_before: d7dd7b62
  plan_head_after: 55052a2f
  completed: 2026-12-24
---

# Quick task 261223-m4l, row 19b: client fixes after review D1

All seven points are done. Six changed code. Point 7 has a real reason against the change. Nothing was run in the game and no test was run: the proof is the strict build, the static checks and reading.

## Commits

| Hash | Subject |
| --- | --- |
| `7a149187` | Add the texts for a changed job and the wood in the stash |
| `fa421ce5` | Rebind the content index after the texts of the job answer and the stash wood |
| `33c19ba1` | Refuse a job change when the person has another job by now (point 1) |
| `51bdba43` | Keep the job list closed until the accepted change is in the world (point 2) |
| `8e1041ea` | Drop the out of reach reason of the job list (point 3) |
| `8956aacf` | Show the wood of the stash at the workshop bench (point 4) |
| `bca1128d` | Count a ring during an alarm as done (point 5) |
| `f64f33e0` | Show every player a steady sign while the camp alarm is on (point 6) |
| `55052a2f` | Keep the three counts of the bench in one line (found by the review of the row) |

## The seven points

### 1. D1-01 / U-28: the job request names the job the player saw

- **Wrong:** the request had the person, the new job and the price. A press on an old picture moved a person that another player had just hired, and the money was gone.
- **Changed:** the request has the member `From`. `CampEconomyActions.TargetStatus` compares it with the job of now. Another job answers the new word `JobChanged`. Both client builders send it: plus sends `unassigned`, minus sends the id of the row, the old detail path sends the job of the person (`CampRosterDetail.Role`).
- **One rule, and what it covers:** the order in the handler is: a broken request, reach, unknown job, gone or dead, hostile, controlled, **the job changed**, same job, full, price. The payment comes after all of them.

| Case | Answer | Money |
| --- | --- | --- |
| plus or minus on a person that has another job by now | `JobChanged` | not touched |
| the person died or left the camp | `SurvivorGone` | not touched |
| a player took control | `Controlled` | not touched |
| the same request number again | the stored answer, replayed | not touched again |
| no `From`, a second `From`, an empty or too long `From` | `InvalidAction` | not touched |
| a forged `From` that is not the job of now | `JobChanged` | not touched |
| a forged `From` that is the job of now | the normal rules and the normal price | as a normal press |

- **Text:** "Job change not completed: The job of Survivor 9 changed a moment ago. No money was spent." The decision says "was just given another job". That is false after a minus of another player, so the row says that the job changed.
- **How I know:** the status is returned before `RunCampPayment.Charge` is called, and `RoleTerms` makes no candidate. The host list and the client list have the same 25 words in the same order (script).

### 2. D1-02 / U-27: the guard against a second quick press

- **Wrong:** the guard read the answer on the screen. Each press and each selection calls `Dismiss` first, so the guard was gone at the moment it was needed.
- **Changed:** `CampWindowRequests` keeps the last accepted request of each kind (`Accepted(kind)`). `Dismiss` does not touch it. `CampPeopleTab` gives it to `FoundationCampRoster.Build` (new optional parameter `changed`), and `CampJobBoard` reads only this.
- **It cannot lock the list for ever:**

| Case | What releases the list |
| --- | --- |
| accepted, the world shows the new job | the job of the person |
| accepted, another player changed the person again | a `JobAssigned` event of the person after the request |
| accepted, then the person died or left | the person is not in the People rows |
| accepted, the world never shows it | 10 seconds (`ChangeWaitMilliseconds`) |
| refused | a refusal is never kept as accepted; the request in flight ends with the answer |
| the answer is lost | answers come in order on a reliable link; the next camp answer ends the request, and a closed window, a new control epoch or a lost connection clears it |

- The row that changes now also keeps its "Changing job" line until the world is there; before, it fell back to the price while the buttons were still off.

### 3. D1-03: the dead branch

- **Wrong:** `CampJobBoard` had an "out of reach" reason for plus and minus. `CampPeopleTab.UpdatePeople` builds the view only for a player at the main building, and the host sends no such row.
- **Changed:** `Inputs.Away` and its two uses are gone. Should such a row ever come, the button is off with "Camp unavailable".
- **Unused text ids:** none. `camp.access.main` is still used by a refused answer, the recruit button, the bell and the window.

### 4. U-30: the wood of the stash

- **Wrong:** the bench said "Waiting for wood" also while the stash was full of wood and the master walked.
- **Changed on the host:** the Works row of a workshop has `StashWood`, the thirteenth and last member. It is the count that `CraftDuty` uses. It is null on every other kind.
- **Changed on the client:** `CampWorksProtocol` (null or a whole number from 0), `CampWorksReader` (a value on another kind of building drops the row), `CampWorksRow`, the bench label `BenchStash` ("Wood in the stash 12").
- **Unknown is not 0:** without the number the label is hidden and the bench does not claim that wood is missing. Without the Works row there is no bench at all, as before.
- **"Waiting for wood"** needs all three: too little wood on the bench for the first product, 0 in the stash, and a master that stands at the bench. The third is there because the master takes the last wood out of the stash and carries it for some seconds.
- Works is public, so every player gets the number, also away from the stash. That is what U-30 asks for.

### 5. U-30: a ring during an alarm

- **Changed:** one place, `CampWindowOutcome.Accepted`: a `camp-bell` request with the answer `AlarmActive` counts as done. The sound, the notice and the bell block all read this property, and host and guest both make this object. The bell shows "Alarm is on" also while the world of a guest is late.
- The host still answers `AlarmActive` and changes nothing. No other request can get this answer.

### 6. The lasting alarm sign

- **Built:** `hud/HudPaneAlarm.cs`, node `AlarmSign`: a small dark box, "! Alarm is on" in the warning colour, 22 px high and about 110 px wide. It uses the row `camp.bell.on`. It never blinks and takes no mouse.
- **When:** only the `Alarm` flag of the public world decides, each frame. A joiner sees it with the first world. A dead player and a spectator see it too. It is hidden while a guest waits for the host.
- **Where:** at (24, 113), below the health and stamina bars and the notice line (ends at 112) and above the area of the camp cues (starts at 136). The health, the clock (x 636), the prompt (x 636) and the hand tiles (y 648) are far away.
- **In the inventory and the camp window:** at (318, 690), below the key hints, above the backdrop. So it is there on every screen of the run.

### 7. HUD hand tile tooltip: no change

- The tiles are made by `HudRunScene.Fill` with `MouseFilter = Ignore`. Godot shows no tooltip for such a control, so no player has ever seen the text.
- A tile that takes the mouse would swallow the strike of a player who aims at that corner: the whole screen below is the `WorldInput` surface. With a bow the system pointer is hidden. While the inventory or the camp window is open, the row is hidden.
- A Damage or Armor line there would be text that nobody can read. The same line is in the inventory, one key press away.

## Points judged wrong

None of the review points is wrong. Point 7 is no fault, for the reason above. The wording that U-28 gives was changed, see point 1.

## Text counts

638 text rows, 266 camp rows, 284 required ids (before: 636, 264, 282). New: `camp.workshop.stash-wood` and `camp.people.job-changed`. No row was removed or reworded.

## For rows 20, 21 and 22

- No name that these rows use was renamed. `Board`, `Rows`, `Result`, `Job(view, row, plus)`, `Select`, `SelectRow`, `Track`, `Dismiss` are as they were.
- **Row 20:** drop the reason "out of reach" of plus and minus from `PeoplePick_PlusDeadEnds_SayWhyInOrder` (six reasons now) and `PeoplePick_MinusDeadEnds_SayWhyInOrder` (three now), and the part of `PeopleAway_...` and of O-1 that builds such a scope by hand. The refused answer `OutOfReach` and the recruit reason stay.
- **Row 20:** the request has four members: `Survivor`, `From`, `Role`, `Price`. The fixture `Works(...)` needs the member `StashWood` in each row: a number for a workshop, null for the others.
- **Row 20:** a test of the guard gives `changed:` to `Build`. Without it the shown answer counts, but only for 10 seconds after `At`.
- **Row 21:** `CampPeopleTab.UpdatePeople` must keep `changed: _model.Requests.Accepted(kind: Roster.RoleKind)`. When the old detail goes, `CampRosterDetail.Role` goes with it. No text id became unused here.
- **Row 21:** the old detail buttons still look only at the request in flight, not at the guard. The host refuses the second press, so it costs nothing. They go in row 21.
- **Row 22:** hand-made Works rows need `StashWood`. A sample for the bench that waits for wood needs `StashWood` 0, a Ground value and a master in the Actors rows within 3000 of the site.

## Tests and scenarios that now state an old fact

Changed in this row, only so that they still build the request that they mean: `CampRoleChangeTests`, `CampRolesTests`, `CampCoherenceTests`, `CampConvergenceTests`, `CampSeamTests`, `CampTabTests`, `camp-headless.cjs`, `camp-headless-lan.cjs`. The loser of the job race is now `JobChanged` in `CampConvergenceTests` and in race 3 of `camp-headless-lan.cjs`. None of them was run.

Still open for their rows:

- `CampRoleChangeTests.RoleChange_MalformedOrStaleTerms_ChangeNothing` has no case for a missing, doubled, empty or wrong `From`.
- `InventoryScreenFramesTests` lists the frames by hand and does not know `AlarmSign`. The sign ends at 712, below the bottom row (702), so it does not belong into the test that wants everything inside that row.
- `survivors-rendered.cjs`: `textLayers`, `bandsKept` and `noticesKept` do not know the node `AlarmSign`. `FoundationDrawObserver` reports it now.
- `camp-solo.cjs` and `camp-headless.cjs` press the old detail buttons; that is known since row 19.
- The master plan says that a second ring is refused with `AlarmActive`. The host still does it; a player no longer notices a refusal.

## Facts for the new pure tests of rows 28 to 30

1. **Job request:** two players, both see person X unemployed. The first plus is accepted. The second one with `From = unassigned` answers `JobChanged`, and the run is the same object as before. The same for two minus presses. `From` equal to the job of now and `Role` equal too answers `NotEligible`. A dead person with a wrong `From` answers `SurvivorGone`, a controlled one `Controlled`. A replay returns the first answer with replayed true.
2. **Guard:** after an accepted change `Dismiss` leaves `Accepted("camp-role")`, `Clear` removes it, a refusal does not replace it, a recruit does not replace it. The board is closed with `changed` and an old world, also with `result: null`; it opens in each of the four ways of the table in point 2, and exactly at 10,000 ms.
3. **Dead branch:** no text of plus or minus is `camp.access.main` for any scope.
4. **Stash wood:** the row of a workshop has the count of the direct stash cells, not of bags in the stash; every other row has null. The protocol refuses -1, 1.5, a text and a missing member. A sawmill row with a number is dropped by the reader. Bench state with too little wood: stash 0 and the master at the bench gives `no-wood`; stash 0 and the master away gives `away`; stash 1 gives `away`; stash null gives `away` and no label.
5. **Bell:** `Accepted` is true for `camp-bell` with `AlarmActive`, false for `camp-role` with `AlarmActive`, false for `camp-bell` with `OutOfReach`. `CampBellLines.Build` with such an answer and a world without the flag shows "Alarm is on".
6. **Sign:** `HudPaneAlarm.On` is true only for a flag that is true; null, a world without Works and a malformed row give false and no exception. `InventoryScreenFrames.AlarmSign` is (318, 690, 632, 22) at 1280 x 720 and touches neither `KeyHints`, `Clock` nor a quick slot.

## Sentences for section 17.9

- A request to change a job names the job in which the player saw the person. When the person has another job by then, the host refuses the request, takes no money and says that the job changed a moment ago.
- No plus or minus works until the player's world shows the last accepted job change, for at most ten seconds.
- The panel of the workshop shows the wood in the stash beside the wood in the workshop. It says that it waits for wood only when both lack it and the master stands at the bench.
- A ring during an alarm changes nothing and is no refusal.
- While the alarm is on, every player sees a small steady sign "Alarm is on" on every screen of the run, also without a survivor.

## For the merge with Phase 8

- `HudRunScene.cs` now has 20 methods, which is the limit, and Phase 8 adds `Spectate`. After the merge delete `HudRunScene.Prepare` and let `HudPaneAlarm.Build` read `RunArt?.Theme`: Phase 8 builds the HUD also for a player without a survivor. Keep `Visible = false` of the new panel; Phase 8 sets it to true itself.
- `FoundationHud.cs`: this row adds the field `_alarm` and one call after `_scene.Observe`; Phase 8 changes only the hint text.
- `HudPaneCover.cs`: `CoverLayer` is internal now and `AlarmPlace` is new; Phase 8 changes `UpdateCover`. The sign keeps clear of the clock plate of several lines, which Phase 8 lifts in the bottom row.
- `FoundationDrawObserver.cs`: both change the same list of layers. Keep all names, also `AlarmSign`.
- `CampActionStatus.cs` and the `Statuses` of `FoundationCampProtocol.cs`: Phase 8 appends its words too. Keep the words of both in the same order in both files.
- `text-data.cjs`, `en.json`, `expanded.json` and the packs: merge the source, author again, close the chain, never merge generated files by hand.

## Deviations

- The commit trailer names Claude Opus 5.6, as the session settings ask, not the model in the brief.
- The two text rows are in one commit before the points, with the rebind commit after it, because one closed chain for both is less risk than two.
- The bench state asks where the master stands. The brief asked only for the stash count, but with the count alone the line is false while the master carries the last wood.
- The sign also shows inside the inventory and the camp window. The brief asked for it outside the camp window at least.
- Points 5 and 6 were built together, points 3 and 4 too; each has its own commit.

## Checks run, with result

| Check | Result |
| --- | --- |
| `node --check` of `text-data.cjs`, `camp-headless.cjs`, `camp-headless-lan.cjs` | no output, exit 0 |
| `text-data.cjs --author`, `--author-documentation`, `--author-compat` | exit 0 each |
| `row06-pins.cjs . packs`, then `. catalog --write` | three `unchanged` lines; `delivery textPackBinding 3e36c0b4 -> b088839d` |
| `asset-bindings.cjs --check`, on the last commit | `PASS asset-bindings valid=180` |
| `row06-proof.cjs text ids count packs support stale` | `ROW 06 PROOF PASSED` |
| `row06-proof.cjs stale --base d7dd7b62`, on the last commit | `stale pins: none`, passed |
| `row18-check.cjs 1`, `2`, `3` | the three `ok` lines |
| `row18-fit.cjs .` with a new line for the three counts | first failed with 402 of 400 px, fixed, then `ROW 18 FIT PASSED` |
| `row19b-lists.cjs`: status words and Works members of host and client | 25 and 25, 13 and 13, same order |
| `basic.strict-build` after point 1, point 2, points 3 and 4, points 5 and 6, and on the final code | `PASS 1/1 objective checks` each |

Two builds failed on the way: one line of 159 characters in point 4, and a type with 21 methods and one line of 121 characters in point 6. Both were fixed before the commit. The helper scripts are in `.local/temp/261223-m4l` and are not committed.

## What the review of the row found

- The three counts of the bench were two pixels too wide beside the scroll bar, with a full queue and three digits of wood. The gap is 8 px now. With 1000 wood or more the word "Full" is cut; the detail line still says that the queue is full.
- The first version of point 6 moved large parts of `HudRunScene`, a file of Phase 8. The sign now hangs on `FoundationHud`, and `HudRunScene` has 12 new lines.
- The first version of the bench state was false while the master carried the last wood (see Deviations).

## What was NOT verified

- No test and no scenario was run, also not the ones whose request was changed.
- Nobody has seen the sign, the bench line or the refusal in the game. For rows 35 and 38: the sign over bright snow or sky and at night, with the camp notice above it, in the inventory with a dragged item, and for a dead player; the bench with a full queue; two players that press plus at the same moment.
- The width of the sign is a sum of font widths. The box takes the real width of its text.

## Sizes (lines / methods)

`CampEconomyActions` 390/19, `CampWorksRows` 141/6, `CampJobBoard` 454/16, `FoundationCampRoster` 458/14, `CampRosterWording` 348/19, `CampWindowRequests` 107/7, `CampWindowOutcome` 27, `CampBellLines` 98/5, `CampBenchLines` 394, `CampWorksProtocol` 144/8, `CampWorksReader` 204/13, `FoundationCampProtocol` 350/20, `FoundationCampSites` 458/19, `CampPeopleTab` 494/19, `CampWorkshopPanel` 255/19, `FoundationHud` 84/5, `HudRunScene` 335/20, `HudPaneCover` 281/13, `HudPaneAlarm` 111/6, `InventoryScreenFrames` 170/7.
