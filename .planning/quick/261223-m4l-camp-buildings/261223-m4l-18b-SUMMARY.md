---
quick: 261223-m4l
row: 18b
title: Fixes after the review of the building panels and of the fix row 19b
status: complete
completed: 2026-12-24
commits: 5
head_before: 9eb85e1b
head_after: ce99205b
decisions:
  - "R18b-1: a queue that empties gives the focus to Close site (completes R18-25)."
  - "R18b-2: a master without room brings to the stash what is in the way with the haul return record (replaces the borrower list of R14-10 for the master)."
  - "R18b-3: a master without any help waits at Crafting stage 3, and the Works row has the member Waiting: null, Room, Danger or Route."
  - "R18b-4: nobody starts a walk to the stash for a meal that its pack cannot take."
  - "R18b-5: the alarm notice follows the connection to the run; the first flag gives no notice (changes R18-10)."
  - "R18b-6: a Works count above 100,000,000 is refused."
---

# Quick task 261223-m4l, row 18b: summary

All four points were right and are fixed. No point was judged wrong. No test was run and no game was started: "how it
is known" below means reading the code, the strict build and the helper scripts.

| Point | Commit | Subject |
| --- | --- | --- |
| m1 | `e622cc21` | Give the focus of an emptied queue to Close site |
| m3 | `5303b944` | Tell each start and end of the alarm once to every player |
| m4 | `e4f04cca` | Bound the counts of the host and widen the sums |
| m2 | `3f2d3120` | Let the workshop master make room and tell the player what stops it |
| m2, chain | `ce99205b` | Rebind the content index |

## Point 1 (m1): the focus of an emptied queue

- Wrong: `FoundationSitePanel.Next` gave the focus to the first product when the last slot emptied, so the same key
  queued an axe.
- Changed: it goes to the last filled slot, else to Close site.
- Known to hold: `Next` is the only place that hands on the focus of the bench, and after the first view it returns only
  a filled slot, Close site or null. Null keeps the focus or, when the control left, `KeepFocus` gives it to Close site.

Every control that can go away while it has the focus:

| Control | What happens | Where the focus goes |
| --- | --- | --- |
| Queue slot, other slots filled | the slot empties | last filled slot; a press takes that product back, it buys and queues nothing |
| Queue slot, the last one | the slot empties | Close site (new) |
| Product tile | turns off (full queue, pending answer) | stays; a disabled tile does nothing |
| Whole bench | the workshop falls or the row is missing | Close site |
| Shelf cell | is no button, has no focus | - |
| Build, Upgrade, Repair, Rebuild, Clear button | turns off | stays; it does nothing |
| The same buttons | leave the list | Close site |
| Site selector | only one site is left in reach | Close site |
| Row of the site list | a choice is made or the list changes | Close site |
| Everything in the body | the list opens, or the view is pending | Close site when the focus was in the body |
| Bell button (Main tab) | turns off | stays; it never leaves |
| Order button (Main tab) | leaves | the tab button Main building, which only opens that tab |
| Tab button | the header is drawn again | the active tab button |

The first view of a panel still gives the focus to the first product. That is no control that disappeared.

## Point 2 (m2): the master that cannot go on

Wrong: a master with a full pack stood at the bench, and the bench said "on the way" or "carries the products". Only gear
of another job was brought away (R14-10).

| Way to get stuck | Rule now |
| --- | --- |
| Pack full of loot, tools, bags or food; wood or products do not fit | `CraftRoom`: the least load that helps goes to the stash: gear of another job, then the pack without the food reserve, then the whole pack |
| Hands full with gear of another job | the same, first load. All items that go into a hand are job gear |
| The food that the stash gives back blocks again | every load is tried together with that refill before the walk, so no walk repeats |
| Clothes too small or none | `CraftRoom`: clothes or a bag of the stash, with the existing equipment visit, only when the trial says that it helps |
| Hungry, no food, pack full | it stood at the stash for ever, with any job. No walk starts now for food that does not fit (`StashMeal`); the master makes room for the meal |
| Nothing helps | Crafting stage 3 at the bench, word `Room`, own line |
| Zombie near, or no free way | the walk is refused and the master is Idle, flees or defends: word `Danger` or `Route` |
| Full stash | cannot happen: the stash gets a new page when it is full |
| Too heavy | cannot stop the master: load only slows, never to 0 |

With the starting shirt and trousers the master always finds room: three items of food and one stack of wood or arrows
fit, and single tools go into a hand. "No room" needs a master without clothes or nearly so.

Nothing is lost: each load is the cargo of the haul return record, which the hauling and the night shelter already know.

