---
phase: 07-camp-economy-and-development
plan: "23"
subsystem: camp-guards
tags: [csharp, godot, camp, towers, guards, projectiles, snapshot, tier-1]
status: complete
requires:
  - phase: 07-01
    provides: "RunCampGuards seam (Slot, State, Data, Advance, Reconcile, Validate, rows) and the camp tick order"
  - phase: 07-02
    provides: "Typed DT-10 tiers and DT-11 profiles, sockets and main attachments"
  - phase: 07-05
    provides: "Public Guards rows built from RunCampGuards"
  - phase: 07-07
    provides: "camp-role request shape and SurvivorGone"
  - phase: 07-08
    provides: "FoundationSpectator.PixelsPerUnit and AuthoredArtScale"
  - phase: 07-10
    provides: "Phase07SafetyTests.Seed and the tick shape"
  - phase: 07-11
    provides: "Structure-attack witness that joins Arrow.SourceId to a Defense impact"
  - phase: 07-12
    provides: "Kind.Wildlife, HitsWildlife and the wildlife contact pass"
  - phase: 07-17
    provides: "Order lifecycle, Defense.Maximum, the Trace world argument and Phase07OrderTests helpers"
provides:
  - "RunDamage.SourceKind {Survivor, Structure} on hits, arrows and impacts, persisted and validated per kind"
  - "RunProjectiles.LaunchFrom: intrinsic friendly structural shots"
  - "Tower guard slots by completed tier (1, 2, 3) and the two tier-3 main attachments"
  - "Attacker memory (structure, hostile survivor, At) in the guards section"
  - "StructureTier.CollisionPixels (DT-10 collision.rect)"
  - "Edges E139 to E152"
affects: [07-24, 07-25, 07-26, 07-27, 07-29, 07-30]
actuals:
  tokens: 32000
  tasks: 4
  commits: 4
plan_head_before: ca44a8f241828820573385c9818e711d2fb5ac9f
plan_head_after: 7a4f4c919c1983d5d66e180d47c8ecb9bd4c2a34
tech-stack:
  added: []
  patterns:
    - "Guard slots are derived from mounts every tick: kept slots keep ReadyAt and target, new slots are ready at once"
    - "Source discriminator on Arrow, Hit and Impact with per-kind codec validation (RunCampGuards.ValidSource)"
key-files:
  created:
    - src/godot-game/tests/verification/Phase07GuardTests.cs
    - src/godot-game/tests/verification/Phase07AttachmentTests.cs
  modified:
    - src/godot-game/core/RunCampGuards.cs
    - src/godot-game/core/RunProjectiles.cs
    - src/godot-game/core/RunDamage.cs
    - src/godot-game/core/RunSnapshotDocument.cs
    - src/godot-game/core/RunSnapshotCodec.cs
    - src/godot-game/core/RunCampDefinitions.Structures.cs
    - src/godot-game/tests/verification/Phase07WildlifeTests.cs
key-decisions:
  - "The defended structure of a slot is the structure that hosts it: its tower, or the main building for attachments"
  - "Reconcile prunes attackers only; slots are re-derived by the next guards slot (07-05's seeded witness slot on a dead tower must survive a publish)"
  - "GUARD_SLOT_SOURCE keeps rules (b) target and (c) ReadyAt bound; rule (a) SlotId/ValidSource is left out because the 07-01 and 07-05 seeds use guard.left.tower.1"
  - "Phase07WildlifeTests passes sourceId and sourceKind to the Impact full constructor (compile fix under the standing authorization)"
patterns-established:
  - "Phase07GuardTests helpers: Tower, Hostile, Tracer, Root, Slots, Arrows, Impacts, Mounts, Health, Items, Combat, Kind, Arrow, Impact, Fall, Accept, SeedSlot, Animal, Shots, Section, Completion, Digit"
requirements-completed: [BUILD-07, BUILD-08]
duration: 40min
completed: 2026-12-01
---

# Phase 7 Plan 23: Structural Tower Guards and Main Attachments Summary

**Completed towers now field one, two or three intrinsic archers by completed tier. The completed tier-3 main building fields two tier-1 attachments that share its health. The guards slot of the camp tick fires each ready slot once at the nearest living hostile in range. At equal distance it prefers an attacker of its own structure, then the ordinal ID. The arrows are friendly and carry `SourceKind.Structure` and the slot ID. They start at the authored DT-11 socket, converted at 125 subunits per authored pixel. They spend and create no item, and they pass friends, defenses and animals. Arrow, hit and impact sources persist at snapshot Version 1 and are validated per kind. Edges E139 to E152 pass, and `--pr` passed 4/4 with 703 of 703 tests.**

