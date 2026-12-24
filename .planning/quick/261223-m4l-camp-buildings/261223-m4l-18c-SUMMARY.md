---
quick: 261223-m4l
row: 18c
title: A survivor that needs room for its goods or for food makes room at the stash
status: complete
completed: 2026-12-24
commits: 4
plan_head_before: edd12b28
plan_head_after: 2e1043fd
decisions:
  - "R18c-1: one rule for every job, PackRoom and PackSpares. A survivor keeps one of each thing that it uses; the rest may go (rest of U-31, replaces the load order of R18b-2)."
  - "R18c-2: a lumberjack that nothing helps waits at Sawing stage 2, and the Works row of a sawmill has Waiting too."
  - "R18c-3: the food rule of every job makes the room for a meal; the meal step of the master is gone."
  - "R18c-4: gatherer, forager, hunter and idle hauler make room by the same rule. A guard and every other job do so only for food."
  - "R18c-5: nobody starts this walk at night or during an alarm."
---

# Quick task 261223-m4l, row 18c: summary

The rest of decision U-31 is built. No test was run and no game was started. "Known" below means reading the code, the
strict build and the helper scripts.

| Commit | Subject |
| --- | --- |
| `bdc71745` | Let every survivor make room for its food and the lumberjack for its wood |
| `919d4d50` | Rebind the content index after the text of the stopped lumberjack (only `delivery.json`) |
| `773ce170` | Let gatherers, hunters and idle haulers make room for their goods |
| `2e1043fd` | Bind the pack index to the text of the stopped lumberjack |

## What was built

- `PackRoom` (was `CraftRoom`) finds the walk that makes room. `PackSpares` (new) says what may leave a pack. Master,
  lumberjack, gatherer, forager, hunter, idle hauler and the food rule call this one class.
- Lumberjack: `SawDuty.Load` tries the wood before the walk. Without room it makes room, and then it carries. When nothing
  helps, it waits at the sawmill at stage 2 (`SawDuty.NoRoomStage`), outside.
- Panel of the sawmill: `BenchWait` and `BenchWaiting` are now `WorksWait` and `WorksWaiting` and serve both buildings. The
  `Waiting` word of a sawmill is `Room`, `Danger`, `Route` or null.
- Food: `StashMeal.Room`, called by `UpkeepDuty.NecessaryFood`. It decides on each step before the duties, so paid work does
  not turn a hungry worker round on its way. At the stash it puts the load down in the same step.

Order of the sawmill line, first true one wins: none, controlled, alarm, night, working, **no room / danger / no way
(new)**, full, no axe, away. The new line stands before "full", because "the wood goes to the stash in the evening" is
false while nobody can carry it. It shows only when it stops every lumberjack. One that waits for an axe is left out, so a
sawmill with one lumberjack without an axe and one without room names the room first, and the axe after it.

## Every "no room" stop

| Stop | Before | Now | Changed |
| --- | --- | --- | --- |
| Lumberjack, wood in the evening | went idle, the wood stayed | makes room, carries; else waits and the panel says why | yes, it stood |
| Any job, food | worked on hungry | makes room, takes food, eats; when nothing helps it works on | yes, it starved |
| Master, wood and products | made room (18b) | same, with the new order | order only |
| Gatherer, berries and fruit | no plant was chosen, went to forage or stood | makes room for the food of the nearest open plant | yes, it stood |
| Forager, find | only the part that fitted came home, the rest was lost | makes room for every find at its highest amount before the trip; else goes when anything fits | yes, goods were lost |
| Hunter, meat | killed the animal and left the meat | makes room for a full stack of meat before the hunt or for meat that lies there; else hunts as before | yes, goods were lost |
| Idle hauler (worker, unemployed), loot | stood at the fire beside loot | makes room; the trial runs once in a second | yes, it stood |
| Other jobs, loot | took nothing | same | no: hauling is extra for them, their own job goes on |
| Guard, loot | stayed at the post | same | no: a guard shall not leave the post for loot |
| Worker fetches a hammer, lumberjack an axe | the item goes into a hand, the old hand item goes to the stash | same | no: it needs no room in the pack |
| Guard fetches a weapon | the same | same | no: same reason |
| Hunter, archer fetch arrows | the first arrows go into the free hand beside the bow | same | no: same reason |
| Borrower in an alarm | takes what fits, else fights with what it has | same | no: the alarm comes first |
| Night shelter | goes in with a full pack | same | no: nothing is needed |