New on the wire: the fourteenth Works member `Waiting`, only on a workshop. Host `BenchWait`, `BenchWaiting`, `WorksRow`,
`CampWorksRows`; guest `CampWorksProtocol.Waitings`, `CampWorksReader`, `CampWorksRow`. An unknown word is refused with
`WIRE_CAMP_WORKS` and with `CAMP_WORKS_ROW Waiting`.

The line of the bench, first true row wins, so exactly one line shows:

| Host state | Line | True because |
| --- | --- | --- |
| nobody has the job | `camp.workshop.no-master` | `Workers` is 0 |
| players control every master | `camp.site.controlled` | People rows |
| queue empty, nothing finished | `camp.workshop.empty` | nothing to make |
| queue empty, finished products do not fit when they are due | `camp.workshop.no-room` (new) | `Waiting` is `Room` |
| queue empty, finished products wait or are carried | `camp.workshop.ready-note` | says when they go |
| alarm | `camp.workshop.alarm` | flag of the bell |
| night | `camp.workshop.night` | clock |
| the product gets work | `camp.workshop.working` | `Working` |
| no wood or product fits and nothing helps | `camp.workshop.no-room` | stage 3 |
| flees, defends, or a zombie blocks the walk | `camp.wait.danger` | record or the check of the walk |
| no free way to the bench or the stash | `camp.wait.route` | the same check |
| product store full | `camp.workshop.store-full` | the master carries, or makes room and then carries |
| no wood in bench and stash, master at the bench | `camp.workshop.no-wood` | counts and place |
| fetches wood, brings things away, eats, takes clothes, changes gear | `camp.workshop.away` (reworded) | "on the way or busy with something else" |

At night and during an alarm with an empty queue the bench keeps the older line about the queue, which is also true.

## Point 3 (m3): the notices of the alarm

- Wrong: the watch needed a camp scope and restarted with each control epoch. So no survivor meant no notice, and a new
  survivor repeated the start notice.
- Changed: `CampAlarmWatch.Observe(alarm, run)`. `run` is the attempt id of the connection, which every run and every join
  gets anew; it is null while the host is away. The first flag of a connection gives no notice, each later change gives
  one. The alarm is announced last in the frame, so a panel that closes in that frame does not hide it.
- Known to hold: a player without a survivor gets the public world and `FoundationCampWindow.Observe` runs for it in each
  frame; the HUD sign already uses the same world.
- Changed rule: a player who joins during an alarm no longer reads the start notice. The steady sign tells it.

## Point 4 (m4): numbers of the host

- The wire and the reader refuse a Works count above 100,000,000 (`WIRE_CAMP_WORKS`, `CAMP_WORKS_ROW <member>`). That is
  the most items a configuration allows on a shelf: 10,000 recipes of 10,000 items.
- `CampBenchLines.StoreFull` adds in a long; the shelf cell reads its one product and adds nothing.
- Also found and fixed: `CampJobBoard` added the worker limits of all buildings in an int; `FoundationCampSites.Near`
  squared any distance in decimal (it runs in the wood line of the bench); `CampOrderReader` took a place of any size.
- Checked and already safe: money and price of the Food tab (`Range` gives a named failure), prices of jobs and orders
  (bounded), copy numbers, order progress.

## Texts

639 text rows, 267 camp rows, 285 required ids (before 638, 266, 284).

- New `camp.workshop.no-room`: "The workshop master has no room for the goods. Put clothes with pockets or a backpack in
  the stash."
- Reworded `camp.workshop.away`: "The workshop master is on the way or busy with something else."

## For rows 20, 21 and 22

- Works rows have fourteen members; the last is `Waiting` (null, "Room", "Danger", "Route"), only on a workshop. A
  hand-made row without it is refused. `CampPeopleFixture.Works` writes it as null. The samples of row 22 need it.
- No name that the plans 20, 21 and 22 use was renamed.
- Row 21 changes `camp.activity.delivering` to "Carrying goods to the stash". That is needed: the master now also brings
  tools and loot with this line.
- Row 21 must take the text `camp.workshop.away` from `text-data.cjs` as it is now.

## Tests and scenarios that now state an old fact (rows 24 to 27, 30 to 33)

- `CampCopyTests` lines 44 and 51 pin 177 required ids and 165 camp ids. These were old before this row; the numbers now
  are 285 and 267.
- No existing test or scenario names `CraftDuty`, the crafting stages, `CampAlarmWatch` or a Works row outside
  `CampPeopleFixture` and `CampPeopleHost`.
