---
phase: 261223-m4l-camp-buildings
plan: 15b
subsystem: core-camp-works
status: complete
completed: 2026-12-24
tags: [review-C, restore, balance, RecordOwner, FinishedRecipe, tool, foraging, WORKSHOP_BENCH, INSIDE, FORAGE_RANDOM]

requires:
  - "Rows 01 to 16; head bf84603a"
provides:
  - "A saved run loads after every valid change of a balance number of the works section and of the inside state"
  - "FinishedRecipe: a finished product keeps the number of items that were made"
  - "RecordOwner: one table from activity kind to the jobs that own it, asked before the duties"
  - "RoleEssentials.Equipped: no wood without an axe, no paid work without a hammer"
  - "Foraging at the drawn 4 to 14 u, home before dusk under load"
affects: [row 18, row 19, rows 24 to 30, specification sync row, Phase 8 merge]

key-files:
  created:
    - src/godot-game/core/camp/duty/RecordOwner.cs
    - src/godot-game/core/camp/works/FinishedRecipe.cs
    - src/godot-game/core/camp/works/FinishedRecipeData.cs
  modified:
    - src/godot-game/core/camp/CampActionPhase.cs
    - src/godot-game/core/camp/RunCampPolicy.cs
    - src/godot-game/core/camp/definitions/CampBuildingRulesReader.cs
    - src/godot-game/core/camp/duty/BuildDuty.cs
    - src/godot-game/core/camp/duty/ForageDuty.cs
    - src/godot-game/core/camp/duty/RoleEssentials.cs
    - src/godot-game/core/camp/duty/SawDuty.cs
    - src/godot-game/core/camp/duty/StoreCarry.cs
    - src/godot-game/core/camp/people/CampWorkStop.cs
    - src/godot-game/core/camp/sites/RunCampSites.cs
    - src/godot-game/core/camp/works/BenchWork.cs
    - src/godot-game/core/camp/works/CampShelter.cs
    - src/godot-game/core/camp/works/CampWorksRows.cs
    - src/godot-game/core/camp/works/ForageRandom.cs
    - src/godot-game/core/camp/works/ForageSearch.cs
    - src/godot-game/core/camp/works/RunCampWorks.cs
    - src/godot-game/core/camp/works/WorkshopBench.cs
    - src/godot-game/core/camp/works/WorkshopBenchData.cs
    - src/godot-game/core/session/SessionRevisions.cs
    - src/godot-game/core/world/RunLocomotion.cs

actuals:
  tokens: 17900
  tasks: 3
  commits: 4
plan_head_before: bf84603a
plan_head_after: 965f7abc461db2819d6e253d2fb8753d870495fe
---

# Row 15b: Fixes after review C Summary

A change of a balance number no longer makes a saved run unloadable, every activity record has an owner, nobody works
without the tool of the job, and a forager searches at the drawn distance and is home before dusk under load.

Everything below was checked by reading and by the strict build. No test and no game ran, so the behaviour in a running
game is not proven yet.

| Commit | Content |
| --- | --- |
| 6de12a0d | M1: the restore checks of the bench and of the inside state; `FinishedRecipe` |
| 16c0995c | m3: the range of the forage counter; a trip of a dead survivor |
| c3913fea | m4 and the distance |
| 965f7abc | m2 with MI-01, and m1 for the axe and the hammer |

## The findings

