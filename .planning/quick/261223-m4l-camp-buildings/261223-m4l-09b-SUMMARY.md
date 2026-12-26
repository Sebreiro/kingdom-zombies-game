---
phase: 261223-m4l-camp-buildings
plan: 09b
subsystem: core-camp-people
tags: [review-A, tool-in-hand, hand-pair, jobs-reader, work-words, client-reach, stale-return, own-job-quote]

requires:
  - "Rows 01 to 09 (review A read them); head 05b35778"
provides:
  - "M-1, m-4: a tool fetch that always ends; CampEquipmentTransfers.Fetch (one equipment visit, also used as a trial)"
  - "RunCampEquipment.StashSupplies(bundle, definitions, survivor, cargo, missing): stock and, at the stash, a trial visit"
  - "m-1: JobWork (the 13 work words in one place); CampJobsReader refuses roles.<id>.work and roles.<id>.price"
  - "m-2: the client reach of a building site from buildings.json; CampArtModel.LocalReach from inventory.json npcUnits"
  - "m-3: BuildDuty.Act ends a Returning record that no duty owns (a duty owns it; the restore check is unchanged)"
  - "The camp-role row of a survivor's own job carries the real price of the job; status unchanged"
affects: [row 10, rows 11 to 15 (work words, Returning), row 19 (job list price), rows 24 to 27 (stale tests), rows 28 to 30 (new tests), Phase 8 merge]

actuals:
  tokens: 7457
  tasks: 3
  commits: 5
plan_head_before: 05b35778232cc16ce0099cf41bfb77b0201edb24
plan_head_after: cd51bfb755aa7d29c0372f77fcab4e62eb9a9d1d

key-files:
  created:
    - src/godot-game/core/camp/definitions/JobWork.cs
  modified:
    - src/godot-game/core/camp/RunCampEquipment.cs
    - src/godot-game/core/camp/CampEquipmentTransfers.cs
    - src/godot-game/core/camp/duty/UpkeepDuty.cs
    - src/godot-game/core/camp/duty/RoleDuty.cs
    - src/godot-game/core/camp/duty/BuildDuty.cs
    - src/godot-game/core/camp/definitions/CampJobsReader.cs
    - src/godot-game/core/camp/RunCampPolicy.cs
    - src/godot-game/core/camp/RunCampSafety.cs
    - src/godot-game/core/camp/actions/CampJobLimits.cs
    - src/godot-game/core/camp/actions/CampEconomyActions.cs
    - src/godot-game/game/foundation/camp/cues/CampBuildingReader.cs
    - src/godot-game/game/foundation/camp/cues/CampArtCatalog.cs
    - src/godot-game/game/foundation/camp/cues/CampArtModel.cs
    - src/godot-game/game/foundation/camp/cues/CampArtReader.cs

decisions:
  - "m-3: a duty owns the stale Returning record (BuildDuty.Act); it is not refused at restore"
  - "m-1: the reader also ties gather-food to the gatherer and hunt to the hunter, and demands price 0 for the job of a recruit"
  - "M-1: the transfer sends a bow away from the other hand for any planned item but arrows (also for a guard's weapon)"

status: complete
---

# Quick task 261223-m4l, row 09b: fixes after review A — Summary

All six points of the row are closed: the endless tool fetch (M-1) with the broken tool in the hand (m-4),
the strict jobs reader (m-1), the client reach of a building site (m-2), the restored walk home that nobody
ends (m-3), and the real price on the row of a survivor's own job. No finding was judged wrong.

Only the strict build and static checks ran. No test ran, no other `check.cjs` case, no game start.

## Commits

| Hash | Subject |
| --- | --- |
| c7c55f36 | Stop the endless tool fetch of a survivor that holds a bow |
| cccdc9d7 | Make the jobs reader strict on work words and prices |
| da6ffaae | Read the client work reach of a building site from buildings.json |
| 746e4d63 | End a restored walk home that no duty owns |
| cd51bfb7 | Quote the real price on the row of a survivor's own job |

Not pushed. Nothing under `.planning/` is committed. This summary is not committed.

## What was built, finding by finding

### M-1: the endless tool fetch (commit c7c55f36)

