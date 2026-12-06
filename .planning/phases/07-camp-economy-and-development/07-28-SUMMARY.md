---
phase: 07-camp-economy-and-development
plan: "28"
subsystem: game-tests
tags: [scenarios, rendered, catalog, camp-window, lan, draw-observer]
status: complete
requires:
  - phase: 07-camp-economy-and-development
    provides: "07-13 camp window and control paths; 07-18 People and Food sales; 07-24 site panel and Main tab; 07-25 CampCues, campWorldCues and campArt; 07-27 phase07-headless helpers (advance, waitCamp, ledger, cueEntries, convergence), camp-works, camp-name fixture-attack and the declared rendered groups"
provides:
  - "FoundationDrawObserver reports the CampWindow, SitePanel and CampCues layers and a tooltip field on every observed control"
  - "phase06-rendered.cjs: copy(id, values) over TXT-01 (CAMP_COPY), camp layers and camp.pending.opening in settledView, stash() through the camp window, E168 Escape steps"
  - "phase07-solo.cjs: eight solo rendered cases, the shot wrapper with the action-row rule, budgetMs and the rendered camp helpers"
  - "phase07-lan.cjs: three host-plus-guest cases and three planned four-player bodies, contest (CAMP_CONTEST), campPrivacy (CAMP_PRIVACY), converge, budgetMs"
  - "catalog: eleven required owner-7 rendered rows (no phaseEnd) and three planned owner-11 variants"
  - "07-SCENARIOS Rendered groups: shared rules, solo and LAN rows, four-player variants, OQ5 decision, budgets, changed Phase 6 rendered regressions"
affects: [07-29, 07-30, 07-31, Phase 11]
tech-stack:
  added: []
  patterns:
    - "Rendered drivers record committed frames through 07-27's stream with a 40 ms puller, so long draw waits never lose frames"
    - "Every Phase 7 picture goes through one shot wrapper: settledView plus the uncovered HUD action row"
key-files:
  created:
    - src/godot-game/tests/scenarios/phase07-solo.cjs
    - src/godot-game/tests/scenarios/phase07-lan.cjs
    - .planning/phases/07-camp-economy-and-development/07-28-SUMMARY.md
  modified:
    - src/godot-game/game/foundation/FoundationDrawObserver.cs
    - src/godot-game/tests/scenarios/phase06-rendered.cjs
    - src/godot-game/tests/scenarios/phase06-solo.cjs
    - src/godot-game/tests/scenarios/phase06-lan.cjs
    - src/godot-game/tests/scenarios/phase06-drivers.test.cjs
    - src/godot-game/tests/scenarios/phase07-drivers.test.cjs
    - src/godot-game/tools/game-tests/catalog.json
    - src/godot-game/tools/game-tests/catalog.test.cjs
    - .planning/phases/07-camp-economy-and-development/07-SCENARIOS.md
key-decisions:
  - "07-28: rendered phase07 rows carry no phaseEnd (OQ5); owner 7 selects them at the Phase 7 end and impact.phase07 later"
  - "07-28: rendered LAN runs a host and one guest; the three .four-player forms are planned owner-11 rows with no Phase 7 credit"
  - "07-28: hintFits accepts the hint sentence at the start of a line, because host and solo append the delivered rest sentence on the same line"
  - "07-28: a stash backpack is equipped by dragging it onto equipment_backpack; the delivered item menu of a stash bag offers only Open and Close"
  - "07-28: every allowance stays at the plan's starting value (solo 2 860 000 ms, LAN 1 350 000 ms); every 07-27 analog gives less"
requirements-completed: []
actuals:
  tokens: 59000
  tasks: 4
  commits: 7
plan_head_before: 3e3ac0b28ba485d0f1be0d6079186b310aa4b5b2
plan_head_after: 39d68fa31629e12a590c724d2133c988fe8f1464
duration: 38min
completed: 2026-12-02
---

# Phase 7 Plan 28: Phase 7 rendered drivers Summary

**Eleven rendered camp rows (eight solo at 1280×720, three on a host and one guest) with planned four-player variants, the draw observer and shared settled view extended to the camp window, site panel and world cues, and the Phase 6 rendered drivers moved to the camp window. All of it is proven window-free; the rows first run in 07-31.**

## Performance

- **Duration:** about 38 min (11:02Z to 11:40Z, 2026-12-02)
- **Tasks:** 4 of 4 (Task 1 tracer, Tasks 2 to 4 TDD)
- **Files:** 2 drivers created, 9 files modified (3 578 insertions, 41 deletions)