| Finding | What was wrong | What changed | How I know it holds (by reading) |
| --- | --- | --- | --- |
| M1 | `BenchWork.Validate`, `BenchWork.Sound` and `CampShelter.Validate` compared the save with today's numbers. Confirmed. | Both checks ask only what no configuration can give. The table below has every check and its healing. | `Sound` reads of today's definitions only whether a recipe exists. `CampShelter.Validate` asks no place, no crew and no reach. |
| M1, one step further | The number of items in a finished product was read from today's recipe, so a changed `quantity` changed goods that exist already. Section 11.2 keeps "already generated items". | `FinishedRecipe(ProductId, Quantity)` is saved. The carry and the Works row use the saved number. | `StoreCarry.Products` and `CampWorksRows.Workshop` no longer read a recipe for finished products. |
| M1, the negative rest | Work above a shorter recipe would have given time back to the next product. | `need` in `BenchWork.Worked` is never below 0. | The product is finished, `time` stays, each round takes one entry out of the queue, so the loop ends. |
| m3 | `checked(+1)` on a forged counter threw in every step. A trip of a dead survivor was accepted. Confirmed. | `ForageRandom.LastCounter` is 1 000 000 000 000. The restore refuses more. `ForageRandom.Next` starts again at 0 after it and never throws. The trip check asks `Health > 0`. | `Next` is the only place that raises the counter. The works pass drops trips of dead, unknown, hostile and controlled survivors already (`Population.Ordinary()`). |
| m2 | `Delivering` with nothing owed had no owner for five jobs; more pairs had none in a forged save. Confirmed. | `RecordOwner`, asked in `DecideOne` after the shelter hook and before `Duties`. An unowned record becomes Idle: goods kept, reservations released, no walk. | The owner table below. |
| MI-01 | A gatherer made lumberjack with food read "Carrying wood" for a step. | `CampWorkStop.End` ends `Delivering` too. The record is Idle with its goods in the commit of the job change, then `RoleDuty` makes it `Returning`. | The client reads "Carrying wood" only for `Delivering` with the job lumberjack, and that pair now appears only for wood of the store. |
| m1, axe | `SawDuty.Continue` and `Holds` never asked for the axe. Confirmed. | The inside rule asks for a usable axe for a Sawing record, so not even one step of wood is made. `Continue` ends without it, also in the evening, as `Start` did. | `CampShelter.Settle` runs at every publication, also at the release by the player. `Holds` trusts the inside mark. |
| m1, hammer | Same fault: `BuildDuty.Decide` went on with Building, Returning and Hauling records without a hammer. | A worker without a usable hammer gets no task and goes home, where `RoleDuty` and the equipment rule find one. `RunCampSites.Contributors` does not count it. The order keeps its progress. | Both places ask `RoleEssentials.Equipped`. |
| m1, bow | No fault. | Nothing. | `HuntDuty` asks for a usable bow before it hunts and `RunCombat.Prepare` refuses a shot without one. Collecting meat needs none. The gatherer and the master have no tool. |
| m4 | The daylight rule used the plain walk speed. Confirmed. | The way out is counted with the load of now, the way home with the heaviest possible find on top, and one second is spare for the steps between walk and search. `RunLocomotion.Speed` is the one load curve. | Example of the review (28 kg, 20 u inside, spot at 14 u): out 14.9 s at 2.28 u/s, search 20 s, home 6.7 s at 2.1 u/s (2 kg wood more), spare 1 s: the trip needs 42.6 s of daylight, not 36. |
| Distance | The definitions and 17.9 say that the search spot is 4 to 14 u outside. The gatherer stopped 2 u before it. The code was wrong. | It walks to the spot and stops less than one step before it. Once it searches it may go on anywhere within 2 u, so different step lengths cannot make it walk to and fro. | `ForageDuty.Foraging` and `Stride`. With a step of 50 ms the error is at most 0.15 u. With steps above 0.67 s the old 2 u apply. |

No finding was wrong. Two of the proposed fixes were changed: the axe is asked by the inside rule and not in `Holds`,
and there is no settle at the load itself, because the client accepts the first frame as it is and the next publication
settles.

## Restore checks of the works section and of the inside state

"Refused" means that no configuration can give it. "Healed" means that it only disagrees with today's numbers.

