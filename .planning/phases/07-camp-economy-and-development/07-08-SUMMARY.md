---
phase: 07-camp-economy-and-development
plan: "08"
subsystem: core
tags: [csharp, world, travel-limit, camera, borders, portals, barriers, dt-09, tier-1]

requires:
  - phase: 07-camp-economy-and-development
    provides: "07-01 RunCamp Territory and Sites sections with their With* copy helpers and RunPublication.Camp; 07-02 RunCampDefinitions.SiteMap (edges, portals with blocker rects, walls, towers, clearings); 07-05 protocol version 3 and RunProjections CampLeft/CampRight"
provides:
  - "RunWorld.TravelLimitSubunits = 320 000, the one travel bound for locomotion, roster, snapshot, hostile placement and LAN evidence, checked against DT-09 at session start (RUN_WORLD_EDGES)"
  - "FoundationSpectator PixelsPerUnit 16, AuthoredArtScale 2, HalfViewportPixels 640, TravelLimitSubunits, CameraLimitPixels 4 480; both cameras and the ±5 120 px ground"
  - "RunWorld.SurvivorBarrier / SurvivorBarriers / WithSurvivorBarriers, derived from the territory on every RunPublication"
  - "RunCampTerritory.Authored/BarrierShape/Barriers/WithBarriers, RunCampSites.Authored/SideOf; CreateFromResources seeds the authored DT-09 camp"
  - "rendered.cjs portalFaces() and the rendered.world clamp at ±99 000"
  - "Tier-1 Phase07WorldTests with edges E005 to E011"
affects: [07-10, 07-11, 07-17, 07-21, 07-23, 07-25, 07-26, 07-28, 07-31]

actuals:
  tokens: 20000
  tasks: 4
  commits: 4
plan_head_before: 46f42f5b110d4b8a03635456a9d06595658358f8
plan_head_after: 0ef5b5c0255a06952f98ec7e63abc5a423032c0f

tech-stack:
  added: []
  patterns:
    - "Derived world state: SurvivorBarriers are recomputed from the territory's Portal.Active in the RunPublication constructor and never persisted; the same RunWorld instance is kept when nothing changed"
    - "One compiled limit with a startup equality check against packaged design data, and Tier-1 pins tying the Godot copies to the Core constant"

key-files:
  created:
    - src/godot-game/tests/verification/Phase07WorldTests.cs
  modified:
    - src/godot-game/core/RunWorld.cs
    - src/godot-game/core/RunLocomotion.cs
    - src/godot-game/core/FoundationSnapshot.cs
    - src/godot-game/core/RunSnapshotCodec.cs
    - src/godot-game/core/FoundationSession.cs
    - src/godot-game/core/RunCampTerritory.cs
    - src/godot-game/core/RunCampSites.cs
    - src/godot-game/game/foundation/FoundationSpectator.cs
    - src/godot-game/game/foundation/FoundationView.cs
    - src/godot-game/game/foundation/FoundationWorld.tscn
    - src/godot-game/game/foundation/FoundationNativeRegression.cs
    - src/godot-game/tools/gameplay-checks/rendered.cjs
    - src/godot-game/tools/lan-checks/evidence.cjs
    - src/godot-game/tests/verification/FoundationMovementTests.cs
    - src/godot-game/tests/verification/FoundationLanProtocolTests.cs
    - src/godot-game/tests/verification/Phase06SnapshotTests.cs

key-decisions:
  - "Portal barriers are a new survivor-only RunWorld.SurvivorBarriers collection, not RunWorld.Blockers: Blockers are solid terrain for arrows, melee and access, while DT-09 portals block survivors only; the territory's Portal.Active is the single authority and barriers are derived, never persisted"
  - "07-02's SubunitRect keeps DT-09's downward orientation, so barriers flip y: minimum (X + rect.X, -(rect.Y + rect.Height)), maximum (X + rect.X + rect.Width, -rect.Y); DT-09 [-1,-64,2,70] gives (x - 1 000, -6 000) to (x + 1 000, 64 000)"
  - "RunCampTerritory.WithBarriers validates the derived world whenever it adds or changes barriers, so an ID clash introduced by derivation rejects inside TryPublish instead of publishing an unvalidated world"

requirements-completed: [WORLD-05]

duration: 75min
completed: 2026-12-01
status: complete
---

