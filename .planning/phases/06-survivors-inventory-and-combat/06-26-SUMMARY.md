---
phase: 06-survivors-inventory-and-combat
plan: "26"
subsystem: ui
tags: [godot, csharp, rendered, layout, settled-view, gap-closure, d-50]
status: complete

requires:
  - phase: 06-15
    provides: "Run 3 (31e62718, solo 52d77d2c, LAN 1ba3d2be) and the verifier's human items 3-5 and 8 that this plan closes"
provides:
  - "Stash pager, nearby list pager, spectator follow row, Close inventory and bag window headers laid out from the controls' real minimum sizes, so every control draws whole, apart from its siblings and inside its panel"
  - "A settled-view gate that rejects clipped or covered text, overlapping interactive siblings, interactive controls outside their panel or the screen, and an unbuilt or hidden authored appearance layer, with driver tests built from the Run 3 records"
  - "D-50: A-05, A-22, A-23 and A-27 are carried by Phase 10 release acceptance with no Phase 6 credit"
  - "A clean reviewed revision 71fe736 and its fresh phase-end run 85473c2c (155 of 164, the 9 failures the expected scoped-out rows)"
affects: [06-verification, 10, 11]

actuals:
  tokens: 109749  # chars/4 over git diff 2912a82..e1ecdcc (438,996 chars, of which 363,884 in the execution range; mostly planning records and binding rederivations)
  tasks: 4
  commits: 28     # git rev-list --count 2912a82..e1ecdcc; execution alone (2912a82..90cda29) is 14; the completion docs commit is one more
plan_head_before: 2912a82533aedaa0f8a866f2b8bc5e21b11d9218
plan_head_after: e1ecdcc263af98647db7a6f92ed56f53d1d56fe6

tech-stack:
  added: []
  patterns:
    - "Rows of controls are placed with Flow from GetCombinedMinimumSize() after AddChild, never from hand-written widths; right-aligned buttons use Math.Max(Size.X, minimum.X)"
    - "FoundationDrawObserver records interactive and bounds for each control; an interactive control is clipped when a later visible interactive sibling covers it or it leaves its nearest Panel ancestor (within 1280x720), with rows under a ScrollContainer exempt (bounds null)"
    - "settledView waits for every World actor and corpse to have a visible authored node, so no phase06 picture is taken during the appearance build"
    - "Each new engine call in a presenter begins with _gateway.RequireThread() and gets an exact path, type and signature presenter permit in EngineAccessPolicy; the pinned FoundationDrawObserver production method list stays unchanged"

key-files:
  created:
    - .planning/phases/06-survivors-inventory-and-combat/06-26-SUMMARY.md
  modified:
    - src/godot-game/game/foundation/FoundationDrawObserver.cs
    - src/godot-game/game/foundation/FoundationSpectatorPanel.cs
    - src/godot-game/game/foundation/FoundationInventoryWorkspace.cs
    - src/godot-game/game/foundation/FoundationInventoryWorkspace.External.cs
    - src/godot-game/game/foundation/FoundationInventoryWorkspace.Layout.cs
    - src/godot-game/game/foundation/FoundationInventoryInteraction.cs
    - src/godot-game/tests/scenarios/phase06-rendered.cjs
    - src/godot-game/tests/scenarios/phase06-drivers.test.cjs
    - src/godot-game/tests/verification/EngineAccessPolicy.cs
    - src/godot-game/tools/verification/required-cases.json
    - src/godot-game/tools/gameplay-checks/required-cases.json
    - docs/code/engine-generated-spans.json
    - .planning/PROJECT.md
    - .planning/phases/06-survivors-inventory-and-combat/06-CONTEXT.md
    - .planning/phases/06-survivors-inventory-and-combat/06-VERIFICATION.md
    - .planning/phases/06-survivors-inventory-and-combat/06-RENDERED-EVIDENCE.md
    - .planning/phases/06-survivors-inventory-and-combat/06-REVIEW.md
    - .planning/ROADMAP.md
    - .planning/STATE.md

