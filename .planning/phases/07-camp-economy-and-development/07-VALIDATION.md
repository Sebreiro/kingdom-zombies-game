---
phase: "07"
slug: "camp-economy-and-development"
status: validated
nyquist_compliant: true
wave_0_complete: true
created: "2026-11-18"
revised: "2026-12-07"
plans: 32
waves: 11
---

# Phase 07 Validation Strategy

Strategy regenerated on 2026-11-30 from the [refreshed research](07-RESEARCH.md#validation-architecture) for the full replan (D-19); the plan-dependent tables were regenerated on 2026-12-01 from the 32 committed plans (07-01 to 07-32, 11 waves) and the [plan outline](07-PLAN-OUTLINE.md), including its 2026-12-01 amendment that split 07-26 into 07-26 (wave 7) and 07-32 (wave 8). Plan numbers, waves, dependencies, tasks and verify commands below are read from each plan's frontmatter and `<verify>` blocks; the research numbering is superseded. It replaces the 2026-11-18 strategy, which used a per-phase runner, per-edge catalog cases and four-player rendered LAN; the 2026-11-18 coverage ledger is retired, because the outline and each plan now carry ownership.

Planning base is `dev` at `c012a6c` plus the Phase 7 planning commits. The baseline `node src/godot-game/tools/game-tests/check.cjs --pr` on the starting revision is recorded by 07-01 Task 1 Step 0 in `07-01-SUMMARY.md`; it ran as `d9838c4d` (4/4). **Status: validated (updated 2026-12-07, after the phase verification).** All 32 plans are executed. 07-VERIFICATION.md (2026-12-06) passed: 5/5 roadmap criteria, 22/22 requirements, and 168/168 resolved edges tested and passing.

- **Baseline.** 07-01 Step 0 recorded `--pr` `d9838c4d` at 4/4 with no failures.
- **Final run.** Run 13 (`4bdc0420-5a3a-4576-9b45-c2c2f13ff3af`, revision `8910d73`) is the final selected-set run. 187 of 196 selected rows passed. The 9 failures are the declared owner-4 rows. All 32 required owner-7 rows passed, and `basic.pure` ran 820 Tier-1 tests with none failed or skipped. The creator accepted J1–J5 on 2026-12-06.
- **Nyquist.** No requirement has a gap: each one has Tier-1 edge tests and a headless or rendered row that passed in Run 13. `nyquist_compliant` is therefore true.
- **Wave 0.** Phase 7 has no separate Wave 0 scaffold (see [Wave 0](#wave-0)), so `wave_0_complete` is true.
- **Open.** Only 07-31 Task 4 steps 2 to 7 remain open, and they wait for the orchestrator: local `--pr`, hosted checks, the PR body, the ready transition and task-end cleanup.

The sections below keep the planning text of 2026-12-01, with these later updates: the task statuses and their status definition, the `phase07.headless.lan` roles, the Wave 0 paragraph, the D-24 run-group paragraph, the Later Owners table, Known Pre-Existing Failures and the sign-off.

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
| End of implementation | `--tier 1`; `edge-check.cjs 7`; strict build (07-29) | — |
| Phase gate | Clean whole-phase review (07-29); bindings (07-30); one `--phase-end --phase 7`; repair cycle; tracked evidence record (07-31) | — |

Every plan ends with: record results and reproduction steps, then delete superseded run payload with `workspace-cleanup.cjs --apply --path`, keeping reports until task end.

## Wave Structure

| Wave | Plans |
| ---: | --- |
| 1 | 07-01, 07-02, 07-03, 07-04 |
| 2 | 07-05, 07-06 |
| 3 | 07-07, 07-08, 07-09 |
| 4 | 07-10, 07-11, 07-12, 07-13 |
| 5 | 07-14, 07-15, 07-16, 07-17, 07-18 |
| 6 | 07-19, 07-20, 07-21, 07-22, 07-23, 07-24 |
| 7 | 07-25, 07-26, 07-27 |
| 8 | 07-28, 07-32 |
| 9 | 07-29 |
| 10 | 07-30 |
| 11 | 07-31 |

07-32 runs in wave 8 beside 07-28; 07-29 depends on both (outline amendment, 2026-12-01).

## Scope and Dependency Audit

| Research item | Plan response |
| --- | --- |
| Single writer has no extension registry (B-01, B-02, C-01) | 07-01 adds one `RunCamp` aggregate with pre-declared section and action-stub files; later plans edit sections only, one writer per wave (outline note 2) |
| Closed protocol v2, guest-visible camp state (B-03, C-02) | 07-05 writes the camp wire contract, bumps to protocol v3 and adds a private reach-gated `camp` scope |
| Config loaded too late (B-06, C-08) | 07-02 extends `RunDefinitions` with the DT-01 fields and DT-02/07/08/09/10/11 in `RunCampDefinitions` |
| TXT-01 copy (D-23, C-13) | 07-03 is the only Phase 7 content editor; 07-30 rebinds the content cascade once, late |
| UIH handoff rows (D-24, A-05) | 07-04 activates the six rows as owner-7 rows in `phase07.inspection` |
| ±59 u clamp vs DT-09 (B-07, C-07) | 07-08 widens to the DT-09 edges, seeds the authored camp, fixes camera and pinned tests |
| No NPC movement, routes or blocking (B-09, C-03) | 07-10 adds blocker collision, routes, NPC intents, the activity record and the DT-07 dispatcher with one duty stub per later owner |
| No production threats (B-08, C-05) | 07-11 adds DEBUG camp fixture modes and implements the `fixture-structure-attack` route stubbed by 07-05; fixtures count for rule acceptance as in Phase 6 |
| No wildlife model (C-04) | 07-12 adds a separate wildlife collection, an animal-owned meat location, wildlife arrow contacts and its own stream |
| Frames undamageable, no main health (B-11) | 07-17 extends `RunWorld.Defense`, damages frames, gives the main building structure health |
| Survivor-only arrow sources (C-06) | 07-23 adds an arrow/hit source discriminator validated by the codec |
| Order state split across types (B-16, C-14) | 07-17 owns one order-slot type; 07-20 (upgrade, repair, rebuild) and 07-21 (clearing) add kinds |
| Minting and NPC transfer helpers missing (C-09) | 07-06 adds stash, carried and equipment minting helpers |
| View state in Core (B-12) | 07-13 keeps tabs, selection, quantity and bag positions in the engine-free `FoundationCampInteraction`; 07-18 and 07-24 extend it |
| Phase 6 drivers depend on Close inventory and E at the stash | 07-13 (headless) and 07-28 (rendered) update them as changed regressions |
| Whole-camp coherence and restore (B-18, C-10, A-02 E164) | 07-26 tightens restore-time validation; 07-32 proves coherence, changed configuration, convergence and the E164 races |
| Testing model, catalog, D-49, D-20 (A-01–A-16) | 07-27 writes `07-SCENARIOS.md`, headless rows and drivers; 07-28 the rendered rows; 07-29 review; 07-30 bindings; 07-31 phase end |

## Requirement and Unit-Edge Ownership

Owning plan per requirement (outline note 4; contract-only and late plans list "Contributes" IDs in their frontmatter, and credit stays with the owner):

| Spec R | Project IDs | Behavior | Owning plan | Tier-1 edge identities |
| --- | --- | --- | --- | --- |
| R01 | — | Day/night and dawn events | 07-09 | E001–E004, E165, E166 |
| R02 | WORLD-05 | Borders and fallback | 07-08 | E005–E011 |
| R03 | ECON-01 | Physical payments | 07-06 | E012–E018 |
| R04 | ECON-02 | Food sales | 07-06 | E019–E025 |
| R05 | ECON-03 | Finite gathering | 07-16 | E026–E032 |
| R06 | ECON-04 | Hunting and meat | 07-19 | E033–E039 |
| R07 | ECON-05 | Daily wildlife | 07-12 | E040–E046 |
| R08 | NPC-01 | Recruits | 07-07 | E047–E053 |
| R09 | NPC-02 | Fireside and population limits | 07-07 | E054–E060 |
| R10 | NPC-03 | Roles and basic guards | 07-14 | E061–E067 |
| R11 | NPC-04 | Equipment upgrades | 07-15 | E068–E074 |
| R12 | NPC-05 | Food, ammunition, unusable gear | 07-15 | E075–E081 |
| R13 | NPC-06 | Civilian safety and night | 07-10 | E082–E088 |
| R14 | NPC-07 | Unassigned workers | 07-22 | E089–E095 |
| R15 | NPC-08 | Hauling | 07-19 | E096–E102 |
| R16 | BUILD-01 | Paid clearing | 07-21 | E103–E109 |
| R17 | BUILD-02 | Three-tier development | 07-17 | E110–E116 |
| R18 | BUILD-03 | Orders and frames | 07-17 | E117–E123 |
| R19 | BUILD-04 | Upgrades and full-health completion | 07-20 | E124–E127 |
| R20 | BUILD-05 | Flat-fee repair | 07-20 | E128–E131, E167 |
| R21 | BUILD-06 | Last-tier rebuild | 07-20 | E132–E138 |
| R22 | BUILD-07 | Tower archers | 07-23 | E139–E145 |
| R23 | BUILD-08 | Main attachments | 07-23 | E146–E152 |
| R24 | — | Interfaces and feedback | 07-18 (E153, E154), 07-25 (E155), 07-13 (E156, E168) | E153–E156, E168 |
| R25 | — | Authority, snapshots, config, proof | 07-32 | E157–E164 |

All ranges are inclusive; 168/168 edges are allocated once, and every edge-owning plan's frontmatter truths name exactly its range above. Each E-ID has exactly one Tier-1 method named `Phase07_E###_<Description>` in a `[Trait("Tier", "1")]` class under `src/godot-game/tests/verification/`, written by its owning plan before the whole-phase review. No edge has a catalog row, case ID, command or evidence file (A-02, D-41). 07-26 may move earlier edge methods to their final intended behavior but owns no edge. The E164 multi-peer form additionally appears in the `phase07.headless.lan.races` scenario row, which is not an edge row. `edge-check.cjs 7` fails on any missing, duplicate or unexpected ID; 07-29 runs the full census.

## Per-Plan Summary

From each plan's frontmatter (`wave`, `depends_on`, `requirements`, edge truths). The last column lists every runner selection the plan text names (task verify steps and plan-close checks).

| Plan | Wave | Depends on | Requirements (frontmatter) | Tier-1 edges | Tasks | Runner invocations in its verify steps |
| --- | ---: | --- | --- | --- | ---: | --- |
| 07-01 | 1 | — | ECON-01, BUILD-03 | — | 4 | `--pr`; `--group phase06.headless` |
| 07-02 | 1 | — | NPC-02, ECON-05 | — | 4 | `--case basic.headless`; `--tier 1` |
| 07-03 | 1 | — | ECON-02, NPC-03 | — | 4 | `--case engine.source-policy`; `--case asset-pipeline.text.catalog`; `--case asset-pipeline.content.census`; `--case asset-pipeline.text.catalog, asset-pipeline.text.compatibility, asset-pipeline.text.support-catalog, asset-pipeline.content.census, asset-pipeline.data.economy, asset-pipeline.data.world, asset-pipeline.layouts.camp`; `--tier 1` |
| 07-04 | 1 | — | ECON-02, NPC-03 | — | 3 | `--list` |
| 07-05 | 2 | 01, 02 | ECON-01, ECON-02 | — | 4 | `--pr`; `--group phase06.headless` |
| 07-06 | 2 | 01, 02 | ECON-01, ECON-02 | E012–E025 | 3 | `--pr` |
| 07-07 | 3 | 05, 06 | NPC-01, NPC-02 | E047–E060 | 3 | `--pr` |
| 07-08 | 3 | 01, 02, 05 | WORLD-05 | E005–E011 | 4 | `--pr`; `--group phase06.headless` |
| 07-09 | 3 | 01, 02, 03, 05 | ECON-03, ECON-05 | E001–E004, E165–E166 | 4 | `--case engine.source-policy`; `--case basic.headless`; `--pr`; `--group phase06.headless` |
| 07-10 | 4 | 05, 07, 08, 09 | NPC-06 | E082–E088 | 4 | `--pr`; `--group phase06.headless` |
| 07-11 | 4 | 05, 07, 08 | NPC-06, BUILD-03, BUILD-07 | — | 3 | `--pr`; `--group phase06.headless` |
| 07-12 | 4 | 08, 09 | ECON-05 | E040–E046 | 3 | `--pr`; `--group phase06.headless` |
| 07-13 | 4 | 03, 05, 09 | ECON-02, NPC-01 | E156, E168 | 4 | `--case engine.source-policy`; `--case basic.headless`; `--case phase06.headless.inventory`; `--group phase06.headless`; `--pr` |
| 07-14 | 5 | 07, 10 | NPC-03 | E061–E067 | 4 | `--pr` |
| 07-15 | 5 | 02, 06, 07, 10 | NPC-04, NPC-05 | E068–E081 | 4 | `--pr`; `--group phase06.headless` |
| 07-16 | 5 | 05, 06, 09, 10, 12 | ECON-03 | E026–E032 | 3 | `--pr`; `--group phase06.headless` |
| 07-17 | 5 | 06, 07, 08, 09, 10, 11, 12 | BUILD-02, BUILD-03 | E110–E123 | 4 | `--pr`; `--group phase06.headless` |
| 07-18 | 5 | 07, 13 | NPC-01, NPC-02, NPC-03, ECON-01, ECON-02 | E153–E154 | 4 | `--case engine.source-policy`; `--case basic.headless`; `--group phase06.headless`; `--pr` |
| 07-19 | 6 | 02, 05, 06, 10, 12, 14, 15, 16, 17 | ECON-04, NPC-08 | E033–E039, E096–E102 | 4 | `--pr`; `--group phase06.headless` |
| 07-20 | 6 | 07, 10, 17 | BUILD-04, BUILD-05, BUILD-06 | E124–E138, E167 | 4 | `--pr` |
| 07-21 | 6 | 05, 06, 07, 08, 09, 10, 11, 16, 17 | BUILD-01 | E103–E109 | 3 | `--pr` |
| 07-22 | 6 | 05, 07, 10, 14, 15, 17 | NPC-07 | E089–E095 | 3 | `--pr` |
| 07-23 | 6 | 01, 02, 05, 07, 08, 10, 11, 12, 17 | BUILD-07, BUILD-08 | E139–E152 | 4 | `--pr`; `--group phase06.headless` |
| 07-24 | 6 | 17, 18 | BUILD-01, BUILD-02, BUILD-03, BUILD-04, BUILD-05, BUILD-06 | — | 4 | `--case engine.source-policy`; `--case basic.headless`; `--group phase06.headless`; `--pr` |
| 07-25 | 7 | 19, 20, 21, 22, 23, 24 | NPC-06, NPC-07, BUILD-05 | E155 | 4 | `--case engine.source-policy`; `--case basic.headless`; `--group phase06.headless`; `--pr` |
| 07-26 | 7 | 14, 15, 16, 19, 20, 21, 22, 23 | ECON-02, ECON-03, ECON-04, ECON-05, NPC-01, NPC-02, NPC-03, NPC-04, NPC-05, NPC-06, NPC-08, WORLD-05, BUILD-02, BUILD-03, BUILD-05, BUILD-07, BUILD-08 | — | 4 | `--pr` |
| 07-27 | 7 | 04, 11, 13, 14, 15, 16, 18, 19, 20, 21, 22, 23, 24 | WORLD-05, ECON-01, ECON-02, ECON-03, ECON-04, ECON-05, NPC-01, NPC-02, NPC-03, NPC-04, NPC-05, NPC-06, NPC-07, NPC-08, BUILD-01, BUILD-02, BUILD-03, BUILD-04, BUILD-05, BUILD-06, BUILD-07, BUILD-08 | — | 4 | `--list`; `--group phase07.headless`; `--case phase07.headless.clock`; `--case phase07.headless.sales, phase07.headless.roles, phase07.headless.gathering, phase07.headless.hunting, phase07.headless.safety, phase07.headless.hauling`; `--group phase06.headless`; `--case phase07.headless.clock, phase07.headless.sales, phase07.headless.roles, phase07.headless.gathering, phase07.headless.hunting, phase07.headless.safety, phase07.headless.hauling, phase07.headless.walls, phase07.headless.repairs, phase07.headless.main-tiers, phase07.headless.guards, phase07.headless.clearing` |
| 07-28 | 8 | 25, 27 | WORLD-05, ECON-01, ECON-02, ECON-03, ECON-04, ECON-05, NPC-01, NPC-02, NPC-03, NPC-04, NPC-05, NPC-06, NPC-07, NPC-08, BUILD-01, BUILD-02, BUILD-03, BUILD-04, BUILD-05, BUILD-06, BUILD-07, BUILD-08 | — | 4 | `--group phase07.solo`; `--list`; `--pr` |
| 07-29 | 9 | 28, 32 | WORLD-05, ECON-01, ECON-02, ECON-03, ECON-04, ECON-05, NPC-01, NPC-02, NPC-03, NPC-04, NPC-05, NPC-06, NPC-07, NPC-08, BUILD-01, BUILD-02, BUILD-03, BUILD-04, BUILD-05, BUILD-06, BUILD-07, BUILD-08 | — | 4 | `--pr`; `--group phase06.headless`; `--group phase07.headless`; `--list` |
| 07-30 | 10 | 29 | WORLD-05, ECON-01, ECON-02, ECON-03, ECON-04, ECON-05, NPC-01, NPC-02, NPC-03, NPC-04, NPC-05, NPC-06, NPC-07, NPC-08, BUILD-01, BUILD-02, BUILD-03, BUILD-04, BUILD-05, BUILD-06, BUILD-07, BUILD-08 | — | 3 | `--case asset-pipeline.text.catalog, asset-pipeline.text.compatibility, asset-pipeline.text.support-catalog, asset-pipeline.content.census`; `--pr` |
| 07-31 | 11 | 30 | WORLD-05, ECON-01, ECON-02, ECON-03, ECON-04, ECON-05, NPC-01, NPC-02, NPC-03, NPC-04, NPC-05, NPC-06, NPC-07, NPC-08, BUILD-01, BUILD-02, BUILD-03, BUILD-04, BUILD-05, BUILD-06, BUILD-07, BUILD-08 | — | 4 | `--pr`; `--list`; `--group phase07.headless` |
| 07-32 | 8 | 24, 26 | WORLD-05, ECON-01, ECON-02, ECON-03, ECON-04, ECON-05, NPC-01, NPC-02, NPC-03, NPC-04, NPC-05, NPC-06, NPC-07, NPC-08, BUILD-01, BUILD-02, BUILD-03, BUILD-04, BUILD-05, BUILD-06, BUILD-07, BUILD-08 | E157–E164 | 4 | `--pr`; `--group phase06.headless`; `--group phase07.headless`; `--group phase07.headless.lan` |

## Per-Task Verification Map

One row per task (119 tasks), in wave order. "Strict build" means the task's verify block starts with `check.cjs --case basic.strict-build`. Class entries are run as `dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class <class>`; `ts/` = `src/godot-game/tests/scenarios/`, `tools/` = `src/godot-game/tools/`, and bare `check.cjs`, `catalog.test.cjs` and `basic.test.cjs` live in `src/godot-game/tools/game-tests/`. "Inline `node -e` assertion" is a one-off structural check whose exact text is in the plan. Every row uses only delivered commands or a file created earlier in the same plan or by a predecessor in an earlier wave. Status (2026-12-07): `green` means that the plan closed with its focused verification passing (see its SUMMARY) and that Run 13 passed the same classes and rows at the reviewed revision. 07-31-T3 is the creator's judgment, and 07-31-T4 is partly open. 07-27-T4 and 07-32-T3 keep their 2026-12-01 four-peer titles, but their `green` covers only the two-peer form that D-27 kept (a host and one guest); their four-peer and four-participant parts carry no Phase 7 credit and belong to Phase 11 (07-CONTEXT D-45 of 2026-12-07; ROADMAP Phase 11 criterion 10).

| Task | Wave | Type | Task | Strict build | Automated verification (focused) | Status |
| --- | ---: | --- | --- | :---: | --- | --- |
| 07-01-T1 | 1 | tracer | Camp root end to end: publication, step tick, receipt-fenced command and snapshot | yes | `*Phase07CampSeamTests`; `*Phase06SnapshotTests` | green |
| 07-01-T2 | 1 | auto | Clock, territory and sites sections with the single structure record and order slot | yes | `*Phase07CampSeamTests` | green |
| 07-01-T3 | 1 | auto | People, resources and guards sections, NPC intent hook and complete tick order | yes | `*Phase07CampSeamTests`; inline `node -e` assertion (plan text) | green |
| 07-01-T4 | 1 | auto | Camp action router, handler stubs and eligibility stubs through the real session | yes | `*Phase07CampSeamTests` | green |
| 07-02-T1 | 1 | tracer | Load DT-02 time and the DT-01 camp fields end to end through the delivered loader | yes | `*Phase07CampDefinitionsTests`; `*Phase06PopulationTests`; `node check.cjs --case basic.headless` | green |
| 07-02-T2 | 1 | auto | Type DT-07 jobs with single authorities for caps, role, outfit, ranges and loads | yes | `*Phase07CampDefinitionsTests`; `*Phase06PopulationTests` | green |
| 07-02-T3 | 1 | auto | Type all of DT-08 and the DT-09 camp map with equality and placement checks | yes | `*Phase07CampDefinitionsTests`; `*Phase06RecoveryTests` | green |
| 07-02-T4 | 1 | auto | Type DT-10 structures and DT-11 guards with tier, fee, fireside, worker and socket relationships | yes | `*Phase07CampDefinitionsTests`; `node check.cjs --tier 1`; `node check.cjs --case basic.headless` | green |
| 07-03-T1 | 1 | tracer | End-to-end `Survivor {ordinal}` (D-22): COPY row → packaged TXT-01 → engine-free reader → Tier-1 test | yes | `*Phase07CampCopyTests`; inline `node -e` assertion (plan text) | green |
| 07-03-T2 | 1 | auto | Every Copywriting Contract string in TXT-01 and TXT-02, with typed placeholders and count-governed plural forms | — | inline `node -e` assertion (plan text); `*Phase07CampCopyTests` | green |
| 07-03-T3 | 1 | auto | Complete typed formatting, plural selection and atomic rejection, plus the guarded packaged-text loader | yes | `*Phase07CampCopyTests`; `node tools/verification/check.cjs --case engine.source-policy` | green |
| 07-03-T4 | 1 | auto | Rebind the content cascade, confirm the Phase 7 field documentation (AC-42) and run the touched asset cases | — | `node tools/verification/asset-bindings.cjs --check`; inline `node -e` assertion (plan text); `node check.cjs --case asset-pipeline.text.catalog,asset-pipeline.text.compatibility,asset-pipeline.text.support-catalog,asset-pipeline.conte…`; `node tools/asset-pipeline/cases/text-data.cjs --author && git status --porcelain -- src/godot-game/game/content docs/content` | green |
| 07-04-T1 | 1 | tracer | End-to-end owner-7 activation — handoff register to catalog row to runnable hub driver, one common path | — | `node --test catalog.test.cjs`; inline `node -e` assertion (plan text); `node check.cjs --list \| grep -cF '"phase07.inspection"'` | green |
| 07-04-T2 | 1 | auto | Declared state observations for all six form/control rows, with window-free driver self-tests | — | `node --test ts/phase07-drivers.test.cjs`; `node --test ts/phase06-drivers.test.cjs` | green |
| 07-04-T3 | 1 | auto | Phase-end selection, ownership and non-regression proofs for the activation | — | `node --test catalog.test.cjs basic.test.cjs`; `node check.cjs --list \| grep -cF 'asset-pipeline.UIH.UI-FORMS-CONTROLS'` | green |
| 07-05-T1 | 2 | tracer | Guest camp command end to end on protocol version 3 | yes | `*Phase07CampWireTests`; `*Phase06PublicationTests`; `*FoundationLanProtocolTests` | green |
| 07-05-T2 | 2 | auto | Camp projection builders, D-22 ordinal and the FoundationCampProtocol tables | yes | `*Phase07CampWireTests` | green |
| 07-05-T3 | 2 | auto | Wire the public camp world, the camp scope validation and the DEBUG structure-attack route | yes | `*Phase07CampWireTests`; `*Phase06PublicationTests`; `*Phase06FixtureTests` | green |
| 07-05-T4 | 2 | auto | Request, transport and guest convergence of the private camp scope | yes | `*Phase07CampWireTests`; `*Phase06PublicationTests`; `*Phase06InventoryInteractionTests` | green |
| 07-06-T1 | 2 | tracer | Sell stash food end to end: visible terms, stash removal, stack-first proceeds and one receipt-fenced commit | yes | `*Phase07SaleTests`; `*Phase07CampSeamTests`; `*Phase06StashTests` | green |
| 07-06-T2 | 2 | auto | Carried-money payment entry with exact change, lease-only payer and one charge per command | yes | `*Phase07PaymentTests` | green |
| 07-06-T3 | 2 | auto | Sale eligibility, sale adjacency, precision and races, and the carried and equipment minting helpers | yes | `*Phase07SaleTests`; `*Phase07MintingTests`; `*Phase06StashTests`; own-edge subset of `edge-check.cjs 7` | green |
| 07-07-T1 | 3 | tracer | Buy a recruit end to end: canonical ID, basic outfit, limits, payment and one receipt-fenced commit that Respawn can serve | yes | `*Phase07RecruitTests`; `*Phase07CampSeamTests`; `*Phase06PopulationTests`; `*Phase06SuccessionTests`; `*Phase06SnapshotTests` | green |
| 07-07-T2 | 3 | auto | Paid job change with local presence, free same job and a fireside-checked unassignment, plus per-survivor job eligibility rows | yes | `*Phase07RoleChangeTests`; `*Phase07CampSeamTests`; `*Phase07SaleTests`; `*Phase07CampWireTests` | green |
| 07-07-T3 | 3 | auto | People header counts and recruit blocking reason (D-09), proven across every count category, overflow, lower caps, ID order and last-place races | yes | `*Phase07PopulationTests`; `*Phase07RecruitTests`; `*Phase07CampWireTests`; `*Phase07RoleChangeTests`; own-edge subset of `edge-check.cjs 7` | green |
| 07-08-T1 | 3 | tracer | One travel limit end to end, from the authority to the guest roster wire | yes | `*FoundationMovementTests`; `*FoundationLanProtocolTests`; `*Phase06WorldTests` | green |
| 07-08-T2 | 3 | auto | Cameras, ground, art scale, native edge markers and the rendered.world target | yes | `*Phase06UiStateTests`; `node --check tools/gameplay-checks/rendered.cjs`; inline `node -e` assertion (plan text) | green |
| 07-08-T3 | 3 | auto | Bounds in the snapshot, hostile placement and LAN evidence; DT-09 edge check; live border edges E005–E011 | yes | `*Phase07WorldTests`; `*Phase06SnapshotTests`; `node --test tools/lan-checks/timing.test.cjs`; inline `node -e` assertion (plan text); own-edge subset of `edge-check.cjs 7` | green |
| 07-08-T4 | 3 | auto | Seed the authored camp from DT-09 with derived survivor barriers for active portals | yes | `*Phase07WorldTests`; `*Phase07CampSeamTests`; `*Phase07CampWireTests`; `*Phase06BowTests`; `*Phase06LoadTests` | green |
| 07-09-T1 | 3 | tracer | Nightfall end to end: host clock boundary → public Clock header → TXT-01 HUD clock | yes | `*Phase07ClockTests`; `*Phase07CampWireTests`; `node tools/verification/check.cjs --case engine.source-policy`; `node check.cjs --case basic.headless` | green |
| 07-09-T2 | 3 | auto | Dawn events in DT-02 order, processed identities, opening dawn, step segments and the R01 edges | yes | `*Phase07ClockTests`; `*Phase07CampSeamTests`; `*Phase07SaleTests` | green |
| 07-09-T3 | 3 | auto | Engine-free cue table, packaged audio validation and the one-shot ledger | yes | `*Phase07CampAudioTests` | green |
| 07-09-T4 | 3 | auto | Guarded audio player, composition, AI-executable evidence and scene defaults | yes | `node tools/verification/check.cjs --case engine.source-policy`; `node check.cjs --case basic.headless`; `*Phase07CampAudioTests` | green |
| 07-10-T1 | 4 | tracer | Civilian danger flee end to end: threat rule, dispatcher, people intents, ordinary movement, public People row and CampEvents | yes | `*Phase07SafetyTests`; `*Phase07CampSeamTests`; `*Phase07PopulationTests`; `*Phase07CampWireTests` | green |
| 07-10-T2 | 4 | auto | Active portal barriers at every jump height, passable and zombie-clear routes, the exterior permit, and walk and deposit primitives | yes | `*Phase07MovementTests`; `*FoundationMovementTests`; `*Phase07WorldTests`; `*Phase06BowTests`; `*Phase07SafetyTests` | green |
| 07-10-T3 | 4 | auto | Post-tick action phase, self-defense only while escape is blocked, nightfall retreat and warriors' combat duty | yes | `*Phase07SafetyTests`; `*Phase07CampSeamTests`; `*Phase06SnapshotTests`; `*Phase06MeleeTests` | green |
| 07-10-T4 | 4 | auto | Complete the DT-07 dispatcher with every duty hook, and prove edges E082–E088 | yes | `*Phase07SafetyTests`; `*Phase07MovementTests`; inline `node -e` assertion (plan text); own-edge subset of `edge-check.cjs 7` | green |
| 07-11-T1 | 4 | tracer | The camp mode and one real structure attack end to end, from the fixture name to the defense impact | yes | `*Phase07CampFixtureTests`; `*Phase06FixtureTests`; `*Phase07CampWireTests` | green |
| 07-11-T2 | 4 | auto | The breach and destroyed-portal modes, derived positions and fixture-state integrity | yes | `*Phase07CampFixtureTests`; `*Phase07WorldTests` | green |
| 07-11-T3 | 4 | auto | Harden the structure-attack contract: request shape, eligibility, the production fence and the attacker impact | yes | `*Phase07CampFixtureTests`; `*Phase06FixtureTests`; `*Phase07CampWireTests` | green |
| 07-12-T1 | 4 | tracer | Animal-owned meat end to end: mint, publish, hide, snapshot, move to a pile, loot | yes | `*Phase07WildlifeTests`; `*Phase06SnapshotTests`; `*Phase07CampSeamTests` | green |
| 07-12-T2 | 4 | auto | Dawn admission per zone with living cap, ordering, owned meat, persisted stream and day guard | yes | `*Phase07WildlifeTests`; `*Phase07ClockTests`; `*Phase07WorldTests` | green |
| 07-12-T3 | 4 | auto | Friendly-arrow wildlife contacts, death to a carcass pile, flight from camp characters | yes | `*Phase07WildlifeTests`; `*Phase06BowTests`; `*Phase06SnapshotTests` | green |
| 07-13-T1 | 4 | tracer | Main building E to the camp Stash selection, end to end through the real camp scope, plus the complete engine-free window model | yes | `*Phase07CampInteractionTests`; `*Phase06InventoryInteractionTests`; `*SuppressionTests`; `*Phase07CampWireTests`; own-edge subset of `edge-check.cjs 7` | green |
| 07-13-T2 | 4 | auto | Camp window presenter in the WorkspaceInput slot, shared layout helper and the workspace's camp-mode Stash tab | yes | `node tools/verification/check.cjs --case engine.source-policy`; `*FoundationLanPermissionTests`; `*Phase06InventoryInteractionTests`; `node --test ts/phase06-drivers.test.cjs`; `node check.cjs --case basic.headless`; `node check.cjs --case phase06.headless.inventory` | green |
| 07-13-T3 | 4 | auto | Stash header details, item-menu clamp, HUD Open inventory reason and the campWindow observation | yes | `node tools/verification/check.cjs --case engine.source-policy`; `*Phase06InventoryInteractionTests`; `node --test ts/phase06-drivers.test.cjs`; `node check.cjs --case basic.headless`; `node check.cjs --case phase06.headless.inventory` | green |
| 07-13-T4 | 4 | auto | Main-building hint and the Phase 6 headless drivers moved to the camp window | yes | `node --test ts/phase06-drivers.test.cjs`; `node --check ts/phase06-headless.cjs`; `node check.cjs --case basic.headless`; `node check.cjs --group phase06.headless` | green |
| 07-14-T1 | 5 | tracer | Job change to stash deposit end to end: the ChangeRole commit marks the change, and Roles brings the survivor to the stash and deposits its cargo and obsolete role gear before any new duty | yes | `*Phase07RolesTests`; `*Phase07RoleChangeTests`; `*Phase07CampSeamTests`; `*Phase07PopulationTests`; `*Phase07SafetyTests` | green |
| 07-14-T2 | 5 | auto | Waiting for equipment from data-derived essentials, yielding to the stash equipment visit when the stash can supply them | yes | `*Phase07RolesTests`; `*Phase07SafetyTests` | green |
| 07-14-T3 | 5 | auto | Warriors guard the nearest completed living wall or the refuge, follow destruction on foot, and close on and fight local hostiles with their real equipment | yes | `*Phase07RolesTests`; `*Phase07SafetyTests`; `*Phase07MovementTests` | green |
| 07-14-T4 | 5 | auto | Prove edges E061–E067 for presence, deposits, waiting and guarding | yes | `*Phase07RolesTests`; `*Phase07RoleChangeTests`; own-edge subset of `edge-check.cjs 7` | green |
| 07-15-T1 | 5 | tracer | Hungry NPC eats its carried food end to end with the 6 s NPC cooldown on the shared FoodAvailableAt | yes | `*Phase07ReservesTests`; `*Phase06RecoveryTests`; `*Phase07SafetyTests` | green |
| 07-15-T2 | 5 | auto | Shared arrow refill and combat fallback beside RunCombat, wired into the upkeep action phase | yes | `*Phase07RefillTests`; `*Phase06BowTests`; `*Phase06SnapshotTests`; `*Phase07ReservesTests` | green |
| 07-15-T3 | 5 | auto | Food and arrow restocking with the 5 s calm rule, and edges E075–E081 | yes | `*Phase07ReservesTests`; `*Phase07RefillTests`; `*Phase06StashTests`; `*Phase07CampSeamTests`; own-edge subset of `edge-check.cjs 7` | green |
| 07-15-T4 | 5 | auto | Equipment ranking, 20 s decisions on safe stash visits, container-preserving swaps, and edges E068–E074 | yes | `*Phase07EquipmentTests`; `*Phase07ReservesTests`; `*Phase07MintingTests`; `*Phase07SafetyTests`; own-edge subset of `edge-check.cjs 7` | green |
| 07-16-T1 | 5 | tracer | One gatherer, one berry, end to end: opening-dawn plants, walk, 3 s of work into carried storage, delivery to the stash, public stock | yes | `*Phase07GatherTests`; `*Phase07CampSeamTests`; `*Phase07WildlifeTests`; `*Phase07ClockTests`; `*Phase07SafetyTests` | green |
| 07-16-T2 | 5 | auto | Daily refill once per dawn, exact work accounting and atomic rejection of forged plant data (E026, E030, E031) | yes | `*Phase07GatherTests`; `*Phase07CampSeamTests`; `*Phase07CampWireTests`; `*Phase07WorldTests`; `*Phase06SnapshotTests` | green |
| 07-16-T3 | 5 | auto | Several gatherers share plants, follow night and danger rules, and never duplicate a collection (E027, E028, E029, E032) | yes | `*Phase07GatherTests`; `*Phase07SafetyTests`; `*Phase07MovementTests`; own-edge subset of `edge-check.cjs 7` | green |
| 07-17-T1 | 5 | tracer | Buy a wall frame through the real camp command: site checks, carried-money payment, frame and committed order (D-12) | yes | `*Phase07OrderTests`; `*Phase07CampSeamTests`; `*Phase07CampWireTests`; `*Phase07PopulationTests` | green |
| 07-17-T2 | 5 | auto | Defense maximum as part of the single health authority, persisted and validated (B-10) | yes | `*Phase07StructureTests`; `*Phase07OrderTests`; `*Phase06SnapshotTests`; `*Phase06WorldTests` | green |
| 07-17-T3 | 5 | auto | Order lifecycle in the camp tick, damageable frames and world-aware arrow tracing (B-11, B-16; edges E117 to E122) | yes | `*Phase07OrderTests`; `*Phase07StructureTests`; `*Phase06BowTests`; `*Phase07WorldTests`; `*Phase07CampFixtureTests`; `*Phase07WildlifeTests`; `*Phase07CampSeamTests`; `*Phase07RolesTests`; inline `node -e` assertion (plan text) | green |
| 07-17-T4 | 5 | auto | The main building as a real structure, three-tier progression and the fireside re-verification (edges E110 to E116) | yes | `*Phase07StructureTests`; `*Phase07WorldTests`; `*Phase07CampFixtureTests`; `*Phase07PopulationTests`; `*Phase07RecruitTests`; `*Phase06LoadTests`; own-edge subset of `edge-check.cjs 7` | green |
| 07-18-T1 | 5 | tracer | Sell the visible quote end to end: engine-free Food quote and request tracker through a real coordinator | yes | `*Phase07CampTabTests`; `*Phase07CampInteractionTests`; `*SuppressionTests` | green |
| 07-18-T2 | 5 | auto | Food sales presenter and the window's single Submit path | yes | `node tools/verification/check.cjs --case engine.source-policy`; `*FoundationLanPermissionTests`; `*Phase07CampInteractionTests`; `node check.cjs --case basic.headless` | green |
| 07-18-T3 | 5 | auto | Engine-free People roster model, job table, recruit naming and the two R24 edges | yes | `*Phase07CampTabTests`; `*SuppressionTests`; own-edge subset of `edge-check.cjs 7` | green |
| 07-18-T4 | 5 | auto | People presenter with the fixed recruit header, persistent roster and detail, plus the campWindow observation | yes | `node tools/verification/check.cjs --case engine.source-policy`; `*Phase07CampTabTests`; `*Phase07CampInteractionTests`; `node check.cjs --case basic.headless`; `node check.cjs --group phase06.headless` | green |
| 07-19-T1 | 6 | tracer | One hunter, one rabbit, end to end: target, stance, real bow shot, carcass meat collection, delivery to the stash | yes | `*Phase07HuntTests`; `*Phase07WildlifeTests`; `*Phase07ReservesTests`; `*Phase07CampSeamTests` | green |
| 07-19-T2 | 6 | auto | Hunting range, portals, empty gear, ordering, precision, idempotency and races (E033–E039) | yes | `*Phase07HuntTests`; `*Phase06BowTests`; `*Phase07SafetyTests`; own-edge subset of `edge-check.cjs 7` | green |
| 07-19-T3 | 6 | auto | One hauler, one pile, end to end: DT-07 priority, reservations by item ID, real pickup within grid and load, delivery of cargo only, validated restore | yes | `*Phase07HaulTests`; `*Phase07CampSeamTests`; `*Phase07RolesTests`; `*Phase07GatherTests`; `*Phase07HuntTests` | green |
| 07-19-T4 | 6 | auto | Return threshold, unfit loot, orphan reservations, carrier death, interruption and races (E096–E102) | yes | `*Phase07HaulTests`; `*Phase06DeathTests`; `*Phase06SnapshotTests`; own-edge subset of `edge-check.cjs 7` | green |
| 07-20-T1 | 6 | tracer | Buy a flat-fee repair and watch workers restore full health once (D-12, D-16; the thinnest path through the handler, the tick and the public row) | yes | `*Phase07RepairTests`; `*Phase07CampSeamTests`; `*Phase07OrderTests`; `*Phase07StructureTests`; `*Phase07CampWireTests` | green |
| 07-20-T2 | 6 | auto | Upgrades keep the old tier working until full-health completion (edges E124 to E127, purchased main tiers) | yes | `*Phase07UpgradeTests`; `*Phase07CampWireTests`; `*Phase07StructureTests`; `*Phase07PopulationTests`; `*Phase07RepairTests` | green |
| 07-20-T3 | 6 | auto | Rebuild destroyed walls and towers at their last completed tier (edges E132 to E138) | yes | `*Phase07RebuildTests`; `*Phase07OrderTests`; `*Phase07WorldTests`; `*Phase07CampSeamTests`; `*Phase07CampWireTests`; `*Phase07UpgradeTests`; `*Phase07StructureTests` | green |
| 07-20-T4 | 6 | auto | Repair under damage, buyer loss and main destruction (edges E128 to E131 and E167, AC-32 main half) | yes | `*Phase07RepairTests`; `*Phase07StructureTests`; own-edge subset of `edge-check.cjs 7` | green |
| 07-21-T1 | 6 | tracer | Buy a clearing through the real camp command: reach, route, price, carried-money payment and the committed Clearing order (D-12) | yes | `*Phase07ClearingTests`; `*Phase07CampSeamTests`; `*Phase07CampWireTests`; `*Phase07OrderTests` | green |
| 07-21-T2 | 6 | auto | Workers clear the trees in the camp tick, the site pair opens through Access, and clearing rows report workers and waiting reasons (B-16 clearing kind, D-18 data) | yes | `*Phase07ClearingTests`; `*Phase07SafetyTests`; `*Phase07OrderTests`; `*Phase07WorldTests`; `*Phase07CampFixtureTests`; `*Phase07CampSeamTests`; `*Phase07CampWireTests` | green |
| 07-21-T3 | 6 | auto | The seven clearing edges E103 to E109 as Tier-1 proofs, with the partial edge census | yes | `*Phase07ClearingTests`; own-edge subset of `edge-check.cjs 7` | green |
| 07-22-T1 | 6 | tracer | One paid wall frame built end to end by dispatched unassigned workers: claims, walk, worker-second accrual, completion, fireside return and the public waiting reason | yes | `*Phase07WorkerTests`; `*Phase07CampWireTests`; `*Phase07OrderTests`; `*Phase07StructureTests`; `*Phase07SafetyTests` | green |
| 07-22-T2 | 6 | auto | The DT-07 ranks across repairs, construction and clearing, incumbent claims, waiting reasons from the route, and stale work records after a job change | yes | `*Phase07WorkerTests`; `*Phase07RolesTests`; `*Phase07GatherTests`; `*Phase07SafetyTests` | green |
| 07-22-T3 | 6 | auto | Edges E089–E095 with the override, death, lease, restore and replacement witnesses | yes | `*Phase07WorkerTests`; `*Phase07ReservesTests`; own-edge subset of `edge-check.cjs 7` | green |
| 07-23-T1 | 6 | tracer | One tower archer end to end: completed tower, camp tick, structure-sourced friendly arrow, hit on a stand-in (C-06, C-07) | yes | `*Phase07GuardTests`; `*Phase07CampDefinitionsTests`; `*Phase06BowTests`; `*Phase06MeleeTests`; `*Phase07WildlifeTests`; inline `node -e` assertion (plan text) | green |
| 07-23-T2 | 6 | auto | Persist and validate the source discriminator per kind (C-06 codec half) | yes | `*Phase07GuardTests`; `*Phase06SnapshotTests`; `*Phase07CampSeamTests`; `*Phase07CampWireTests`; `*Phase07CampFixtureTests`; `*Phase07WildlifeTests` | green |
| 07-23-T3 | 6 | auto | Tower targeting with attacker preference, lifecycle and intrinsic rules; edges E139 to E145 (AC-37, AC-38) | yes | `*Phase07GuardTests`; `*Phase07StructureTests`; `*Phase07OrderTests`; `*Phase07SafetyTests`; own-edge subset of `edge-check.cjs 7` | green |
| 07-23-T4 | 6 | auto | The tier-3 main building's two attachments sharing its health; edges E146 to E152 (AC-39) | yes | `*Phase07AttachmentTests`; `*Phase07GuardTests`; `*Phase07StructureTests`; `*Phase07CampFixtureTests`; own-edge subset of `edge-check.cjs 7` | green |
| 07-24-T1 | 6 | tracer | Build at a tower site end to end: site reach, the E route and the order terms through a real coordinator, plus the site panel state model | yes | `*Phase07SitePanelTests`; `*Phase07CampInteractionTests`; `*Phase07CampTabTests`; `*SuppressionTests` | green |
| 07-24-T2 | 6 | auto | Complete site and Main building view rules: status lines, every order status, paid repair, empty state, completion feedback, panel geometry and fail-closed readers | yes | `*Phase07SitePanelTests` | green |
| 07-24-T3 | 6 | auto | Right-docked site panel presenter, window routing and observation, and the site hint on host and solo | yes | `node tools/verification/check.cjs --case engine.source-policy`; `*FoundationLanPermissionTests`; `*Phase07SitePanelTests`; `*Phase07CampInteractionTests`; `node --test ts/phase06-drivers.test.cjs`; `node check.cjs --case basic.headless` | green |
| 07-24-T4 | 6 | auto | Main building tab presenter in the camp window | yes | `node tools/verification/check.cjs --case engine.source-policy`; `*Phase07SitePanelTests`; `*Phase07CampTabTests`; `node check.cjs --case basic.headless`; `node check.cjs --group phase06.headless` | green |
| 07-25-T1 | 7 | tracer | Bought tower end to end: purchase, frame art choice, waiting marker, then a work bar for the local survivor, from a real coordinator into the engine-free cue model | yes | `*Phase07WorldCueTests`; `*SuppressionTests` | green |
| 07-25-T2 | 7 | auto | Complete cue, art and sound-trigger rules (E155), and raise interface sound requests from the camp window | yes | `*Phase07WorldCueTests`; `*Phase07CampAudioTests`; `*Phase07CampTabTests`; `*Phase07SitePanelTests`; `*Phase07CampInteractionTests` | green |
| 07-25-T3 | 7 | auto | Produced world art and work poses in the native game | yes | `node tools/verification/check.cjs --case engine.source-policy`; `*FoundationLanPermissionTests`; `*Phase07WorldCueTests`; `node check.cjs --case basic.headless` | green |
| 07-25-T4 | 7 | auto | World cue overlay, triggered camp sounds and AI-executable evidence | yes | `node tools/verification/check.cjs --case engine.source-policy`; `*Phase07CampAudioTests`; `*FoundationLanPermissionTests`; `node check.cjs --case basic.headless`; `node check.cjs --group phase06.headless` | green |
| 07-26-T1 | 7 | tracer | Restore-time tightening of the clock, resources and guards sections, end to end through the snapshot path, with CampSeam and CampWire moved to their final seeds | yes | `*Phase07CampSeamTests`; `*Phase07CampWireTests`; `--filter-method Phase07_E003_RestoredClockNeverReplaysDawn…`; `--filter-trait Tier=1`; inline `node -e` assertion (plan text) | green |
| 07-26-T2 | 7 | auto | People reservation rules that 07-19 left out, and the Safety, Roles, Reserves and Haul classes moved to the final behavior | yes | `*Phase07SafetyTests`; `*Phase07RolesTests`; `*Phase07ReservesTests`; `*Phase07HaulTests`; `--filter-method Phase07_E038_ShotsAndMeatMoveOnce…`; `--filter-trait Tier=1`; inline `node -e` assertion (plan text) | green |
| 07-26-T3 | 7 | auto | Sale, Recruit, RoleChange, Population and Clock classes moved to the final behavior | yes | `*Phase07SaleTests`; `*Phase07RecruitTests`; `*Phase07RoleChangeTests`; `*Phase07PopulationTests`; `*Phase07ClockTests`; inline `node -e` assertion (plan text) | green |
| 07-26-T4 | 7 | auto | World, Wildlife, Order, Structure and Repair classes moved to the final behavior, then the plan close | yes | `*Phase07WorldTests`; `*Phase07WildlifeTests`; `*Phase07OrderTests`; `*Phase07StructureTests`; `*Phase07RepairTests`; inline `node -e` assertion (plan text); `node check.cjs --pr` | green |
| 07-27-T1 | 7 | tracer | End-to-end clock row — impact, groups, one catalog row, the solo headless driver and the full 07-SCENARIOS.md, run headless | — | `node --test catalog.test.cjs ts/phase07-drivers.test.cjs`; `node check.cjs --list`; inline `node -e` assertion (plan text); `node check.cjs --case phase07.headless.clock` | green |
| 07-27-T2 | 7 | auto | Camp-name fixture trigger and the six economy and NPC rows | yes | `*Phase07ScenarioFixtureTests`; `*Phase06FixtureTests`; `*Phase07CampFixtureTests`; `node check.cjs --case phase07.headless.sales,phase07.headless.roles,phase07.headless.gathering,phase07.headless.hunting,phase07.headless.saf…`; `node check.cjs --group phase06.headless`; `node --test catalog.test.cjs ts/phase07-drivers.test.cjs` | green |
| 07-27-T3 | 7 | auto | camp-works mode and the five structure rows | yes | `*Phase07ScenarioFixtureTests`; `*Phase07CampFixtureTests`; `node check.cjs --case phase07.headless.clock,phase07.headless.sales,phase07.headless.roles,phase07.headless.gathering,phase07.headless.hunti…`; `node --test catalog.test.cjs ts/phase07-drivers.test.cjs` | green |
| 07-27-T4 | 7 | auto | Four-peer headless LAN rows (races, orders, spectator) and the final catalog pins | — | `node --test catalog.test.cjs ts/phase07-drivers.test.cjs basic.test.cjs`; inline `node -e` assertion (plan text); `node check.cjs --group phase07.headless` | green (two-peer form, D-27; four-peer form handed to Phase 11, D-45) |
| 07-28-T1 | 8 | tracer | End-to-end camp window row — observer layers, shared settled view, the solo rendered driver, its catalog row and window-free proofs | yes | `node --test ts/phase07-drivers.test.cjs ts/phase06-drivers.test.cjs catalog.test.cjs`; `node check.cjs --list`; inline `node -e` assertion (plan text) | green |
| 07-28-T2 | 8 | auto | Phase 6 rendered drivers moved to the camp window (changed regressions) and the shared E168 Escape order | — | `node --test ts/phase06-drivers.test.cjs`; `node --check ts/phase06-rendered.cjs`; `node --check ts/phase06-solo.cjs`; `node --check ts/phase06-lan.cjs`; inline `node -e` assertion (plan text) | green |
| 07-28-T3 | 8 | auto | The seven remaining solo rendered rows (People, Food sales, sites, repairs, Main building, night, danger) | — | `node --test ts/phase07-drivers.test.cjs ts/phase06-drivers.test.cjs catalog.test.cjs`; `node --check ts/phase07-solo.cjs`; inline `node -e` assertion (plan text) | green |
| 07-28-T4 | 8 | auto | Host-plus-guest rendered LAN rows with planned four-player variants, and the catalog contract pins | — | `node --test catalog.test.cjs ts/phase07-drivers.test.cjs ts/phase06-drivers.test.cjs basic.test.cjs`; inline `node -e` assertion (plan text) | green |
| 07-32-T1 | 8 | tracer | Whole-camp codec coherence end to end: populated authored camp, byte-identical restore, lock-step continuation, no restore effects, measured public world, E162 | yes | `*Phase07CoherenceTests`; `--filter-trait Tier=1` | green |
| 07-32-T2 | 8 | auto | Boundary, adjacency, empty, encoding, ordering and idempotency edges, plus accepted terms under changed configuration (AC-44) | yes | `*Phase07CoherenceTests`; `--filter-trait Tier=1` | green |
| 07-32-T3 | 8 | auto | Guest convergence with three guests (B-18), four-participant races (E164, AC-07), per-frame cost (C-10), the 07-18 and 07-24 contracts, and the stash-stock fold | yes | `*Phase07ConvergenceTests`; `*Phase07CampWireTests`; `--filter-trait Tier=1` | green (two-peer form, D-27: one guest and two-participant races; three-guest B-18, four-participant E164 and four-peer C-10 handed to Phase 11, D-45) |
| 07-32-T4 | 8 | auto | Upgrade, Rebuild, Clearing, Worker and the tail-slot class moved to the final behavior, then the plan close | yes | `*Phase07UpgradeTests`; `*Phase07PaymentTests`; inline `node -e` assertion (plan text); `node check.cjs --pr` | green |
| 07-29-T1 | 9 | tracer | Baseline, hand-off ledger and review brief, with the first ledger fix end to end (one site waiting rule, K-06) | yes | `*Phase07ClearingTests`; inline `node -e` assertion (plan text) | green |
| 07-29-T2 | 9 | auto | Remaining hand-off fixes, candidate gates and the round-1 review request | yes | `--filter-trait Tier=1`; inline `node -e` assertion (plan text); `node check.cjs --pr`; `node check.cjs --group phase06.headless`; `node check.cjs --group phase07.headless`; `node edge-check.cjs 7` | green |
| 07-29-T3 | 9 | checkpoint:human-action | Review round {N} by fresh gsd-code-reviewer subagents (orchestrator step, repeated once per round) | — | inline `node -e` assertion (plan text) | green |
| 07-29-T4 | 9 | auto | Round {N}: merge the lanes, fix every finding with regression proof, gate, then request the next round or close the review | yes | inline `node -e` assertion (plan text); `--filter-trait Tier=1`; `node check.cjs --pr`; `node check.cjs --group phase06.headless`; `node check.cjs --group phase07.headless`; `node edge-check.cjs 7` | green |
| 07-30-T1 | 10 | tracer | Docs/code layer end-to-end — preflight, current producer replay with its registry pins, and the proof-project pin | — | `node tools/verification/current-replay.cjs --check`; inline `node -e` assertion (plan text) | green |
| 07-30-T2 | 10 | auto | Content layer — source-support stamp, identity closure, field reference, asset cascade and the touched asset cases | — | `node tools/verification/asset-bindings.cjs --check`; inline `node -e` assertion (plan text); `node check.cjs --case asset-pipeline.text.catalog,asset-pipeline.text.compatibility,asset-pipeline.text.support-catalog,asset-pipeline.content.census` | green |
| 07-30-T3 | 10 | auto | ac-08 layer last — theory rows for the grown stages, ac-08 bindings, and the whole chain green | — | inline `node -e` assertion (plan text); `node tools/verification/ac08-bindings.cjs --check`; `node tools/verification/current-replay.cjs --check`; `node tools/verification/asset-bindings.cjs --check` | green |
| 07-31-T1 | 11 | tracer | End-to-end phase-end run — declare, bind the review record, run once on the reviewed HEAD and record Run 1 | — | inline `node -e` assertion (plan text) | green |
| 07-31-T2 | 11 | auto | Repair cycle to the final selected-set pass, allowance recalibration and owner-7 reconciliation | — | inline `node -e` assertion (plan text) | green |
| 07-31-T3 | 11 | checkpoint:decision | Creator judgments on the final run's images | — | human checkpoint (no automated command) | green (creator accepted J1–J5, 2026-12-06) |
| 07-31-T4 | 11 | auto | Record judgments, local and hosted PR checks, ready transition, How to reproduce and task-end cleanup | — | `gh pr view feature/07-camp-economy-and-development --json isDraft,state,headRefOid`; inline `node -e` assertion (plan text); `node tools/workspace-cleanup.cjs` | partial: step 1 done (judgments recorded); steps 2–7 wait for the orchestrator |

## Wave 0

Phase 7 has no Wave 0 and no scaffold plan. The shared runner, catalog, edge census and Tier-1 project already exist (Phases 5 and 6), so `wave_0_complete` has no separate prerequisite. It is true since the 2026-12-07 update, because every plan is executed and verified. Each Tier-1 class, driver and procedure file is created by the first plan that needs it, before any later task invokes it:

| Test file or artifact | Created by (wave) | Later writers |
| --- | --- | --- |
| `Phase07CampSeamTests` | 07-01 (W1) | 07-06, 07-07, 07-17, 07-20, 07-21, 07-26 |
| `Phase07CampDefinitionsTests` | 07-02 (W1) | — |
| `Phase07CampCopyTests` | 07-03 (W1) | — |
| `phase07-inspection.cjs` | 07-04 (W1) | 07-31 |
| `Phase07CampWireTests` | 07-05 (W2) | 07-07, 07-17, 07-20, 07-21, 07-26 |
| `Phase07SaleTests` | 07-06 (W2) | 07-07, 07-26 |
| `Phase07PaymentTests` | 07-06 (W2) | 07-32 |
| `Phase07MintingTests` | 07-06 (W2) | 07-29 |
| `Phase07RecruitTests` | 07-07 (W3) | 07-26 |
| `Phase07RoleChangeTests` | 07-07 (W3) | 07-26 |
| `Phase07PopulationTests` | 07-07 (W3) | 07-26 |
| `Phase07WorldTests` | 07-08 (W3) | 07-17, 07-26 |
| `Phase07ClockTests` | 07-09 (W3) | 07-26 |
| `Phase07CampAudioTests` | 07-09 (W3) | — |
| `Phase07SafetyTests` | 07-10 (W4) | 07-21, 07-26, 07-29 |
| `Phase07MovementTests` | 07-10 (W4) | — |
| `Phase07CampFixtureTests` | 07-11 (W4) | 07-17, 07-29 |
| `Phase07WildlifeTests` | 07-12 (W4) | 07-26 |
| `Phase07CampInteractionTests` | 07-13 (W4) | — |
| `Phase07RolesTests` | 07-14 (W5) | 07-26 |
| `Phase07ReservesTests` | 07-15 (W5) | 07-26 |
| `Phase07RefillTests` | 07-15 (W5) | — |
| `Phase07EquipmentTests` | 07-15 (W5) | — |
| `Phase07GatherTests` | 07-16 (W5) | — |
| `Phase07OrderTests` | 07-17 (W5) | 07-20, 07-26 |
| `Phase07StructureTests` | 07-17 (W5) | 07-26 |
| `Phase07CampTabTests` | 07-18 (W5) | — |
| `Phase07HuntTests` | 07-19 (W6) | — |
| `Phase07HaulTests` | 07-19 (W6) | 07-26 |
| `Phase07RepairTests` | 07-20 (W6) | 07-26 |
| `Phase07UpgradeTests` | 07-20 (W6) | 07-32 |
| `Phase07RebuildTests` | 07-20 (W6) | 07-32 |
| `Phase07ClearingTests` | 07-21 (W6) | 07-32 |
| `Phase07WorkerTests` | 07-22 (W6) | 07-32 |
| `Phase07GuardTests` | 07-23 (W6) | — |
| `Phase07AttachmentTests` | 07-23 (W6) | — |
| `Phase07SitePanelTests` | 07-24 (W6) | — |
| `Phase07WorldCueTests` | 07-25 (W7) | — |
| `07-SCENARIOS.md` | 07-27 (W7) | 07-28 |
| `phase07-headless.cjs` | 07-27 (W7) | — |
| `phase07-headless-lan.cjs` | 07-27 (W7) | — |
| `Phase07ScenarioFixtureTests` | 07-27 (W7) | — |
| `phase07-solo.cjs` | 07-28 (W8) | 07-31 |
| `phase07-lan.cjs` | 07-28 (W8) | 07-31 |
| `Phase07CoherenceTests` | 07-32 (W8) | — |
| `Phase07ConvergenceTests` | 07-32 (W8) | — |
| `07-REVIEW.md` | 07-29 (W9) | 07-31 |
| `Phase07ReviewTests` | 07-29 (W9) | — |
| `07-RENDERED-EVIDENCE.md` | 07-31 (W11) | — |

## Locked Acceptance Crosswalk

Primary AC owners from outline note 4 and the 2026-12-01 amendment (07-32 takes AC-07 and AC-43 to AC-46; 07-26 contributes the restore-time half of AC-45 and AC-46). Headless rows are written by 07-27, rendered rows by 07-28.

| AC | Primary Tier-1 owner | Headless row (`phase07.headless*`) | Rendered row (`phase07.solo` / `phase07.lan`) |
| --- | --- | --- | --- |
| AC-01, AC-02 | 07-09 | `clock` | `solo.night` |
| AC-03 | 07-08 | `walls`, `clearing` | `solo.sites` |
| AC-04, AC-21, AC-22 | 07-10 | `safety`, `clearing` (night) | `solo.danger`, `solo.night` |
| AC-05, AC-06 | 07-06 | `sales` | `solo.sales`, `solo.window`, `lan.sales` |
| AC-07 | 07-32 | `lan.races` | `lan.purchase`, `lan.sales` |
| AC-08 | 07-16 | `gathering`, `clock` | — |
| AC-09, AC-25, AC-26 | 07-19 | `hunting`, `hauling` | `solo.night` |
| AC-10 | 07-12 | `clock` | `solo.night` |
| AC-11, AC-12, AC-13 | 07-07 | `sales` (recruit, fireside) | `solo.people`, `lan.purchase` |
| AC-14, AC-15, AC-16 | 07-14 | `roles`, `walls` | `solo.people` |
| AC-17–AC-20 | 07-15 | `roles`, `gathering`, `hunting` | `solo.people` |
| AC-23, AC-24 | 07-22 | `repairs`, `walls` | `solo.sites`, `lan.sites` |
| AC-27 | 07-21 | `clearing` | `solo.sites` |
| AC-28, AC-29, AC-30 | 07-17 | `walls`, `guards`, `main-tiers` | `solo.sites`, `lan.sites` |
| AC-31–AC-36 | 07-20 | `walls`, `repairs`, `main-tiers` | `solo.repairs`, `solo.main` |
| AC-37, AC-38, AC-39 | 07-23 | `guards`, `main-tiers` | `solo.repairs`, `solo.main` |
| AC-40 | 07-24 (People and Food sales half 07-18) | — | every `phase07.solo` row, `lan.*`; six UIH rows in `phase07.inspection` |
| AC-41 | 07-13 (sounds 07-09, 07-25) | — | `solo.window` and the other solo rows |
| AC-42 | 07-02 (documentation half 07-03) | — | — |
| AC-43, AC-44, AC-45, AC-46 | 07-32 (07-26 restore-time half of AC-45, AC-46) | — | — |
| AC-47 | 07-27 | `lan.races`, `lan.orders`, `lan.spectator` | `lan.purchase`, `lan.sales`, `lan.sites` |
| AC-48 | 07-31 | all rows saved | phase-end selection |

## Locked UI Decisions

D-01–D-24 and 07-UI-SPEC (UA-1 rejected; UA-2–UA-13 accepted) bind 07-13 (camp window frame, Stash tab, input routing: D-01–D-05, D-21), 07-09 (HUD clock and moved hint: UA-5), 07-18 (People and Food sales: D-06–D-14 UI, D-22 display), 07-24 (Main building tab and site panel: D-12 orders, panel half of D-15, D-16, D-18), 07-25 (world cues: D-15, D-16, D-18 world half, D-17 cue), 07-03 (copy: D-22 row, D-23) and 07-04 (D-24 hub rows). View state (tab, selection, typed quantity, scroll, bag positions) stays in an engine-free Godot model linked into the test project and is tested at Tier 1. The HUD action row stays visible and uncovered under every panel; the settled-view check treats it as visible. Rendered proof uses production input at 1280×720 on the solo game and on rendered LAN with a host and one guest (Phase 6 D-49).

## Scenario Groups and Active Row Contract

D-24 replaced the earlier `phase07.forms` group with `phase07.inspection` in the kept inspection hub. Five Phase 7 run groups carry Phase 7 credit; the four-player variants are planned rows owned by Phase 11 (catalog owner 11 since 07-CONTEXT D-45, 2026-12-07).

| Run group | Tier | Roles | Driver | Rows (writer) |
| --- | --- | --- | --- | --- |
| `phase07.headless` | 2 | solo, DEBUG camp fixtures (`camp`, `camp-breach`, `camp-portal`, `camp-works`) | `phase07-headless.cjs` | 12 rows (07-27): `clock`, `sales`, `roles`, `gathering`, `hunting`, `safety`, `hauling`, `walls`, `repairs`, `main-tiers`, `guards`, `clearing` |
| `phase07.headless.lan` | 2 | host + one guest, headless (07-CONTEXT D-27; 07-29 K-21 reduced the 07-27 four peers) | `phase07-headless-lan.cjs` | 3 rows (07-27): `lan.races` (AC-07/AC-47, E164 two-participant form; four participants are Phase 11's under D-45), `lan.orders`, `lan.spectator` |
| `phase07.solo` | 3 | solo, 1280×720 | `phase07-solo.cjs` | 8 rows (07-28): `window`, `people`, `sales`, `sites`, `repairs`, `main`, `night`, `danger` |
| `phase07.lan` | 3 | host + one guest (D-49) | `phase07-lan.cjs` | 3 rows (07-28): `purchase`, `sales`, `sites` |
| `phase07.inspection` | 3 | kept inspection hub | `phase07-inspection.cjs` | The six shared `asset-pipeline.UIH.UI-FORMS-CONTROLS.*` rows (07-04; see below) |
| `phase07.lan.four-player` | 3, planned, owner 11 | host + three guests | `phase07-lan.cjs` | `phase07.lan.{purchase,sales,sites}.four-player` variants (07-28), no Phase 7 credit |

Row IDs above are abbreviated: `clock` is `phase07.headless.clock`, `lan.races` is `phase07.headless.lan.races`, `window` is `phase07.solo.window`, `purchase` is `phase07.lan.purchase`. Together the five credited groups hold 32 required owner-7 rows (12 + 3 + 8 + 3 + 6), which 07-31 reconciles.

Each row: `owner: 7`, `requirements`, `sourceIds` (A-IDs only as `sourceIds`, D-20), importance and consequence rationale, `tags` including `phase07`, tier, run group and order, setup, production actions, expected results, reset, roles, evidence, `freshProcessReason` where needed, `procedure` = `.planning/phases/07-camp-economy-and-development/07-SCENARIOS.md` (the UIH rows keep their 04-SCENARIOS procedures), `driver` = `src/godot-game/tests/scenarios/phase07-<group>.cjs` (one per run group, `budgetMs(ids)` ≤ 60 min when it times itself). A row is `required` only once its behavior and driver exist. `catalog.json` gains `impact.phase07` (07-27); every new path must be covered so `--phase-end` cannot throw `SELECTION_UNKNOWN_IMPACT`. A required Critical row must join the fixed smoke set within its two-minute budget or carry `smoke: true`; otherwise use High. 07-27 and 07-28 set `phaseEnd: true` deliberately and sparingly (OQ5).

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

Membership from `src/godot-game/tools/asset-pipeline/handoff.json` key `"7"`; procedures in [04-SCENARIOS](../04-asset-production/04-SCENARIOS.md) (`### UIH.UI-FORMS-CONTROLS.*`). 07-04 activates exactly these shared IDs as required owner-7 rows by generalizing `assetRows` in `src/godot-game/tools/game-tests/catalog.cjs` beyond `originalOwner === 6` into an owner → group/driver map (with `catalog.test.cjs` assertions). Under D-24 they run in the kept inspection hub through `phase07-inspection.cjs` with a measured `budgetMs`; 07-31 runs them at the phase end and records results and images. Do not duplicate or rename them.

| Declared asset ID | Exact shared catalog ID | Original native group/order | Phase 7 run group |
| --- | --- | --- | --- |
| `UIH.UI-FORMS-CONTROLS.empty` | `asset-pipeline.UIH.UI-FORMS-CONTROLS.empty` | G1-hub / 1061 | `phase07.inspection` |
| `UIH.UI-FORMS-CONTROLS.loading` | `asset-pipeline.UIH.UI-FORMS-CONTROLS.loading` | G1-hub / 1062 | `phase07.inspection` |
| `UIH.UI-FORMS-CONTROLS.error` | `asset-pipeline.UIH.UI-FORMS-CONTROLS.error` | G1-hub / 1063 | `phase07.inspection` |
| `UIH.UI-FORMS-CONTROLS.partial` | `asset-pipeline.UIH.UI-FORMS-CONTROLS.partial` | G1-hub / 1064 | `phase07.inspection` |
| `UIH.UI-FORMS-CONTROLS.overflow` | `asset-pipeline.UIH.UI-FORMS-CONTROLS.overflow` | G1-hub / 1065 | `phase07.inspection` |
| `UIH.UI-FORMS-CONTROLS.long-text` | `asset-pipeline.UIH.UI-FORMS-CONTROLS.long-text` | G1-hub / 1066 | `phase07.inspection` |

## Release-Acceptance Rows (D-20)

`A-06, A-10, A-11, A-12, A-13, A-15, A-18, A-19, A-20, A-21, A-25, A-29` stay `planned` with catalog owner 7 and are carried by Phase 10 release acceptance with no Phase 7 credit. The phase-end selection lists them as Phase 7-owned pending procedures, omitted without credit; 07-31 records them as Phase 10's. Passing `phase07.*` rows do not stand in for them.

## Known Pre-Existing Failures

07-31 declares these before the first phase-end run. If the binding chain touches packaged content, these required owner-4 rows were failing on the relocated tree in Phase 6 and may be reselected: `asset-pipeline.runner.prelaunch-source` (expected-blocked, 05-CONTEXT D-46) and `asset-pipeline.audio.feasibility`, `asset-pipeline.media.conversion`, `asset-pipeline.media.scale`, `asset-pipeline.bodies.b-wide`, `asset-pipeline.bodies.complete-fit`, `asset-pipeline.buildings.defense-state`, `asset-pipeline.export.profile`, `asset-pipeline.export.layout` (06-RENDERED-EVIDENCE.md, repair round 3 scope decisions). They receive no pass credit. The phase-end check fails on any other failed or blocked row. Any game C# change requires `current-replay.cjs --write` (07-30), which changes `docs/code/engine-generated-spans.json` and selects `verification.rules`, `verification.engine` and `verification.register`; budget for them, along with the asset rows reselected by the D-23 content chain.

## Later Owners

| Item | Owner |
| --- | --- |
| Named listening verdicts for Phase 7 sounds | Phase 9 (04-CLOSURE-EXCEPTION) |
| Saves, load, late join, changed-configuration sessions | Phase 9 |
| The D-36 gap: an idle specialist outside its work range never walks home (07-CONTEXT D-46) | ROADMAP backlog 999.5 |
| Zombie AI, waves, full map, warrior allocation/rally/recall, COMBAT-04 | Phase 8 |
| The 12 release-acceptance rows (D-20) | Phase 10 |
| `phase07.lan.*.four-player` variants and the other Phase 7 four-player hand-offs (07-CONTEXT D-27 and D-45; ROADMAP Phase 11 criterion 10), `lan-checks.rendered.admission` and timing proofs (D-49), full hosted rendered/LAN runs, measured coverage, evidence reuse (TEST-11, TEST-12), `asset-pipeline.runner.prelaunch-source` and the eight deferred recipe rows (05-CONTEXT D-46) | Phase 11 |
| Stash filtering (INV-14) | Phase 12 |

## Review and Validation Sign-off

- [x] Every task has an automated command from the delivered tooling, or a declared dependency on a plan that creates it (07-31 Task 3 is a human image-judgment checkpoint; 07-29 Task 3 is the orchestrator review round). The task map has a command in every row except 07-31-T3.
- [x] No three consecutive tasks lack an automated check. Only 07-31-T3 lacks one.
- [x] All 168 edges are allocated to exactly one plan and method name pattern. `edge-check.cjs 7` printed `"expected": 168` with no `EDGE_` error at `673c69c`, at `c4900c8` (07-VERIFICATION re-verification, 2026-12-07) and at `50ca1d1` (exit 0, 168 methods, no `EDGE_`; records round 31, 2026-12-07).
- [x] No plan runs rendered tests before the whole-phase review. The first rendered run is 07-31 Run 1, after the clean 07-29 review.
- [x] Same-wave plans share no predecessor file, catalog file or driver (outline note 2). The independent plan check passed this (`78ddf42`).
- [x] Each plan carries the cleanup and evidence-recording paragraph.
- [x] Independent plan check of the 32 plans recorded: `e2171e9` revised the plans after the check, and `78ddf42` records that it passed.
- [x] `nyquist_compliant: true` set only after this audit passes (2026-12-07).

**Approval:** validated on 2026-12-07 from 07-VERIFICATION.md (passed) and Run 13. 07-31 Task 4 steps 2 to 7 remain with the orchestrator.