# Phase 7 Plan 08: World Extent, Authored Camp and Live Borders Summary

**One DT-09 travel limit (±320 000 subunits) now bounds locomotion, the roster, the run snapshot, hostile placement and LAN stop evidence, and session start rejects packaged edges that disagree with it. Both cameras follow actors across the whole map over a ±5 120 px ground, with the 8 px/u → 16 px/u art scale pinned at 2. A production start seeds the authored camp: six active portals with derived survivor barriers, sixteen unbuilt wall and tower sites, and six clearings. Edges E005 to E011 prove the live border on the authored wall positions through the delivered `RunWorld.Borders()`.**

## Performance

- **Duration:** about 75 min (2026-12-01)
- **Tasks:** 4 of 4
- **Files:** 1 created, 16 modified (906 insertions, 53 deletions)

## Accomplishments

- **Task 1, tracer (610d37a):** `RunWorld.TravelLimitSubunits`; `RunLocomotion.BoundedMotion`, `Walk` and `Move`, `FoundationSnapshot.ValidateParticipant` and `RunWorld.CoordinatesValid` read it. FoundationMovementTests walk to exactly ∓320 000 (rightward over 120 000 ms, then back to 317 000). New `Roster_TravelLimitEdges_AcceptOnlyInside`; the malformed-envelope list rejects ±320 001. Tracer gate: the automated verify passed (strict build; FoundationMovementTests 2/2, FoundationLanProtocolTests 2/2, Phase06WorldTests 6/6) before expansion.
- **Task 2 (a929944):** FoundationSpectator constants and clamp; FoundationView `Project` clamps the target and camera at ±`CameraLimitPixels` and converts with `PixelsPerUnit`; Ground and GroundLine span ±5 120 px; native `MarkerCases` sit at ±`TravelLimitSubunits`, and FINITE_CAMERA_RECOVERY accepts 640 ∓ 4 480; rendered.world clamps at `portalFaces()` with distance-based deadlines.
- **Task 3 (615dac5):** `ValidSurvivor` and `TryAddHostile` bounds, the RUN_WORLD_EDGES start check, `travelLimitSubunits` in `STOP_POSITION_BOUNDS`, the Phase06SnapshotTests limit hostile, and the new Phase07WorldTests with the three TravelLimit proofs and E005 to E011.
- **Task 4 (0ef5b5c0255a06952f98ec7e63abc5a423032c0f):** survivor barriers, authored seeding and the six AuthoredCamp/SurvivorBarriers proofs.

## Final names and signatures

No rename against "Artifacts this phase produces".

- **RunWorld:** `internal const long TravelLimitSubunits = 320_000`; `internal readonly record struct SurvivorBarrier(string id, Point minimum, Point maximum)` with `Id`, `Minimum`, `Maximum`; `internal ImmutableArray<SurvivorBarrier> SurvivorBarriers`; optional last constructor parameter `IEnumerable<SurvivorBarrier>? survivorBarriers = null`; `internal RunWorld WithSurvivorBarriers(ImmutableArray<SurvivorBarrier> barriers)`. `WithHostiles`, `WithDefenses` and `WithAnchors` carry the barriers. `Validate` adds barrier IDs to the unique set, `FixturesValid` checks barrier boxes through the new private `ValidBox` (shared with Blockers), and `OccupiesId` includes barriers. `Borders`, `CampBorders`, `Safety`, `SafeGroundRest` and `Reachable` are unchanged.
- **RunCampTerritory:** `State Authored(RunCampDefinitions.SiteMap map, IReadOnlyCollection<string> destroyedPortals)` (RUN_CAMP_PORTAL on an unknown or repeated ID); `RunCampDefinitions.SubunitRect BarrierShape(SiteMap map)` (RUN_CAMP_PORTAL_BLOCKER); `ImmutableArray<RunWorld.SurvivorBarrier> Barriers(State state, SiteMap map)`; `RunWorld WithBarriers(RunWorld world, State state, SiteMap map)`. `Validate` also requires the world's barriers to equal `Barriers(state, root.Definitions.Camp.Sites)` (problem `PORTAL_BARRIER`) and calls `root.World.Validate()`.
- **RunCampSites:** `State Authored(SiteMap map)`, `Side SideOf(RunCampDefinitions.Side side)` (RUN_CAMP_SIDE for an undefined value).
- **FoundationSession:** internal constructor gains `bool authoredCamp = false, IEnumerable<string>? destroyedPortals = null`; private static `StartCamp(world, definitions, sessionKey, authoredCamp, destroyedPortals)` throws `ArgumentException("RUN_CAMP_DESTROYED_WITHOUT_AUTHORED")` for a non-empty list without `authoredCamp`, seeds, derives and validates. `CreateFromResources` passes `authoredCamp: true` on the ordinary and the observed world; the DEBUG fixture path and `CreateObserved` stay unseeded. The `RunPublication` constructor sets `World = RunCampTerritory.WithBarriers(world, camp.Territory, definitions.Camp.Sites)`.
- **FoundationSpectator:** `internal const int PixelsPerUnit = 16`, `AuthoredArtScale = 2`, `HalfViewportPixels = 640`, `internal const long TravelLimitSubunits = 320_000`, `internal const double CameraLimitPixels` = 4 480.
- **rendered.cjs:** exported `portalFaces()` returns `{left: -99000, right: 99000}` for DT-09; private `walkDeadline(target, from)`.
- **evidence.cjs:** `const travelLimitSubunits = 320000`.
- **Diagnostics:** `RUN_WORLD_EDGES`, `RUN_CAMP_PORTAL`, `RUN_CAMP_PORTAL_BLOCKER`, plus `RUN_CAMP_SIDE`, `RUN_CAMP_DESTROYED_WITHOUT_AUTHORED` and the snapshot problem `RUN_SNAPSHOT_CAMP_PORTAL_BARRIER`.