## Performance

- **Duration:** about 40 min
- **Started:** 2026-12-01T21:54Z
- **Completed:** 2026-12-01T22:30Z
- **Tasks:** 4
- **Files modified:** 9 (2 created)

PLAN_HEAD_BEFORE: `ca44a8f241828820573385c9818e711d2fb5ac9f`.

## Task Commits

1. **Task 1 (tracer): one tower archer end to end:** `7aa6f7c` (feat)
2. **Task 2: persist and validate the source discriminator:** `1b41651` (feat)
3. **Task 3: targeting with attacker memory, edges E139 to E145:** `33fec10` (feat)
4. **Task 4: main attachments, edges E146 to E152:** `7a4f4c9` (feat)

The tracer gate re-ran the Task 1 verify (strict build, six focused classes, the HitsWildlife and LaunchFrom node checks) after the commit. It passed, so expansion continued.

## Delivered names and signatures

No symbol from "Artifacts this phase produces" was renamed. Every new symbol is internal.

- **RunDamage:**
  - `internal enum SourceKind { Survivor, Structure }`.
  - `Hit.SourceKind`, an optional last constructor parameter `sourceKind` that defaults to Survivor.
  - `Apply(inventory, definitions, survivor, sourceId, sourceHostile, raw, at, SourceKind sourceKind = SourceKind.Survivor)`.
- **RunProjectiles:**
  - `Arrow.SourceKind`, an optional last constructor parameter that defaults to Survivor.
  - `internal static Arrow? LaunchFrom(RunCombat.State combat, RunDefinitions definitions, long now, string sourceId, (decimal x, decimal y) origin, RunCombat.Aim aim, decimal damage)`.
  - A private `Velocity(origin, aim, rule)` helper, shared with `Launch`.
  - `Impact.SourceId` and `Impact.SourceKind`. The contact constructor copies both from the arrow. The full constructor gained the required parameters `sourceId` and `sourceKind`.
  - `HitsWildlife` returns `!arrow.Hostile && arrow.SourceKind == RunDamage.SourceKind.Survivor`.
  - The Apply survivor arm passes `sourceKind: contact.Arrow.SourceKind`.
- **RunSnapshotDocument:**
  - `ArrowData.SourceKind`, `HitData.SourceKind`, `ImpactData.SourceId` and `ImpactData.SourceKind`, all `required`.
  - `Version` is still 1.
- **RunSnapshotCodec:**
  - `ValidArrowSource` (problem ARROW).
  - The per-kind `ValidImpact` (ARROW_IMPACT).
  - The per-kind `ValidHit`, also used by FATAL_HIT.
  - Every problem name is unchanged.
- **RunCampDefinitions:**
  - `readonly record struct PixelRect(X, Y, Width, Height)`.
  - `StructureTier.CollisionPixels` (`PixelRect?`), an optional last constructor parameter.
  - `ReadCollision`: wall and tower tiers require exactly four integers. X and Y must be 0..4096, and Width and Height 1..4096. Main tiers must not carry `rect`. A violation reports `RUN_DEFINITION_INVALID content/config/structures.json: <tier>.collision`, for example `tower-2.collision`; this is the existing tier-prefixed shape.
- **RunCampGuards:**
  - `AuthoredPixelsPerUnit = 8` and `SubunitsPerAuthoredPixel = 125`.
  - `SlotId(structureId, socketId)`.
  - `record Mount(SlotId, StructureId, PostX, BodyX, ReleaseY, ReleaseReach, Facing, Profile)`.
  - `Mounts(RunCampSites.State sites, RunWorld world, RunDefinitions definitions)`.
  - `Release(Mount mount, RunWorld world, decimal targetX)`.
  - `Target(Mount mount, RunPopulation population, RunWorld world, ImmutableArray<Attacker> attackers)`. The attackers parameter was added for the Task 3 preference.
  - `ValidSource(FoundationSession.RunPublication root, string sourceId)`.
  - `record Attacker(StructureId, SurvivorId, At)`, `State.Attackers`, and `Data.Attackers` (`AttackerData[]`).
  - `Advance` and `Reconcile`.
  - Validate problems `GUARD`, `GUARD_SLOT_SOURCE` and `GUARD_ATTACKER`.

## Measured socket geometry

Values are subunits. A post is the structure X on the ground. Release height is measured above the ground. The release moves 1 500 toward the target, or along the socket facing when the target is level with the post.