| Check | Kind | Rule |
| --- | --- | --- |
| Alarm: ring and quiet time inside the run | refused, `WORKS_ALARM` | no number of today in it |
| Borrowers: valid, ascending, living, not hostile | refused, `WORKS_BORROWER` | no number of today in it |
| Sawmill store: site is a sawmill, order, wood 0 to 10 000, work 0 to below the longest duration, no empty row | refused, `SAWMILL_STORE` | unchanged |
| Wood above the store of the sawmill | healed (already) | the wood stays, the saw waits |
| Work above a shorter time of one wood | healed (already) | it gives one wood, never more |
| Bench: site is a workshop, order, no empty row, no negative number, wood and products at most 10 000 | refused, `WORKSHOP_BENCH` | |
| Queue entry or finished product without a recipe | refused, `WORKSHOP_BENCH` | missing content (11.2) |
| Finished product with 0, a negative number or more than 10 000 items | refused, `WORKSHOP_BENCH` | new |
| Queue longer than 32, the longest that a configuration may give | refused, `WORKSHOP_BENCH` | |
| Queue longer than today's limit | healed | all entries stay and are made; a click gets `QueueFull` until the queue is below the limit |
| Bench wood above today's wood store | healed | the wood stays, no more is fetched, the work goes on |
| Finished products above today's product store | healed | they stay, the work waits, the master carries them away at once |
| Work without a queue, below 0, or not below the longest duration | refused, `WORKSHOP_BENCH` | |
| Work above a shorter recipe | healed | the product is finished at the next step with a master at the bench by day |
| Other `quantity` in the recipe | healed | finished products keep the old number, new ones get the new one |
| Other `wood` in the recipe | healed | the wood is taken at the finish, so today's cost counts; a missing part is fetched |
| Inside: living, not hostile, no guard, not controlled, stage 1, the record names the building and admits it by kind and time of day, the building stands | refused, `INSIDE` | |
| More people inside than places or crew | healed | at the next publication the first ones in ordinal id order stay, the others stand outside unharmed. The save does not know who came last. Sleepers find another bed, lumberjacks become Idle |
| Inside, but out of today's shorter reach, or without an axe | healed | out at the next publication; with an axe it walks closer and goes in again. The record goes on |
| Outside, but the rule would let it in | healed | always accepted; it goes in at the next publication |
| Forage counter 0 to 1 000 000 000 000 | refused, `FORAGE_RANDOM` | |
| Trips: order, known, living, not hostile, place in the range of a saved place, time below the longest duration | refused, `FORAGE_TRIP` | |
| Time above a shorter search, or a spot outside today's distances | healed (already) | the search ends at the next daylight step; the spot stays |

Searched in the rest of the camp restore (rows 07 to 15) and found right: activity stages, site levels and kinds (the
reader fixes the number of levels), order contributors (fixed 1 to 100), job marks, reservations. A building site with
another id in the file is missing content, like a wall site.

**Found outside these rows, not changed:** `SnapshotPopulationValidation.ValidSurvivorStats` refuses a saved run when a
survivor has more health or stamina than today's maximum. Section 11.2 says to clamp. This is older than the task and
the same kind of fault as M1. It needs an owner. Also older: a forged `NextEventSequence` at the highest number makes
`RunCamp.WithEvent` throw.

## Owner table on the built code

`RecordOwner` ends every pair that is not named in the second column. So there is no pair without an owner.

| Kind | Jobs that own it | Who goes on with it |
| --- | --- | --- |
| Gathering | `gather-food` | `GatherDuty` |
| Foraging | `forage` | `ForageDuty`, time by `ForageSearch` |
| Hunting | `hunt` | `HuntDuty` |
| Sawing | `saw-wood` | `SawDuty`, held by `ShelterDuty.Early` |
| Crafting | `craft` | `CraftDuty` |
| Delivering | `gather-food`, `hunt` or `saw-wood` | `GatherDuty`, `HuntDuty`, `SawDuty` |
| Building, Repairing, Clearing | the worker job | `BuildDuty.Decide` |
| Returning | a marked job change, the worker job, or `idle-hauling` | `RoleDuty`, `BuildDuty.Decide`, `BuildDuty.Fireside` |
| Depositing | a marked job change | `RoleDuty` |
| Fleeing, Retreating | civilian jobs | `EscapeSlot`, `NightfallSlot` |
| Idle, WaitingForEquipment, Guarding | every job | `RoleDuty` and the duties after it |
| CollectingEquipment, RestockingFood, RestockingArrows, Eating | every job | `UpkeepDuty` |
| Hauling | every job | `HaulDuty`, at night `ShelterDuty` |
| Defending | every job | `EscapeSlot`, `DefenseSlot`, `AlarmDuty` |
| Sheltering | every job | `ShelterDuty` |
| Mustering | every job | `AlarmDuty` |

`BuildDuty.Act` and the special case of `SawDuty` for a job that does not saw are gone, because the table does both. The
result of a step is the same: an old `Returning` record is Idle after one step.

## Counts (limits: 500 lines, 20 methods, 60 body lines)

`RunCampPolicy` 475 lines, 19 methods; the body of `Duties` is unchanged at 54 lines. `CampShelter` 310 lines, 13
methods. `BuildDuty` 333. `SawDuty` 286. `ForageDuty` 251. `BenchWork` 195. `RecordOwner` 83. `RunCampSites` 313.
`RunLocomotion` 324. `SessionRevisions` 282.

## My own review of the row diff