## Barrier orientation

07-02's `SubunitRect` stores DT-09's authored orientation (y grows downward, ground at 0), so the derivation flips y. DT-09's shared blocker rect is `[-1,-64,2,70]` u, giving for a portal at x: minimum `(x - 1 000, -6 000)`, maximum `(x + 1 000, 64 000)` subunits. right.portal.1 spans (99 000, -6 000) to (101 000, 64 000); left.portal.1 spans (-101 000, -6 000) to (-99 000, 64 000). Both are asserted in `AuthoredCamp_ProductionStart_SeedsSitesPortalsAndClearings`.

## Hand-offs to later plans (verbatim)

- **07-10 (barrier collision and routes).** `RunLocomotion` stops a living non-hostile survivor's contact x at the near face of the first active barrier in its direction, at every height (DT-09 `extendsAllJumpHeights`):
  - moving right from x ≤ `Minimum.X`, it stops at `Minimum.X`;
  - moving left from x ≥ `Maximum.X`, it stops at `Maximum.X`.
  Hostile survivors (zombie stand-ins), wildlife and arrows ignore `SurvivorBarriers`. `Trace` must apply the same stop. rendered.world asserts exactly ±99 000 for the first portals. A route from x₁ to x₂ crosses an active portal when a barrier lies between them.
- **07-11 (camp fixtures).** The camp modes construct the session with `authoredCamp: true` and, for the destroyed-portal variant, `destroyedPortals` listing DT-09 portal IDs.
- **07-17 (structures).** It seeds the main-building structure with its Defense health, and creates wall and tower Defense rows only when a frame starts. Borders stay `RunWorld.Borders()`. Phase07WorldTests builds Defense rows with the six-argument constructor; if 07-17 changes that constructor, it updates these tests.
- **07-23 and 07-25.** Authored pixel data (DT-11 sockets, DT-09 and map.json art) converts to runtime pixels with `AuthoredArtScale` 2 at `PixelsPerUnit` 16 (C-07 socket half stays with 07-23).
- **07-26 (hardening).** The plain-constructor sessions in `Phase07CampSeamTests`, `Phase07CampWireTests` and `Phase07SaleTests` stay empty by design. The authored-start coherence (a whole authored camp round trip and guest projection of Sites and Portals) is 07-26's to prove; this plan proves the codec round trip of the authored territory only (B-18).
- **07-28 (rendered drivers).** `tests/scenarios/phase06-lan.cjs` duplicates the spectator clamp in its `center` helper at ±320 px. It must become ±4 480 px (`FoundationSpectator.CameraLimitPixels`) before phase06.lan runs at the phase end. 07-28 already owns that file.
- **07-09 (same wave, note only).** `FoundationMovementTests` and `Phase06WorldTests` step the clock by the whole remaining `long` range, so the clock tick must compute day and phase arithmetically rather than per boundary.
- **07-31 (phase end).** rendered.world, the native projection regression (`lan-checks` regression-browser) and the lan-checks evidence rows are reselected as changed regressions.