| Mount | Frame anchor (px) | Body X | Release height |
| --- | --- | --- | --- |
| tower-1 guard-0 | (22, 48) | 0 | 6 625 |
| tower-2 guard-0 and guard-1 | (36, 64) | −1 750 and +1 750 | 6 750 |
| tower-3 guard-0, guard-1 and guard-2 | (48, 80) | −3 750, 0 and +3 750 | 8 250 |
| main.guard-left | tier-1 platform (−8 px), centre 80 px | post at main X − 11 000, body 0 | 6 625 |
| main.guard-right | tier-1 platform (168 px), centre 80 px | post at main X + 11 000, body 0 | 6 625 |

**Defended structure.** A slot's defended structure is the structure that hosts it: its tower, or `main` for both attachments. Each Defense impact from a hostile survivor's arrow on a Tower or Main structure records the pair (structure, survivor, latest At). The guards slot records these pairs from that step's impacts, then prunes them. Reconcile prunes them again at publish time. A pair is pruned when its survivor is no longer a living hostile, or when the structure's Defense is missing or not Living.

## Task 2 seed guard

The seeds in 07-01 (`Phase07CampSeamTests.SeedPeople`) and 07-05 (`Phase07CampWireTests.SeededCamp`) both use `{"Id":"guard.left.tower.1","StructureId":"left.tower.1","ReadyAt":250.5,"TargetId":null}` at elapsed 1 000.

- **Applied (GUARD_SLOT_SOURCE):**
  - (b) TargetId is null or names a hostile population survivor, alive or dead.
  - (c) ReadyAt is at most root elapsed plus 1 400, the largest DT-11 interval.
- **Left out:**
  - (a) Id equals `SlotId(StructureId, socket)` and passes `ValidSource`. The seeded ID `guard.left.tower.1` would fail it.
  - Handed to 07-26, together with renaming those two seeds to `left.tower.1.guard-0`.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] Phase07WildlifeTests compile fix**
- **Found during:** Task 2.
- **Issue:** The Impact full constructor now requires `sourceId` and `sourceKind`, as the plan specifies. `Phase07WildlifeTests` (07-12) built an Impact through that constructor.
- **Fix:** That call now passes `sourceId: Phase06MeleeTests.Owner, sourceKind: RunDamage.SourceKind.Survivor`. This is setup only. The claim is unchanged, and the edit was made under the standing orchestrator authorization.
- **Files modified:** src/godot-game/tests/verification/Phase07WildlifeTests.cs
- **Commit:** `1b41651`

**2. [Rule 1 - Correctness] Reconcile does not prune slots**
- **Found during:** Task 1.
- **Issue:** The plan says Reconcile drops slots whose structure has no Completed, Living Defense. Reconcile runs on every publish, including `TryReplaceRunWorld`. 07-05's `SeededCamp` seeds a slot on the destroyed `left.tower.1`, publishes a world replacement, and then asserts the Guards row. Pruning there would break `CampCollections_SeededCamp_SerializeEveryRow` and its neighbours.
- **Fix:** Reconcile prunes attackers only. Slots are re-derived by every guards slot, which runs after flight inside the same Step. Every in-Step destruction, including E142, E149 and E152, therefore still removes slots in that Step's publication. A slot row on a structure destroyed outside a Step stays until the next Step.
- **Files modified:** src/godot-game/core/RunCampGuards.cs
- **Commit:** `7aa6f7c`

**3. [Documented] Collision diagnostic shape**
- **Issue:** The plan quotes `...: collision`. The reader's existing shape prefixes the tier, so the message is `...: tower-2.collision`.
- **Fix:** The test asserts that exact message.

No other-plan test failed under Task 3. Every Phase 7 class passed in `--pr`, so nothing is handed to 07-26 under the Task 3 rule.

## Plan-close runs

The tested revision is `7a4f4c919c1983d5d66e180d47c8ecb9bd4c2a34`, on a clean tree.

- **Free space:** checkout drive 117.6 GiB and profile drive 12.5 GiB, so the check passed.
- **`node src/godot-game/tools/game-tests/check.cjs --pr`:** invocation `e488cee8-ef31-4dea-9d5c-74c481498d84`, **exit 0**, PASS 4/4.
  - basic.strict-build, basic.repository and basic.headless passed.
  - basic.pure ran **703 of 703** tests, with 0 failed and 0 skipped.