- The bench loop, the carry of saved quantities, the order of the two settles and the walk to the spot were read again as a whole. Nothing more had to change after the last commit.
- Known and left: a forged Foraging record of another job can get one find in the first step, because `ForageSearch` does not ask for the job. It ends in the same step. Whoever forges a save can write the item itself.
- A forged survivor inside a sawmill without an axe counts for one step.
- With more than one step of 0.67 s or longer in a row the walk to the spot is as rough as before.

## Deviations from the row plan

- `SessionRevisions.cs`, `RunLocomotion.cs`, `RunCampSites.cs` and `StoreCarry.cs` are not named in the plan. They hold the callers, the load curve, the hammer count and the carry of products.
- The saved form of `Benches[].Products` changed from a list of ids to a list of `{ProductId, Quantity}`. Runs saved by earlier commits of this branch with finished products on a bench do not load. No released version has this section.
- The commit trailer names Claude Opus 5.6, the model that did the work.
- The strict build ran after each task, not before the first edit.

## Checks run, with result

- `basic.strict-build`: 72d31aec failed (order of members), caceaaed passed (tree of 6de12a0d and 16c0995c together), c544f741 and ed03ddb7 failed (long comment lines, a missing using, a wrong argument name), 7fc4d138 passed, **5dc7d862-5890-40d7-9891-78080654eba6 passed: the tree of the last commit 965f7abc**. The commits 6de12a0d and c3913fea were not built alone.
- "Source changed during execution" did not appear.
- Nothing else ran: no test, no other case, no game start, no game build.

## Not verified

- That a run saved under other numbers really loads and heals. Only the code was read.
- The walk to the spot, the way home and the axe rule in a running game.
- The list of stale tests below comes from a text search and from reading a few of the tests.

## For rows 24 to 27: tests that now state an old fact

New fact: **a worker needs a usable hammer (IT-25) to get paid work, to keep it and to be counted.** No test in
`tests/verification` gives a worker a hammer. The shared helpers put a survivor with the worker job at a task without
one. The best repair is one place: let the helper that gives the worker job also give a hammer.

| Place | What breaks |
| --- | --- |
| `CampOrderTests.Work` (536) and `CampClearingTests.Finish` (775) | the helpers under most of the rows below |
| `CampRepairTests.Worker` (491), `Crew` (668) | `RepairTracer`, E128 to E130, `MainDestruction_...` and all users in other files |
| `CampWorkerTests.DecideNow` (889) and the tests that use it or wait for Building: `WorkerTracer_*`, `Priority_*`, `Claims_*`, E089 to E094 | no task without a hammer |
| `CampClearingTests` E103 to E108, `ClearingWork_*`, `ClearingRows_*` | no counted worker |
| `CampUpgradeTests` E124 to E126 and `MainUpgrade_*`, `CampRebuildTests` E132 to E137 | the same |
| `CampStructureTests`, `CampGuardTests`, `CampAttachmentTests`, `CampCoherenceTests` (418, 722), `CampSafetyTests` (825) | the users of these helpers; to check |

Many of these tests were stale before this row, because an idle worker without a hammer waits for one since row 09.

Looked at and not stale: `CampWorkerTests` 592 to 634 (no `Returning` record stays; `RecordOwner` gives the same result
as the old cleanup). No test calls `BuildDuty.Act`, `CampShelter`, `BenchWork`, `ForageSearch` or `WorkshopBench`. No
test file had to change to compile.

## For rows 28 to 30: facts for the pure tests

- M1, bench: work of 50 s on an axe, load with a 40 s axe: loads, and one step with a master by day finishes one axe, uses today's wood and leaves work 0; the time of that step goes to the next product. Queue of 8 with limit 6: loads, all 8 stay, a click gets `QueueFull`, and it is accepted at 5. Wood 10 with a store of 8, and 8 products with a store of 6: load, nothing is lost.
- M1, still refused: a queue of 33, a product without a recipe, `Quantity` 0 and 10 001, negative work, work without a queue, a bench on a sawmill site.
- M1, quantity: arrows finished with 10 stay 10 after the recipe says 5, on the Works row and in the stash.
- M1, inside: two lumberjacks inside and a crew of 1: loads, after one step the first id is inside, the second is outside with full health and Idle one step later. The same for a barracks with fewer places at night. A shorter reach: out, walks closer, in again. A guard, a leased, a dead survivor, a record that names another building, and a fallen building: `INSIDE`.
- m3: the counter at `LastCounter` loads, a trip starts and the counter is 0; `LastCounter + 1`, -1 and the highest number give `FORAGE_RANDOM`. `Next` never throws for any number. A trip of a dead survivor gives `FORAGE_TRIP`.
- m2: for each kind and each of the eight jobs either a duty changes or keeps the record by its rule, or the record is Idle after one step with the same cargo, no reservation and no walking intent. Real case: a warrior with an empty `Delivering` record.
- MI-01: a gatherer with food and `Delivering` becomes lumberjack: the record is Idle at that publication, never `Delivering`; the food reaches the stash.
- m1: a lumberjack whose axe a player put into the stash is not inside at the release, the store does not grow, and it fetches the axe. With no axe in the stash it waits for one. A worker without a hammer at a site: no progress from the first step on, the order keeps its work, it goes home and collects a hammer. A broken hammer (condition 0) counts as none.
- m4: with 28 kg a trip needs more daylight than without a load, exactly the walk out, the search, the walk to the border with the heaviest find, and one second. One millisecond less: no trip.
- Distance: with steps of 50 ms the search starts from less than one step before the drawn spot, so never nearer to the border than the least distance less 0.15 u.