Additional note for 07-10 and 07-26: Phase 6 Tier-1 classes that start through `CreateFromResources` (Phase06Load, Inventory, Melee, Movement, Population tests) now run in the authored camp. All of them passed unchanged in `basic.pure`, because nothing reads `SurvivorBarriers` yet. Once 07-10's collision lands, any such test that walks a survivor beyond ±99 u will stop at the barrier.

## Plan-close verification

| Command | Revision | Invocation | Result |
|---|---|---|---|
| `node src/godot-game/tools/workspace-cleanup.cjs` | 0ef5b5c | n/a | 121.2 GiB free on the checkout drive, 12.9 GiB on the profile drive |
| `node src/godot-game/tools/game-tests/check.cjs --pr` (first attempt) | 0ef5b5c | `5c4d0c03-9597-4e76-a0d7-5dcf4385d908` | FAIL 0/4 with "Source changed during execution": I appended the 07-08 entry to `.planning/WINDOWS.md` while it ran. Not a code failure; re-run below |
| `node src/godot-game/tools/game-tests/check.cjs --pr` | 0ef5b5c0255a06952f98ec7e63abc5a423032c0f | `33e04bbd-2521-4dd5-afed-08f2fdd986a4` | Exit 0, PASS 4/4 (basic.strict-build, basic.repository, basic.pure, basic.headless), `failures` empty; `clean: false` only because of the uncommitted WINDOWS.md entry |
| `node src/godot-game/tools/game-tests/check.cjs --group phase06.headless` | 0ef5b5c | `0b3bd4ce-89d4-4c06-ae9f-d9bfbc825233` | Exit 0, PASS 6/6 (world, start, inventory, combat, lifecycle, lan-privacy) |
| Task 3 partial edge census (`node -e ... edge-check.cjs 7`) | 0ef5b5c | n/a | Exit 0. E005 to E011 are all discovered; only later plans' edges remain EDGE_TEST_MISSING |

Per-task cadence (test DLL with `PHASE1_ROOT` set; every run Failed 0, Skipped 0):

- Task 1: strict build `3ab2f6a8-0885-4726-8ea4-12824054523e` PASS; FoundationMovementTests 2/2, FoundationLanProtocolTests 2/2, Phase06WorldTests 6/6.
- Task 2: strict build `48e449f9-4dcc-40d7-a018-08d983e7e5f2` PASS; Phase06UiStateTests 9/9; `node --check rendered.cjs` 0; `portalFaces()` check 0; scene/camera check 0.
- Task 3: strict build `48e211a3-2b7b-485b-89ff-a3bc7a12382b` PASS; Phase07WorldTests 10/10, Phase06SnapshotTests 8/8; `timing.test.cjs` 7/7; stop-bound check 0; partial census 0.
- Task 4: strict build `349d76f8-d78f-4677-ba5b-71f85bcaea5b` PASS; Phase07WorldTests 16/16, Phase07CampSeamTests 21/21, Phase07CampWireTests 22/22, Phase06BowTests 12/12, Phase06LoadTests 7/7.
- No basic.pure fix under the verification rule was needed. No game window opened; no rendered group, rule suite, full census or binding chain ran.