- **`node src/godot-game/tools/game-tests/check.cjs --group phase06.headless`:** invocation `b8636ced-76ee-42f2-953e-901d95a63473`, **exit 0**, PASS 6/6: world, start, inventory, combat, lifecycle and lan-privacy.
- **Partial edge census (Task 4 form):** exit 0. All fourteen of E139 to E152 were discovered. The census still reports E155 and E157 to E164 missing; they belong to other plans.
- **Per-task strict builds:** `305a00f7` (Task 1), `660a9604` (Task 2), `b1e504b7` (Task 3) and `b61471a2` (Task 4) all passed.
- **Focused classes, all with Failed 0 and Skipped 0:**
  - Phase07GuardTests 18 and Phase07AttachmentTests 8.
  - Phase07CampDefinitionsTests 15, Phase06BowTests 12, Phase06MeleeTests 14 and Phase07WildlifeTests 19.
  - Phase06SnapshotTests 8, Phase07CampSeamTests 21 and Phase07CampWireTests 22.
  - Phase07CampFixtureTests 42, Phase07StructureTests 15, Phase07OrderTests 11 and Phase07SafetyTests 22.
- **Reproduce:**
  - `dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class *Phase07GuardTests`, with `PHASE1_ROOT` set to the worktree root.
- **Cleanup:** the two `imported-game` payloads were deleted with `workspace-cleanup.cjs --apply --path`:
  - `.local/runs/game-tests/e488cee8-…/basic.headless/78aace91-…/imported-game`
  - `.local/runs/game-tests/b8636ced-…/241f5150-…/imported-game`
  - Every report was kept.

## Hand-offs to later plans (verbatim from the plan)

- **07-24 (site panel and Main building tab, same wave; consistent with its committed plan).** Show **Archers {n}** as the number of public Guards rows whose StructureId is the site, as 07-24 already plans. Show **Attached archers 2 (share the main building's health)** from the Guards rows with StructureId `main`. No other field is needed.
- **07-25 (world presenters).**
  - Draw each tower tier frame with its DT-10 collision bottom-centre at (site X, ground), and the main tier-3 frame centred on `MainBuilding.X`, both at `AuthoredArtScale` 2. Core uses the same anchors.
  - Draw a guard per Guards row at its socket or attachment and aim it at TargetId.
  - Play a release when a new Arrows row appears at that slot's release origin. Attachments get no health bar of their own.
  - No protocol member is needed (C-06 presentation half).
- **07-20 (upgrade, repair, rebuild, same wave; its committed hand-off to 07-23 is honoured, see Outline deviation 6).** Completed Upgrade and Rebuild orders get their guards in the same tick, and destruction removes them. Repair-under-damage scenarios must keep their stand-ins outside the 20/24/28 u range of completed towers and the tier-3 main posts, or account for guard shots.
- **07-19 (hunting, same wave).** Hunter and player arrows stay Survivor kind and keep hitting animals. Structure arrows pass animals.
- **07-26 (coherence).**
  - Include guard slots and attackers in the whole-camp round trip.
  - Measure the public world with up to 26 Guards rows (8 towers × 3 plus 2 attachments).
  - Prove guest projection of Guards rows (B-18).
  - Add any slot rule the Task 2 seed guard left out, together with the matching 07-01 and 07-05 seeds.
  - Take over any other-plan test failure recorded under Task 3.
- **07-27 (headless scenarios).** In mode `camp`, build and complete left.tower.1 (camp-build plus workers). The tower first shoots `fixture.camp.melee` (ordinal tie at −40 000, 19 u away). Once fixture-structure-attack makes `fixture.camp.ranged` hit the tower, it switches to the ranged stand-in. Main attachment rows need two main upgrades through 07-20's purchase. Step at most 1 s around shots.
- **Closed:**
  - 07-08: C-07 socket half done.
  - 07-11: the impact now names its source directly; `SourceId` was not renamed, so its test stands.
  - 07-12: `HitsWildlife` tightened.
  - 07-17: the Trace world argument and the Maximum-preserving `with` were kept.

**Additional hand-off to 07-26 from this execution:**

- Seed guard rule (a) and the slot ID rename of the two seeds.
- Optionally, publish-time slot pruning once the 07-05 witness seed names a living tower (Deviation 2).

## Known Stubs

None.

## Threat Flags

None. The new snapshot members are covered by T-07-111, and the structural launch by T-07-112.

## Self-Check: PASSED

- All nine listed files exist.
- Commits `7aa6f7c`, `1b41651`, `33fec10` and `7a4f4c9` are ancestors of HEAD.
- The measured commit count is 4, from `ca44a8f..7a4f4c9`.