## Accomplishments

- **Task 1, tracer (d2ae0cc).** The observer appends `CampWindow`, `SitePanel` and `CampCues` to its layer list and reports `tooltip`. `phase06-rendered.cjs` gains `copy(id, values)` and judges the three camp layers and `camp.pending.opening`. `phase07-solo.cjs` holds the `shot` wrapper, `actionRowUncovered`, `campHeader`, `sameHeader`, `hintFits`, `inside`, `emptyPoint`, the camp input helpers, `budgetMs` and the window case. Catalog row `phase07.solo.window`. Nine new Node tests. Tracer gate: the automated verify was re-run on the committed tree (257/257), so the slice was proven before expansion.
- **Task 2 (RED 0e99c77, GREEN 417b319).** `stash()` waits for `campWindow.AtMainBuilding` before E and resolves on the camp Stash tab. `escapeOrder` adds the four E168 steps. `phase06.solo.stash` and `phase06.lan.conflicts` use `NearbyTarget` and Close camp, and the LAN spectator clamp is ±4 480 px. The catalog texts of the three changed Phase 6 rows were updated.
- **Task 3 (RED f0ec1ba, GREEN e564758).** Seven solo cases: people, sales, sites, repairs, main, night and danger. Added the frame recorder, `cueSpan`, `eventsSince`, the cue-entry judges, `openSite`, `structureAttack` and `aimedAttack`. Seven catalog rows. 07-SCENARIOS "Shared rules" and "Solo rows".
- **Task 4 (RED 99bb7a5, GREEN 39d68fa).** `phase07-lan.cjs`, three LAN rows and three planned variants, three new catalog contract tests and the 07-27 test extensions. 07-SCENARIOS LAN rows, four-player variants, OQ5, budgets and changed Phase 6 regressions.

## Rows, variants and allowances

| Run group | Order | ID | Mode | Allowance (ms) | Allowance source |
|---|---|---|---|---|---|
| phase07.solo | 1 | phase07.solo.window | camp | 240 000 | start value; 07-27 clock 2 987 → 70 000 |
| phase07.solo | 2 | phase07.solo.people | camp-works | 360 000 | start value; roles 2 562 → 70 000 |
| phase07.solo | 3 | phase07.solo.sales | camp | 180 000 | start value; sales 5 805 → 70 000 |
| phase07.solo | 4 | phase07.solo.sites | camp-works | 420 000 | start value; walls 26 840 + clearing 140 491 → 300 000 |
| phase07.solo | 5 | phase07.solo.repairs | camp-works | 420 000 | start value; repairs 60 678 → 150 000 |
| phase07.solo | 6 | phase07.solo.main | camp-works | 420 000 | start value; main-tiers 37 845 → 120 000 |
| phase07.solo | 7 | phase07.solo.night | camp | 300 000 | start value; hunting 10 193 → 80 000 |
| phase07.solo | 8 | phase07.solo.danger | camp-breach | 240 000 | start value; safety 5 668 → 70 000 |
| phase07.lan | 1 | phase07.lan.purchase | camp | 360 000 | start value; LAN races 31 870 → 110 000 |
| phase07.lan | 2 | phase07.lan.sales | camp | 360 000 | start value; races 31 870 → 110 000 |
| phase07.lan | 3 | phase07.lan.sites | camp-works | 360 000 | start value; orders 47 172 → 130 000 |
| phase07.lan.four-player | 1–3 | phase07.lan.{purchase,sales,sites}.four-player | as base | 480 000 each | planned owner 11 |

The rule is the slower 07-27 run × 1.4 + 60 000, rounded up to 10 000 ms. Solo runs were 3793371a and 92515557; LAN runs were 278e6f8c and 93a4dd06. Every analog gives less than the plan's starting value, so none was raised. Budgets are as follows:

- Solo: 120 000 session + 8 × 20 000 reset + 2 580 000 = 2 860 000 ms, within the 55-minute cap.
- LAN, the three base rows: 180 000 + 3 × 30 000 + 1 080 000 = 1 350 000 ms.

## Gates (before → after)