## Sentences for section 17.9

1. In place of the row 15 sentence "The gatherer searches from up to 2 u beside the spot.": nothing. That sentence must not go in; the table row "4 to 14 u" is true as it stands.
2. In place of the row 15 sentence on the daylight: "A trip starts only when the gatherer carries no goods and has room for at least one kind of find, and when the daylight left is enough for the walk, the search and the way back to the border at the speed that its load and the heaviest find allow."
3. Sawmill: "A lumberjack whose axe is gone leaves the sawmill at once and gets another one before it saws again. Without an axe no wood is made."
4. Jobs: "A worker without a usable hammer does no paid work: it goes home and gets a hammer. The order keeps its progress."
5. Job change: "A delivery of the old job ends too; the goods go to the stash first."
6. Workshop, from row 14: "A destroyed workshop loses its wood, its queue, the time worked on the product in work and its finished products. What the master carries at that moment still goes to the stash." I checked it against `BenchWork.Worked` and `CraftDuty`: it is right.

## Sentences for section 11.2

1. "A sawmill or workshop with more goods than its store now holds keeps them; its work or its fetching waits until there is room."
2. "A workshop queue above a lowered limit keeps all its entries and takes no new click until it is below the limit."
3. "Work already done on a product counts against the new time of the recipe. When it is enough, the product is finished at the next work of the master. Finished products keep the number of items they were made with; the wood is taken at the finish by the current recipe."
4. "When a building holds more people than it now has places for, the extra ones step outside unharmed and look for another place."
5. "A queued or finished product whose recipe is no longer in the configuration is missing required content."

## Notes for the client rows 18 and 19

- No wire word, Works field or action name changed, and the client reader needed no change.
- A panel can meet, for a short or a long time: a queue longer than the limit (at most 32), wood above `WoodLimit`, more products than the store, and in the first frame after a load `Inside` above `Places` or `WorkerLimit`. The queue list must scroll or wrap, a bar must stop at full, and a counter shows both numbers as they are, for example 10 / 8.
- After a job change the row reads `Idle` for one step, also with goods, then `Returning`. "Carrying wood" is always wood now.
- A worker without a hammer shows `Returning`, then waiting for or collecting equipment. An order without such a worker has the waiting reason `Worker`.
- A lumberjack without an axe appears in the world beside the sawmill.

## Notes for the merge with Phase 8

- `CampActivityKind`: `Assaulting` and `AssaultReturning` have no line in `RecordOwner`, so every job owns them. `AssaultDuty.Decide` stands in `Duties`, after the table. If it does not end the record of a job that may not assault, add a line with `JobWork.Assault`. Decide in `CampWorkStop.Ends` too.
- `RunCampPolicy` has 475 lines, and the Phase 8 change adds about 21. That stays below 500, with little left. The table hook is in `DecideOne`, so the four lines in `Duties` still fit (58 of 60).
- `CampActionPhase`: the line of `BuildDuty.Act` is gone. Keep the new `AssaultDuty.Act` line only.
- `SessionRevisions`: `CampShelter.Settle` takes the inventory now: `items` in `TryPublish`, `tick.Inventory` in `FinishStep`. After the merge it must be the inventory that is published.
- `RunLocomotion` got `Speed` and `Fraction`; Phase 8 changes `Advance` there.

## Self-Check: PASSED

The three new files exist, the four commits are on the branch, `git status` showed no change under `src`, and the strict
build passed on the tree of the last commit. This file is not committed.