- By reading, the hunger tests of `CampReservesTests` still hold: their survivors have room. They were not run.
- The facts for tests in the summaries of rows 14 and 18 that change: the room of R14-10 (haul return record instead of
  the borrower list and the job-change mark) and the notice for a joiner (R18-10).

## Facts for the new pure tests of rows 28 to 30

1. Site panel: a queue with one product and the focus on its slot; the product goes; the focus owner is Close site.
2. `CampAlarmWatch`: ("a", true) gives null, then ("a", false) gives ended, then ("a", true) gives active, then a null flag
   and ("a", true) give null. ("b", true) gives null. After a null run the next flag gives null.
3. `CraftDuty`: a master with the pack full of scraps and wood needed gets a Hauling record to the stash with the scraps;
   after the walk it takes wood. Total of each item is equal before and after.
4. `CraftDuty`: food of more than the reserve in the way: the smallest stacks go, the largest stay up to 3 items.
5. `CraftDuty`: a master without clothes and an empty stash of clothes stands at stage 3, `Waiting` is `Room`; a backpack in
   the stash gives a CollectingEquipment record and then the wood trip.
6. `UpkeepDuty`: a hungry survivor with a full pack without food gets no RestockingFood record.
7. `CampPeopleValidation`: Crafting stage 3 is accepted, 4 is `PEOPLE_STAGE`; Hunting stage 3 is `PEOPLE_HAUL_STAGE`.
8. `BenchWait`: null at night, in an alarm and while working; `Danger` for an Idle master with a zombie on the way.
9. Reader and wire: count 100,000,000 is taken, 100,000,001 is refused; `Waiting` "Other" is refused; `Waiting` on a sawmill
   drops the row in the reader.
10. `CampBenchLines`: two products of 100,000,000 arrows give the store-full line and no exception.
11. `CampBenchLines`: one test for each row of the status table above.

## Sentences for section 17.9

- Replace the sentence on gear of another job: "When the master has no room for wood, products or a meal, it first brings
  to the stash what is in the way: gear of another job, then its loot, then its food. When that does not help and the stash
  has clothes or a bag with more room, it takes them."
- Add: "When nothing helps, the master waits at the bench, and the bench says that it has no room."
- Add: "The bench always names one true cause: danger, no safe way, no room, a full store, no wood, or a master that is on
  the way or busy."
- Add to food: "A survivor does not walk to the stash for food that its pack cannot take."
- Bell: "Every player reads one notice when the alarm starts and one when it ends, also without a survivor. A player who
  joins later sees the steady sign only."

## For the merge with Phase 8

- Phase 8 also changes `UpkeepDuty.cs` and `FoundationCampCopy.cs`. Here `NecessaryFood` has one changed condition and
  comment, and the id list has one more id on one line.
- Text files and packs: merge `text-data.cjs`, author again, close the chain; never merge generated files by hand.

## Deviations and proposals

- The commit trailer names Claude Opus 5.6, as the system of this session demands; the brief names another model.
- The first strict builds of points 1, 2 and 4 failed on style or compile errors. They were fixed before each commit. No
  build said "Source changed during execution".
- Text and code of point 2 are in one commit, and the rebind follows in its own commit.
- Proposal, not done (files of other rows): a lumberjack with a full pack cannot load the wood of the sawmill in the
  evening, and a hungry survivor of another job with a full pack works on hungry. `CraftRoom.Make` knows nothing of the
  workshop, so `SawDuty.Load` and a general rule for meals can call it. It needs a decision, because loot then leaves the
  pack of every job by itself.

## Checks run, with result

| Check | Result |
| --- | --- |
| `basic.strict-build` before each commit and on the last one | PASS |
| `text-data.cjs --author`, `--author-documentation`, `--author-compat` | no error |
| `row18-check.cjs 1`, `2`, `3` | three ok lines |
| `row18-fit.cjs .` with the three new bench lines | `ROW 18 FIT PASSED`, each at most two lines |
| `row19b-lists.cjs` | works members 14 and 14, same order |
| `row06-pins.cjs . packs`, `. catalog --write` | three unchanged; delivery `b088839d -> 6d0bede3` |
| `asset-bindings.cjs --write`, `--check` | `PASS asset-bindings valid=180` |
| `row06-proof.cjs text ids count packs support stale` | `ROW 06 PROOF PASSED` |
| `row06-proof.cjs stale --base 9eb85e1b` on the last commit | stale pins: none |
| Read of the whole row diff | no open finding |

Not checked: tests, the running game, two players on two computers.

## Self-Check: PASSED

The five commits are on the branch, and the four new files exist: `CraftRoom.cs`, `StashMeal.cs`, `BenchWait.cs`,
`BenchWaiting.cs`.