Acceptance greps re-run: no `59000`/`59001` across Core, the foundation scene code, the verification tests and the two tools; `TravelLimitSubunits` 3 in RunLocomotion, 1 in FoundationSnapshot and RunSnapshotCodec; `RUN_WORLD_EDGES` 1; seven `Phase07_E0NN_` methods; `travelLimitSubunits` 2 in evidence.cjs; `portalFaces` 3+; no `min: -320, max: 320` in game/foundation; SurvivorBarrier 1, `WithSurvivorBarriers(` 1, both `Authored(` 1, `RUN_CAMP_PORTAL_BLOCKER` 1, `RunCampTerritory.WithBarriers(` 2, `authoredCamp: true` 1. `git diff --name-only 0ef5b5c^..0ef5b5c -- RunSnapshotDocument.cs Phase07CampSeamTests.cs Phase07CampWireTests.cs Phase07SaleTests.cs` prints nothing.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 2 - Correctness] WithBarriers validates a changed world**
- **Found during:** Task 4.
- **Issue:** `TryPublish` validates the candidate world before the `RunPublication` constructor derives barriers. A candidate whose Defense, Blocker, Hostile or Anchor ID equals an active portal ID would publish an unvalidated world with duplicate IDs.
- **Fix:** `RunCampTerritory.WithBarriers` calls `Validate()` on the derived copy whenever it adds or changes barriers. When nothing changed, it returns the same instance without extra work. The InvalidDataException is caught by TryPublish's existing handler, so the publication is unchanged.
- **Files modified:** RunCampTerritory.cs. **Commit:** 0ef5b5c.

**2. [Rule 3 - Analyzer shape] Layout adjustments**
- Constants follow the public test methods (SCR0008). `FINITE_CAMERA_RECOVERY` uses two comparisons, because a float relational pattern cannot take a double constant. `RunSnapshotCodec.ValidSurvivor` and `TryAddHostile` use plain comparisons for the same reason. `MarkerCases` uses a local `Edge` constant to stay within 120 columns.

**3. Test shape choices**
- E005 places the hostile at the probe's 12 000 / 12 001 subunit distance (probe -25 000, hostile -13 000 / -12 999).
- E011's first part commits each loss as a read-modify-write of the live world and asserts the header against that publication's own `CampBorders` after every commit. The second part fires both archers with a level aim at `(0, 0)` from +90 000; one Defense impact (22 on right.wall.2) is the only impact in the step.
- `TravelLimit_SnapshotAndPlacement_AcceptEdgesOnly` edits the hostile survivors' `Position` to ±320 001 (both rejected, previous publication kept) and to exactly 320 000 (accepted).
- `TravelLimit_DesignEdges_MatchEveryLayer` reads the two scene lines that follow the `Ground` and `GroundLine` node headers.

### TDD note

Tasks 1, 3 and 4 carry `tdd="true"` on an `execute` plan. As in 07-01 and 07-05 to 07-07, each task's tests were written with its implementation and committed in the same task commit, because the hooked strict build rejects test code that does not compile. This is recorded in `.planning/WINDOWS.md` (deviation entry for 07-08).

**Total deviations:** 1 correctness fix, plus analyzer and test shapes. **Impact:** none on the planned contract.

## Known Stubs

None. `SurvivorBarriers` stop nothing yet by design; collision is 07-10's (hand-off above).

## Threat surface

All new surface is covered by the plan's threat model: T-07-36 (roster and snapshot bounds), T-07-37 (barriers derived, never read from bytes, re-validated), T-07-38 (distance-based rendered.world deadlines, same-instance derivation), T-07-39 (RUN_WORLD_EDGES and the Tier-1 pins) and T-07-40 (internal constructor parameters only). No endpoint, protocol member, action kind or public type was added.

## Cleanup

The results above were recorded first. Then `node src/godot-game/tools/workspace-cleanup.cjs --apply --path <entry>` deleted the three `imported-game` payloads under `.local/runs/game-tests/33e04bbd-.../basic.headless/20f52ab9-.../`, `.local/runs/game-tests/0b3bd4ce-.../e21eb455-.../` and `.local/runs/game-tests/5c4d0c03-.../basic.headless/822349c0-.../`. All reports stay until the phase ends.

## How to reproduce

From the worktree root at 0ef5b5c, with `PHASE1_ROOT` set to that root for the DLL runs:

```
node src/godot-game/tools/game-tests/check.cjs --case basic.strict-build
dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class *Phase07WorldTests
dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class *FoundationMovementTests
dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class *FoundationLanProtocolTests
dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class *Phase06SnapshotTests
node --test src/godot-game/tools/lan-checks/timing.test.cjs
node src/godot-game/tools/game-tests/check.cjs --pr
node src/godot-game/tools/game-tests/check.cjs --group phase06.headless
node src/godot-game/tools/game-tests/edge-check.cjs 7
```

## Self-Check: PASSED

Phase07WorldTests.cs exists. Commits 610d37a, a929944, 615dac5 and 0ef5b5c are ancestors of HEAD.