What was wrong (verified by reading). `ToolHand` put the tool into the first empty hand. The hand rule of the
inventory (`RunInventoryRules.ValidHandPairs`) refuses anything but arrows beside a bow. So for a worker with a
bow in one hand and the other hand empty, the planned change was refused on every step, the plan was not empty,
`Worth` was true, and the survivor started `CollectingEquipment` again and again. The same loop existed for a
guard (`MeleeHands`): a bow in one hand, one melee weapon in the stash. The review only hinted at that one.

What changed.
- `RunCampEquipment.ToolHand`: the hand is chosen by the new rank `Spare` (lowest gives way, left on a tie):
  0 broken item of the need, 1 other broken item, 2 bow, 3 empty hand, 4 arrows, 5 other usable item.
  The need is now only the required items that a hand can hold (item slot `either-logical-hand`), so a
  required item of another slot plans no hand change (open point of row 08).
- `CampEquipmentTransfers.Apply`: the new `Clash` makes the transfer follow the hand rule in both directions.
  A planned bow sends away what is not arrows (as before). Any other planned item but arrows now sends a bow
  in the other hand away. So no planned hand change is refused for the pair, for a tool and for a guard's weapon.
- `CampEquipmentTransfers.Fetch` (new): one equipment visit, `Execute` of the plan and, at the stash,
  `DepositBroken`. It returns the same instance when nothing moves. `UpkeepDuty.Equip` runs it, and the
  decisions try it first.
- `UpkeepDuty.Worth` is now "the visit would change the inventory" (trial of `Fetch`), no longer "the plan is
  not empty". A plan whose every change is refused starts nothing.
- `RunCampEquipment.StashSupplies` has a new signature and meaning: the stash has a usable item for every
  missing group and, when the survivor stands at the stash, a trial visit (`Fetch`, then
  `RunCampSupplies.TopUp` for arrows) leaves fewer groups missing. `RoleDuty.Decide` and
  `UpkeepDuty.Equipment` both read it. A survivor at the stash that could take nothing gets
  `WaitingForEquipment`, which is stable and has a reason, and does not start the same visit on every step.

How I know it holds. The decision and the action run the same pure function (`Fetch`), so a decision that says
"worth it" always moves something, and a visit that moves nothing is never started. Table of hand contents
for a worker that needs a hammer (T), at the stash. T0 is a broken hammer, W a usable weapon, W0 a broken one.

| Left, right before | Rank left, right | Left, right after | Displaced item goes to |
| --- | --- | --- | --- |
| bow, empty | 2, 3 | T, empty | bow to the stash |
| empty, bow | 3, 2 | empty, T | bow to the stash |
| arrows, bow | 4, 2 | arrows, T | bow to the stash |
| bow, arrows | 2, 4 | T, arrows | bow to the stash |
| broken bow, empty or arrows | 1, 3 or 4 | T, empty or arrows | broken bow to the stash |
| T0, empty | 0, 3 | T, empty | T0 to the stash |
| empty, T0 | 3, 0 | empty, T | T0 to the stash |
| T0, T0' | 0, 0 | T, empty | both to the stash (the second by `DepositBroken`) |
| T0, bow | 0, 2 | T, empty | T0 and the bow (`Clash`) to the stash |
| W0, bow | 1, 2 | T, empty | W0 and the bow to the stash |
| W0, empty | 1, 3 | T, empty | W0 to the stash |
| W0, W | 1, 5 | T, W | W0 to the stash |
| W, empty | 5, 3 | W, T | nothing |
| W, W' | 5, 5 | T, W' | W to the stash |
| W, arrows | 5, 4 | W, T | arrows to the stash |
| arrows, empty | 4, 3 | arrows, T | nothing |
| arrows, arrows' | 4, 4 | T, arrows' | arrows to the stash |
| empty, empty | 3, 3 | T, empty | nothing |
| a usable T in a hand | | unchanged | nothing is planned |

Away from the stash (the tool is in the backpack) the displaced item is stowed in carried storage. If it does
not fit, the trial moves nothing, `Worth` is false and nothing starts until the survivor stands at the stash.
There are no two-handed items, shields or pair items. Food and materials have no hand slot. A cargo item in a
hand is displaced like any other. Nothing is deleted on any path.

### m-4: the broken tool that stays in the hand (commit c7c55f36)

What was wrong: the new hammer went into the empty hand and the broken one stayed, because `Broken` listed only
items in carried storage. What changed: rank 0 of `Spare` replaces the broken tool in place, and `Broken` /
`DepositBroken` now also take broken items (Condition 0, outside the cargo) from the hands. How I know: rows
"T0, empty", "empty, T0" and "T0, T0'" of the table. `Condition` is null for items without wear, so arrows and
food are never listed.

