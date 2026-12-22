---
phase: quick-261221-lnw
plan: 06
subsystem: verification
status: complete
tags: [edge-tests, phase-7-R02, wall-border, refuge-fallback, coverage-restore]
requires: ["261221-lnw-05"]
provides:
  - "CampWorldTests: Phase07_E005 to Phase07_E011 (R02 wall border and refuge fallback) restored"
  - "edge-check.cjs 07 exits 0 again (168 of 168 resolved edges have a test)"
affects: []
tech-stack:
  added: []
  patterns: []
key-files:
  created:
    - src/godot-game/tests/verification/CampWorldTests.cs
  modified: []
decisions:
  - "Only the seven edge tests come back; the other nine tests of the deleted Phase07WorldTests stay deleted (outside this plan; see Findings)"
  - "No CampSerialGroup collection: the original class did not use the serial group"
metrics:
  duration: "about 15 min"
  completed: 2026-12-22
actuals:
  tokens: 4500
  tasks: 1
  commits: 1
plan_head_before: 7b08f041f79fef929d04677f00c5af3a582b89d6
plan_head_after: e8eee992e0841d93d0b5090961cd00ab14ec49e1
---

# Quick 261221-lnw Plan 06: Restore the Phase 7 wall-border edge tests Summary

The seven Phase 7 R02 edge tests (inclusive wall border and danger distance, towers and frames never set a border, refuge fallback per side, outer-to-inner-to-refuge order, positive health and exact subunits, stable border across republication and restore, concurrent wall losses and a same-step double hit) are back as `CampWorldTests`, with every assertion and expected value unchanged.

## What was done

- Read `Phase07WorldTests.cs` at `7639e7d7^`. `git grep` found no `Phase07_E005` to `Phase07_E011` method anywhere at the base. Plan 109 of 261208-1vt deleted the whole class on purpose (CONTEXT Q13: "it reads `.tscn` lines"). The decision record `docs/architecture/decisions/0001-enforcement.md` lists only "the world test that pinned the Godot copy of the travel limit" as dropped and keeps "every behavior test". The seven edge tests are pure behavior tests, so restoring them fits that record.
- Created `src/godot-game/tests/verification/CampWorldTests.cs` (class `CampWorldTests`, namespace `KingdomZombies.Verification.Tests`, `[Trait("Tier", "1")]`). The method names stay `Phase07_E005_...` to `Phase07_E011_...` (D1).
- Only names changed, to match the 261208-1vt refactor and the plan 02 class renames: `RunWorld.Defense/Hostile/Point` became `WorldDefense/WorldHostile/WorldPoint`, `FoundationSession.RunPublication` became `RunPublication`, `RunCampDefinitions.SiteMap` became `SiteMap`, `RunCombat.Aim/Status` became `CombatAim/CombatStatus`, `RunProjectiles.Impact/Kind` became `ProjectileImpact/ProjectileKind`, and `Phase06MeleeTests` became `SurvivorsMeleeTests`. The private helpers are copied as they were. Helpers that only the dropped tests used are left out.

## Verification

| Gate | Command | Result |
| --- | --- | --- |
| Strict build | `check.cjs --case basic.strict-build` | PASS 1/1 |
| Edge census 07 | `edge-check.cjs 07` | exit 0, E005-E011 map to `CampWorldTests` methods, no EDGE_TEST_MISSING |
| Edge census 06 (control) | `edge-check.cjs 06` | exit 0 |
| Seven tests | `dotnet <Verification.Tests.dll> --filter-class KingdomZombies.Verification.Tests.CampWorldTests` (after `--print-env sh`) | total 7, succeeded 7, failed 0, skipped 0 |

`dotnet test --filter` does not work in this repository: the .NET 10 SDK rejects VSTest under Microsoft.Testing.Platform. The xUnit v3 executable filter that `basic.cjs` uses works instead.

## Deviations from Plan

None. The plan executed as written. The verification command used the repository's own xUnit executable filter (`--filter-class`), because the plan's example `dotnet test --filter` is not supported on this SDK.

## Findings (outside this plan)

- The 261208-1vt Q13 deletion also removed nine other behavior tests of `Phase07WorldTests` that no current test covers under the same name: `TravelLimit_SnapshotAndPlacement_AcceptEdgesOnly`, `TravelLimit_MismatchedDesignEdges_RejectSessionStart`, the four `AuthoredCamp_*` tests (production seeding, destroyed portal, snapshot round trip and plain session) and the two `SurvivorBarriers_*` tests. Only `TravelLimit_DesignEdges_MatchEveryLayer` read `.tscn` lines. Some of these may be covered by other classes, such as `CampSafetyTests` and `CampDefinitionsTests`; this was not audited. They have no SPEC edge ID, so `edge-check` does not report them.

## Known Stubs

None.

## Self-Check: PASSED

- FOUND: src/godot-game/tests/verification/CampWorldTests.cs
- FOUND: e8eee992 (ancestor of HEAD)