key-decisions:
  - "D-50 (creator, 2026-11-30): A-05, A-22, A-23 and A-27 are carried by Phase 10 release acceptance (ROADMAP Phase 10 criterion 3) with no Phase 6 credit; the catalog owner stays 6 because acceptanceRows derives it, so no catalog change"
  - "The bow-seed placeholder was a capture-timing defect, not a game defect: the authored layer builds one subject per frame and shows after all eleven exist; the fix is a settled-view appearance condition, and the game is unchanged"
  - "The arrow in flight cannot be captured with the stash case's overlapping-target fixture (it exists for one committed frame); the fixture and capture timing stay unchanged, and the creator accepted the captures without an arrow"
  - "GR-01 (P3) is accepted by the orchestrator and carried forward as gate hardening, not repaired in Phase 6"
  - "The post-review rerun is the full selected set, not a focused set: local-testing step 7 requires the whole selected set after repairs, and the 164-check phase-end selection contains all 88 affected checks"
  - "The creator keeps the inspection hub after release (PROJECT.md Key Decisions)"

metrics:
  duration: "About 13.5 h on 2026-11-30 (02:00Z plan commit to 15:28Z), including the 4 h 42 min phase-end run 85473c2c"
  completed: 2026-11-30
---

# Phase 6 Plan 26: Rendered layout, appearance capture and settled-view gate repairs Summary

**The stash pager, spectator follow row, Close inventory and bag window headers now lay out from real control sizes, the bow captures show the authored survivor and bowman, and the settled-view gate rejects covered, escaping and placeholder views; the reviewed revision `71fe736` passed its phase-end run `85473c2c` with 155 of 164, the 9 failures being the rows scoped out before Run 3.**

## Performance

- **Plan commit:** 2026-11-30T02:00:55Z (`2912a82`)
- **Execution:** `f357bcb` 02:06Z to `90cda29` 07:24Z, with diagnostic runs `cb25e265`, `f98b9107` and `44c26c6b`
- **Review, fixes and re-review:** `cbff84c` to `71fe736`
- **Phase-end run `85473c2c`:** 10:10:58Z to 14:52:50Z (16912.166 s)
- **Creator judgments recorded:** `441e642` (round 1) and `e1ecdcc` (round 2)
- **Tasks:** 4
- **Commits:** 28 before this completion commit (14 in execution)

## Accomplishments

- **Defects proven before any change.** Each cause was proven from the Run 3 records (`31e62718`, solo `52d77d2c`, LAN `1ba3d2be`):
  - **Covered controls.** Godot never draws a control smaller than its themed minimum size, and the hand-written widths were smaller. Each control grew, and a later sibling drew over it. The stash pager asked for 84/58/105/84 px but drew Previous 824–934, page field 912–1004, Go to page 1046–1177 and Next 1154–1238. The spectator row drew Previous teammate 38–273 under Next teammate 228–418. The same scan found Close inventory (1090–1260, past the panel edge at 1256) over the nearby target button, and Close bag over the move grip in every bag window.
  - **Why the gate missed them.** `ObserveControl` compared a control's text with its own grown rect, which always fits. It never looked at a sibling drawn on top or at the panel edge, and `settledView` had no overlap rule.
  - **Bow-seed placeholder.** The authored layer builds one subject per frame and stays hidden until all eleven exist (frame 404, about 360 ms in). `combat-ready-14` (frame 396) and `combat-fired-15` (frame 400) were taken during the build, as were `inventory-equipped-4` and `nearby-outline-0-8`. The game is right after the build; the captures were early.
  - **No arrow in flight.** Both melee hostiles stand on the survivor, and an arrow stops at the first eligible hit, so it exists for one committed frame. No fixed capture can hold it with this fixture.
