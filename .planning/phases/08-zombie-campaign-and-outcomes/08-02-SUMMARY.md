---
phase: 08-zombie-campaign-and-outcomes
plan: "02"
subsystem: game-tests
status: complete
tags: [handoff, inspection-hub, scenario-driver, catalog]
requires: []
provides: ["group campaign.inspection with 11 required rows", campaign-inspection.cjs, campaign-drivers.test.cjs, mapSample]
affects: ["08-34 to 08-39 extend campaign-drivers.test.cjs", "08-42 runs the rows first"]
tech-stack:
  added: []
  patterns: [one entry in handoffActivations for each owner, expected values derived from the authored file when the recipe is built]
key-files:
  created:
    - src/godot-game/tests/scenarios/campaign-inspection.cjs
    - src/godot-game/tests/scenarios/campaign-drivers.test.cjs
  modified:
    - src/godot-game/tools/game-tests/catalog.cjs
    - src/godot-game/tools/game-tests/catalog.test.cjs
decisions:
  - "08-02: the long-text world row shows the missing-atlas diagnostic of IT-24, because the authored action asks for a diagnostic longer than one row"
metrics:
  completed: 2026-12-22
actuals:
  tokens: 13081
  tasks: 3
  commits: 3
plan_head_before: bb5cfa51270331b8d41d94bcbcf8e2b87ff6e95a
plan_head_after: aa7cffa07cf6028d88e75f2547b570341dbc9315
---

# Phase 8 Plan 02: Inspection rows Summary

**The 11 hand-off rows of owner 8 are required rows of the group `campaign.inspection`. One driver opens each resource with real input and compares what the hub writes from the authored file. No row has run yet: the hub opens a window, and the first run is in 08-42.**

Commits:

- `34c85ad0` test(08-02): require the hub rows of the campaign and drive the first one
- `9d08c8aa` test(08-02): add the other world rows of the inspection hub
- `aa7cffa0` test(08-02): add the map rows of the inspection hub and pin the exact list

## The 11 rows, none of them proved yet

All IDs start with `asset-pipeline.UIH.`.

| Row | Resource | Stimulus | Expected state | Allowance |
| --- | --- | --- | --- | --- |
| `WORLD-ITEM-PREVIEW.empty` | category Items | Search for `IT-NO-DATA` | 0 rows, count line with the recovery hint, no selected resource, no preview | 85 s |
| `WORLD-ITEM-PREVIEW.loading` | `IT-07` | Press Recheck | Operation text, Cancel enabled, "Pack incomplete — Loading", no old preview | 85 s |
| `WORLD-ITEM-PREVIEW.error` | `IT-11`, then `world.assembled` | Remove `assets/equipment/items-11-24.png` | Error with code and path in the status, path in the failure list; the world still opens | 140 s |
| `WORLD-ITEM-PREVIEW.overflow` | `world.assembled` | Zoom 8x, Home and End on the pan slider, scroll the body | Pan −2560 and 2560, art scale and position follow, the body scrolls | 140 s |
| `WORLD-ITEM-PREVIEW.long-text` | `IT-24` | Remove the same atlas | The whole diagnostic in `Identity`, wrapped, selectable, details collapsed | 85 s |
| `UI-FIXTURE-PREVIEW.empty` | `UI-20` | Sample `fixture.empty` | Its reason, scope and legend; 0 markers; "No living teammate available to follow." | 85 s |
| `UI-FIXTURE-PREVIEW.loading` | `UI-20` | Sample `fixture.loading` | Its reason, scope and legend; 0 markers; nobody to follow | 85 s |
| `UI-FIXTURE-PREVIEW.error` | `UI-20` | Sample `fixture.error` | Its reason; 4 players, 2 known portals, 2 defences | 85 s |
| `UI-FIXTURE-PREVIEW.partial` | `UI-20` | Sample `fixture.partial` | Its reason; 2 players, 2 known portals, 2 defences | 85 s |
| `UI-FIXTURE-PREVIEW.overflow` | `UI-20` | Sample `fixture.overflow`, then the mouse wheel | 4 players, 2 portals, 2 defences; the map scrolls to its last line | 140 s |
| `UI-FIXTURE-PREVIEW.long-text` | `UI-20` | Sample `fixture.long-text` | The whole text in a label that wraps | 85 s |

Budget of the group: 1100 s for the rows, 10 s of reset for each row and 60 s for the session, together 1270 s. The limit of the runner is 3600 s.

The two `.populated` rows of owner 4 stay planned for Phase 11, as before.

## Checks

- `node --test` on `catalog.test.cjs`, `campaign-drivers.test.cjs` and `camp-drivers.test.cjs`: 442 passed, 0 failed.
- `basic.strict-build`: passed. `basic.repository`: passed.
- The tests can fail. Six rules were broken for a moment, one after the other, and each time a test failed: no restore of the atlas, a wrong node name, a wrong pan end, hidden portals counted, a sample used by two rows, a missing row. The driver was then restored byte by byte.
- The engine was asked without a window (`--headless`, a small scratch scene, deleted afterwards): a click gives the slider the focus, Home and End set −2560 and 2560, and `item_count`, `selecting_enabled` and `wrap_mode` are properties that the remote inspector can read.

## Changed assertion

`HandoffActivation_OtherOwners_KeepTheirRowsAndGroups` loops over the owners 5 and 9 instead of 5, 8 and 9, and its count no longer adds the rows of owner 8. These rows are required since U-11 and have their own two tests. No other existing line of the test file changed.

## Deviations from the plan

1. **`error`: the code is only in the status.** The plan expects `WORLD_INSPECTOR_MISSING` also in the failure list. `InspectionRoot.Read` writes the path and "missing or oversized resource" there, without the code. The row expects what the presenter writes.
2. **`long-text` removes the atlas.** The authored action is "Expose diagnostic identifier exceeding one row". No ordinary identity is that long, so the row shows the diagnostic of `IT-24`. It restores the atlas like the `error` row.
3. **`error` has 140 s instead of 85 s.** It has two steps, but it types two IDs, one with 15 characters.
4. **`overflow` has five steps.** Zoom, each pan end and the body scroll are separate checks, so a failure names its cause.
5. **`leaveFirst` compares with the first `map.` sample.** `UI-20` opens with that one, not with the first sample of the file. No row needs this step today; a self-test covers it.

## Open points

- First run in 08-42. A repair there may touch `campaign-inspection.cjs`, its self-tests and the allowances. The authored JSON, the hub and the shared drivers stay as they are, unless the run proves a defect in them.
- The allowances are estimates from the measured rows of Phase 6. 08-42 records the first real durations.
- After the `error` and `long-text` rows the hub remembers `IT-11` and `IT-24` as failed until someone presses Recheck. No other row of the group opens these two items.

## Self-Check: PASSED

The four files exist, and the three commits are in the history.