## What leaves, in which order

Before all: goods that the record lists already. Then, one group after another until the trial says that it helps:

1. Goods: money, wood, scraps, spare clothes, everything broken, bags that give no more room than they take.
2. Spare gear: weapons, tools and arrows beyond what it uses, also from a hand; armor that is not better than its own.
3. Food above the reserve of 3 items.
4. When no load helps: better clothes or a bag from the stash, with the existing equipment visit. Not for an unemployed
   survivor, which takes no gear (D-26).

Never leaves: what it wears; the best usable tool of its job (two weapons for a guard that fights hand to hand); its
strongest usable weapon (a bow only counts with arrows); the arrows of its job, or 20 when its strongest weapon is a bow of
another job; armor in the pack that is better than its own; its food reserve; a bag that holds something or that gives more
room than it takes.

This changes 18b in one point: the master no longer gives away weapon, armor, arrows for its bow or the food reserve. A
master whose hands and pockets hold only such things waits, and the bench says so.

### No loop

- By itself the stash gives a pack only food up to 3 items and arrows up to the number of the job. Exactly these amounts
  never leave, so what was brought away is not fetched again.
- Hauling takes only from bodies and piles, never from the stash. Equipment visits only fill hands and slots, and the old
  piece goes to the stash.
- Each load is tried before the walk, together with the food and arrows that the stash gives back. So a walk that changes
  nothing never starts, and after the walk the goods fit.
- Each walk brings at least one thing away that only a player or a job can bring back.
- On the way the same load is found again on each step.

### Conservation

The load is the cargo of the haul return record. Items move only with `RunStash.Deposit`. The stash gets new pages, so it
does not refuse for lack of room. If it ever refused, the item would stay carried and listed as cargo, and the hauling and
the night shelter would try again. A load that would be refused does not help in the trial, so nobody walks with it.

### Night, alarm, danger, player

- No such walk starts at night or during an alarm. A walk that already runs is then treated like any carried goods: a
  civilian answers the bell, and at nightfall brings the goods to the stash before it goes to sleep. A guard ends its short
  walk to the stash.
- Each walk is asked with `RunCampSafety.Permit` on each step, like every stash trip.
- The policy skips a survivor that a player controls, before any of this.

## Two walks through the built code

- **Evening, two lumberjacks, B with a full pack of loot.** Both leave the sawmill. A takes 5 wood (Delivering). For B no
  wood fits; the loot alone helps, so B gets Hauling to the stash, puts it down, is Idle, finds wood in the store and carries.
  If A was faster, the store is empty and B hauls or rests. If B had nothing to give, it would wait at stage 2; the panel names
  it only when A is stopped too.
- **Hungry worker with a full pack and a paid order.** The food rule comes before the building duty. It gives Hauling on each
  step, also when the worker held a Building record. At the stash the load goes down, on the next step food fits, the trip for
  food takes it, and the worker eats and goes back to work.

Found and fixed in this review: the shared store of the trial in `GatherDuty` and `ForageDuty` was a copy of
`StoreCarry.Fitting`; the axe case of the panel above; an idle hauler tried on each step beside a thing that is too large for
every pack, now once in a second.

## Names for rows 21 and 22

- New text row `camp.sawmill.no-room`: "A lumberjack has no room for the wood. Put clothes with pockets or a backpack in the
  stash." 640 text rows, 268 camp rows, 286 required ids.
- Works rows still have fourteen members. `Waiting` may now be set on a sawmill. Hand-made rows with null stay valid;
  samples that show the new line set `"Waiting": "Room"` on a sawmill with `Working` false.
- Renamed: `CraftRoom` to `PackRoom`, `BenchWait` to `WorksWait`, `BenchWaiting` to `WorksWaiting`,
  `CampWaitLines.Master(waiting)` to `CampWaitLines.Stopped(waiting, room)`. No plan of rows 20 to 22 names them.
- A waiting lumberjack still reads "Sawing wood" in the People list, and a waiting master "Working in the workshop": the list
  words the kind of the record, and the wire has no stage. Row 21 owns the activity texts and can choose a word that is true for
  both.

## Tests for rows 24 to 27

- `CampCopyTests` pins old counts; they are now 286 and 268.
- By reading, no assertion on a full pack changes: `CampHaulTests` E096 and E098 (99 and 100 coins, 60 berries) ask only for
  reservations, and the walk that makes room holds none. A survivor in them may now walk to the stash. They were not run.