| Gate | Before | After | Run / revision |
|---|---|---|---|
| `check.cjs --case basic.strict-build` | not run | PASS 1/1 | 2f20fad2-1553-4821-ad65-a4e68ae6fd8e (Task 1 tree) |
| `verification/check.cjs --case engine.source-policy` (extra, observer) | not run | PASS 1/1 | 18b0c4fb-e677-47fb-b16a-06d3996837c0 |
| `node --test` phase07-drivers + phase06-drivers + catalog | 07-27 close: 75 (catalog + phase07-drivers) | 257 → 268 → 276 pass, 0 fail after Tasks 1, 2, 3 | d2ae0cc, 417b319, e564758 |
| `node --test` catalog + phase07-drivers + phase06-drivers + basic | 07-27 close: 226 | 309 pass, 0 fail | 39d68fa |
| `check.cjs --list` | exit 0 | exit 0, no `CATALOG_` | every task |
| `select group phase07.solo` | throws SELECTION_GROUP | `phase07.solo.window` (Task 1), then the eight ids in order, `true true` | |
| `select group phase07.lan` / `--case …sales.four-player` | throws SELECTION_GROUP | `phase07.lan.purchase,phase07.lan.sales,phase07.lan.sites` / `planned` | |
| Phase-end 7 over `git diff origin/dev...HEAD` | n/a | `20 false` (11 Phase 7 + 9 Phase 6 rendered, no owner 11), no SELECTION_UNKNOWN_IMPACT | 39d68fa |
| `check.cjs --group phase07.solo` / `--group phase07.lan` without review | n/a | `gated` / `gated` (no `Selected`, no run directory) | |
| Phase 6 selections | unchanged | `phase06.solo.world,…movement,…inventory,…stash,…combat,…life` and `phase06.lan.population,…conflicts,…succession` | |
| Acceptance greps | 0 | `"CampWindow"`, `"SitePanel"`, `"CampCues"`, `TooltipText` each 1; `copy('camp.pending.opening')` 1; solo `named('CloseInventory')` 1, `CloseCamp` 2; LAN `named('CloseInventory')` 0, `CloseCamp` 1, `Math.max(-320` 0, `4480` 1; rendered `AtMainBuilding` 1, `close camp window` 1; `run.picture(` 1 in solo, 0 in LAN; 8 `phase07.solo.` ids; 3 four-player run-group rows; 07-SCENARIOS 8 H2 | |

The plan ran no window, rendered group, rule suite, `--phase-end`, `--pr` or binding writer. `.local/runs/game-tests` grew by exactly one directory: the strict-build run 2f20fad2. That is a basic check, and no rendered run directory was created. phase07-headless.cjs, phase07-headless-lan.cjs, phase07-inspection.cjs, catalog.cjs, scenario-group.cjs and check.cjs are unchanged.

## Delivered names that differ from the plan text

- **Tab ids:** `Stash`, `People`, `Food` and `Main` (FoundationCampInteraction.Tab), as planned.
- **Copy IDs used:**
  - `camp.survivor.name` ("Survivor {ordinal}");
  - `camp.people.group-heading` with `camp.role.unassigned` and `camp.people.group.<role>`;
  - `camp.people.requirement-item.bow` inside `camp.people.waiting-detail`;
  - `camp.food.in-stash`, `camp.food.unit-price`, `camp.food.proceeds` and `camp.food.after` (the quote labels `InStash`, `UnitPrice`, `Proceeds`, `StashAfter`);
  - `camp.site.frame` (no-benefit line), `camp.work.repair`, `camp.work.upgrade` and `camp.work.none`;
  - Close camp is `camp.close`.
- **Control names:**
  - People header: `FiresideCount`, `PopulationCount`, `CarriedMoney` and `RecruitReason`. Detail: `Detail/DetailBody/JobReason`. Groups: `Roster/RosterRows/Group_<key>` in the order unassigned, gatherer, hunter, melee-warrior, warrior-archer, controlled.
  - Main tab: `MainTier`, `MainHealth`, `MainWorkLine`, `MainOrdersEmpty` and `MainOrder_<kind>`.
  - Food tab: `FoodEmptyHeading` and `FoodEmptyBody`.
- **campArt part keys:**
  - walls: `site-wall`, then `wall-1-frame`, then `wall-1`, and `wall-1-ruin` when destroyed;
  - main: `tier-N-intact`;
  - clearings: `intact`, `marked-paid`, `chopping`, `cleared-stump`, and `falling` during the fall;
  - plants: `stock-n`;
  - portals: `active`;
  - archers: `<guard slot>:<body frame>`.
  Work poses are drawn by FoundationActorArt and are not listed in campArt.
- **Cue keys:** `Work:<site>`, `Waiting:<site>`, `Repair:<site>`, `Nightfall:<id>` and `Danger:<id>`. `Shown` entries are `{EventId}:{Kind}:{Subject}`.
- **AU-14 completion:** identified by route suffix `wood-complete` and `metal-complete`.

## RunCombatFixture finding (Phase 6 modes)