- **Gate (`f357bcb`).** `ObserveControl` reports `interactive` and marks an interactive control clipped when a later visible interactive sibling covers it or it leaves its panel. `settledView` rejects a run-layer text without the flag, overlapping interactive siblings of one parent, and any world actor or corpse without a visible authored node. `SettledView_OverlappingOrPlaceholder_Rejected` uses the Run 3 rects and the bow build-up: six of its nine subtests fail against the previous gate, and all pass now.
- **Layouts (`aa7d9c9`, `50310c5`).** `Flow` places each row from the combined minimum sizes. The stash pager uses compact 8 px button padding and a two-character page field. The spectator card widens to fit both teammate buttons. Close inventory is right-aligned inside the panel with the target button below it. Bag windows are at least 352 px wide. Pager captions are created unwrapped, so "of 2" sits in its row.
- **D-50 (`e81c4de`).** Recorded in 06-CONTEXT; 06-VERIFICATION item 8 and the Gate 2 omission line cite it.
- **Review fixes.** The fresh deep review (`cbff84c`) found GC-01 (P2) and GC-02 to GC-05 (P3). All were fixed, and the re-review (`2cf9959`) found only GR-01 (P3), which the orchestrator accepted in `71fe736`.
- **Runs.** Three diagnostic runs passed 9 of 9 (no credit). The phase-end run `85473c2c` on the reviewed `71fe736` passed 155 of 164 with 0 blocked. All six solo, all three LAN (host and one guest, D-49), all six headless, the package, the 18 handoff inspections, both Critical smoke cases and every affected `gameplay-checks.rendered` and `lan-checks.rendered` case passed.
- **Creator judgments.** The creator accepted all 31 judgment items on the [judgment page](https://claude.ai/artifact/FxCsZwPaND7Pmoqrz19Kn3): 22 in round 1 (P1–P4, H14/H16/H17/H18, six character preview states, eight collection states) and 9 in round 2 (six solo and three LAN groups from `85473c2c`).

## Task Commits

1. **Task 1, settled-view gate:** `f357bcb`
2. **Task 2, layouts:** `aa7d9c9`, then `50310c5` (caption fix found by the first diagnostic run)
3. **Task 3, D-50:** `e81c4de`
4. **Task 4, rederivations, engine access permits and evidence:** `af344c5`, `f9adc4f`, `e72de25`, `f1c4a1c`, `7dd67b9`, `5dd6169`, `5aa0ef1`, `66d01ce`, `8406518`, `90cda29`

After execution:

- **Creator round 1 and hub decision:** `441e642`
- **Review:** `cbff84c`
- **Review fixes:** `07dc186` (GC-01), `2aadb3c` (GC-02), `6ded45b` (GC-03), `4999623` (GC-04), `08d59f4` (GC-05); rederivations `ffc7ab2` and `c385446`; fix note `dafef1b`
- **Re-review and acceptance:** `2cf9959`, `71fe736`
- **Phase-end run record:** `432c18f`
- **Creator round 2:** `e1ecdcc`

## Files Created/Modified

- `FoundationDrawObserver.cs`: the `interactive` flag, `Obstructed` and, after GC-01, `Enclosure` with the recorded `bounds`.
- `FoundationSpectatorPanel.cs`: `Arrange` sizes the card from the follow row and the teammate list from the real row height (GC-01).
- `FoundationInventoryWorkspace*.cs`, `FoundationInventoryInteraction.cs`: `Flow`, `Compact` and `Caption`, the pagers, Close inventory, the target button and the bag window headers.
- `phase06-rendered.cjs`, `phase06-drivers.test.cjs`: the settled-view rules and their tests. The no-window test count grew from 185 to 194, then to 208.
- `EngineAccessPolicy.cs`: presenter permits for the new engine calls.
- `required-cases.json` (verification and gameplay-checks), `engine-generated-spans.json`: rederived bindings.
- `06-CONTEXT.md` (D-50), `06-VERIFICATION.md` (items 8 and the creator judgments), `06-RENDERED-EVIDENCE.md` ("Gap closure 06-26" and "Post-review focused rerun"), `06-REVIEW.md` (review, re-review and acceptance), `PROJECT.md` (hub decision).

## Decisions Made

See key-decisions above. D-50 and the hub decision are creator decisions. The GR-01 carry-forward is an orchestrator acceptance of a P3 finding.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] Page total drawn under the pager row**
- **Found during:** Task 4, first diagnostic run `cb25e265`
- **Issue:** "of 2" drew at 27×91 px under the row. A label created through `TextLine` enters the tree word-wrapped and keeps its wrapped minimum size for that frame.
- **Fix:** `Caption` creates the label unwrapped.
- **Commit:** `50310c5`