### m-1: the jobs reader (commit cccdc9d7)

What was wrong: `CampJobsReader` accepted any text as a work word and price 0 for every job, while the code
decides by the words.

What changed.
- `core/camp/definitions/JobWork.cs` (new): the 13 work words as constants and `JobWork.Words`. The four places
  that decide by a word now name it only through `JobWork`: `RunCampPolicy.Duties`, `BuildDuty.Idles`,
  `RunCampSafety.IsCivilian`, `CampJobLimits`. No literal work word is left in `core` or `game` C# code (grep).
- `CampJobsReader.RequireDuties` and `Holders` (new, private). For every job: each word is a `JobWork` word and
  stands once; a deciding word is held by exactly its jobs (`construction`, `repair`, `clearing`: the job of
  `work.workerRole`; `gather-food`: gatherer; `hunt`: hunter; `defend`: the two guard jobs; `saw-wood`:
  lumberjack; `craft`: workshop master); the worker job and the job of a recruit hold `idle-hauling`; the price
  is 0 for the job of a recruit and above 0 for every other job. The refusal names the job and the key:
  `roles.<id>.work`, `roles.<id>.price`.

One step further than the finding: `gather-food` and `hunt` are tied too (they open a duty), and price 0 is
required for the job of a recruit, not only allowed.

How I know: a node script replayed the same rules on the present `jobs.json`: no refusal. The reader has 12
methods and 305 lines.

### m-2: the client reach of a building site (commit da6ffaae)

What was wrong: the client used the constant 3 u for work at a barracks, workshop or sawmill site; the host
reads `interactionRadius` of `buildings.json`.

What changed. `CampBuildingReader.Parse` reads the `sites` rows of `buildings.json` (`Reaches`: the id, the
radius as a whole number from 1 to 1000 as on the host, times 1000; a site twice is refused) and adds them to
`model.StructureReaches` after all checks; a site id that the model already has a reach for is refused.
`CampArtModel.LocalReach` (new) is read from `inventory.json` `ranges.npcUnits` in `CampArtReader.ReadInventory`,
and `CampArtCatalog.StructureReach` falls back to it, like the host falls back to its local range
(`RunCampSites.ReachSubunits`). `CampArtCatalog` got no new method (20).

What is left: the constant `CampArtCatalog.ReachSubunits` is still the default of the main and local reach of a
catalog that was parsed without `inventory.json` (only tests do that) and of a plant that the map does not
author. The game always passes `inventory.json`.

How I know: the present content gives the same numbers as before (3 u for the three sites, local range 3 u), so
nothing changes on screen; the ids do not clash with the 16 walls and towers of `map-sites.json` (node script).

### m-3: the restored walk home that nobody ends (commit 746e4d63)

What was wrong (verified): a Returning record is ended by `BuildDuty.Decide` for the worker job, by
`BuildDuty.Fireside` for a job with `idle-hauling`, and by `RoleDuty` while a job change is marked. For another
job without a mark nobody ended it. The game never writes this state: the only writers of Returning are
`BuildDuty.Home` (called by the two owners) and `RoleDuty.CargoFirst` (marked), the only role change is
`ChangeRole` (always marks), and `RoleDuty.Settle` makes the record Idle in the same call that clears the mark.

What I chose: **a duty owns it.** `BuildDuty.Act`, which already clears a Building, Repairing or Clearing
record of a survivor that is no worker, now also makes a Returning record Idle (cargo kept, intent removed)
when the survivor is not leased, has no marked job change, is not the worker and its job has no
`idle-hauling`. The duty of the job decides in the next step. `BuildDuty` keeps 18 methods.

Why not the restore check. (1) More than ten test setups give a job by editing a captured snapshot
(`["Role"] = ...`), and `CampReservesTests.DropWalk` exists because exactly this state then walks on. A refusal
would turn every such setup that does not drop the walk into a restore error, and no test may run in this row
to find them. (2) A stale walk is harmless and is healed in one step; refusing the whole saved run for it is
the harder answer for a player. (3) A later row that gives another job a walk home would have to know the
check, or real saves would stop loading. `CampPeopleValidation` is unchanged (8 methods).

The reviewer's own second proposal (let `Fireside` do it) does not work as written: the policy calls `Fireside`
only for a job with `idle-hauling`.