The `field`, `bow`, `life`, `far` and `wire` modes take the non-camp branch of `RunCombatFixture.Create`: a plain `FoundationSession` with the fixture hostiles and kit, and no camp sites or People records. `IsCamp` is false for them. So no NPC upkeep or hauling (07-15, 07-19) changes `phase06.lan.population` or `succession`. `population` uses an ordinary start (`startLan(state, null)`) and takes no stash item. Both rows stay unchanged.

## Deviations from Plan

1. **[Rule 3 - Blocking] 07-27 headless contract narrowed in Task 1, not Task 4.** `Phase07Catalog_HeadlessRows_MatchDriversAndContract` filtered rows by the `phase07` tag alone, so row 1 broke Task 1's own gate. The row's tags are fixed by the plan, so the test now filters rows whose tags include `headless`. This is the plan's Task 4 instruction applied early (d2ae0cc).
2. **[Rule 3 - Blocking] 07-27 impact test and planned variants (Task 4).** `Phase07Catalog_Impact_SelectsOnlyPhase07Rows` compared the selection with every `phase07`-tagged row, and that set now includes the planned variants, which are never selected. The test now compares with the required rows and also asserts that every variant is omitted as planned. No claim was weakened.
3. **[Delivered behavior] Hint line.** On host and solo, `WorldHint` puts the reach text and the rest sentence on one line (`Main building in reach (E). Safe to rest.`), and a guest gets the reach text alone. `hintFits` therefore accepts the copy as a whole line or as the sentence that starts a line. The test pins both forms, and the window row asserts that the stash sentence is gone.
4. **[Delivered behavior] Equipping a stash bag.** The item menu of an external bag offers only Open and Close. `equipBag` therefore drags the stash IT-23 onto `equipment_backpack` instead of using an item-menu option. 07-31 confirms the drop target.
5. **[Choreography] Window row.** The bag is equipped before the berries are withdrawn, so the bag window has an item to right-click.
6. **[Delivered behavior] Opening dawn (07-27 deviation 1).** No Dawn CampEvent exists on day 1. The night row therefore asserts no Dawn event and no AU-20 entry before the first nightfall, instead of one day entry.
7. **[Delivered behavior] Work poses.** FoundationActorArt draws work poses outside campArt. The sites row asserts the Work cue and campArt structure keys, and leaves the pose to 07-31's image notes.
8. **[Choreography] Sites selector.** E opens the nearest site. The row chooses the other site (`SiteChoice_left_wall_1`, or `SiteChoice_left_tower_1` when E opened the wall), so the title always changes, as 07-27 deviation 6 did.
9. **[Interface] `contest` takes an extra `corrected` flag** for the unsent path, and `campPrivacy` returns the number of judged frames.
10. **[Choreography] Night stepping.** `stepTo(ends − 1000, [ends], {window: 60 000})` gives far steps until 60 s before nightfall and near steps after that.
11. **[Test fix] EmptyPoint fixture.** The expected grid point is x 656 (the grid starts 8 px inside the Surface). The RED commit had x 648.

## Received hand-offs adjusted, with reasons (verbatim from the plan)

- **07-18 long-name ellipsis and Unicode names (UIC-21, UIC-24), and 07-24 long site-title ellipsis and tooltip.** D-22 names every survivor `Survivor {ordinal}`, and production loads only TXT-01. The expanded TXT-02 catalog is loaded only by the inspection hub. No production input yields a name or title long enough to ellipsize, or a Unicode name. The rendered rows assert every roster name and site title unclipped, and the ellipsis, tooltip and Unicode proofs stay 07-18's and 07-24's Tier-1 tests (E154, UIC-21).
- **07-13 guest hint observation.** It is judged in `phase07.lan.purchase` (main building) and `phase07.lan.sites` (site) instead of in the Phase 6 LAN driver, so that Phase 6 drivers read no Phase 7 copy. The observation and the 97 px budget are unchanged.
- **07-18 stale-sale race on a host and one guest.** Physical input reaches one window at a time, so a genuinely stale request depends on delivery timing (B-14: no 250 ms assumption). The row sends both Sell clicks back to back from one resting draw pair and judges by the Phase 6 resting-draw rule. The guaranteed stale rejection stays with 07-06 and 07-18 at Tier 1 and with 07-27's four-peer race. Each rendered run records which path occurred.
- **07-24 body scroll.** It is judged only when a site body actually overflows y 640 at 1280×720 with TXT-01 text. Otherwise the evidence records `bodyFits: true`.
- **07-15 and 07-19 notes for Phase 6 rendered drivers.** No change is needed. The field, bow, life and far fixtures are plain sessions without NPC autonomy, and `phase06.lan.population` takes no stash item (Task 2 confirms and records this).

