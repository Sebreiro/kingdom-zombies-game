# Deferred items: quick task 261221-lnw

## From plan 02

- **`edge-check.cjs 07` fails before and after this task: `EDGE_TEST_MISSING E005, E006, E007, E008, E009, E010, E011`.**
  The phase 7 SPEC edge table marks E005 to E011 (requirement R02: inclusive wall border, empty-wall refuge and live
  fallback) as `resolved`. Their tests lived in `Phase07WorldTests.cs`, which commit `7639e7d7` (quick task 261208-1vt,
  PR #25) deleted without moving the seven `Phase07_E005_` to `Phase07_E011_` methods anywhere. No such method exists
  at `65b98bd8` (the base of this task), so the rename did not cause the failure. Phase 7 census now: 168 resolved
  edges, 161 tests found, 7 missing. Phase 6 passes: 132 of 132.
  Fix options, outside this task: restore the seven R02 edge tests, or record a dated disposition change in the
  phase 7 SPEC edge table through a creator-approved history exception. The final verification command list
  (`261221-lnw-VERIFY-COMMANDS.md` section 3 step 2) expects `edge-check.cjs 07` to exit 0 and will report this.
  **Resolved by plan 06 (commit `e8eee992`):** the seven tests are restored, unchanged except for type names, as
  `CampWorldTests` (`Phase07_E005_` to `Phase07_E011_`). `edge-check.cjs 07` exits 0 (168 of 168) and the seven tests
  pass. The deleted class also held eight non-edge behavior tests (`TravelLimit_SnapshotAndPlacement_AcceptEdgesOnly`,
  `TravelLimit_MismatchedDesignEdges_RejectSessionStart`, the four `AuthoredCamp_*` and the two `SurvivorBarriers_*`
  tests) plus `TravelLimit_DesignEdges_MatchEveryLayer`, which read `.tscn` lines and stays deleted (261208-1vt Q13).
  The plan 06 SUMMARY "Findings" counted these as "nine".
  **Resolved by review fix WR-01:** the eight behavior tests are restored, unchanged except for type names, as
  `CampTerritoryTests`. They cover `RUN_WORLD_EDGES`, `RUN_CAMP_PORTAL` and the "barriers are never captured" check
  again, and all eight pass.
