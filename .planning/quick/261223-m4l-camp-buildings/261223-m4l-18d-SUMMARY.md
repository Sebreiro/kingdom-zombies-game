---
quick: 261223-m4l
row: 18d
title: Fixes after the review of the make-room rule, and four small points of the People tab
status: complete
completed: 2026-12-24
commits: 4
plan_head_before: 1a88e9ed
plan_head_after: 17872718
decisions:
  - "R18d-1: the answers of the costly trials are remembered for each session (CampTrials). The memory changes no decision, is not saved and costs no field of the record."
  - "R18d-2: a trial runs again at once when the things of the survivor, the stash, its job, its listed goods or the wanted goods changed, else after the 20 s of the equipment decision (DT-07). This takes the place of the 1 s limit of the hauler."
  - "R18d-3: U-22 holds for hands. A product of the workshop is the only cargo that travels in a hand. What is in the way goes into the pack when it fits, else to the stash, as the last help."
  - "R18d-4: PackRoom asks the safety rule in one place. 'Nothing helps' reads as no room, 'a walk would help but is not permitted' reads as the way."
  - "R18d-5: clothes or a bag with things inside are spare when everything inside is spare. The things inside are put down first."
  - "R18d-6: camp.people.unemployed stays, camp.role.unassigned is gone."
  - "R18d-7: Construction: {site} and Repair: {site}."
---

# Quick task 261223-m4l, row 18d: summary

All nine points are done. No test was run and no game was started. "Known" below means reading the code, the strict
build and the helper scripts. No finding of review E was wrong.

| Commit | Subject |
| --- | --- |
| `dd304534` | Remember the trials for room, free a hand for products and ask the way first |
| `351cd524` | Say a refused recruit once and reword the site lines of the People tab |
| `c1981620` | Sort the inventory by owner once for all remembered trials |
| `17872718` | Rebind the content index after the second People tab text |

## The points

| Point | What was wrong | What changed | How it is known to hold |
| --- | --- | --- | --- |
| 1 (M1) | A trial that did not help ran again on each step in five callers | `CampTrials` keeps the answer (ids and flags, never an inventory) for survivor and question. `PackRoom.Plan` asks it | Table below. A changed thing brings a trial in the same step, so nothing that would work is delayed. A record waits at the same stage while the answer stands, so `Waiting` does not flicker |
| 2 (m1) | A weapon in a hand of the master blocked a product that travels in a hand | `PackSpares.Held` lists the things in the hands, the least useful first, never a usable tool of the job. `PackRoom` tries: stow it (at the bench, no walk), the normal loads, clothes from the stash, and at last a load with the hand things | Reading: `RunStash.EquipNew` needs an empty hand and a valid pair, and the trial uses the same call |
| 3 (m2) | Master and lumberjack started the walk without `Permit`. With products that fit, the master also loaded them and stood still with them | One check in `PackRoom.Plan`. While the way is closed the products stay on the bench and the wood stays in the sawmill. The master works on, and only without work it stands Idle with empty hands | Reading of `Serve`, `Fetch` and `SawDuty.Load`; see the walk |
| 4 (m3) | Clothes with something inside never left | `PackSpares.Of` goes from the inside out. `StoreCarry.InsideFirst` orders the trial and the real deposit | A container with a kept thing or a roomy bag inside stays. The stash counts only things in its direct cells, so the content goes first |
| 5 | Nothing false found after the change | None | Table below |
| 6 to 9 | See part 2 | See part 2 | Usage and fit scripts |

Also found and fixed: a master that put down its last wood and needed room in the same step wrote ids of wood that no longer
existed into the cargo of the walk. `CampPeopleValidation` refuses such a record. `Unload` now goes on with empty cargo.

What a lumberjack does with its axe: wood never goes into a hand, only into pockets and bags. So the axe stays in the hand
while it carries wood, and a second weapon in the other hand is not in the way. The same holds for loot, plants, finds, meat
and the wood for the bench.

## Point 1: how often a trial can run

"Change" means: the things of the survivor, the things in the stash, its job or its listed goods.

| Caller | Before | Now | What releases it |
| --- | --- | --- | --- |
| Master, products (`CraftDuty.Serve`) | each step | once for one state | change; another list of finished products; 20 s |
| Master, wood (`CraftDuty.Fetch`) | each step | once | change; 20 s |
| Lumberjack (`SawDuty.Load`) | each step | once | change; 20 s |
| Gatherer (`GatherDuty.Room`) | each step | once for each food | change; the nearest open plant has another food; 20 s |
| Forager (`ForageDuty.Start`), every find and any find | each step | once | change; 20 s |
| Hunter (`HuntDuty.Room`) | each step | once | change; 20 s |
| Idle hauler (`HaulDuty.Room`) | once in 1 s | once | change; another list of free loot; 20 s |
| Meal (`StashMeal.Fits`, `Room`) | each step, also on the walk | once | change; 20 s |

The other work for each step of this task:

| Work | Found |
| --- | --- |
| Alarm borrow | The same fault: `Draw` and `Choose` tried to stow on each step for each civilian while it failed. Both use the memory now |
| Shelter settle | No trial. It reads places and records |
| Record owner table | A pure table |
| Forage search | It places the find once, at the end of the search |
| `GatherDuty.Fits`, `RunCampLoot.Plan` | One placement for each food or source on a step without work. They are older than this task and were left |
| `RunCampEquipment.StashSupplies` | One trial while a survivor waits at the stash. Left |

The answers are the same with a full and with an empty memory. So replays and saves do not change, and a `CampInterval`
without a memory (all tests) runs every trial.

## Point 5: the values of `Waiting`

The host works it out from the records at each publication (`WorksWait.Of`), so nothing has to clear it. It is null at night,
during an alarm, while the building works, and when one free person of the job is not stopped.

| Building | `Waiting` | When the host sets it | People list | Panel |
| --- | --- | --- | --- | --- |
| Sawmill | `Room` | `Sawing` stage 2: evening, wood in the store, nothing helps | Waiting: no room for the goods | `camp.sawmill.no-room` |
| Sawmill | `Danger` | `Idle` and the way to the sawmill or the stash is dangerous; or it flees, defends or retreats | Waiting until the way is clear; else the line of the flight | `camp.wait.danger` |
| Sawmill | `Route` | `Idle` and the way is blocked | Waiting until the way is clear | `camp.wait.route` |
| Workshop | `Room` | `Crafting` stage 3: products or wood fit nowhere, nothing helps, no work at the bench | Waiting: no room for the goods | `camp.workshop.no-room` |
| Workshop | `Danger` | as the sawmill; the master is Idle only without work at the bench | as the sawmill | `camp.wait.danger` |
| Workshop | `Route` | as the sawmill | Waiting until the way is clear | `camp.wait.route` |
| both | null | everything else | the line of the activity | the normal state line |

With several people of one job in different trouble the word is the first of Room, Danger, Route, but each person still
reads its own cause, because `CampWaitLines.Stuck` looks at the record of the person. One limit stays: when one lumberjack
stands without room and another one is busy, `Waiting` is null and the first one reads "Working at the sawmill". The wire has
no stage for a person.

## Part 2: the final texts

| Id | Old | New |
| --- | --- | --- |
| `camp.role.unassigned` | Unemployed | row removed; `camp.people.unemployed` ("Unemployed") is used everywhere |
| `camp.people.controlled` | Controlled by P{slot} | row and the unreachable branch removed |
| `camp.activity.building` | Building {site} | Construction: {site} |
| `camp.activity.repairing` | Repairing {site} | Repair: {site} |

- Point 6: the inspection hub and `261223-m4l-22-PLAN.md` name neither id, so there both cost nothing. The tests of row 20 and
  its plan use `camp.people.unemployed`, so that one stays.
- Point 8: the recruit line stays out when the answer above it holds the same sentence. This also covers a refused job change
  with the same reason: the main building out of reach, or an unknown status. With another reason both lines stay.
- Point 9: "Construction: Main building", "Construction: Wall 2 (left)", "Repair: Sawmill". An upgrade and a rebuild have the
  activity `Building` too. "Clearing trees" names no site and reads well. The widest line takes 262 of 348 px.
- Counts: 625 text rows (627 before), 252 camp rows (254), 270 required ids (272).

## The walk of a master with a bow, a full pack and danger on the way

1. The store is full and eight clubs wait. The pack has no room, the bow and arrows fill the hands. Spare things in the pack
   would go first. Without them, the load with the bow is the only help.
2. Danger on the way: the plan is "closed". With work at the bench the master goes on. With a full store it stands Idle, the
   panel says danger and the People list says that it waits for the way. It asks the way on each step, but no trial runs.
3. The way is clear: the walk starts in that step. It puts the bow down and comes back. The arrows stay in the other hand.
4. It takes one club in the free hand and one with each further trip. The stash gives a master no weapon back, so the walk
   does not repeat.
5. Found here and left: when danger comes while the master is already on the way with goods, it stands Idle with them until the
   way is clear, also when the bench has work. Every job with goods does this.

## For rows 20 and 22

| Old | New |
| --- | --- |
| `PackRoom.Make` | `PackRoom.Plan`, gives a `RoomPlan` (`Fits`, `Held`, `Walk`, `Closed`) |
| `StashMeal.Fits(inventory, ...)` | `StashMeal.Fits(context, survivor, activity)` |
| `HaulDuty.TrialMilliseconds` | gone |
| `CampInterval(previous, now, definitions)` | an optional last argument `trials` |

No plan and no test names these. The helper `row21-check2.sh` still expects the text of `camp.role.unassigned`.

## Tests and scenarios that now state an old fact

