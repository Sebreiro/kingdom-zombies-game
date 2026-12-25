---
quick_id: 261223-m4l
row: 34a
title: Eight new camp cases without a game window
status: complete
requires: [row 31, row 32, row 33]
provides: [eight camp.headless cases, their judges and self-tests, catalog rows 13 to 20, scenarios section for 17.9]
key-files:
  created: []
  modified:
    - src/godot-game/tests/scenarios/camp-headless.cjs
    - src/godot-game/tests/scenarios/camp-drivers.test.cjs
    - src/godot-game/tools/game-tests/catalog.json
    - src/godot-game/tools/game-tests/catalog.test.cjs
    - .planning/phases/07-camp-economy-and-development/07-SCENARIOS.md
actuals:
  tokens: 25100
  tasks: 1
  commits: 1
plan_head_before: 1be44137596743d536ece32e734ad7dc869412ea
plan_head_after: f95896fdf319569dae73caeb3c8c0ce8074fd689
completed: 2026-12-25
---

# Quick task 261223-m4l, row 34, part A: summary

All eight cases are written: `camp.headless.places`, `.night-inside`, `.bell`, `.sawmill`, `.workshop`, `.workers`,
`.foraging` and `.jobs`. **No case has been run in the game.** What this summary says about a case comes from reading the
driver and the game code, and from the self-tests of the judges.

Commit: `f95896fd`. The scenarios document is changed and not committed (it is under `.planning/`).

## Files with their tests

| File | Change | Test |
| --- | --- | --- |
| `camp-headless.cjs` | Eight cases, twelve judges, helpers, time allowances | `camp-drivers.test.cjs` |
| `camp-drivers.test.cjs` | Twelve new tests: a good trail and broken trails for each judge, control names, content facts | itself |
| `catalog.json` | Rows 13 to 20 of the run group `camp.headless` | `catalog.test.cjs` |
| `catalog.test.cjs` | The eight names in the list `campRows`; no rule changed | itself |
| `07-SCENARIOS.md` | Section "Buildings, bell and job list (specification 17.9)" | read only |

Nothing was restated or deleted. The older `phase07.*` rows of the document are out of date and were not touched.

## Place of the document

`catalog.test.cjs` accepts only `.planning/phases/07-camp-economy-and-development/07-SCENARIOS.md` as the procedure of a
camp row, so a procedure in the task folder is refused. The text is therefore a section of that file, before
"Step discipline".

## What each case proves, and what it cannot

| Case | Proves | Cannot prove |
| --- | --- | --- |
| places | Limit 6, 16, 6 with the standing barracks; six refusals without a charge; a job frees no place; nobody leaves | The words on the sign |
| night-inside | The count of a building is the people inside; both buildings used; guard outside; empty at dawn | Pictures of doors and windows |
| bell | End 20 s after the last hostile; one ringing; work stops; club, bow or nothing by damage; same stash afterwards; one sound each | How loud the bell is; a guest who rings |
| sawmill | Closed job, two places, axe first, wood by time, evening trips, empty store | A full store of 20: one day gives at most 18 |
| workshop | Queue order, limit, taking back, no master, wood trips, evening carry, night, full shelf by day | The tiles and the progress bar |
| workers | Nothing moves without a worker; hammer out and back; three at most; repair to full | A guard with an axe (it is in `jobs`) |
| foraging | Nothing left to pick, place and time of the search, one allowed find, nothing at night | The chances of the finds |
| jobs | Each reason, counts at 40 people, choice of plus and minus, C1, keyboard to the last row and person, axe of a guard | The words, the mouse wheel, the scroll position |

The guard with an axe needs six melee warriors, because each holds two weapons and five of them use up the bats and
machetes. Only the camp of `camp-jobs` has enough people.

## Run groups and time

All eight join the run group `camp.headless` (one process, no window). By estimate, not measured: places 45 s,
night-inside 60 s, bell 80 s, sawmill 45 s, workshop 150 to 250 s, workers 45 s, foraging 100 s, jobs 60 s. Together
that is about 10 to 12 minutes more for one run of the group. The allowances of the eight add up to 1270 s, and the
whole group to 2420 s of the highest 3600 s.