### The price on the row of the own job (commit cd51bfb7)

`CampEconomyActions.RoleRow` wrote price 0 on the row of the job the survivor holds. It now writes
`role.Price` on every row. The status is unchanged.

Proof by reading.
- The refusal comes before any payment: `ChangeRole` calls `RoleTerms`; `RoleTerms` calls `TargetStatus`, which
  answers `NotEligible` for the own job; `RoleTerms` returns that status before it compares the price
  (`StaleQuote`), and `ChangeRole` returns it with no candidate before `RunCampPayment.Charge`. The price in the
  request does not matter.
- On the row, `TargetStatus` never answers `Accepted` for the own job, so the money check of `RoleRow` (now
  against `role.Price`) never applies to it.
- No caller reads price 0 as "own job". The client finds the own job by the job id
  (`FoundationCampRoster.JobRow`: `role.Id == person.Role`) and writes no price in its text. `Roster.Job`
  builds terms only for an enabled line; the own line is never enabled. `CampRosterReader` and
  `FoundationCampProtocol` accept any price from 0. `RunCampPayment` reads price 0 as "nothing to charge",
  which is the unemployed job.

## Exactly what changed in CampEconomyActions (for row 10)

Only below everything that row 10 edits. `ChangeRole`, `RoleTerms` and `TargetStatus` are untouched.
- The summary of `RoleEligibility` (about line 295): "(0 for the current role)" became three lines that say the
  row of the current role carries the price and nothing is charged (+2 lines).
- `RoleRow`: the line `int price = ... ? 0 : role.Price;` is gone; the two uses of `price` are `role.Price` (-1
  line).
The file has 375 lines (was 374) and still 19 methods. Lines above 295 did not move.

## Deviations from the row plan

1. **m-3 by a duty, not by the restore check** (the plan allowed both). Reasons above.
2. **m-1 is stricter than the plan text** in two points: `gather-food` and `hunt` are tied to their jobs, and
   the job of a recruit must cost 0. Both follow table 7.1; the present `jobs.json` passes.
3. **M-1 is wider than the review's fix**: `Clash` in the transfer, the trial in `StashSupplies` and `Worth`.
   The review's hand choice alone would have left the guard loop and every other refused plan.
4. **Three commits for task 2**, one per finding (the plan allowed it). `BuildDuty.cs` is in two of them.
5. The first strict build of task 1 failed on a line of 121 characters (SCR0007); the comment was shortened.

"Source changed during execution" never appeared. No Contract name changed: `StashSupplies` kept its name and
got new parameters; neither the master plan nor a later row plan names it. Limits hold: no file above 500
lines (the largest changed file is `UpkeepDuty.cs` with 456), no type above 20 methods, no new field.

## Checks run, with result

| Check | Tree | Result |
| --- | --- | --- |
| Strict build, run 12a5e200 | task 1, first try | FAIL: SCR0007, `RunCampEquipment.cs(97,121)` |
| Strict build, run bf48ff16-3573-4b4e-bb3f-ce8244df548d | task 1 (c7c55f36) | PASS 1/1 |
| Strict build, run b53daf0a-1527-4aa9-83e5-57f38bb2440e | tasks 1 and 2 (the tree of 746e4d63) | PASS 1/1 |
| Strict build, run 89cda074-c6c7-40f0-bf84-55ea4a312fce | the final tree (cd51bfb7) | PASS 1/1 |
| Node script: the rules of `RequireDuties` on `jobs.json` | present content | no refusal |
| Node script: `buildings.json` sites (radius whole, 1 to 1000, no id of `map-sites.json`) | present content | 3 sites, all pass |
| grep: literal work words in `core` and `game` C# | final tree | none outside `JobWork.cs` |
| Method counts (line rule of the row checks) | final tree | BuildDuty 18, RoleDuty 17, UpkeepDuty 19, RunCampPolicy 19, CampEconomyActions 19, CampJobsReader 12, CampArtCatalog 20, CampPeopleValidation 8 |
| `awk length > 120` on the changed files | final tree | none |
| `git status --short` | after the last commit | only two untracked plan files of other agents |

The commits cccdc9d7 and da6ffaae were not built alone: the build ran on the tree of 746e4d63, which holds
all three. `BuildDuty.cs` was split by hand between cccdc9d7 and 746e4d63 and compared with the built file.

## For rows 24 to 27: tests and scenarios that now state an old fact