**2. [Rule 3 - Blocking] Engine access permits for the new presenters**
- **Found during:** Task 4, no-window gate `528d2286`
- **Issue:** Five cases failed (`basic.repository`, both `core.permissions`, `verification.rules`, `verification.engine`) because `Obstructed`, `Flow`, `Compact`, `Caption` and the spectator `Arrange` had no permit. The first attempt added `Obstructed` to the observer's production method list. That failed `lan-checks.core.permissions` (`84ed13d9`), which pins the list exactly.
- **Fix:** `Obstructed` became an instance method guarded by `RequireThread`, and all five became exact presenter permits by path, type and signature. The pinned production list is unchanged.
- **Files modified:** `src/godot-game/tests/verification/EngineAccessPolicy.cs`, `FoundationDrawObserver.cs`. These were outside the plan's file list.
- **Commits:** `7dd67b9`, `66d01ce`; rerun `5308ebbd` passed 7 of 7

### Review fixes

These fixes came from the fresh review of the plan's delta. They are not plan deviations, but they changed source after the plan's own runs:

- **GC-01 (P2):** the teammate list was sized for 30 px rows, but rows draw 42 px high, so three teammates would leave the card and the screen. Fixed by sizing from the real row height (card 342–696, list ending at 688). The gate gained `Enclosure`, `bounds` and the `escaping` rule against the nearest `Panel` ancestor and the screen.
- **GC-02 to GC-05 (P3):** a test for the outside-panel half on its own, a test for a built but hidden layer, right-aligned widths from `Math.Max(Size.X, minimum.X)`, and the corrected subtest count in the evidence.

### Scope

- **The post-review rerun ran the full selected set.** [Local testing](../../../docs/workflow/local-testing.md) step 7 requires the whole selected set after repairs, and the 164-check phase-end selection contains all 88 affected checks. One invocation was therefore both the focused and the final pass.
- **PROJECT.md** gained the creator's keep-the-hub decision (`441e642`), which is outside the plan.

## Issues Encountered

- **No-window gate failures.** The first no-window gate failed five cases, and its rerun failed one, both on engine access permits (deviation 2).
- **Expected failures in the phase-end run.** `85473c2c` had 9 failures, exactly the rows scoped out before Run 3, with the same causes:
  - `asset-pipeline.runner.prelaunch-source` (D-46);
  - the eight deferred Phase 4 recipe cases: `audio.feasibility`, `media.conversion`, `media.scale`, `bodies.b-wide`, `bodies.complete-fit`, `buildings.defense-state`, `export.profile` and `export.layout`.
- **Edge census.** `edge-check 6` reports 132.

## Open Items

- **GR-01 (P3, gate hardening, carried forward in 06-VERIFICATION):**
  - **Problem.** `bounds: null` exempts an interactive control from both the panel and the screen check, and the JS gate accepts `null` on any path. No test runs `Enclosure` or `Obstructed`. Two C# mutants survive all tests.
  - **Hardening.** Restrict `bounds: null` to the four storage `/Rows/` paths (`CarriedStorage`, `NearbyChoices`, `NearbyStorage`, `BagStorage`). Add a native regression test for `Enclosure`/`Obstructed`.
- **Review notes (not findings):**
  - The `ScrollContainer` exemption skips the scroll container itself, and a row wider than its viewport is not seen.
  - Tall wrapped label rects persist for `TextLine` and `LabelAt` labels.
  - Covering across parents is not detected, for example the item tooltip over the nested pouch's Close bag.
  - Page numbers of three or more digits scroll inside the two-character field.
  - `_choiceHeight = 36` is an unused initializer.
- **Unobserved case.** No three-teammate or four-player session has been observed. The four-player variants are Phase 11 cases (D-49).
- **Carried from 06-25 and 06-15.** These open items are unchanged and listed in 06-VERIFICATION.

## User Setup Required

None.

## Next Phase Readiness

All 26 Phase 6 plans are complete. The next step is the phase 6 verification re-run on this branch. Nothing was pushed in this completion step.

## Self-Check: PASSED

- `06-26-SUMMARY.md`, `06-RENDERED-EVIDENCE.md` (with "Gap closure 06-26" and "Post-review focused rerun (2026-11-30)") and `06-REVIEW.md` (with the review, re-review and acceptance) exist.
- `plan_head_before` `2912a82`, `90cda29`, `71fe736` and `plan_head_after` `e1ecdcc` are ancestors of HEAD, as are all the commits listed above.
- The commit count is measured: `git rev-list --count 2912a82..e1ecdcc` is 28.