## Bugs found

None in the game. Two weak spots of my own drafts were fixed before the commit:

- the foraging case waited for the end of a search that can go straight into the next one;
- the sawmill judge gave a fixed tolerance where somebody can go out during a step.

While wrapping long lines I also deleted two lines of the export list by mistake. They were restored before the first
run of the self-tests.

## Expected to fail until later

Nothing known.

## For rows 35 to 38

Selection: `node src/godot-game/tools/game-tests/check.cjs --group camp.headless`, or `--case camp.headless.<name>`.
Set `KZ_GODOT`. The first real run may trip over these points, which reading could not settle:

- **bell**: a stand-in must live when the bell rings, and the barracks must be in work at the second ringing. Both are
  checked and fail as `CAMP_PRECONDITION`. The pack must hold the clubs that are taken out (about four).
- **workshop**: 40 people make each step slower, so its time is the least certain. The judge also expects one load by
  day and compares every step of wood, queue and shelf.
- **jobs**: the Tab order from the last job row into the list of people, and one Enter for each person.
- **foraging**: a search finds nothing in 7 of 19 tries. The case waits until 45 s before dusk, so a run of bad luck
  can end it with `CAMP_WAIT`.
- **places**: about 14 arrows at the barracks need everybody east of it.
- **night-inside**: everybody must stand within 7 u of a building when the last one comes out.

## For part B

- Helpers exported by `camp-headless.cjs`: `workOf`, `orderBuilding`, `siteStands`, `ringBell`, `bellReady`, `openBench`,
  `craft`, `benchTile`, `takeItems`, `compact` and all judges (`judgePlaces`, `judgeInside`, `judgeNight`, `judgeCalm`,
  `judgeAlarm`, `judgeSawmill`, `judgeBench`, `judgeWorkers`, `judgeForaging`, `judgeJobLimits`, `judgePick`,
  `judgeGuardWeapons`). The judges take compact rows and touch no game.
- Control names: `CampWindow/CampPanels/CampContent/MainBell`; under `SitePanel/SitePanels/SiteBody/SiteColumn`:
  `BenchProducts/Craft_<item>`, `BenchStrip/Queue_<0 to 7>`, `BenchShelf/Ready_<item>`.
- Document: extend the section with a row in "Run groups" and a table with the same five columns. The list "Seen by a
  person only" names what a window case can take over: words, scrolling, pictures, bench tiles.
- Catalog traps: `catalog.test.cjs` counts the solo rows (8) and the LAN rows (3) and limits the solo budget to
  55 minutes. New rows change these counts. The list `campRows` holds the names in order. The procedure must be
  `07-SCENARIOS.md`. Only requirement IDs of phase 7 are allowed.
- The older rows of `07-SCENARIOS.md` still say `phase07.*`, fireside and roster.

## Checks run, with result

| Check | Result |
| --- | --- |
| `node --check` on the three changed scripts | passed |
| `check.cjs --list` | shows the eight cases in `camp.headless` |
| `camp-drivers.test.cjs` | 439 passed, 0 failed (427 before) |
| `survivors-drivers.test.cjs` | 197 passed, 0 failed |
| `catalog.test.cjs` | 45 passed, 0 failed |
| `basic.test.cjs` | 7 passed, 0 failed |
| `asset-bindings.cjs --check` | `PASS asset-bindings valid=180`; no pinned file changed |
| `basic.strict-build` before the commit | PASS 1/1 |

## Deviations

- The commit names Claude Opus 5.6 as co-author, because the session rule replaces the line of the brief.
- One commit instead of several: `catalog.test.cjs` and `camp-drivers.test.cjs` need the rows and the driver together.

## Not verified

No scenario case, no game start and no `dotnet test`. The self-tests prove that each judge refuses a broken trail. They
do not prove that the real game gives a good one.

## Self-Check: PASSED

The changed files exist and commit `f95896fd` is the head of the branch.