Found by reading; no test ran.

| Place | Old fact | Now |
| --- | --- | --- |
| `CampRoleChangeTests.cs:214` | `survivor-04/hunter` row is `(0, NotEligible)` | `(15, NotEligible)`: the own row carries the price |
| `CampRoleChangeTests.cs:67` (comment), `:82` | "its row reads NotEligible at price 0" | The value still holds, because the job is `unassigned` and costs 0. The reason in the comment is old. |
| `CampTabTests.cs:583`, `:584` | client fixture rows of the own job with price 0 | Still valid client input, but no longer what the host sends (8 and 15). |
| `CampDefinitionsTests.cs:149`, `:150` | `"price": 12 -> 0` and `"price": 8 -> 0` are refused with the field `price` | Both are refused again, now by `roles.<id>.price` (contains `price`). Line 150 matches two rows (gatherer and worker), as row 08 noted. |
| `CampDefinitionsTests.cs:94`, `:112` | old jobs facts (row 08 lists them) | unchanged by this row |
| Setups that give a job by a snapshot edit and keep a Returning record (`["Role"] =` in CampOrderTests 335, CampRepairTests 339, CampRolesTests 846, CampSafetyTests 840, 1030, 1078, CampWorkerTests 87, 88, 1228, CampGatherTests 847, CampCoherenceTests 1283, CampRecruitTests 362, 382) | the record stayed Returning and the survivor walked on | After the next step the record is Idle and the job's duty decides. A test that relied on the endless walk would change; I found none that states it. |
| Any test that expects a `CollectingEquipment` record or a `DecidedAt` stamp for a plan whose every change is refused | the collection started | It no longer starts. `CampEquipmentTests` `SevereRefused(500)` checks only the armor slot and still holds. |
| Any test that expects a broken item to stay in a hand through a stash visit | it stayed | It is deposited. I found none. |

Scenario `tests/scenarios/camp-headless.cjs:756` (own job with `Price: 0`, expects `NotEligible`) still holds:
the refusal comes before the price check. No scenario reads the price of an own row.

No test file was changed in this row. `RunCampEquipment.StashSupplies` changed its signature; no test calls it.

## Facts for the new pure tests of rows 28 to 30 (one per finding at least)

- M-1: every row of the table above is a pure case for `CampEquipmentTransfers.Fetch(inventory, definitions,
  population, survivor, cargo, atStash: true)`. Second call returns the same instance (nothing left to do).
- M-1, guard: melee warrior, bow in the right hand, left empty, one club in the stash: the club ends in a hand
  and the bow in the stash; the second `Fetch` is the same instance.
- M-1, wait: at the stash, the stash has the tool but the trial moves nothing (for example a body change that
  the Severe load refuses and no hand change): `RunCampEquipment.StashSupplies` is false, `RoleDuty.Decide`
  gives `WaitingForEquipment`, `UpkeepDuty.Equipment` starts no collection.
- m-4: `Broken` lists a Condition 0 item in a hand and in storage, not one in the cargo, not worn armor.
- m-1: `RunDefinitions.Load` refuses, with the field text `roles.<id>.work`: an unknown word; a word twice;
  `construction` on the gatherer; the worker without `repair`; `defend` missing on `warrior-archer`;
  `saw-wood` on the worker; the worker or `unassigned` without `idle-hauling`. With `roles.<id>.price`: any
  job but `unassigned` at 0, and `unassigned` above 0. `JobWork.Words` has 13 distinct words.
- m-2: after `CampBuildingReader.Parse`, `catalog.StructureReach(id: "left.barracks.1", main: false)` equals
  `interactionRadius * 1000`; a changed radius in `buildings.json` changes it; radius 0, 1001, 2.5, a site
  twice and a site id of a wall are refused with `CAMP_CUE_ART`. With `npcUnits` changed in `inventory.json`,
  the reach of an unknown structure id follows it.
- m-3: restore a snapshot with a lumberjack (or gatherer, hunter, guard), record Returning, intent 1, no mark:
  after one `Step` the record is Idle and the intent is gone; cargo is kept. Not touched: the same record of a
  worker, of `unassigned`, of a marked survivor, of a leased survivor.
- Own job: the row `survivor/<own job>` has the price of the job and `NotEligible` (or `OutOfReach`,
  `Controlled`); a request for the own job with the right price answers `NotEligible` and the money is the same.

## Notes for later rows