- Fact 10 of the 18b summary is half old: `Waiting` on a sawmill is now read. On a barracks or the main building it still
  drops the row. Facts 3 to 5 and 8 use the new class names.

## Facts for the new pure tests of rows 28 to 30

1. `PackSpares`: worker with hammer, club, bat, 5 food, money, scraps: first money and scraps, then the club, then the food
   stacks above 3 items. Hammer and bat never.
2. `PackSpares`: hunter with 60 arrows in two stacks keeps one; a gatherer with a bow and arrows keeps the bow and 20 arrows; with
   a bow and no arrows the bow is spare.
3. `PackSpares`: a worn or better armor stays, an equal one in the pack goes; a pouch stays; a broken weapon is in group 1.
4. `PackRoom`: null at night and in an alarm; an unemployed survivor gets no equipment visit; the totals of all items are equal
   before and after the walk.
5. `SawDuty`: evening, full pack: Hauling, then Sawing or Delivering with wood. Without clothes and with an empty stash: stage
   2 and `Waiting` is `Room`; the survivor is not inside.
6. `CampPeopleValidation`: Sawing stage 2 is accepted, 3 is `PEOPLE_STAGE`; Foraging stage 2 is refused.
7. `UpkeepDuty`: a hungry worker with a full pack and a paid order gets Hauling on each step until the stash, and then eats.
8. `GatherDuty`, `ForageDuty`, `HuntDuty`, `HaulDuty`: the rows of the table above; a warrior beside loot with a full pack gets no
   Hauling.
9. Run each case for some game days: the number of walks that make room stays finite.
10. `CampBuildingLines`: sawmill with a full store and `Waiting` `Room` shows `camp.sawmill.no-room`.

## Sentences for section 17.9

These replace the first two sentences that the 18b summary proposes.

- "A survivor that has no room for the goods of its job or for food first brings to the stash what is in the way: loot and
  materials, then spare gear, then food above its reserve. When that does not help and the stash has clothes or a bag with
  more room, it takes them."
- "It never gives away what it wears, the tool of its job, its best weapon with its arrows, better armor or its food reserve."
- "It does not walk for this at night or during an alarm."
- "When nothing helps, a lumberjack waits at the sawmill and a workshop master at the bench, and the panel of the building
  says that there is no room. Every other survivor goes on with its work."
- "Guards leave their post for food, but not to make room for loot."

## For the merge with Phase 8

- `UpkeepDuty.cs`: only the end of `NecessaryFood` and the small method `Fed` changed. The file has 494 lines and 20 methods, so
  nothing more fits in it.
- `HuntDuty.cs` has 492 lines. `FoundationCampCopy.cs` has one more id.
- Merge `text-data.cjs`, author again and close the chain. Never merge generated files by hand.

## Deviations

- The commit trailer names Claude Opus 5.6, as the system of this session demands.
- The strict build ran on the whole tree before the first commit and on the last commit. The two commits between were not
  built alone.
- The index was not written in the rebind commit `919d4d50`, because `asset-bindings` refuses a tree with open changes. The last
  commit binds it. Between them the index is stale.
- Three strict builds failed on style rules and were fixed. No build said "Source changed during execution".

## Checks run, with result

| Check | Result |
| --- | --- |
| `basic.strict-build` before the first commit and on the last one | PASS |
| `text-data.cjs --author`, `--author-documentation`, `--author-compat` | no error |
| `row18-check.cjs 1`, `2`, `3` | three ok lines, 640 / 268 / 286 |
| `row18-fit.cjs .` | `ROW 18 FIT PASSED`, the new line has two lines |
| `row19b-lists.cjs` | works members 14 and 14, same order |
| `row06-pins.cjs . packs`, `. catalog --write` | three unchanged; delivery `6d0bede3 -> 643373a9` |
| `asset-bindings.cjs --write`, `--check` on the last commit | `PASS asset-bindings valid=180` |
| `row06-proof.cjs text ids count packs support stale` | `ROW 06 PROOF PASSED` |
| `row06-proof.cjs stale --base edd12b28` on the last commit | stale pins: none |
| Read of the whole row diff | no open finding |

Not checked: tests, the running game, the time that the trials cost in a large camp.

## Self-Check: PASSED

The four commits are on the branch, and the new files `PackRoom.cs`, `PackSpares.cs`, `WorksWait.cs` and `WorksWaiting.cs` exist.