## Hand-offs to later plans (verbatim from the plan)

- **07-29 (review).** Review:
  - the observer change (read-only, observation-scoped);
  - the shared helper changes that alter the Phase 6 rendered regressions (`stash`, `escapeOrder`, `settledView`);
  - the rendered drivers' preconditions and contest judges.
  Rendered runs stay forbidden until the review is clean.
- **07-30 (bindings).**
  - `FoundationDrawObserver.cs` changed: run `current-replay.cjs --write`.
  - `catalog.json`, `phase06-rendered.cjs`, `phase06-solo.cjs`, `phase06-lan.cjs` and both new drivers need `ac08-bindings.cjs --write` last.
  This plan runs no binding writer.
- **07-31 (phase end).**
  - The Phase 7 selection includes the eleven rendered rows (owner 7, `due in this phase`) and every `phase06.solo` and `phase06.lan` row (changed regressions: the driver and the shared helper changed). The four-player variants stay planned owner 11 and are not run.
  - Run the groups at 1280×720 on Windows after the clean review, with two window slots for LAN.
  - Write agent image notes per picture: the highlight, warning color, cue placement under panels and produced art. Make no listening verdict (A-15).
  - Set every rendered allowance to at least 1.4 × its first measured duration. Record any `CAMP_PRECONDITION` choreography repair and which contest path each LAN run took.
- **Phase 11.** Owns the three `phase07.lan.*.four-player` variants.

### Added by execution

- **07-29.** Also review these:
  - `hintFits`, which accepts the copy as the start of a hint line;
  - the drag equip of a stash bag (`equipBag`);
  - the `contest` signature, which includes `corrected`;
  - the 40 ms frame puller in `record()`.
- **07-30.** These changed test files also join the binding chain: `phase06-drivers.test.cjs`, `phase07-drivers.test.cjs` and `catalog.test.cjs`.
- **07-31.** The drivers have not run yet, so expect first-run choreography repairs. These are the assumptions to check first:
  - the `equipment_backpack` drop target;
  - contested clicks sent to two windows back to back without a focus change between them;
  - the `People` roster click on rows below the visible scroll area;
  - the exterior-hunter precondition at nightfall;
  - the nearest-survivor precondition in the danger row.

## Threat model

- T-07-136: rows are required only with a self-tested driver, the variants are planned owner 11, and A-IDs appear only as `sourceIds`. Pinned by `Phase07Catalog_RenderedRows_MatchDriversAndContract`, `Phase07Catalog_RenderedLan_HostAndOneGuestOnly` and 07-27's `Phase07Catalog_ReleaseRows_StayPlannedForPhase10`.
- T-07-137: `finish` requires physical input, and `picture` binds the capture to its draw.
- T-07-138: `budgetMs` caps each driver, and both rendered groups are review-gated (`gated`).
- T-07-139: `campPrivacy` and `run.privacy`.
- T-07-140: the observer adds only layer names and one read field (strict build, engine.source-policy).

No new trust boundary.

## TDD Gate Compliance

| Task | RED | GREEN | RED evidence |
|---|---|---|---|
| 2 | 0e99c77 | 417b319 | 4 tests failed on their target assertions: the stash selector wait (RENDERED_DEADLINE), the missing E168 steps, the 320 px clamp, and the CloseInventory source |
| 3 | f0ec1ba | e564758 | `cueSpan is not a function`; the group and allowances held only `phase07.solo.window` |
| 4 | 99bb7a5 | 39d68fa | 10 failures: `phase07-lan.cjs` missing, no `phase07.lan` rows, the eleven-row selection at 8 |

## Known Stubs

None. The drivers are complete procedures. Their first execution is 07-31's, by plan.

## Cleanup

No game run directory or imported-game payload was created. The strict-build run 2f20fad2 (108 KB) and the verification run 18b0c4fb (161 KB) are reports and stay until phase end. The scratch row builders are in the session scratchpad, outside the repository.

## Self-Check: PASSED

- Files exist: `phase07-solo.cjs` and `phase07-lan.cjs`.
- Commits d2ae0cc, 0e99c77, 417b319, f0ec1ba, e564758, 99bb7a5 and 39d68fa are ancestors of HEAD.
- The catalog holds 8 `phase07.solo.*` rows and 6 `phase07.lan*` rows.
- `git rev-list --count 3e3ac0b..39d68fa` is 7.