- **Row 10.** See "Exactly what changed in CampEconomyActions". `CampWorkStop.End` does not end Returning, and
  the mark is set in the same commit, so `BuildDuty.Act` does not touch such a record (it skips a marked
  survivor). `BuildDuty.cs` changed here (368 lines, 18 methods); row 10 leaves it alone. `RoleDuty.Decide` now
  calls `RunCampEquipment.StashSupplies` (the plan of row 12 already knows it).
- **Rows 11 to 15.** Name a work word only through `JobWork` (`JobWork.SawWood`, `JobWork.Craft`, ...); the
  check of row 14 accepts `JobWork.Craft`. A new work word must be added to `JobWork.Words`, and to `Holders`
  in `CampJobsReader` if code decides by it, or `jobs.json` will not load. A row that lets another job walk
  home with a Returning record must give that job `idle-hauling`, or mark it, or extend the test in
  `BuildDuty.Act`; else the record becomes Idle after one step. Row 14 asks about a restore check of m-3:
  there is none, so nothing is to do there.
- **Row 19.** Every `camp-role` row now has the real price, so the price of a job can be read from any row of
  that job. The own job is still found by the job id, never by the price.
- **Rows 16 to 18.** `CampBuildingReader.Parse` now needs the `sites` list in the `buildings.json` bytes it
  gets (id and `interactionRadius`); a document with only `presentation` is refused.

## For the merge with Phase 8

Read with `git diff origin/dev...origin/feature/08-zombie-campaign-and-outcomes`; nothing was merged.
- Phase 8 does not touch `BuildDuty.cs`, `CampJobsReader.cs`, `CampPeopleValidation.cs`, `CampEconomyActions.cs`,
  `CampJobLimits.cs`, `CampBuildingReader.cs`, `CampArtModel.cs` or `CampArtReader.cs`.
- `RunCampPolicy.cs` (Phase 8: 41 lines) and `RunCampSafety.cs` (23 lines): this row changed only the word
  literals to `JobWork` constants (4 lines and 1 line). If Phase 8 writes `"defend"` or `"assault"` again in a
  moved line, take its line and put the constant back.
- `CampArtCatalog.cs`: Phase 8 changes lines from about 212; this row changed lines 142 to 155.
- `RoleDuty.cs`: Phase 8 edits the `Guard` call a few lines below the `StashSupplies` call of this row;
  `UpkeepDuty.cs`: Phase 8 adds about 14 lines. `RoleEssentials.cs` and `RunInventoryRules.cs`, which Phase 8
  changes, were not edited.
- The fixture `CampCombatFixture.PublishSiege` of Phase 8 sets guard jobs without a mark on a fresh session.
  There are no records yet, so `BuildDuty.Act` has nothing to end.

## Decisions for the orchestrator

1. **m-3 by a duty** (see above). If the creator wants the hard refusal too, it is one condition in
   `CampPeopleValidation.ValidateActivities` with a code like `PEOPLE_RETURN_OWNER`, but the test setups listed
   above must then drop the walk first.
2. **Proposal, not built (other rows own the files):** the same gap exists for other kinds in a saved run:
   Gathering, Delivering, Depositing or Hunting of a job without that duty and without a mark, and Fleeing or
   Retreating of a guard job (R10-1 of row 10). Row 10 ends them at the job change, so after row 10 the game
   no longer writes them, but an edited or older saved run can still hold them. Proposal for the row after 15:
   one pure table "kind, the work word that owns it" next to `CampWorkStop`, used by `End` and by one cleaner in
   the action phase, in place of the two kind lists in `BuildDuty.Act`.

## What was NOT verified

- No test ran, so every statement about tests is from reading. The list of stale tests can be incomplete.
- The game was not started: the tool fetch, the wait and the healed walk were not seen in a running game.
- The client reach was not seen in a running game; the numbers are equal to the old ones for the present content.
- The commits cccdc9d7 and da6ffaae were not built alone (see "Checks run").
- The Phase 8 notes come from reading diffs; no trial merge was made.

## Known stubs

None.

## Threat flags

None. The new reads are of files the game already reads (`buildings.json`, `inventory.json`), with strict checks.

## Self-check: PASSED

- Created file exists: `src/godot-game/core/camp/definitions/JobWork.cs`.
- The five commits are ancestors of HEAD (cd51bfb7); `git rev-list --count 05b35778..HEAD` is 5.
- `git status --short` shows no changed source file.
