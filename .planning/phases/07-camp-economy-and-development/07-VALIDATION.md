---
phase: "07"
slug: "camp-economy-and-development"
status: draft
nyquist_compliant: false
wave_0_complete: false
created: "2026-11-18"
revised: "2026-11-30"
---

# Phase 07 Validation Strategy

Regenerated on 2026-11-30 from the [refreshed research](07-RESEARCH.md#validation-architecture) for the full replan (D-19). It replaces the 2026-11-18 strategy, which used a per-phase runner, per-edge catalog cases and four-player rendered LAN. Planning base is `dev` at `c012a6c` plus the Phase 7 planning commits. The baseline `node src/godot-game/tools/game-tests/check.cjs --pr` on the starting revision is still to be recorded (the research ran no build or test). No Phase 7 implementation, test, review, rendered or release evidence is asserted here. `nyquist_compliant` and `wave_0_complete` stay false until the plans are audited; Phase 7 has no separate Wave 0 scaffold, because every Tier-1 class is written by the plan that implements its behavior and the shared runner already exists.

Plan numbers below refer to the recommended decomposition in [07-RESEARCH.md](07-RESEARCH.md#recommended-decomposition-suggestion-for-the-planner). The planner may renumber; it must then update the ownership tables here.

## Test Infrastructure and Feedback

| Property | Value |
| --- | --- |
| Tier-1 framework | xUnit v3 + Shouldly in `src/godot-game/tests/verification/KingdomZombies.Phase1.Tests.csproj`; classes `Phase07<Feature>Tests` with `[Trait("Tier", "1")]` |
| Strict build | `node src/godot-game/tools/game-tests/check.cjs --case basic.strict-build` (or the documented `cd src/godot-game` form after `node src/godot-game/tools/workspace-paths.cjs --print-env …`) |
| Per task | `dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class *Phase07<Feature>Tests` after the strict build |
| All pure tests | `node src/godot-game/tools/game-tests/check.cjs --tier 1` |
| Per plan | `node src/godot-game/tools/game-tests/check.cjs --group <touched group>` or `--case <id>[,<id>]`; `node --test` for driver and catalog changes |
| Edge census | `node src/godot-game/tools/game-tests/edge-check.cjs 7` (168 resolved edges; passes only when all exist) |
| PR checks | `node src/godot-game/tools/game-tests/check.cjs --pr` locally; hosted `Basic game checks (windows-2025)` and `(ubuntu-24.04)` |
| Phase end | `node src/godot-game/tools/game-tests/check.cjs --phase-end --phase 7 --review .local/temp/phase07-review.json` on a clean tree after `git fetch` of `origin/dev` |
| Repair | `--failed .local/runs/game-tests/<invocation>/summary.json --review .local/temp/phase07-review.json` plus `--case` for newly affected rows, then the complete reduced selection once on the repaired reviewed commit (an initial clean run is final) |
| Free space | `node src/godot-game/tools/workspace-cleanup.cjs` before every heavy step (checkout ≥ 20 GiB, profile ≥ 10 GiB); `--apply --path <entry>` for superseded payload after each plan, wave or repair iteration |

The runner accepts only `--list|--pr|--full|--phase-end|--case|--group|--tier|--failed` with `--review`, `--base` and `--phase`. No plan creates a runner, manifest, bridge, prerequisite script or negative-control suite, and nothing under a phase-named tool folder (D-35, D-41). The review JSON is ignored local input (`revision` = full tested `HEAD`, `reviewer`, `status: clean`, optional `reviewedSource`); a tracked file can never satisfy the runner's revision check.

## Cadence (Nyquist sampling)

| Moment | Required checks | Not run |
| --- | --- | --- |
| Each task | Strict build; that task's focused Tier-1 class | Rendered runs, Tier-2 groups, rule suites |
| Each plan | Touched Tier-2 groups only: `phase06.headless` when the plan changes delivered Phase 6 behavior (protocol, bounds, E routing, stash opening); `phase07.headless` once its rows exist; `node --test` for any driver or catalog change; binding `--check` modes after hashed-source changes | Whole selection, rendered groups, `verification.*` rule suites |
| End of implementation | `--tier 1`; `edge-check.cjs 7`; strict build | — |
| Phase gate | Clean whole-phase review; one `--phase-end --phase 7`; repair cycle; tracked evidence record | — |

Every plan ends with: record results and reproduction steps, then delete superseded run payload with `workspace-cleanup.cjs --apply --path`, keeping reports until task end.

## Scope and Dependency Audit

| Research item | Plan response |
| --- | --- |
| Single writer has no extension registry (B-01, B-02, C-01) | 07-01 adds one `RunCamp` aggregate with pre-declared section files; later plans edit sections only |
| Closed protocol v2, guest-visible camp state (B-03, C-02) | 07-02 writes the full camp wire contract from 07-UI-SPEC, bumps to v3, adds a private `camp` scope |
| Config loaded too late (B-06, C-08) | 07-01 extends `RunDefinitions` for DT-01 fields and DT-02/07/08/09/10/11 at once |
| ±59 u clamp vs DT-09 (B-07, C-07) | 07-03 widens to the DT-09 edges, seeds the authored camp, fixes camera and pinned tests |
| No NPC movement, routes or blocking (B-09, C-03) | 07-05 adds blocker collision, routes, NPC intents through `MovementControl`, activity record |
| No production threats (B-08, C-05) | 07-05 adds DEBUG camp fixture modes and a structure-attack trigger; fixtures count for rule acceptance as in Phase 6 |
| No wildlife model (C-04) | 07-09 adds a separate wildlife collection, meat location, wildlife arrow contacts, own random stream |
| Frames undamageable, no main health (B-11) | 07-10 extends `RunWorld.Defense`, damages frames, gives the main building structure health |
| Survivor-only arrow sources (C-06) | 07-13 adds an arrow source discriminator validated by the codec |
| Order state split across types (B-16, C-14) | 07-10 owns one order slot type; 07-12 adds kinds |
| Minting and NPC transfer helpers missing (C-09) | 07-06 adds stash and carried minting helpers |
| View state in Core (B-12) | 07-07 keeps tabs, selection, quantity and bag positions in an engine-free Godot model |
| Phase 6 drivers depend on Close inventory and E at the stash | 07-07 (headless) and 07-16 (rendered) update them as changed regressions |
| Testing model, catalog, handoff, D-49, D-20 (A-01–A-16) | 07-16 writes rows, drivers, `07-SCENARIOS.md`; 07-17/07-18 run the delivered procedure |

## Requirement and Unit-Edge Ownership

| Spec R | Project IDs | Behavior | Plans | Tier-1 edge identities |
| --- | --- | --- | --- | --- |
| R01 | — | Day/night and dawn events | 07-01, 07-04 | E001–E004, E165, E166 |
| R02 | WORLD-05 | Borders and fallback | 07-03, 07-05 | E005–E011 |
| R03 | ECON-01 | Physical payments | 07-06 | E012–E018 |
| R04 | ECON-02 | Food sales | 07-06, 07-07 | E019–E025 |
| R05 | ECON-03 | Finite gathering | 07-09 | E026–E032 |
| R06 | ECON-04 | Hunting and meat | 07-09, 07-11 | E033–E039 |
| R07 | ECON-05 | Daily wildlife | 07-09 | E040–E046 |
| R08 | NPC-01 | Recruits | 07-06 | E047–E053 |
| R09 | NPC-02 | Fireside and population limits | 07-06 | E054–E060 |
| R10 | NPC-03 | Roles and basic guards | 07-06, 07-08 | E061–E067 |
| R11 | NPC-04 | Equipment upgrades | 07-08 | E068–E074 |
| R12 | NPC-05 | Food, ammunition, unusable gear | 07-08 | E075–E081 |
| R13 | NPC-06 | Civilian safety and night | 07-05 | E082–E088 |
| R14 | NPC-07 | Unassigned workers | 07-10 | E089–E095 |
| R15 | NPC-08 | Hauling | 07-11 | E096–E102 |
| R16 | BUILD-01 | Paid clearing | 07-10 | E103–E109 |
| R17 | BUILD-02 | Three-tier development | 07-10 | E110–E116 |
| R18 | BUILD-03 | Orders and frames | 07-10 | E117–E123 |
| R19 | BUILD-04 | Upgrades and full-health completion | 07-12 | E124–E127 |
| R20 | BUILD-05 | Flat-fee repair | 07-12 | E128–E131, E167 |
| R21 | BUILD-06 | Last-tier rebuild | 07-12 | E132–E138 |
| R22 | BUILD-07 | Tower archers | 07-13 | E139–E145 |
| R23 | BUILD-08 | Main attachments | 07-13 | E146–E152 |
| R24 | — | Interfaces and feedback | 07-07, 07-14 | E153–E156, E168 |
| R25 | — | Authority, snapshots, config, proof | 07-15 | E157–E164 |

All ranges are inclusive. Each E-ID has exactly one Tier-1 method named `Phase07_E###_<Description>` in a `[Trait("Tier", "1")]` class under `src/godot-game/tests/verification/`, written before the whole-phase review. No edge has a catalog row, case ID, command or evidence file. E164's multi-peer form may additionally appear in a headless four-peer row and a two-player rendered row. `edge-check.cjs 7` fails on any missing, duplicate or unexpected ID.

## Per-Plan Verification Map

The planner replaces this with per-task rows once tasks exist. Every row uses only delivered commands.

| Plan | Wave | Requirement IDs | Automated verification | Touched Tier-2 |
| --- | ---: | --- | --- | --- |
| 07-01 | 1 | (seam) | Strict build; `--filter-class *Phase07CampSeamTests`; `*Phase06SnapshotTests` | `phase06.headless` |
| 07-02 | 2 | (seam) | Strict build; `*Phase07WireTests`; `*Phase06PublicationTests`; `*FoundationLanProtocolTests` | `phase06.headless` (incl. `lan-privacy`) |
| 07-03 | 3 | WORLD-05 | Strict build; `*Phase07WorldTests`; `*FoundationMovementTests`; `*Phase06SnapshotTests` | `phase06.headless` |
| 07-04 | 3 | (R01) | Strict build; `*Phase07ClockTests`; HUD state tests | — |
| 07-05 | 4 | NPC-06, WORLD-05 | Strict build; `*Phase07SafetyTests`; `*Phase06FixtureTests` | `phase06.headless` |
| 07-06 | 4 | ECON-01, ECON-02, NPC-01, NPC-02, NPC-03 | Strict build; `*Phase07EconomyTests`; `*Phase06StashTests`; `*Phase06SuccessionTests` | — |
| 07-07 | 5 | ECON-02, NPC-03 (UI), R24 | Strict build; `*Phase07CampInteractionTests`; `*Phase06InventoryInteractionTests`; `node --test` for the updated headless driver | `phase06.headless` |
| 07-08 | 5 | NPC-03, NPC-04, NPC-05 | Strict build; `*Phase07RoleDutyTests` | — |
| 07-09 | 5 | ECON-03, ECON-04, ECON-05 | Strict build; `*Phase07ResourceTests`; `*Phase06BowTests` | — |
| 07-10 | 6 | NPC-07, BUILD-01, BUILD-02, BUILD-03 | Strict build; `*Phase07StructureTests`; `*Phase06BowTests`; `*Phase06WorldTests` | — |
| 07-11 | 6 | ECON-04, NPC-08 | Strict build; `*Phase07HuntingHaulingTests`; `*Phase06DeathTests` | — |
| 07-12 | 7 | BUILD-04, BUILD-05, BUILD-06 | Strict build; `*Phase07UpgradeRepairTests` | — |
| 07-13 | 8 | BUILD-07, BUILD-08 | Strict build; `*Phase07GuardTests`; `*Phase06BowTests`; `*Phase06SnapshotTests` | — |
| 07-14 | 8 | BUILD-01–06 (UI), R24 | Strict build; `*Phase07SitePanelTests` | — |
| 07-15 | 9 | All 22 (coherence) | Strict build; `*Phase07CoherenceTests`; `--tier 1` | — |
| 07-16 | 10 | All 22 (scenarios) | `check.cjs --list`; `node --test src/godot-game/tests/scenarios/phase07-drivers.test.cjs src/godot-game/tools/game-tests/catalog.test.cjs`; binding `--check` modes | `phase07.headless`, `phase07.headless.lan` |
| 07-17 | 11 | All 22 | `--tier 1`; `edge-check.cjs 7`; strict build | `phase07.headless`, `phase06.headless` |
| 07-18 | 12 | All 22 | `--phase-end --phase 7 --review …`; `--failed …`; `--pr`; hosted checks | full reduced selection |

## Locked Acceptance Crosswalk

| AC | Tier-1 owner | Headless row | Rendered row |
| --- | --- | --- | --- |
| AC-01, AC-02 | 07-04 | clock/dawn | solo clock and night warning |
| AC-03, AC-04 | 07-03, 07-05 | territory, danger/night | — |
| AC-05, AC-06, AC-07 | 07-06 | purchases; four-peer races | solo purchase and sale; LAN guest sale race |
| AC-08 | 07-09 | gathering | — |
| AC-09, AC-10 | 07-09, 07-11 | wildlife, hunting | — |
| AC-11–AC-15 | 07-06, 07-08 | recruit, limits, roles | solo People tab |
| AC-16 | 07-08 | guards | — |
| AC-17–AC-20 | 07-08 | equipment, reserves | — |
| AC-21, AC-22 | 07-05 | danger/night retreat | solo interruption cue |
| AC-23, AC-24 | 07-10 | work dispatch | solo world work bar |
| AC-25, AC-26 | 07-11 | hauling, carrier death | — |
| AC-27–AC-32 | 07-10, 07-12 | clearing/portal state, frames, upgrades | solo site panel |
| AC-33–AC-36 | 07-12 | repair, rebuild | solo paid repair under damage |
| AC-37–AC-39 | 07-13 | towers, main tier 3 | — |
| AC-40, AC-41 | 07-07, 07-14, 07-04 | — | solo and LAN panels, six UIH rows |
| AC-42–AC-46 | 07-01, 07-15 | config/snapshot | — |
| AC-47 | 07-15 | four-peer convergence | LAN host + one guest |
| AC-48 | 07-16–07-18 | all rows saved | phase-end selection |

## Locked UI Decisions

D-01–D-18 and 07-UI-SPEC (UA-1 rejected; UA-2–UA-13 accepted) bind 07-07 (camp window, Stash/People/Food sales), 07-04 (HUD clock, hint move) and 07-14 (Main building tab, site panel, world cues). View state (tab, selection, typed quantity, scroll, bag positions) stays in an engine-free Godot model linked into the test project and is tested at Tier 1. The HUD action row stays visible and uncovered under every panel; the settled-view check treats it as visible. Rendered proof uses production input at 1280×720 on the solo game and on rendered LAN with a host and one guest.

## Scenario Groups and Active Row Contract

| Run group | Tier | Roles | Cases (planned by 07-16) |
| --- | --- | --- | --- |
| `phase07.headless` | 2 | solo, normal start or DEBUG camp fixture | Clock/dawn, territory, economy, NPC duties, safety, resources, structures, guards |
| `phase07.headless.lan` | 2 | host + three guests, headless | AC-07/AC-47 races, E164 convergence, spectator denial |
| `phase07.solo` | 3 | solo, 1280×720 | Camp window tabs, People, Food sales, site panel, world cues, HUD clock, damage and night over panels |
| `phase07.lan` | 3 | host + one guest (D-49) | Guest purchase and sale, convergence on both windows |
| `phase07.lan.four-player` | 3, planned, owner 11 | host + three guests | `<id>.four-player` variants, no Phase 7 credit |
| `phase07.forms` | 3 | solo | The six handoff rows below |

Each row: `owner: 7`, `requirements`, `sourceIds` (A-IDs), importance and consequence rationale, `tags` including `phase07`, tier, run group and order, setup, production actions, expected results, reset, roles, evidence, `freshProcessReason` where needed, `procedure` = `.planning/phases/07-camp-economy-and-development/07-SCENARIOS.md`, `driver` = `src/godot-game/tests/scenarios/phase07-<group>.cjs` (one per run group, `budgetMs(ids)` ≤ 60 min when it times itself). A row is `required` only once its behavior and driver exist. `catalog.json` gains `impact.phase07`; every new path must be covered so `--phase-end` cannot throw `SELECTION_UNKNOWN_IMPACT`. A required Critical row must join the fixed smoke set within its two-minute budget or carry `smoke: true`; otherwise use High. Set `phaseEnd: true` deliberately and sparingly.

### Source Acceptance Boundaries

| Game-spec cases | Phase 7 executable proof | Continuing scope |
| --- | --- | --- |
| A-06, A-10, A-11 | Recruit, limits and Respawn rows | Release procedure: Phase 10 (D-20) |
| A-12–A-16 | Roles, equipment, reserves, safety, guards | Assault, allocation, recall: Phase 8 |
| A-17–A-21 | Clearing, tiers, full-health completion, repair, rebuild, guards | Release procedure: Phase 10 |
| A-25, A-26 | Delivery, sale proceeds, loot, carrier death | Full zombie roster: Phase 8 |
| A-28, A-29 | Player/NPC competition, carried payments, stash-only sales | Release procedure: Phase 10 |
| A-30 | Finite food, once-only identities, snapshot round trips | Dawn save/load/late join: Phase 9 |
| A-31 | Structural tower arrows | Campaign integration: Phase 8 |
| A-41, A-42 | Paid order, cargo, role and resource snapshot commitments | Player-facing save/load/config: Phase 9 |

## Exact Phase 4 Handoff Cases

Membership from `src/godot-game/tools/asset-pipeline/handoff.json` key `"7"`; procedures in [04-SCENARIOS](../04-asset-production/04-SCENARIOS.md) (`### UIH.UI-FORMS-CONTROLS.*`). Activate exactly these shared IDs as required owner-7 rows (generalize `assetRows` in `src/godot-game/tools/game-tests/catalog.cjs` beyond `originalOwner === 6`, with `catalog.test.cjs` assertions), run them on the production camp forms and controls per 07-UI-SPEC, measure `budgetMs`, and record results and images. Do not duplicate or rename them.

| Declared asset ID | Exact shared catalog ID | Original native group/order | Current shared group |
| --- | --- | --- | --- |
| `UIH.UI-FORMS-CONTROLS.empty` | `asset-pipeline.UIH.UI-FORMS-CONTROLS.empty` | G1-hub / 1061 | `phase07.forms` |
| `UIH.UI-FORMS-CONTROLS.loading` | `asset-pipeline.UIH.UI-FORMS-CONTROLS.loading` | G1-hub / 1062 | `phase07.forms` |
| `UIH.UI-FORMS-CONTROLS.error` | `asset-pipeline.UIH.UI-FORMS-CONTROLS.error` | G1-hub / 1063 | `phase07.forms` |
| `UIH.UI-FORMS-CONTROLS.partial` | `asset-pipeline.UIH.UI-FORMS-CONTROLS.partial` | G1-hub / 1064 | `phase07.forms` |
| `UIH.UI-FORMS-CONTROLS.overflow` | `asset-pipeline.UIH.UI-FORMS-CONTROLS.overflow` | G1-hub / 1065 | `phase07.forms` |
| `UIH.UI-FORMS-CONTROLS.long-text` | `asset-pipeline.UIH.UI-FORMS-CONTROLS.long-text` | G1-hub / 1066 | `phase07.forms` |

## Release-Acceptance Rows (D-20)

`A-06, A-10, A-11, A-12, A-13, A-15, A-18, A-19, A-20, A-21, A-25, A-29` stay `planned` with catalog owner 7 and are carried by Phase 10 release acceptance with no Phase 7 credit. The phase-end selection lists them as Phase 7-owned pending procedures, omitted without credit. Passing `phase07.*` rows do not stand in for them.

## Known Pre-Existing Failures

Declare before the first phase-end run. If the binding chain touches packaged content, these required owner-4 rows were failing on the relocated tree in Phase 6 and may be reselected: `asset-pipeline.runner.prelaunch-source` (expected-blocked, D-46) and `asset-pipeline.audio.feasibility`, `asset-pipeline.media.conversion`, `asset-pipeline.media.scale`, `asset-pipeline.bodies.b-wide`, `asset-pipeline.bodies.complete-fit`, `asset-pipeline.buildings.defense-state`, `asset-pipeline.export.profile`, `asset-pipeline.export.layout` (06-RENDERED-EVIDENCE.md, repair round 3 scope decisions). They receive no pass credit. The phase-end check fails on any other failed or blocked row. Any game C# change requires `current-replay.cjs --write`, which changes `docs/code/engine-generated-spans.json` and selects `verification.rules`, `verification.engine` and `verification.register`; budget for them.

## Later Owners

| Item | Owner |
| --- | --- |
| Named listening verdicts for Phase 7 sounds | Phase 9 (04-CLOSURE-EXCEPTION) |
| Saves, load, late join, changed-configuration sessions | Phase 9 |
| Zombie AI, waves, full map, warrior allocation/rally/recall, COMBAT-04 | Phase 8 |
| Release-acceptance procedures (D-20) | Phase 10 |
| Four-player rendered variants, full hosted runs, coverage, evidence reuse (TEST-11, TEST-12) | Phase 11 |
| Stash filtering (INV-14) | Phase 12 |

## Review and Validation Sign-off

- [ ] Every task has an automated command from the delivered tooling, or a declared dependency on a plan that creates it.
- [ ] No three consecutive tasks lack an automated check.
- [ ] All 168 edges are allocated to exactly one plan and method name pattern.
- [ ] No plan runs rendered tests before the whole-phase review.
- [ ] Same-wave plans share no predecessor file, catalog file or driver.
- [ ] Each plan carries the cleanup and evidence-recording paragraph.
- [ ] `nyquist_compliant: true` set only after this audit passes.

**Approval:** pending