| File | Place | Old fact | New fact | Row |
| --- | --- | --- | --- | --- |
| `CampPeopleTabTests.cs` | 337, `PeopleRejection_Status_StatesNoMoneySpent` | the refused recruit and the same sentence below | only the answer | 20 run 2 |
| `CampCopyTests.cs` | 94, `Format_ContractRows_RenderTheApprovedCopy` | formats `camp.people.controlled` | the row is gone; take `camp.people.person-controlled` with `role` and `slot` | 27 |
| `CampCopyTests.cs` | 44, 51, `Parse_PackagedCatalog_ServesEveryCampRow` | 177 and 165 | 270 and 252 (not 272 and 254) | 27 |
| `camp-solo.cjs` | 1158, `groupCopy` | `camp.role.unassigned` | `camp.people.unemployed` | 31 to 33 |

`CampPeopleRowsTests.cs` words the building and repair lines by the catalog and stays true, by reading.

## Facts for new pure tests of rows 28 to 30

- Point 1: with one `CampTrials`, two `Ask` calls with the same inventory run the trial once. A new item in the stash, in the
  pack of this survivor, another role or another cargo runs it again. An item in the pack of another survivor does not. After
  20 000 ms it runs again.
- Point 1: a master at stage 3 keeps stage 3 on each step. A deposit of a backpack changes the decision in the next step.
- Point 2: a master with an axe product, a bow in the left hand, arrows in the right one and room for the bow in the pack
  loads at the bench in one step, and the bow is in the pack. Without that room the walk lists the bow and not the arrows.
- Point 2: `PackSpares.Held` never lists the usable axe of a lumberjack.
- Point 3: a full product store, wood, a queue and a closed way: the record is `Crafting` stage 2 while there is work. With no
  work it is `Idle` with empty cargo, `Waiting` is `Danger`, and the products are still on the bench.
- Point 3: the same for a lumberjack in the evening: `Idle`, and the wood is still in the store.
- Point 4: a spare coat with spare wood inside: both are listed, and the stash counts the wood afterwards. With the best
  weapon inside, neither the weapon nor the coat is listed. With spare food inside, the coat lies in the list of the food.
- Point 5: each row of the table above.
- The found bug: the last wood goes to the bench, products are due and fit nowhere: every id in the cargo of the walk exists.
- Points 6 to 9: the texts above; a refused recruit in a full camp gives a reason of one line; a refused job change with
  another reason gives two.

## Sentences for section 17.9

- "A workshop master frees its hand for a product, whatever is in it. The thing goes into the pack, and only when it does not
  fit there, to the stash. The tool of a job never leaves the hand for this."
- "Clothes and bags in the pack go to the stash together with their content when nothing in them is needed."
- "While the way to the stash is not safe, finished products stay on the bench and sawn wood stays in the sawmill. The master
  goes on with the wood that is on the bench."
- "A survivor that finds no room tries again as soon as its things or the stash change, else after 20 seconds."

## For the merge with Phase 8

- `UpkeepDuty.cs`: one call in `NecessaryFood` is shorter (492 lines). `HuntDuty.cs`: only the end of `Room` (493 lines).
- `FoundationCampCopy.cs`: two ids are gone. `text-data.cjs`: `BUILDINGS_REWORDED` and the lines of `camp.people.controlled`,
  `camp.role` and `camp.activity.delivering`.
- `SessionRevisions.cs`: `FinishStep` and `AdvanceCamp` are no longer static, because they hand on the memory.
- Author again and close the chain. Never merge generated files by hand.

## Deviations

- Points 1 to 4 are one commit, because they meet in `PackRoom` and `PackSpares`, and a part of them would not have been built
  alone.
- The commit trailer names Claude Opus 5.6, as the system of this session demands.
- The expected texts in the uncommitted helper `row06-proof.cjs` were changed to the new ones.
- Four strict builds failed on style rules, one on the order of methods and lengths of lines among them, and were fixed. No
  build said "Source changed during execution". No foreign change was seen in `src`.

## Checks run, with result

| Check | Result |
| --- | --- |
| `basic.strict-build` before each source commit and on the last commit | PASS |
| `text-data.cjs --author`, `--author-documentation`, `--author-compat`, `row06-pins.cjs` | no error; delivery `03e4bed0 -> b6b5e269` |
| `asset-bindings.cjs --write`, `--check` | `PASS asset-bindings valid=180` |
| `row06-proof.cjs text ids count packs support` | `ROW 06 PROOF PASSED` |
| `row06-proof.cjs stale --base 1a88e9ed` | stale pins: none |
| `row21-usage.cjs` | 252 camp rows, all used; each `Format` call passes its placeholders |
| `row21-fit.cjs` | `ROW 21 FIT PASSED` |
| `row18-check.cjs 1`, `2`, `3`, `row19b-lists.cjs` | ok; same order |
| Read of the row diff | the memory was made cheaper after it (`c1981620`); no open finding but the limits named above |

Not checked: tests, the running game, and the measured time of a step in a large camp.

## Self-Check: PASSED

The four commits are on the branch, and `CampTrials.cs` and `RoomPlan.cs` exist.
