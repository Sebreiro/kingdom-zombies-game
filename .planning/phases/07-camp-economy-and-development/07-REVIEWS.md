---
phase: 7
reviewers: [claude]
reviewed_at: 2026-11-30T21:00:00Z
review_kind: predecessor-delivery revision audit (three independent Claude auditors, read-only, against the delivered dev tree c012a6c)
plans_reviewed: [07-01-PLAN.md … 07-24-PLAN.md as written on 2026-11-18]
models:
  claude: "claude-opus-5-5"
model_sources:
  claude: "orchestrator"
---

# Plan Revision Audit — Phase 7

<!-- gsd:plan-revision-conflicts:begin -->
## Plan-Revision Conflicts
<!-- gsd:plan-revision-conflicts:end -->

## Consensus Summary

The three audits agree that the 2026-11-18 plans cannot execute against the delivered tree. The creator therefore chose a full replan (D-19 in 07-CONTEXT.md) instead of in-place edits. Every finding below is binding input for the new plans: each must be visibly satisfied in a PLAN.md, or explicitly deferred or rejected there with a reason.

### Agreed Strengths

- The locked specification, decisions D-01 to D-18 and the Phase 7 config, schema, text and UI JSON inputs are unchanged and still consistent with the delivered tree (C, A-19).
- All 22 Phase 7 requirement IDs are covered, and their statements have not changed since the plans were written (A-19).

### Agreed Concerns (highest priority)

1. **Single-writer architecture (B-01–B-03, B-05, C-01, C-02):** `FoundationSession` is the only production writer. Snapshot (`RunSnapshotDocument`/`RunSnapshotCodec`, strict v1) and protocol (`FoundationProtocol` v2 with exact-shape allowlists) are closed. Godot reaches Core only through `FoundationCoordinator.SubmitRunAction`/`ReadRunRender`. Every feature plan must list and own its edits to these shared files, and same-wave plans must not collide on them.
2. **Missing foundations (B-07–B-09, B-11, C-03–C-07):** there is no NPC movement or route reachability, no wildlife actor, faction or meat model, no structure damage source (only survivors fire arrows; only DEBUG fixtures exist), and actors are clamped to ±59 u at 16 px/u while the authored camp needs walls at ±75 u, portals at ±100 u and 8 px/u. Foundation plans must deliver these before the features that need them.
3. **Testing model (A-01–A-04, A-10–A-12; D-41):** use the shared runner `src/godot-game/tools/game-tests/check.cjs` and its catalog. The 168 edges become Tier-1 tests named `Phase07_E###_…`, checked by `edge-check.cjs 7`. Add Phase 7 catalog rows, impact entries and drivers plus `07-SCENARIOS.md`, without same-wave catalog collisions. No per-phase runner, no per-edge catalog cases.
4. **Paths (A-03, C-15, B-20):** the plans use the pre-consolidation layout; use the current `src/godot-game/...` paths throughout. 07-RESEARCH.md and 07-PATTERNS.md are stale.
5. **Rendered LAN scope (A-08, B-14, C-11; Phase 6 D-49):** rendered LAN on the development PC is host plus one guest. Four-player rendered forms belong to Phase 11.
6. **Phase-end acceptance (A-05, A-07, A-12, A-13, A-15, C-12, C-13; D-20):** use the delivered phase-end procedure. Select the six `UIH.UI-FORMS-CONTROLS.*` handoff rows. Plan around the known failing Phase 4 rows and the binding regeneration. The 12 release-acceptance rows go to Phase 10 (D-20). Listening verdicts are Phase 9's.
7. **Config (B-06, C-08):** extend the delivered `RunDefinitions` loader early, not a second loader late.
8. **Process (A-09, A-14):** cleanup and free-space steps during the task, hosted basic PR checks, and a How to reproduce section.
9. **UI (B-12, B-13; D-21):** view-only window state stays out of the authoritative snapshot. Bind the camp window to the delivered workspace slot, the E-key selector and the bounds, as 07-UI-SPEC.md specifies.

### Divergent Views

None between auditors. The audits overlap on shared-file collisions (B-05/C-01) and on D-49 (A-08/B-14/C-11); treat each overlap as one concern.

---

## Auditor A Review

### Phase 7 revision audit A: testing model, evidence, workflow and layout

Audited on 2026-11-30 in the worktree `D:/GitWorktrees/KingdomZombies/kz-07-camp-economy-and-development` (branch `feature/07-camp-economy-and-development`, `c012a6c`, identical to `dev`). Read-only: no build, test, game run or commit. The only executed code was the shared catalog's pure `loadCatalog()`/`select()` and `edge-check.cjs`'s `specificationEdges()` functions, evaluated in-process to confirm selection and edge-parsing behavior. Scope: the 24 plans, `07-VALIDATION.md`, `07-COVERAGE.md`, `07-PATTERNS.md` and the ROADMAP Phase 7 section. Drift against the delivered Phase 5/6 game code is left to auditors B and C.

Line references are `file:line` at `c012a6c`. Plan files are abbreviated `07-NN` (`.planning/phases/07-camp-economy-and-development/07-NN-PLAN.md`).

## Current rules and delivered testing model

### Precedence

- The 2026-11-23 test-scope amendment governs Phases 6–10: one shared runner and catalog, three tiers, basic Windows/Linux PR checks, a budgeted Critical smoke set, input-triggered Phase 1 rule-suite groups, edge cases as unit tests carrying their IDs, no whole-selection rerun per plan, commit-based evidence. It says the Phase 7 plans "predate this amendment and need a revision pass before execution" (`.planning/ROADMAP.md:14`; `docs/workflow/local-testing.md:5`; `05-CONTEXT.md:116–127` D-35–D-46; `05-SPEC.md:104`, `:200–214` AC-38–AC-45; `.planning/REQUIREMENTS.md:357`).
- D-41 names this revision: "The Phase 7 plans assume a per-phase runner and one catalog case per edge, so they need a revision pass before execution" (`05-CONTEXT.md:122`).
- Creator decision D-49 (2026-11-28, addendum 2026-11-29): rendered on-screen LAN on the development PC runs a host and one guest; four-player rendered forms are planned Phase 11 variants `<id>.four-player`; headless (no-window) LAN cases keep four peers (`docs/workflow/local-testing.md:7`; `06-CONTEXT.md:129–135`; `.planning/REQUIREMENTS.md:358`; ROADMAP Phase 11 SC9 `.planning/ROADMAP.md:672`).
- D-50 (2026-11-30): release-acceptance rows whose catalog owner is a feature phase are carried by Phase 10 release acceptance without feature-phase credit (`06-CONTEXT.md:139`).
- During-task cleanup amendment (2026-11-30, quick task 261130-nzg): delete bulky payload of superseded runs during the task, keep reports until task end (`docs/workflow/local-testing.md:9`; `docs/workflow/cleanup.md:13–56`).

### Phase workflow and cadence

- Implement the whole phase without real game windows. Each task runs its own pure tests; each plan runs the headless groups it touched. No rendered gates between tasks or plans and no whole-selection rerun at the end of a plan (`docs/workflow/local-testing.md:13`; D-37 `05-CONTEXT.md:118`; D-42 `:123`).
- Whole-phase code review and fixes, then grouped rendered runs on the development OS only, 1280×720, no VM (`docs/workflow/local-testing.md:14–15`). Collect failures, batch repairs, rerun failed/blocked plus newly affected cases, then rerun the entire reduced selection once on the repaired reviewed build; a clean initial run is already final (`:17–21`).
- Measured budgets: Tier 1 execution target 5 s after preparation; fixed Critical smoke set has a 2-minute rendered budget (`docs/workflow/local-testing.md:42`; `05-VERIFICATION.md:37–40`).

### Selection

- Phase-end selection = fixed Critical smoke set + every new/changed case + every affected regression (`docs/workflow/local-testing.md:25–31`). The smoke set is `gameplay-checks.rendered.tracer` and `lan-checks.rendered.walkers` (`src/godot-game/tools/game-tests/catalog.cjs:54–57`); a new required Critical row must be in that set or carry `smoke: true` (`catalog.cjs:436–438`), and may join only within the budget or by replacing another (`local-testing.md:44`).
- Phase 1 rule-suite groups are selected only when their declared inputs change (`local-testing.md:33`; `catalog.cjs:63–81`). `docs/code/` is an input of `rules`, `engine` and `register`, so `current-replay.cjs --write` (needed after any game C# change) selects those groups; Phase 6 paid 4,153 s for `verification.rules` alone (`06-RENDERED-EVIDENCE.md:838–857`).
- Unknown impact blocks selection: any changed path not covered by `impact`, `neutralPaths` or a row's `inputs` throws `SELECTION_UNKNOWN_IMPACT` (`catalog.cjs:490–507`). Dry evaluation: `src/godot-game/game/camp/CampWindow.cs` and `src/godot-game/tools/phase7/check.cjs` both throw it today.
- 38 required rows carry `phaseEnd: true` and are selected in every later `--phase-end` run, whatever `--phase` says, as "phase baseline": the four `basic.pr` rows and 34 Phase 6 rows (6 solo, 3 LAN, 6 headless, packaged, and the 18-case `phase06.inspection` group of about 30 minutes) (`catalog.cjs:585–593`). Phase 6 Run 3 took 16,988 s for 164 checks (`06-RENDERED-EVIDENCE.md:819–822`); plan the Phase 7 phase end on that scale.

### Delivered tooling (use these; add nothing parallel)

| Purpose | Command (from the checkout root) | Source |
| --- | --- | --- |
| Validate/print catalog | `node src/godot-game/tools/game-tests/check.cjs --list` | `docs/workflow/shared-game-tests.md:7` |
| PR selection | `node src/godot-game/tools/game-tests/check.cjs --pr` | `shared-game-tests.md:8`; `.github/workflows/basic-checks.yml:61` |
| Strict build | `node src/godot-game/tools/game-tests/check.cjs --case basic.strict-build`, or `cd src/godot-game` + `dotnet build KingdomZombies.slnx --no-restore --disable-build-servers -p:UseSharedCompilation=false -nodeReuse:false -p:NuGetAudit=false -v:q` after `node src/godot-game/tools/workspace-paths.cjs --print-env …` | `docs/workflow/verification.md:38–45`; `docs/workflow/setup.md:78–90` |
| Tier 1 (all pure tests, one process) | `node src/godot-game/tools/game-tests/check.cjs --tier 1` (`basic.pure`, `--filter-trait Tier=1`) | `shared-game-tests.md:9`; `basic.cjs:149` |
| Tier 1 focused (per task) | `dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class *<Class>` | Phase 6 plans, e.g. `06-01-PLAN.md`, `06-03-PLAN.md` |
| Tier 2 touched groups (per plan) | `node src/godot-game/tools/game-tests/check.cjs --group <group>` or `--case <id>[,<id>]` | `shared-game-tests.md:10,13` |
| Edge census (integration/phase end) | `node src/godot-game/tools/game-tests/edge-check.cjs 7` | `shared-game-tests.md:31`; `edge-check.cjs:47–63` |
| Phase end | `node src/godot-game/tools/game-tests/check.cjs --phase-end --phase 7 --review .local/temp/phase07-review.json` (`--phase` defaults to 5; base defaults to `origin/dev`) | `shared-game-tests.md:12,17,19–27`; `check.cjs:112,128` |
| Focused repair | `node src/godot-game/tools/game-tests/check.cjs --failed .local/runs/game-tests/<invocation>/summary.json --review …` plus `--case` for newly affected rows | `shared-game-tests.md:14,24`; `check.cjs:76–101` |
| Driver/catalog self-tests | `node --test src/godot-game/tests/scenarios/<drivers>.test.cjs src/godot-game/tools/game-tests/catalog.test.cjs` | `06-21-PLAN.md`, `06-14-PLAN.md` |
| Legacy suites (diagnosis only) | `node src/godot-game/tools/verification/check.cjs --group docs`; shared IDs `lan-checks.core.authority`, `gameplay-checks.core.authority` | `verification.md:26`; `shared-game-tests.md:35` |
| Binding derivation | `node src/godot-game/tools/verification/current-replay.cjs`, `asset-bindings.cjs` and `ac08-bindings.cjs` (same folder), each with `--check` or `--write` (ac-08 last); `node src/godot-game/tools/asset-pipeline/cases/text-data.cjs --author-documentation` | `src/godot-game/tools/README.md:21–22,48`; `06-24-SUMMARY.md:217–222` |

- `--review FILE` requires a clean tree (no tracked or non-ignored untracked changes) and a JSON verdict whose `revision` equals the tested `HEAD`, with `reviewer` and `status: clean` (`check.cjs:65–72`). Phase 6 therefore wrote `.local/temp/phase06-review.json` after the final planning commit (`.planning/STATE.md:225`), with a separate `reviewedSource` field for the reviewed code commit (`06-RENDERED-EVIDENCE.md:813`).
- Each run writes `.local/runs/game-tests/<invocation>/selection.json` before work and `summary.json` after, with failure briefs and replay commands (`check.cjs:119–158`). Reports are deleted at task end.
- Hosted PR checks: `Basic game checks` runs `check.cjs --pr` on `windows-2025` and `ubuntu-24.04` for every PR to `dev` (`.github/workflows/basic-checks.yml:3–5,18,61`; D-38 `05-CONTEXT.md:119`). Full hosted rendered/LAN/coverage runs are Phase 11 (TEST-12) (`local-testing.md:76,84`).

### Catalog, scenarios, drivers, edge tests

- A later phase adds test files and catalog rows only; no runner, manifest or negative-control suite of its own (`local-testing.md:64`; AC-39 `05-SPEC.md:202`; D-35 `05-CONTEXT.md:116`).
- Rows live in `src/godot-game/tools/game-tests/catalog.json` (`groups`, `runGroups`, `cases`, `impact`, `impactsByTag`, `neutralPaths`); `catalog.cjs` merges them with the Phase 1–4 suites, the Phase 4 handoff rows and the A-01–A-47 release procedures (`catalog.cjs:324–364`) and validates metadata, drivers, procedures, owners, importance, tiers and run-group order (`catalog.cjs:390–467`).
- A native scenario group needs a row per case and one driver per run group under `src/godot-game/tests/scenarios/` exporting `open(context)`, `cases`, `reset`, `close` and optionally `budgetMs(ids)` (`shared-game-tests.md:31–33`; `scenario-group.cjs:8`). Procedures go in the phase's tracked scenario document (Phase 6: `06-SCENARIOS.md`) (`local-testing.md:54–62`).
- Edge cases: one Tier-1 xUnit method per resolved edge, named `Phase07_E###_<Description>` in a class marked `[Trait("Tier", "1")]`; no catalog row, per-case command or evidence file (`local-testing.md:52`; AC-43 `05-SPEC.md:210`; D-41). `edge-check.cjs 7` parses `07-SPEC.md` `## Edge Coverage` (verified: 168 rows, all `resolved`), lists Tier-1 tests and fails on a missing, duplicate or unexpected ID (`edge-check.cjs:11–45`). It can only pass once all 168 tests exist, so it is an integration/phase-end check.
- `catalog.json` and the Phase 6 drivers are hashed by `ac-08.complete` (`src/godot-game/tools/verification/required-cases.json`), so catalog/driver edits need the ac-08 rebind step.

### Evidence and records

- Evidence for Phases 5–10 is the tested commit plus the run report and its logs, observations and images; per-file hash bindings, receipts and rebind commits are not required (`local-testing.md:72`; D-43 `05-CONTEXT.md:124`). Evidence reuse validation is Phase 11; every selected case executes afresh (`local-testing.md:74`; `.planning/REQUIREMENTS.md:357`).
- Before cleanup, record command, tested revision, exit status, counts, failures, identities and reproduction steps in a tracked record (`docs/workflow/cleanup.md:58–70`). Phase 6 used `06-RENDERED-EVIDENCE.md` (per run: invocation, revision, review record, base, command, environment, timing, selection/omissions by owner, group table, case outcomes, image identities, findings, disk).

### Cleanup, PR and layout

- Check free space (20 GiB checkout drive, 10 GiB profile drive) before every heavy step; after each plan, wave or repair iteration record evidence, then delete bulky payload of superseded runs with `node src/godot-game/tools/workspace-cleanup.cjs --apply --path …`; keep reports until task end; at task end clean up and remove the worktree after push (`docs/workflow/cleanup.md:13–56,92–101`; `docs/workflow/ai-collaboration.md:18–21`; `docs/workflow/gsd.md:21`). Open Phase 6 deferred item: each `.local/temp/build-<guid>` from the verification build fixture is about 55 MB and a full no-window gate creates about 280 (`.planning/phases/06-survivors-inventory-and-combat/deferred-items.md:38–42`).
- Draft PR to `dev` at the first implementation push, description kept current, same PR made ready after required checks, merge left to the creator, a **How to reproduce** section in every PR description (`ai-collaboration.md:7–14,21`; `cleanup.md:68`).
- All game code, tests and tools live under `src/godot-game/`; tool folders are named by responsibility, never by phase (`docs/architecture/repository-layout.md:5–9`); historical paths resolve through the map at `repository-layout.md:38–76`. Phase 4 content records keep logical `src/godot-game/content/…` and `src/godot-game/foundation/…` identities; physical files are under `src/godot-game/game/` (`repository-layout.md:76`).

### Phase 7 inherited obligations visible in the delivered catalog

- Six Phase 4 handoff IDs owned by Phase 7, currently `planned` rows `asset-pipeline.UIH.UI-FORMS-CONTROLS.{empty,loading,error,partial,overflow,long-text}` in run group `asset-pipeline.G1-hub` (`src/godot-game/tools/asset-pipeline/handoff.json` key `"7"`; `04-HANDOFF.md:15,21`; activation code exists only for owner 6, `catalog.cjs:251–278`).
- Twelve `release.acceptance` rows whose computed owner is 7, all `planned`: A-06, A-10, A-11, A-12, A-13, A-15, A-18, A-19, A-20, A-21, A-25, A-29 (`catalog.cjs:303–321`); `catalog.test.cjs:71–78` pins A-06 and A-25 as owner 7 / planned.
- Nine required rows that fail on the relocated tree and are reselected whenever `pack-index.json`/`delivery.json` change: `asset-pipeline.runner.prelaunch-source` (expected-blocked under D-46) and eight pinned Phase 4 recipe cases (`06-RENDERED-EVIDENCE.md:407–420`; still `required`, owner 4).

### Already compliant (keep during revision)

The plans already keep every task and plan window-free until the whole-phase review (`07-02:146` "No rendered acceptance before07-23 review/fixes"; `07-23:144`), require development-OS 1280×720 runs without a VM, describe the collect → batch-repair → focused-rerun → entire-selected-set cycle with an initially clean run counting as final (`07-23:115`), keep physical mixed-OS LAN, displays, hardware and endurance with their release owners, claim no measured coverage, TEST-11, TEST-12 or INV-14 work, plan no stash filtering, and never plan removal of the inspection hub. Only the mechanisms (commands, files, groups, participant counts, evidence form) need to change.

## Path table

Every path prefix the plans, `07-VALIDATION.md`, `07-COVERAGE.md` and `07-PATTERNS.md` use, with its current location. All mapped existing files were checked present at `c012a6c`.

| Old prefix as used | Example references | Current location | Notes |
| --- | --- | --- | --- |
| `src/core/` | `07-02:8–9`, all feature plans' `files_modified`; `07-PATTERNS:23–33` | `src/godot-game/core/` | `FoundationSession.cs`, `FoundationSnapshot.cs`, `ContentPack.cs`, `ExampleStateStore.cs` exist there |
| `src/godot-game/camp/` (proposed new) | `07-02:10` … `07-22:10` | `src/godot-game/game/camp/` (new folder) or the delivered composition folder `src/godot-game/game/foundation/` | Pre-consolidation `src/godot-game/` runtime contents moved to `src/godot-game/game/` (`repository-layout.md:40`). A new folder must be added to `catalog.json` `impact` (A-04) |
| `src/godot-game/foundation/` | `07-01:75`, `07-02:97`, `07-PATTERNS:34,40` | `src/godot-game/game/foundation/` | |
| `src/godot-game/inspection/` | `07-04:114`, `07-05:105`, `07-PATTERNS:35–38` | `src/godot-game/game/inspection/` | The inspection hub stays (creator rule); no plan removes it |
| `src/godot-game/content/` (`config/`, `schema/`, `text/`, `ui/`) | `07-02:78`, `07-24:8–12`, `07-21/22:76–87` | Physical `src/godot-game/game/content/…` | Logical `src/godot-game/content/…` stays valid inside pack/content records only; every such file is hashed in `pack-index.json` (A-12) |
| `tests/phase1/` | `07-02:11`, `07-01:94`, `07-VALIDATION:18`, `07-COVERAGE:157–325`, `07-PATTERNS:43,221,230` | `src/godot-game/tests/verification/` | Project `KingdomZombies.Phase1.Tests.csproj`; edge methods need `[Trait("Tier","1")]` and `Phase07_E###_` names (A-02) |
| `tools/phase1/` | `07-01:77,94`, `07-24:126`, `07-VALIDATION:21` | `src/godot-game/tools/verification/` | |
| `tools/phase3/` | `07-01:76,106,138`, every plan's `<verification>`, `07-PATTERNS:45,232` | `src/godot-game/tools/lan-checks/`; preferably shared IDs via `src/godot-game/tools/game-tests/check.cjs` | `core.authority` → `--case lan-checks.core.authority` |
| `tools/phase7/` (`check.cjs`, `prerequisites.cjs`, `required-cases.json`, `runner-tests.cjs`, `bridge.cjs`) | `07-01:9–14`, 112 command uses | **No current equivalent (prohibited)** | Use `src/godot-game/tools/game-tests/check.cjs` and `edge-check.cjs` (A-01) |
| `tools/phase7/cases/*.cjs` | line 12 of `07-02` … `07-24` | **No current equivalent** | Scenario drivers: `src/godot-game/tests/scenarios/phase07-<group>.cjs`; edge assertions: Tier-1 tests |
| `tools/phase7/scenarios/*.json`, `manifest.json` | line 13 of `07-02` … `07-24`; `07-01:14` | **No current equivalent** | Rows in `src/godot-game/tools/game-tests/catalog.json`; procedures in `.planning/phases/07-camp-economy-and-development/07-SCENARIOS.md` |
| Repository-root `KingdomZombies.slnx` (implied by `dotnet build KingdomZombies.slnx` from the root) | every plan's `<verification>`; `07-23:91`; `07-VALIDATION:19` | `src/godot-game/KingdomZombies.slnx` | Run from `src/godot-game` after `--print-env`, or `check.cjs --case basic.strict-build` |
| `.planning/phases/07-…/07-REVIEW.json` as the review gate input | `07-23:9,41–43` | Ignored `.local/temp/phase07-review.json`; tracked findings record (e.g. `07-REVIEW.md`) | A tracked file can never equal the `HEAD` that contains it (A-07) |
| `07-SELECTION.json` / `07-EXECUTION.json` as runner input/output | `07-23:10–11,105` | Runner-written `.local/runs/game-tests/<invocation>/selection.json` and `summary.json`; tracked record such as `07-RENDERED-EVIDENCE.md` | |
| `.planning/…`, `docs/…`, `specs/…`, `.codex/gsd-core/…` | context blocks | Unchanged | `.codex/gsd-core/workflows/execute-plan.md` exists |
| `.phaseN/` | none in Phase 7 artifacts | `.local/` | — |

Locked `07-CONTEXT.md:105–108` also cites `src/core/…` and `src/godot-game/{inspection,content}/…`; those resolve through the historical map and need no edit to the locked document.

## Findings

### A-01: Per-phase runner and CLI replace the delivered shared runner
- Severity: HIGH
- Affected plans: all (07-01–07-24), `07-VALIDATION.md`, `07-COVERAGE.md`
- Evidence:
  - `07-01:9–14` creates `tools/phase7/{prerequisites,check,bridge,runner-tests}.cjs`, `required-cases.json`, `scenarios/manifest.json`; `07-01:82` "New CLI flags produced here: --list, --required, --case <stable-id>, --group <stable-group>, --headless, --rendered, --selection <path>"; `07-01:110` "Add real independent negative controls for every no-pass condition".
  - Every `<automated>` command targets that CLI: `07-01:97,111`; `07-02:101,117` (`node tools/phase7/check.cjs --case camp.time.tracer --headless`, `--group camp.time --headless`), the same pattern at lines 101–134 of `07-03`–`07-22`; `07-23:91,105,117`; `07-24:113,126`. Each feature plan also writes `tools/phase7/cases/<feature>.cjs` and `tools/phase7/scenarios/<feature>.json` (line 12–13). `07-VALIDATION:22–26,35–83`; `07-COVERAGE:326`.
  - Current rules: "a phase adds test files and catalog rows only. It adds no runner, manifest or negative-control suite of its own" (`docs/workflow/local-testing.md:64`; AC-39 `05-SPEC.md:202`; out of scope `05-SPEC.md:104`; D-35 `05-CONTEXT.md:116`; D-41 `:122`). "Phase numbers belong to delivery records … not current tool-folder names" (`repository-layout.md:7`). The delivered flags are `--list|--pr|--full|--phase-end|--case|--group|--tier|--failed` with `--review`, `--base`, `--phase` (`check.cjs:14–15`); `--headless`, `--rendered`, `--required`, `--selection` do not exist. A changed `src/godot-game/tools/phase7/…` path throws `SELECTION_UNKNOWN_IMPACT` (dry evaluation).
- Required property: No plan creates a runner, CLI, bridge, prerequisite script, required-case manifest, scenario manifest or runner negative-control suite, and nothing under a phase-named tool folder. Every `<automated>` command is one of the delivered entry points in the tooling table above with flags that exist in `check.cjs`, `edge-check.cjs` or `node --test`, and names only catalog IDs that the same plan or an earlier plan creates. Plan `key_links` and threat mitigations that reference the Phase 7 CLI (for example T-07-02, T-07-46, T-07-48) are rewritten against the delivered runner.
- Suggested route: Use this mapping. `--case camp.<f>.tracer --headless` → `check.cjs --case basic.strict-build` then `dotnet …KingdomZombies.Phase1.Tests.dll --filter-class *Phase07<F>Tests` (plus `check.cjs --case phase07.headless.<f>` once that row exists). `--group camp.<f> --headless` → the same focused class plus the Tier-2 group(s) the plan touched. `--list --required` → `check.cjs --list` and `node --test …/catalog.test.cjs`. `review.prelaunch`/`acceptance.selection`/`acceptance.final`/`--group selected --rendered --selection …` → the documented phase-end procedure (A-07). `--group runner --headless` and `prerequisites.cjs --assert-delivered` → delete.

### A-02: Edge cases are planned as 168 catalog cases instead of Tier-1 unit tests carrying their IDs
- Severity: HIGH
- Affected plans: 07-01, 07-02–07-22, 07-23 (E164), 07-24 (regression wording), `07-COVERAGE.md`, `07-VALIDATION.md`
- Evidence:
  - `07-01:109` "independently declare all tracer and individual E001–E168 case IDs from07-COVERAGE"; `07-02:115` (same line in `07-03:123` … `07-22:118`, list in A-08) "Each EID gets its own required case/assertion and recorded observations"; `07-02:120` (and `07-03:128` … `07-22:123`) "Every owned edge has a separate passing positive-assertion result"; each plan's Artifacts paragraph lists `camp.<f>.E###` case IDs (e.g. `07-02:83`).
  - `07-COVERAGE:157–325` "Required case" column (`camp.time.E001`) and assertion `tests/phase1/CampTimeTests.cs::EdgeE001`; `07-COVERAGE:326` "Every edge selector is `node tools/phase7/check.cjs --case <Required case> --headless`"; `07-COVERAGE:320` and `07-23:25,79,103` assign E164 to `tools/phase7/cases/acceptance.cjs::EdgeE164`, a rendered final case; `07-VALIDATION:101`.
  - Current: `local-testing.md:52`; AC-43 `05-SPEC.md:210`; D-41. `edge-check.cjs:34` matches only methods named `^Phase07_(E\d{3,})_[A-Za-z0-9_]+$`, `:56` lists only `Tier=1` tests, `:42–43` fails `EDGE_TEST_MISSING` for any resolved edge without one. `EdgeE001` names, a Tier-2/3 E164 and per-edge catalog rows would all fail the census. Phase 6 model: `06-VALIDATION.md:84` ("Each E-ID has a uniquely named `Phase06_E###_Description` Tier 1 test method").
- Required property: Each of E001–E168 maps to exactly one Tier-1 xUnit method named `Phase07_E###_<Description>` in a `[Trait("Tier", "1")]` class under `src/godot-game/tests/verification/`, written by the plan that implements the behavior (before the whole-phase review). No edge has a catalog row, case ID, command or evidence file. E164's Tier-1 test lives in an implementation plan; its multi-peer convergence may additionally appear in a headless four-peer scenario row and a two-player rendered row (A-08). `node src/godot-game/tools/game-tests/edge-check.cjs 7` is the census, run once all edges exist (end of implementation and in the phase-end plan), not per plan.
- Suggested route: Replace the 07-COVERAGE edge table columns with `Edge | R/AC resolution | Owner plan/task | Test class | Method` and drop the "Required case" column; per plan, replace "own required case" wording with "the plan's `Phase07_E###_` methods pass in the focused Tier-1 class". Move E164 to 07-21 (coherence and concurrency hardening).

### A-03: Old path prefixes and a repository-root build command throughout
- Severity: HIGH
- Affected plans: all, plus `07-VALIDATION.md`, `07-COVERAGE.md`, `07-PATTERNS.md`
- Evidence: see the path table. Every feature plan's `files_modified` uses `src/core/`, `src/godot-game/camp/` and `tests/phase1/` (e.g. `07-02:8–11`); content edits use `src/godot-game/content/…` (`07-24:8–12`); every `<verification>` says "Reuse strict build verbatim: dotnet build KingdomZombies.slnx …" and "Existing node tools/phase3/check.cjs --case core.authority" (`07-02:146`, `07-03:154`, `07-04:163`, `07-05:154`, `07-06:153`, `07-07:146`, `07-08:147`, `07-09:158`, `07-10:156`, `07-11:146`, `07-12:148`, `07-13:149`, `07-14:148`, `07-15:147`, `07-16:148`, `07-17:147`, `07-18:152`, `07-19:146`, `07-20:147`, `07-21:149`, `07-22:150`; `07-01:138`; `07-23:91`; `07-24:126,153`). Current layout: `repository-layout.md:5–13,38–53`; `src/godot-game/tools/README.md:26,44`; the solution is `src/godot-game/KingdomZombies.slnx` and direct .NET commands run from `src/godot-game` after isolation (`verification.md:38–45`; `cleanup.md:105`).
- Required property: Every path in `files_modified`, `<files>`, `<read_first>`, context blocks, artifacts, key links and commands names the current physical location. New Core code goes under `src/godot-game/core/`, Godot code under `src/godot-game/game/…`, Tier-1 tests under `src/godot-game/tests/verification/`, drivers under `src/godot-game/tests/scenarios/`. Content edits name `src/godot-game/game/content/…`. The strict build is `check.cjs --case basic.strict-build` or the documented `cd src/godot-game` form after `--print-env`. Inherited regressions use shared IDs (`lan-checks.core.authority`) or the relocated legacy runner paths.
- Suggested route: Apply the path table mechanically, then re-verify every claimed existing path with `git ls-files`. Decide between a new `src/godot-game/game/camp/` folder and the delivered `game/foundation/` composition with auditors B/C.

### A-04: No plan registers Phase 7 scenarios in the shared catalog; new code would block phase-end selection
- Severity: HIGH
- Affected plans: 07-01–07-24 (each saves `tools/phase7/scenarios/<feature>.json`), 07-23
- Evidence:
  - Scenario storage is per-feature JSON in the per-phase folder (`07-02:13,37,115` and line 13 of every feature plan); groups `camp.<feature>`, `G7-SOLO`, `G7-LAN` exist only in that CLI (`07-01:82,109`). No Phase 7 artifact mentions `catalog.json`, `game-tests`, `07-SCENARIOS.md`, `impact` or a driver under `src/godot-game/tests/scenarios/` (zero matches).
  - Current: rows, drivers and procedures as described in "Catalog, scenarios, drivers" (`shared-game-tests.md:31–33`; `local-testing.md:54–66`; `catalog.cjs:390–467`). Unknown impact blocks the phase-end run (`catalog.cjs:490–507`; dry evaluation of `src/godot-game/game/camp/CampWindow.cs` → `SELECTION_UNKNOWN_IMPACT`). New required Critical rows need `smoke: true` within the 2-minute budget (`catalog.cjs:436–438`; `local-testing.md:42–44`). "Never silently add a launch per case" (`local-testing.md:66`); one launch per Tier-2 group (D-37). Phase 6 model: `06-13-PLAN.md:7–19` (catalog rows, impact activation, drivers, `06-SCENARIOS.md`), `06-SCENARIOS.md`, `06-VALIDATION.md:190–200`.
  - Same-wave plans would all edit the same shared files: waves 3 (07-04, 07-15), 8 (07-09, 07-14, 07-16), 9 (07-10, 07-17, 07-18) and 10 (07-11, 07-12), while `07-COVERAGE:355` requires disjoint same-wave ownership.
- Required property: Phase 7 scenarios are rows in `src/godot-game/tools/game-tests/catalog.json` with `owner: 7`, requirements, `sourceIds` (A-IDs), importance with consequence rationale, tags, tier, run group and order, setup, production actions, expected results, reset, roles, evidence, `freshProcessReason` where needed, `procedure` = `07-SCENARIOS.md` and `driver` = `src/godot-game/tests/scenarios/phase07-<group>.cjs` (one driver per run group, with `budgetMs` when the group times itself and a driver Node test). `catalog.json` gains a Phase 7 `impact` entry (and `impactsByTag` consumers) covering every new path the phase adds, so `--phase-end` cannot throw `SELECTION_UNKNOWN_IMPACT`. Compatible cases share few run groups (headless solo, headless four-peer LAN, rendered solo, rendered two-player LAN, inspection), not one group per feature. A row is `required` only once its behavior and driver exist. `catalog.json`, each shared driver and `07-SCENARIOS.md` have one writer per wave. Any Critical row is justified against the fixed smoke set and budget. `phaseEnd: true` is set only deliberately, because it selects the row in every later phase-end run (`owner: 7` already selects Phase 7 rows in the Phase 7 run). `check.cjs --list` and `node --test …/catalog.test.cjs` pass after each catalog edit.
- Suggested route: Follow Phase 6: per-feature Tier-1 tests during implementation, then one late "scenarios, catalog and drivers" plan (06-13 analogue) and one "handoff activation and review" plan (06-14 analogue); or let each feature plan append rows only when no same-wave sibling also edits the catalog.

### A-05: The six Phase 4 handoff rendered IDs owned by Phase 7 are never selected
- Severity: HIGH
- Affected plans: 07-23 (selection), 07-05 and 07-18 (natural owners of camp forms/controls), `07-VALIDATION.md`, `07-COVERAGE.md`, ROADMAP Phase 7
- Evidence: `.planning/ROADMAP.md:502` "Include the rendered case IDs assigned to Phase … 7 … in the asset handoff when selecting and verifying this phase"; `04-HANDOFF.md:15` ("Each owner imports its exact IDs and original procedures … into its selection and records results there") and `:21` (Phase 7: "Exercise forms and controls with camp interactions"); `src/godot-game/tools/asset-pipeline/handoff.json` key `"7"` = `UIH.UI-FORMS-CONTROLS.empty|loading|error|partial|overflow|long-text`; procedures `04-SCENARIOS.md:2004–2086`. The catalog holds them as `planned`, owner 7, because `assetRows` activates only owner 6 (`catalog.cjs:251–278`). No Phase 7 artifact contains `UI-FORMS-CONTROLS`, `UIH.` or the handoff (zero matches). Phase 6 model: `06-VALIDATION.md:228–251`, `06-14-PLAN.md`, `src/godot-game/tests/scenarios/phase06-inspection.cjs:6,20–30,514`.
- Required property: The plans activate exactly the six shared IDs `asset-pipeline.UIH.UI-FORMS-CONTROLS.*` as required owner-7 rows run by a driver that executes their original 04-SCENARIOS procedures on the current camp forms and controls (not an unrelated gameplay screen), with measured `budgetMs`. They enter the Phase 7 phase-end selection, their results and images are recorded, and none is duplicated or renamed. `07-VALIDATION.md` gains an exact handoff table (declared ID, shared catalog ID, original group/order, current group). Updated `catalog.test.cjs` assertions cover the activation.
- Suggested route: Generalize the owner-6 branch of `assetRows` into a small owner → group/driver map (owner 7 → `phase07.inspection`, `src/godot-game/tests/scenarios/phase07-inspection.cjs` with key `'7'` recipes), activated in the late scenario plan once 07-05/07-18 provide the forms.

### A-06: 07-01's purpose (predecessor gate plus Phase 7 proof entry) no longer exists
- Severity: HIGH
- Affected plans: 07-01; dependants 07-02 (`depends_on: ["07-01"]`), the "Require the successful07-01 contract/evidence gate" paragraph in `07-02:87`, `07-03:96`, `07-04:104`, `07-05:95`, `07-06:94`, `07-07:88`, `07-08:89`, `07-09:100`, `07-10:98`, `07-11:88`, `07-12:90`, `07-13:91`, `07-14:90`, `07-15:89`, `07-16:90`, `07-17:89`, `07-18:93`, `07-19:88`, `07-20:89`, `07-21:90`, `07-22:90`, `07-24:100`; `07-23:73–74`; `07-VALIDATION.md:5–6,22–26,35–36,87–92`; `07-COVERAGE.md:3,10–13,326,330,334`; ROADMAP `:519–520`
- Evidence: `07-01:24` "Execution stops until actual Phase5 catalog/selection/evidence and Phase6 … delivery and evidence exist"; `07-01:95` "The current planning checkout has movement-only FoundationSession and future Phase5/6 contracts, which are insufficient"; `07-01:96` "do not switch the active Phase04 planning branch"; T2 builds the CLI, required list, bridge and controls (`07-01:105–113`); `07-01:16` claims WORLD-05, ECON-01, NPC-07 and BUILD-03 although it delivers no behavior. Current facts: Phase 5 is complete and verified (`.planning/ROADMAP.md:36,396`; `05-VERIFICATION.md`), Phase 6 is complete and verified on 2026-11-30 and merged as `16163c9` (`.planning/ROADMAP.md:37,419`; `06-VERIFICATION.md` status `passed`); the isolated setup and strict build are documented (`verification.md:38–45`; `setup.md:78–90`); the Phase 7 branch and worktree already exist.
- Required property: No Phase 7 plan creates tooling or proves runner behavior, and none waits on a "delivery gate" for already merged phases. What stays useful is (a) a binding of each proposed Camp/Npc component to the actual delivered Phase 6 APIs and files, and (b) a recorded baseline on the starting revision (`check.cjs --pr` on `c012a6c`, as `06-VALIDATION.md:12` recorded for Phase 6). Either fold (a) into this revision pass, using auditors B/C's findings, so each plan names real paths and signatures, or keep 07-01 as a doc-only Wave-0 plan whose outputs are `07-CONTRACTS.md` (and optionally the `07-SCENARIOS.md` skeleton and edge allocation table) verified by `git ls-files` and `check.cjs --list`. Drop 07-01's behavior requirement IDs unless it delivers behavior. Update every dependent reference, the wave numbering, `07-VALIDATION`'s `wave_0_complete` meaning, `07-COVERAGE`'s 07-01 rows and the ROADMAP plan list.
- Suggested route: Preferred: delete 07-01's tooling task, keep a short doc-only 07-01 ("Bind delivered Phase 6 contracts and record the Phase 7 baseline") so plan numbering and dependency chains stay stable.

### A-07: 07-23 cannot run the delivered phase-end procedure as written
- Severity: HIGH
- Affected plans: 07-23, `07-VALIDATION.md` (lines 81–83, 103–111)
- Evidence:
  - `07-23:9–11` track `07-REVIEW.json`, `07-SELECTION.json`, `07-EXECUTION.json`; `07-23:41–43` "07-REVIEW.json … blocks rendered prelaunch until current"; `07-23:90` "Implement review.prelaunch to fail closed …" and `:92` "Gate rejects a deliberately stale review or missing implementation"; `07-23:105` `--group selected --rendered --selection …07-SELECTION.json`; `07-23:117` `--case acceptance.final --headless`.
  - Current: phase-end procedure `shared-game-tests.md:19–27`; the review gate is built into the runner and requires `revision === HEAD` on a clean tree (`check.cjs:65–72`), so a tracked review JSON can never satisfy it (`.planning/STATE.md:225`); selection is computed by `--phase-end` against `origin/dev` and written by the runner (`check.cjs:111–131`); focused repair is `--failed REPORT` (`check.cjs:76–101`); P1–P4 hub judgments are required when the hub smoke is selected (`shared-game-tests.md:23`); keep the game window in the foreground (`shared-game-tests.md:21`). Phase 6 model: `06-15-PLAN.md:65,70–76`, `06-RENDERED-EVIDENCE.md`.
- Required property: 07-23 (1) obtains an independent whole-phase review against the authorities listed in `docs/workflow/code-review.md:7–15`, recorded in a tracked findings file with P0–P3 severities, and fixes/re-reviews findings before any window; (2) runs `edge-check.cjs 7` and the strict build; (3) after the final planning commit writes the ignored `.local/temp/phase07-review.json` (`revision` = full tested `HEAD`, `reviewer`, `status: clean`, optional `reviewedSource`); (4) fetches `origin/dev` and runs `check.cjs --phase-end --phase 7 --review .local/temp/phase07-review.json` on a clean tree; (5) records P1–P4 if `asset-pipeline.rendered.hub-navigation` is selected; (6) on failures keeps the original report, runs `--failed <report> --review …` plus `--case` for newly affected rows, then the complete reduced selection once on the repaired reviewed commit (an initial clean run is final); (7) records every run in a tracked evidence record. No plan adds a review-gate implementation or negative control (the runner and Phase 5 controls already provide them), and no tracked file is a runner input.
- Suggested route: Rewrite 07-23 as three tasks mirroring 06-14 T2 (review), 06-15 T1 (phase-end run) and 06-15 T2 plus 06-25 (repair cycle, reconciliation, PR readiness); rename outputs to `07-REVIEW.md` and `07-RENDERED-EVIDENCE.md`.

### A-08: Rendered LAN is planned as host plus three guests, contrary to D-49
- Severity: HIGH
- Affected plans: 07-02–07-22 ("Register solo G7-SOLO and four-participant G7-LAN groups": `07-02:115`, `07-03:123`, `07-04:132`, `07-05:123`, `07-06:122`, `07-07:115`, `07-08:116`, `07-09:127`, `07-10:125`, `07-11:115`, `07-12:117`, `07-13:118`, `07-14:117`, `07-15:116`, `07-16:117`, `07-17:116`, `07-18:121`, `07-19:115`, `07-20:116`, `07-21:118`, `07-22:118`), 07-23 (`:28` "actual host-plus-three-guests rendered Windows1280×720/noVM groups", `:54`, `:103` "G7-LAN (host+three real guests)", `:106` "solo and allfour roles actually executed"), `07-VALIDATION.md:82,108`
- Evidence: `docs/workflow/local-testing.md:7`; `06-CONTEXT.md:129–135`; `.planning/REQUIREMENTS.md:358`; `.planning/ROADMAP.md:672`; planned four-player rows are generated as owner 11 (`catalog.cjs:196–249`; `catalog.test.cjs:83–106`). Locked 07-SPEC R25/AC-47 ask for "honest solo/four-player evidence" and "one-to-four-participant scenarios"; D-49 keeps headless four-peer proofs in their phase, so the locked text needs no change.
- Required property: Rendered LAN groups on the development PC use a host and one guest (window slots per `local-testing.md:16`). A case whose intent needs three or more participants, or a four-player rendered form, is a planned owner-11 row `<id>.four-player` with no Phase 7 credit. Four-participant concurrency for AC-47, R25 and E164 is proven by Tier-1 tests plus headless (no-window) four-peer scenario rows.
- Suggested route: Mirror `phase06.lan` / `phase06.lan.four-player` and `phase06.headless.lan-privacy` (`06-SCENARIOS.md:20,36–40`).

### A-09: Workspace cleanup, free-space checks and worktree removal are absent
- Severity: HIGH
- Affected plans: all (no Phase 7 artifact mentions `cleanup`, `workspace-cleanup`, free space or worktree removal; zero matches)
- Evidence: `AGENTS.md` ("Before finishing any task, follow the workspace cleanup rules"); `docs/workflow/gsd.md:21` ("At the end of each plan … apply the workspace cleanup rules"); `docs/workflow/cleanup.md:13–56` (minimums, `--path` deletion after each plan/wave/repair iteration, never `--apply` without `--path` during a task), `:58–70` (record evidence before deleting), `:92–101` (worktree removal), `:105` (processes and user PATH); `ai-collaboration.md:18–21`; `local-testing.md:18,70`. Phase 6 Run 3 dropped the D: drive to 2,283 MiB free (`06-RENDERED-EVIDENCE.md:823`); open deferred item on `.local/temp/build-*` (`deferred-items.md:38–42`).
- Required property: Every plan's verification/output states: check free space with `node src/godot-game/tools/workspace-cleanup.cjs` before heavy steps (Tier-2 groups, `--phase-end`, repair runs, rule-suite or asset runs); after each plan, wave or repair iteration first record results and reproduction steps, then delete only the bulky payload of superseded runs with `workspace-cleanup.cjs --apply --path <entry>` (including finished `.local/temp/build-*` fixture copies after rule-suite runs, never during one); keep reports until task end. 07-23 additionally performs task-end cleanup after push, stops owned processes and build servers, checks the user `PATH`, and removes the worktree (or names it in the continuation record if the task pauses).
- Suggested route: Add one standard "Cleanup" paragraph to each plan's `<verification>`, and a cleanup step to 07-23 T3 citing `cleanup.md` sections.

### A-10: Per-task and per-plan test cadence does not match the three tiers
- Severity: MEDIUM
- Affected plans: 07-01–07-22 and 07-24 (`<verification>` lines listed in A-03), `07-VALIDATION.md:27`, `07-RESEARCH.md:491–497` ("Sampling Rate")
- Evidence: "Run affected pure/headless production checks only … Root impact selection includes shared inventory,combat,control,snapshot and transitive consumers" (`07-02:146` and the A-03 list); `07-01:110` "targeting under60 seconds per focused shard"; `07-RESEARCH.md:493–495`: "During each implementation task: strict build plus the affected pure/headless family and its shared inventory/combat/snapshot/authority regressions" and "At a dependency wave: run complete affected non-window groups". Current: `local-testing.md:13`; D-37 (`05-CONTEXT.md:118`); D-42 (`:123`); measured costs of non-window regressions in Phase 6 Run 3: `asset-pipeline.headless` 6,620 s, `verification.rules` 4,153 s, `gameplay-checks.headless` 1,033 s (`06-RENDERED-EVIDENCE.md:838–857`); budgets `local-testing.md:42`.
- Required property: Per task: strict build plus that task's Tier-1 tests (focused class, or `--tier 1`). Per plan: only the Tier-2 groups the plan touched, for example `phase06.headless` when it changes delivered Phase 6 behavior and its own `phase07.headless` rows once they exist, plus `node --test` for any driver/catalog change. Affected regressions, rule-suite groups and rendered groups run only in the phase-end selection. Budgets come from the Phase 5 measurements, not a new 60-second target.
- Suggested route: Replace the shared `<verification>` paragraph with a three-line cadence statement and the concrete commands from the tooling table.

### A-11: Evidence model over-specifies hashes and per-case evidence and assumes reuse
- Severity: MEDIUM
- Affected plans: 07-02–07-22 (acceptance "Every owned edge has a separate passing positive-assertion result … recorded observations", lines listed in A-02), 07-23, 07-24 (T-07-48), `07-VALIDATION.md:111`, `07-COVERAGE.md:153`
- Evidence: `07-23:79` "exact per-file hashes"; `07-23:37` "per-case evidence"; `07-23:102` "any explicitly eligible reused non-rendered evidence"; `07-23:116` "Report executed-now,reused,missing/invalidated,not-selected"; `07-VALIDATION.md:111` same; `07-24` T-07-48 "preserve fresh per-case source/input/peer identity". Current: `local-testing.md:70–74`; D-43 (`05-CONTEXT.md:124`); D-36 (`:117`); `ai-collaboration.md:67`; `verification.md:15,55`; `cleanup.md:58–70`.
- Required property: Evidence is the tested commit, the run report and its logs, observations and images. Every selected case executes afresh; no "reused" category exists before Phase 11. No per-file hash, receipt or input-identity binding is planned for evidence. Edge results are the Tier-1 report and the census, with no per-edge evidence. Each run is recorded, before cleanup, in a tracked record (invocation, revision, review record, base, command, environment, timing, selection and omissions by owner, groups, case outcomes, image identities, findings, disk), appended and never rewritten.
- Suggested route: Use `06-RENDERED-EVIDENCE.md` as the template; drop `07-SELECTION.json`/`07-EXECUTION.json` or define them as copies of runner output that nothing reads.

### A-12: The binding derivation chain and its phase-end consequences are not planned
- Severity: MEDIUM
- Affected plans: every plan that changes game C#, content, `fields.md`, `catalog.json` or drivers (all feature plans; especially 07-21, 07-22, 07-24), and 07-23
- Evidence: `src/godot-game/tools/README.md:48` ("Run their --check mode after any change to a hashed file … ac-08 last … commit the edited code first, then write and commit the bindings alone"); `06-24-SUMMARY.md:217–222` (order: `current-replay.cjs --write`; `asset-bindings.cjs --write` with identity pins and `text-data.cjs --author-documentation` when content or `FoundationRoot.cs` changes; `ac08-bindings.cjs --write` last). Verified: `pack-index.json` hashes every content file the plans edit (`config/jobs.json`, `time.json`, `structures.json`, `text/en.json`, `text/expanded.json`, `schema/fields-economy.json`, `schema/fields-world.json`, `fields.md`, `ui/camp-panels.json`, `foundation/FoundationRoot.cs`); `ac-08.complete` hashes `catalog.json` and the scenario drivers. Consequences at phase end: `docs/code/` changes select `verification.rules/engine/register` (`catalog.cjs:63–81`); `pack-index.json`/`delivery.json` changes reselect nine known failing rows (`06-RENDERED-EVIDENCE.md:407–420`; still `required`, owner 4). D-43 waives hash bindings for evidence only; these repository bindings stay enforced.
- Required property: Plans that change hashed sources state the derivation commands, in order, as separate commits after the code commit, with the three `--check` modes as verification. 07-23 pre-declares, before the phase-end run, the known pre-existing failures (`asset-pipeline.runner.prelaunch-source`; `audio.feasibility`, `media.conversion`, `media.scale`, `bodies.b-wide`, `bodies.complete-fit`, `buildings.defense-state`, `export.profile`, `export.layout`) with their D-43/D-46 Phase 11 basis and no pass credit, and budgets for the rule-suite groups that the `docs/code/` change will select. Because the runner exits 1 whenever any of these rows is selected, the phase-end `fails_when` cannot be "nonzero exit" alone: it names these rows as the only tolerated failures and fails on any other failed or blocked row.
- Suggested route: Add a "Bindings" step to each affected plan's last task and a "Known pre-existing failures" table to 07-VALIDATION and 07-23, citing the Phase 6 scope decisions (`06-RENDERED-EVIDENCE.md:407–420`); if a creator decision is preferred to an orchestrator scope decision, ask for it before the first phase-end run.

### A-13: Disposition of the twelve owner-7 release-acceptance rows is unstated
- Severity: MEDIUM
- Affected plans: 07-01 (`:109` "with original A-ID ownership"), 07-02–07-22 ("original A-ID mapping" in each scenario action), 07-23 (`:102` "Validate all original A-ID mappings"), `07-COVERAGE.md:372`
- Evidence: computed owner rule `catalog.cjs:303–321` makes A-06, A-10, A-11, A-12, A-13, A-15, A-18, A-19, A-20, A-21, A-25 and A-29 Phase 7-owned `planned` procedures; `catalog.test.cjs:71–78` pins A-06 and A-25 as owner 7, planned; D-50 (`06-CONTEXT.md:139`) carried Phase 6's equivalent rows to Phase 10 (`.planning/ROADMAP.md:647`); locked boundaries `07-SPEC.md:322–335`.
- Required property: Phase 7 scenario rows reference A-IDs through `sourceIds` only. The twelve `release.acceptance` rows stay `planned` with no Phase 7 credit and appear as Phase 7-owned pending procedures in the phase-end omissions. The plans state that disposition explicitly, citing D-50 as precedent, and note that a creator confirmation is needed because D-50 names only Phase 6's four rows.
- Suggested route: One sentence in 07-VALIDATION's ownership section and in 07-23's reconciliation task.

### A-14: PR lifecycle omits the hosted basic checks and the reproduction section
- Severity: MEDIUM
- Affected plans: 07-01 (`:96`), the binding paragraphs of 07-02–07-22 (lines listed in A-06), 07-23 (`:30,116,144`)
- Evidence: plans treat all "hosted Windows/Linux" evidence as external (`07-23:30`, `:116`, `:144`; `07-VALIDATION.md:113`) and never run `--pr`; `07-01:96` "do not switch the active Phase04 planning branch" and every binding paragraph says "this planning branch is not implementation authorization". Current: `.github/workflows/basic-checks.yml:3–5,18,61`; `verification.md:11`; `local-testing.md:76`; D-38; `ai-collaboration.md:7–14,21`; `cleanup.md:68`; Phase 6 model `06-15-PLAN.md:70–76` ("Reconcile … hosted basic jobs and same-draft readiness").
- Required property: Implementation continues on the existing `feature/07-camp-economy-and-development` branch; the draft PR to `dev` opens at the first implementation push and its description stays current (scope, completed and pending verification, branch, worktree path). The final plan records local `check.cjs --pr` and the hosted `Basic game checks (windows-2025)` and `(ubuntu-24.04)` outcomes separately and requires both before marking the same PR ready. Full hosted rendered, LAN and coverage runs are named as Phase 11 (TEST-12) work. The PR description has a **How to reproduce** section.
- Suggested route: Replace the stale branch sentence in every binding paragraph with a pointer to `ai-collaboration.md#phase-branches-and-pull-requests`; add the hosted-check reconciliation to 07-23 T3.

### A-15: Human listening checks in an autonomous plan; listening verdicts belong to Phase 9
- Severity: MEDIUM
- Affected plans: 07-23 (`:16` `autonomous: true`; `:103` "actual playback/listening observations"; `:105` and `:117` `<human-check>` "listen to actual committed sounds"), `07-VALIDATION.md:115–122`
- Evidence: the Phase 4 closure exception assigns the 95 named listening verdicts (88 samples, 5 loops, D-31/D-32 mixes) to Phase 9 (`04-CLOSURE-EXCEPTION.md:44`; `.planning/ROADMAP.md:616`); image review is the agent's structured notes plus P1–P4 for the hub (`shared-game-tests.md:23`; D-20/D-21 `05-CONTEXT.md:89–90`). Locked AC-41 needs produced sounds used and no replay of one-shot effects, which is objectively observable.
- Required property: AC-41 sound obligations are proven by AI-executable observations (the produced resource is played once for the committed event and not replayed after publication or restore). Phase 7 claims no subjective listening verdict; those stay with Phase 9. If a creator listening or visual verdict is still wanted, the plan is marked non-autonomous with an explicit checkpoint.
- Suggested route: Replace the `<human-check>` blocks with scenario evidence requirements, and keep agent image notes per scenario as Phase 6 did.

### A-16: 07-VALIDATION and 07-COVERAGE need regeneration around the current model
- Severity: MEDIUM
- Affected plans: `07-VALIDATION.md`, `07-COVERAGE.md`
- Evidence: `07-VALIDATION.md:5–6` flags tied to Wave 0; `:14–27` infrastructure table built on the Phase 7 CLI; `:33–83` per-task map (the Nyquist sampling) of nonexistent commands; `:87–97` Wave-0 producers; `:99–101` per-edge commands; `:103–113` selection with four-participant groups and reuse; `:124` "UI-SPEC is absent" (an untracked draft `07-UI-SPEC.md` appeared in this worktree on 2026-11-30 19:26 from another session). `07-COVERAGE.md:3,151–326,353,372`. Neither names Phase 11, TEST-11 or TEST-12 (zero matches) although four-player rendered LAN, full hosted runs, measured coverage, evidence reuse and the 17 other Phase 4 rendered cases are Phase 11's. No artifact claims measured coverage (compliant). Phase 6 model: `06-VALIDATION.md:12,16–18,57–84,126–170,190–200,228–255`.
- Required property: 07-VALIDATION records the planning baseline (revision and baseline `--pr` run); its per-task map uses only delivered commands and the A-10 cadence; it has sections for unit-edge ownership (`Phase07_E###_` ranges per plan), the locked AC crosswalk to headless/rendered rows, scenario groups and the active row contract, the exact Phase 4 handoff table (A-05), known pre-existing failures (A-12), and later owners including Phase 9 (listening), Phase 10 (release rows, A-13), Phase 11 (TEST-11/TEST-12 items, four-player rendered) and Phase 12 (INV-14). `nyquist_compliant` and `wave_0_complete` stay false until audited, with `wave_0` redefined or removed per A-06. 07-COVERAGE's edge table follows A-02 and its witness column describes Tier-1 assertions, not case runs.
- Suggested route: Regenerate both from the revised plans using 06-VALIDATION's section order.

### A-17: 07-PATTERNS points executors at superseded analogs
- Severity: MEDIUM
- Affected plans: `07-PATTERNS.md`; every feature plan's action ("Apply 07-PATTERNS exact analogs … case registration follows tools/phase3/catalog.cjs independent discovery, rebound to delivered Phase5 tooling", e.g. `07-02:97`)
- Evidence: `07-PATTERNS.md:13` "do not assume a `--phase 7` switch" (`--phase-end --phase 7` exists, `check.cjs:14–15`); `:15` "The active Phase 4 checkout contains unrelated work"; `:21–45` old paths; `:221` pure-proof analog `tests/phase1/FoundationMovementTests.cs`; `:230` `tests/phase1/…csproj`, `tools/phase1/projects.json`; `:232` "Catalog analog: `tools/phase3/catalog.cjs`".
- Required property: Test, scenario and catalog analogs point at the delivered Phase 6 pattern: `src/godot-game/tests/verification/Phase06*Tests.cs` (Tier-1 trait, `Phase06_E###_` naming), `src/godot-game/tests/scenarios/phase06-{headless,solo,lan,inspection}.cjs` and `phase06-drivers.test.cjs`, the `phase06.*` rows and `impact.phase06` in `catalog.json`, and `06-SCENARIOS.md`. All paths use current locations; stale branch and `--phase` statements are removed.
- Suggested route: Rewrite the "Tests, scenarios and catalog integration" section and the file classification rows; production-code analogs are for auditors B/C.

### A-18: ROADMAP Phase 7 section defects
- Severity: LOW
- Affected plans: ROADMAP Phase 7 section (and related roadmap lines); `.planning/STATE.md`
- Evidence: `.planning/ROADMAP.md:502` garbled "Include the rendered case IDs assigned to Phase ### Phase 7: Camp economy and development in the asset handoff" (same defect at `:194` Phase 4, `:595` Phase 8, `:618` Phase 9; Phases 5 and 6 were fixed at `:373,405`); `:519–520` "Wave 0 — prerequisite contracts and proof entry / 07-01-PLAN.md — Verify predecessor contracts and produce Phase7 proof entry"; `:516` "24 plans" versus progress row `:729` "0/TBD"; `:14` "The Phase 7 plans predate this amendment and need a revision pass"; roadmap-wide stale rows that a Phase 7 executor reads: `:56` (phase-end testing "on that OS and a local VM running the other OS", superseded by `local-testing.md:3,76`) and `:706` (Phase 6 "Pending"). `STATE.md:36–39` says Phase 7 is not planned while `:115` records the 24 plans.
- Required property: Line 502 reads "Include the rendered case IDs assigned to Phase 7 in the asset handoff (`UIH.UI-FORMS-CONTROLS.empty`, `.loading`, `.error`, `.partial`, `.overflow`, `.long-text`) when selecting and verifying this phase." The plan list, wave labels and plan count match the revised plans; the amendment sentence about the pending revision is updated once the revision lands; STATE's Phase 7 position names "plans revised, execution next" (or the real state).
- Suggested route: Fix the Phase 8 and Phase 9 lines the same way in the same edit; leave the roadmap-wide VM row to a separate quick task if it is out of the revision's scope.

### A-19: Requirement lists are consistent; one infrastructure plan claims behavior IDs
- Severity: LOW
- Affected plans: 07-01, 07-23
- Evidence: the plans' `requirements` union is exactly the 22 Phase 7 IDs, with no foreign IDs (WORLD-05 in 01/03/13/21–24 … BUILD-08 in 20/22–24). The Phase 7 requirement statements (`.planning/REQUIREMENTS.md:147,155–159,165–172,178–185`) last changed in `1a14684`, the commit that added the plans, so no statement drift exists. Changes since: TEST-12 added for Phase 11 (`:80`), Phase 6 IDs including INV-10 complete (`:108,527`), INV-14 stays Phase 12 (`:112,424`), verification lifecycle amendments (`:357–358`). No plan claims TEST-11, TEST-12 or INV-14 and none plans filtering (compliant with locked AC-40). `07-01:16` lists WORLD-05, ECON-01, NPC-07 and BUILD-03 for a plan that delivers no behavior.
- Required property: 07-01's `requirements` is empty or lists only IDs whose behavior it delivers; 07-23 may keep all 22 as the acceptance plan. The lifecycle amendments of `REQUIREMENTS.md:357–358` are reflected through A-02, A-08, A-10 and A-11.
- Suggested route: Edit the 07-01 frontmatter as part of A-06.

### A-20: Plan check and research carry stale verdicts and sampling
- Severity: LOW
- Affected plans: `07-PLAN-CHECK.md`, `07-RESEARCH.md` (cited in every plan's context block)
- Evidence: `07-PLAN-CHECK.md:3–9` "VERIFICATION PASSED … 0 blockers" (2026-11-18) and "implementation must still stop at 07-01"; `07-RESEARCH.md:388–505` ("Validation Architecture" and "Sampling Rate": "P7-G0 … catalog cases", "P7-G3 reviewed LAN | Host plus three guests", "dependency wave: run complete affected non-window groups") with old commands at `:397–404`, and `:548` "through the Phase7 bridge".
- Required property: After revision a fresh independent plan check replaces `07-PLAN-CHECK.md`. Revised plans do not cite 07-RESEARCH's validation, sampling or command sections as authority; either those sections carry a superseded note pointing to `local-testing.md` and this audit, or the plans' context blocks cite the current documents instead.
- Suggested route: Rerun the GSD plan checker on the revised set; add a two-line superseded banner above 07-RESEARCH's "Validation Architecture" section.


---

## Auditor B Review

### Phase 7 revision audit B: plans 07-01 to 07-12 against delivered Phase 5/6

Audited tree: `feature/07-camp-economy-and-development` at `c012a6c` (identical to `dev`; Phase 5 PR #15 and Phase 6 PR #16 merged; Phase 6 verified `passed` on 2026-11-30). Read-only audit: no build, test or game launch. Paths are repository-relative. "Plan" line numbers refer to `.planning/phases/07-camp-economy-and-development/07-NN-PLAN.md`. Path relocations (`src/core/` → `src/godot-game/core/`, `src/godot-game/foundation/` → `src/godot-game/game/foundation/`, `tests/phase1/` → `src/godot-game/tests/verification/`, `tools/phaseN/` → `src/godot-game/tools/...`) are auditor A's scope and are mentioned here only where the relocated file differs in content or shape.

An untracked `07-UI-SPEC.md` (approval pending, assumptions UA-1 to UA-13 awaiting the creator) appeared in the phase folder during this audit. It already follows several bindings below; it is cited only as a pending reference, not as a decision.

## Delivered predecessor contracts

### Authority, clock and commands

- **Single writer.** `FoundationSession` (`src/godot-game/core/FoundationSession.cs`, 1061 lines, public and allow-listed in `docs/code/visibility-exemptions.json:40-44`) is the production authority for solo and host. Every mutation runs under `_gate` (:703). The immutable root is the nested `FoundationSession.RunPublication` (:1034-1060: `Snapshot`, `World`, `ElapsedMilliseconds`, `Definitions`, `Population`, `Inventory`, `Combat`, `Loot`, `Succession`). It is replaced only through `TryPublish` (:958-993), `PublishInventory` (:995-1015) and `Step`/`FinishStep` (:260-280, :848-877). Each publish re-runs `RunDeathAndLoot.Reconcile`, the safe-rest refresh and `RunSuccession.Settle`, so a newly available survivor serves queued Respawn requests automatically (:967-986). The class doc comment still reads "sole intent and elapsed movement authority" (:12).
- **Clock.** `Step(long elapsedMilliseconds)` (:260) treats a tick as the interval (previous, current], with checked arithmetic, and is called from `FoundationCoordinator.Update` (`src/godot-game/game/foundation/FoundationCoordinator.cs:86-127`, :110). There is no day/night and no splitting at phase boundaries. A DEBUG headless time skip exists: `FixtureAction("fixture-step", {Elapsed})`, at most 180000 ms per call (`FoundationCoordinator.cs:225-241`).
- **Commands.** One generic path. `FoundationCoordinator.SubmitRunAction(kind, JsonElement)` (`FoundationCoordinator.RunWire.cs:19-59`) dispatches locally, or sends a guest envelope to `ReceiveRunAction` (:236-283, per-peer sequence/replay fence) and `DispatchPeerAction` (:285-298). Both reach `FoundationSession.DispatchRunAction(identity, (survivor, epoch, sequence), kind, request)` (:104-125). It returns `AccessLost` for a stale or absent living lease, which also blocks spectators. `RunProjections.Dispatch` (`src/godot-game/core/RunProjections.cs:141-173`) handles `move`, `attack`, `food`, DEBUG `proof-lethal`/`fixture-attack` and item actions, all as strict JSON. Respawn uses `DispatchRunRespawns`/`RequestRespawns` (:128-144, :452-475).
- **Receipts.** Per-category private journals (`_intents`, `_foodRequests`, `_attackRequests`, `_respawnReceipts`, item receipts; :704-710) are captured into and installed from `RunSnapshotDocument` receipt arrays by hand (:716-770).
- **Snapshot.** `RunSnapshotDocument` is a closed, required-member, versioned document (`RunSnapshotDocument.cs:4-21`; `Version = 1`, `RunSnapshotCodec.cs:84`; `UnmappedMemberHandling.Disallow`, :85-90). Validation is `ValidateRun` (:108-119). `ValidSurvivor` checks position ±59000, role ID, a `SprintFence` within the control generations (:169-188, :185-186) and a `MovementPose` of `walk`/`faster`/`idle` (:190-199). `CaptureRunSnapshot()`/`TryRestoreRunSnapshot()` are internal (`FoundationSession.cs:407-444`) and used only by tests (`Phase06SnapshotTests.cs`). There is no production save, load or late join (Phase 9), and guests never receive this document.
- **Publication.** `ReadRunPublic()` → `RunProjections.Public` (`RunProjections.cs:31-78`: `Elapsed`, `OriginX`, `Ground`, `CampLeft`/`CampRight`, `Actors`, `Corpses`, `Defenses`, `Loot`, `Arrows`) is sent as `world-part` frames by `FoundationPublicWorld` (2048 parts, 262144 rows; `FoundationPublicWorld.cs:14-15, 83`). `ReadRunViews()` → `RunProjections.Private` (:80-139; scopes `status`, `nearby`, `own`, `external`, `own.N`, `external.N`) is sent as `view-part` frames (≤256 parts, ≤4096 rows; `FoundationProtocol.cs:17-21`). The protocol is version 2 (:18). Every wire shape is an exact whitelist: actions `KnownAction` (:295-300), scopes and bodies (:302-343), HUD (:426-440), world body/header/rows (:42-61, :538-575) and the exact-name `Shape` (:652-665). No client presenter draws `Defenses`.
- **Public Core surface.** Core types are internal. `InternalsVisibleTo` names only the test assembly (`src/godot-game/core/KingdomZombies.Core.csproj:15`), and public types are allow-listed and checked (`ArchitectureRuleTests.cs:46`). Godot code uses only FoundationSession's public framework-value members (06-02-SUMMARY: "The R-34 public boundary uses the approved FoundationSession type and framework values").

### Population, items and combat

- `RunPopulation` (`RunPopulation.cs`) creates `survivor-01`…`survivor-08` once (:26-37). `Survivor` holds the remembered `Role` (initial `unassigned`, :168; `RunDefinitions.cs:359-362`), the personal `FoodAvailableAt` (:174) and a `Hostile` flag (:181-182). Hostile fixtures are population entries (`FoundationSession.TryAddHostile`, :517-541). `Add` (:125-129), `Candidates()` for succession (:131-136), leases with generations, and `Release` on guest departure (involuntary return) complete the type.
- Items form one ownership graph with pure, survivor-ID-based operations: `RunItemTransfer.Move/Drop/Split/Merge/RemoveOne/CheckPlacement` (`RunItemTransfer.cs:25-150`), `RunStash.Deposit` (stack-first, adds pages) and `WithdrawToCarried(survivorId)` (`RunStash.cs:33-80`), `RunQuickReferences.SpendCarriedFood` and `RunLocomotion.Load(inventory, definitions, survivorId)`. The commit seam is `TryEditInventory(edit, out change, drop)` (`FoundationSession.cs:679-701`), which commits inventory only; population plus inventory commits use the private `PublishInventory`.
- Food: `RunFood.Prepare(current, survivor, …)` (`RunFood.cs:8-46`) sets `FoodAvailableAt` from `Vitals.FoodCooldown`, which is `survivors.json` `foodCooldownSeconds: 2` (:21). The controlled entry is `ConsumeFood` (`FoundationSession.cs:584-628`).
- Combat: `Attack(controller…)`, plus `AttackUncontrolled(survivorId, sequence, aim)` for NPCs and hostiles (:477-504). Melee targets opposing-faction survivors only (`RunCombat.cs:213`). Arrows damage only `Completed && Living` defenses (`RunProjectiles.cs:161-201`). Arrow refill is manual only (06-06-SUMMARY).
- Death, loot and succession: `RunDeathAndLoot`; `RunSuccession` serves waiting requests FIFO by time, then slot, picks randomly among eligible candidates with `ReplayRandom`, and settles on every publish.

### World, safety and access

- `RunWorld` (`RunWorld.cs`) has a `MainBuilding` point (:33) and the stash anchor `foundation.stash` (:15, :44-46). Ranges are refuge 12, danger 12, local 3 and stash/main building 4 u, from `survivors.json` and `inventory.json` (`RunDefinitions.cs:42-43, 181-192`). `Defense(id, contact, completed, living, isWall, health = 100)` (:249-267). `Borders()` returns the outermost completed living wall per side, else the refuge (:199-223), published as `CampLeft`/`CampRight`. `Safety(actor)` (:78-83) and `SafeGroundRest` (:85-101) use stationary `Hostiles` with an inclusive Euclidean range (`RunWorldGeometry.cs:10-16`). `Reachable` is a 3 or 4 u range plus a closed blocker-segment test (:103-122); blockers affect access, melee and arrows only (`RunCombat.cs:222`, `RunProjectiles.cs:150`).
- The production world `RunWorld.Foundation` has no defenses, blockers or hostiles (:44-46). Walls, hostiles and blockers exist only in DEBUG `RunWorld.Observed` (:48-57) and `RunCombatFixture` modes `field`/`bow`/`life`/`far`/`wire` (`RunCombatFixture.cs:1, 22-100`). Fixture hostiles are stationary and attack only on the DEBUG `fixture-attack` trigger.
- Actor travel is clamped to ±59000 subunits (±59 u): `RunLocomotion.cs:119, 190, 236-237`, with validators at `FoundationSnapshot.cs:68`, `RunSnapshotCodec.cs:173` and `FoundationSession.cs:522`. Only leased survivors receive movement intents (`FoundationSession.cs:907-939`). Movement has no blocker collision.

### Configuration

- `RunDefinitions.Load` reads exactly six documents (`RunDefinitions.cs:51-52, 73-94`): DT-06 inventory, DT-03 survivors, DT-04 items, DT-01 run, DT-05 combat, and only the `food` rows of DT-08 (:289-306). Each is limited to 64 KiB (:18), and durations to 600 s (:15). They are embedded for tests (`KingdomZombies.Core.csproj:16-17`), read natively through `FoundationSession.RequiredRunResources` (`FoundationRoot.cs:272`) and copied by `BuildFixture.cs:38`.
- Not consumed: DT-02 time, DT-07 jobs, DT-09 map-sites, DT-10 structures, DT-11 towers, and DT-08 consumption, plants and wildlife.

### Godot composition and input

- `FoundationRoot : Control` is the only production node script (`FoundationRoot.cs:13`); presenters are plain classes that compose controls in guarded methods. There is one workspace slot, `WorkspaceInput = _inventory` (`FoundationRoot.cs:20-32, 220`).
- Input contract: `FoundationInput.IWorkspace { CapturesWorld; Handle(Interact | Inventory | Escape) }` (`FoundationInput.cs:101-112`), gating through `WorldAllowed(alive, focused, popup, panel, guiFocused)` (:16-19) and `SetContext` (:60-67). E, I, Escape and 1–4 are routed in `FoundationWorldInput.cs:109-110, 147-166, 218-245`. E opens the Phase 6 nearby selector, where the stash is one target among NPCs, corpses and piles (`FoundationInventoryWorkspace.cs:15-40`).
- Workspace view state (open, external, bag windows, session positions) lives in the engine-free `FoundationInventoryInteraction` (`FoundationInventoryInteraction.cs:14-38, 113-118, 420`), linked into the test project (`KingdomZombies.Phase1.Tests.csproj:27-28`). Workspace bounds are hard-coded (`FoundationInventoryWorkspace.Layout.cs:36`). The theme is `InspectionTheme.tres` through `FoundationInventoryArt` (:31). The world scene draws the main building as a placeholder polygon (`FoundationWorld.tscn:21-33`).
- Engine calls are allowed only in exact registered `file|type|method` tuples that open with a captured `MainThreadGateway.RequireThread()` guard (`src/godot-game/tests/verification/EngineAccessPolicy.cs:127, 895-951`), enforced by `EngineBoundaryTests.cs:37` and `TypeBoundaryScanner.cs:22`. The asset evidence derivation fails closed for presenters outside `game/inspection/` and `game/foundation/` (`src/godot-game/tools/asset-pipeline/evidence.cjs:765-794`), and the required case `asset-pipeline.acceptance.artifacts-source` runs it (`cases/runner.cjs:1141, 1204-1208`).

### Test and driver seams (detail is auditor A's scope)

- Unit analogs are the `Phase06*Tests.cs` files, which use `FoundationSession.CreateFromResources(…, read: manifest)` and `CaptureRunSnapshot` (for example `Phase06SnapshotTests.cs:24-72`, `Phase06PopulationTests.cs:50`).
- The native headless driver runs catalog rows `phase06.headless.*` with `src/godot-game/tests/scenarios/phase06-headless.cjs`. DEBUG automation reads `fixture.request` for the fixture mode and `input.request` for actions (`click-world`, `fixture-attack`, `fixture-step`, `phase06-action` with a kind whitelist, `phase06-workspace`) when `PHASE3_NONCE == KZ_PHASE06_OWNED` (`FoundationAutomation.cs:19-58, 151-194`). The shared runner is `src/godot-game/tools/game-tests/check.cjs` with 322 catalog rows.
- Changes to hashed sources require `ac08-bindings.cjs --check` and a separate `--write` rebind commit (`src/godot-game/tools/README.md:48`).

### Phase 6 decisions and deferrals relevant here

- **D-49** (`06-CONTEXT.md:129-135`; `docs/workflow/local-testing.md:7`): rendered LAN on the development PC runs a host and one guest; four-player rendered forms are Phase 11 `<id>.four-player` variants; headless LAN keeps four peers; only the focused window applies world movement. The root cause of the burst delivery is deferred to Phase 11.
- **D-50** (`06-CONTEXT.md:139`): the derived-owner `release.acceptance` rows are auditor A's scope.
- **D-46** (`06-CONTEXT.md:122`, HUD load display): honored; no drift found.
- **Deferrals** (`06-CONTEXT.md:40-49`): zombies, waves and portals go to Phase 8; cross-archetype automatic arrow refill and fallback (COMBAT-04) go to Phase 8; the full map and day/night go to later world/campaign phases; saves, load and late join go to Phase 9; filtering goes to Phase 12.

## Findings

### B-01: FoundationSession is the delivered single writer, not a movement-only analog

- Severity: HIGH
- Affected plans: 07-01, 07-02, 07-03, 07-04, 07-05, 07-06, 07-07, 07-08, 07-09, 07-10, 07-11, 07-12
- Evidence:
  - Plans: 07-01:95 "The current planning checkout has movement-only FoundationSession and future Phase5/6 contracts, which are insufficient."; 07-01:24 "Execution stops until actual Phase5 … and Phase6 … delivery and evidence exist."; every "Binding and execution conditions" paragraph (for example 07-02:87) "never substitute FoundationSession movement or inspection fixtures"; 07-02:97 and 07-04:114 cite FoundationSession only as a pattern ("follows src/core/FoundationSession.cs …").
  - Code: `FoundationSession.cs` owns `RunPublication` (:1034-1060), `_gate` (:703), `DispatchRunAction` (:104-125), `Step` (:260-280) and `TryPublish` (:958-993). 06-02-SUMMARY: "FoundationSession commits the persistent RunPopulation, RunInventory, and validated RunDefinitions…". Phase 6 is verified `passed` (06-VERIFICATION.md).
- Required property: the revised plans name `FoundationSession` and `FoundationSession.RunPublication` as the one production writer every camp feature extends: same lock, same publish paths, with `RunSuccession.Settle` and `RunDeathAndLoot.Reconcile` running on each publish. Drop the prohibition on "substituting FoundationSession" and keep only the inspection-sample prohibition. 07-01-T1 becomes a binding check against the named delivered contracts instead of a "stop if absent" gate, and its stop rule must not fire on capabilities Phase 7 itself must build (B-02, B-09).
- Suggested route: replace the shared paragraph in all twelve plans with a binding table taken from "Delivered predecessor contracts", and write it into 07-CONTRACTS during the revision rather than at execution.

### B-02: There is no extension contract for the root or snapshot; camp state requires owned edits to predecessor files

- Severity: HIGH
- Affected plans: 07-01 to 07-12
- Evidence:
  - Every tracer contains the sentence "Add <X>State to the delivered coherent feature state and strict codec through the verified extension contract" (07-02:99, 07-03:107, 07-04:116, 07-05:107, 07-06:106, 07-07:99, 07-08:100, 07-09:111, 07-10:109, 07-11:99, 07-12:101).
  - 07-02:83 "All six feature paths in files_modified are declared new candidate files". No plan from 07-01 to 07-24 lists an existing source file in `files_modified`.
  - 07-01:95 "Record … extension registrations … Missing extension information is an execution blocker". With no registry, this rule halts the phase.
  - Code: `RunPublication` has a fixed nine-member constructor called at `FoundationSession.cs:373, 874, 983` and `RunSnapshotCodec.cs:51`. `RunSnapshotDocument` is a closed required-member schema (`RunSnapshotDocument.cs:4-21`), version 1, with unmapped members disallowed (`RunSnapshotCodec.cs:84-90`) and `ValidateRun` at :108-119. Receipt journals are captured and installed by hand (`FoundationSession.cs:704-770`).
- Required property: each task lists the exact predecessor files it edits to add state: at least `FoundationSession.cs` (the `RunPublication` member and every construction and publish path), `RunSnapshotDocument.cs` and `RunSnapshotCodec.cs` (capture, decode, validation), plus the receipt-journal capture and install for any new command receipt. One plan owns the snapshot version policy. 07-01 must not treat the absence of a registry as a blocker.
- Suggested route: one early scaffolding plan (or an expanded 07-02) adds a single `Camp` sub-root to `RunPublication`, one `Camp` section to `RunSnapshotDocument` and one validation hook. Later plans then edit only Camp-owned files and their own types.

### B-03: Commands and guest publication pass through closed whitelists, and Godot cannot link to internal Core types

- Severity: HIGH
- Affected plans: 07-02 to 07-12
- Evidence:
  - The key links connect Godot adapters directly to Core rule classes, for example 07-02:40-42 "from: src/godot-game/camp/CampTimeAdapter.cs to: src/core/CampTime.cs", and likewise in 07-03 to 07-12.
  - Every tracer accepts on "real host commit, coherent snapshot and actual guest projection" (for example 07-04:121). 07-02:98 "Wire … through CampTime and the delivered immutable root/codec to the actual world/HUD".
  - Code:
    - Visibility: Core internals are visible only to tests (`KingdomZombies.Core.csproj:15`); public types are allow-listed (`docs/code/visibility-exemptions.json`; `ArchitectureRuleTests.cs:46`).
    - Action whitelists: `FoundationProtocol.KnownAction` (:295-300), the `RunProjections.Dispatch` kinds (`RunProjections.cs:152-167`) and the automation kind whitelist (`FoundationAutomation.cs:190-193`).
    - Exact view shapes: scopes and bodies (`FoundationProtocol.cs:302-343`), HUD (:426-440), world header and rows (:42-61, :538-575) and `Shape` (:652-665).
    - Client side: the public collections list (`FoundationPublicWorld.cs:83`) and the inbox scopes (`FoundationViewInbox.cs:83-124`).
- Required property: camp commands go through `SubmitRunAction` → `DispatchRunAction` → `RunProjections.Dispatch`. Each plan adds its kinds to `FoundationProtocol.KnownAction`, and to the DEBUG automation whitelist if it is driven headlessly. Guest-visible state extends `RunProjections.Public`/`Private`, the `FoundationProtocol` validators, `FoundationPublicWorld` and `FoundationViewInbox`, and these files are listed. Godot adapters read state only through public FoundationSession framework-value members. Any new public Core type needs a `visibility-exemptions.json` entry. The plan states whether `FoundationProtocol.Version` (:18) changes.
- Suggested route: add one public-world collection and one private scope for the camp in the scaffolding plan; feature plans then add fields inside them.

### B-04: New Godot presenter files must pass the delivered engine-access, evidence and binding gates

- Severity: HIGH
- Affected plans: 07-02 to 07-12 (every `src/godot-game/camp/*.cs`)
- Evidence:
  - Plans: 07-05:10 "src/godot-game/camp/CampWindow.cs"; 07-09:10 "src/godot-game/camp/CampSiteView.cs".
  - Engine access: engine calls are legal only in registered tuples that open with a captured `RequireThread()` guard (`EngineAccessPolicy.cs:127, 895-951`). This is enforced by `EngineBoundaryTests.cs:37`, `FoundationPermissionTests.cs:76` and `TypeBoundaryScanner.cs:22`.
  - Evidence derivation: `evidence.cjs:782-790` reads "A presenter in any other file fails closed" for presenters outside `game/inspection/` and `game/foundation/`. The required case `asset-pipeline.acceptance.artifacts-source` runs it (`cases/runner.cjs:1141, 1204-1208`).
  - Composition: production presenters are plain classes, and `FoundationRoot.cs:13` is the only production node script.
  - Tests and bindings: engine-free models must be linked into `KingdomZombies.Phase1.Tests.csproj:10-49`. Hashed-source edits need the ac-08 `--check`/`--write` cycle (`src/godot-game/tools/README.md:48`).
- Required property: each plan with a Godot file states:
  - its folder and namespace;
  - its `EngineAccessPolicy` tuples;
  - how the `guardedHostTuples` partition accepts it, either by placing presenters under `src/godot-game/game/foundation/` or by explicitly owning the `evidence.cjs` change;
  - that presenters stay plain composed classes, unless a node script is justified together with its visibility and generated-code registrations;
  - its test-project links for engine-free models.
- Suggested route: put camp presenters in `game/foundation/` with a `FoundationCamp…` prefix, register their tuples in the same task, and rebind ac-08 in a separate commit.

### B-05: Shared-file ownership collides across same-wave plans and breaks the five-file task budget

- Severity: HIGH
- Affected plans: 07-11 and 07-12 (both wave 10); 07-04 (wave 3, alongside 07-15); 07-09 (wave 8, alongside 07-14 and 07-16); 07-10 (wave 9, alongside 07-17 and 07-18); the budget affects all of 07-02 to 07-12
- Evidence:
  - 07-11:5 and 07-12:5 are both `wave: 10` and both depend only on 07-10.
  - Each plan says "re-slice rather than exceed five modified files in a task. Recompute waves and check same-wave ownership whenever rebinding introduces a shared predecessor file" (for example 07-12:90), which defers the work to execution.
  - Every tracer needs the shared seams from B-02, B-03, B-04 and B-06, about ten existing files: `FoundationSession.cs`, `RunSnapshotDocument.cs`, `RunSnapshotCodec.cs`, `RunProjections.cs`, `FoundationProtocol.cs`, `FoundationCoordinator.RunWire.cs`/`FoundationViewInbox.cs`/`FoundationPublicWorld.cs`, `RunDefinitions.cs`, `KingdomZombies.Core.csproj`, `EngineAccessPolicy.cs` and the test csproj.
  - 07-11 and 07-12 also both extend 07-09's selector (07-09:126 "Connect live paid task categories from later structure plans through this one selector") and 07-10's structure order (07-10:124 "One order per structure rejects overlapping build/upgrade/repair").
- Required property: revised frontmatter lists every existing file each task edits; no two plans in one wave own the same file; tasks over five files are re-sliced in this revision, not at execution.
- Suggested route: serialize 07-11 and 07-12, and concentrate shared-seam edits in the scaffolding plan.

### B-06: Camp configuration has no delivered loader, and its typed consumers are scheduled after the features that need them

- Severity: HIGH
- Affected plans: 07-02, 07-03, 07-04, 07-06, 07-07, 07-08, 07-09, 07-10, 07-11, 07-12 (with 07-22)
- Evidence:
  - Plans: 07-02:98 "Use DT-02 600-second daylight/300-second night"; 07-04:115 "exact12 integer money"; 07-06:105 "prices5/8/15/15/15"; 07-10:124 "canonical §8.1 incremental prices,work,health … from DT-10"; 07-12:100 fee table. Each T2 "Changed configuration/documented fields must be reported to07-22". 07-22:5 is wave 15, and 07-22:117 "Implement and validate typed production consumers".
  - Loader and embedding: `RunDefinitions.DocumentPaths` covers six documents only (`RunDefinitions.cs:51-52, 73-94`), and DT-08 is read only for its `food` rows (:289-306). Embedding covers the same six (`KingdomZombies.Core.csproj:16-17`). Durations are capped at 600 s (`RunDefinitions.cs:15`).
  - Cooldown conflict: DT-08 `consumption.cooldownSeconds: 6` (`food-wildlife.json:36`) against the delivered `Vitals.FoodCooldown` from `survivors.json:21` (2 s).
- Required property: the first plan that consumes each document in production owns extending `RunDefinitions` (paths, parser, validation) and the Core embedded list for it: DT-02 in 07-02, DT-07 and DT-09 in 07-03/07-04, DT-10 in 07-10, and so on. 07-22 is re-scoped to hardening and diagnostics on top of that, with one owner per field. Baselines are not hardcoded in the meantime.
- Suggested route: add a camp-definitions member to `RunDefinitions` in the scaffolding plan; each feature adds its own section.

### B-07: The delivered ±59 u travel range cannot reach the authored camp beyond the first wall pair

- Severity: HIGH
- Affected plans: 07-03, 07-06, 07-09, 07-10, 07-11, 07-12 (also 07-15 and 07-16, auditor C)
- Evidence:
  - Plans: 07-03:106 "Wire the authored both-sided camp and representative active/destroyed portals"; 07-09:68 "unlocks only matching site pair"; 07-09:126 "Complete both sides/all clearing groups … intervening portals must be passable".
  - DT-09 positions: walls ±25/±75/±155/±245, towers ±21/±71/…, clearings ±50/±125/±215, portals ±100/±190/±280 (`map-sites.json:54, 153`), wildlife zones ±45/±130/±230. Clearing 1 unlocks `*.wall.2`/`*.tower.2` at ±75/±71 (`map-sites.json:269, 338`).
  - Clamp and validators: `RunLocomotion.cs:119, 190, 236-237`, `FoundationSnapshot.cs:68`, `RunSnapshotCodec.cs:173` and `FoundationSession.cs:522`. 06-01-SUMMARY: "The inherited actor horizontal position stays within ±59000 subunits".
  - Scale: DT-09 `"pixelsPerUnit": 8` (`map-sites.json:6`) against 16 px per unit at runtime (`RunWorld.cs:13`, `FoundationInput.cs:53-54`).
- Required property: a named plan (the first territory plan) owns widening the travel and coordinate bounds consistently across locomotion, the roster snapshot, the run codec, hostile placement and the view. Alternatively, it defines an explicit representative mapping of DT-09 sites into ±59 u that preserves the locked behaviors. Either way, the 8 px/u versus 16 px/u scale is reconciled.
- Suggested route: in 07-03, raise the limit to cover the DT-09 edges (±320 u) with camera and view checks; portal destruction stays with Phase 8.

### B-08: Production starts with no walls, portals or threats; Phase 6 threats exist only as DEBUG fixtures

- Severity: HIGH
- Affected plans: 07-03, 07-06, 07-09, 07-10, 07-11, 07-12
- Evidence:
  - Plans: 07-03:23 "Destroy outer then inner walls on both sides … exact12 u danger interrupts … active portal cannot be jumped"; 07-06:23 "uses real combat, retargets after destruction"; 07-12:23 "damage during active repair". Every acceptance requires "The production action reaches real host commit" and says "no inspection/sample … is counted". 07-RESEARCH.md:296 "Reuse representative threats/barriers from Phase 6".
  - Empty production world: `RunWorld.Foundation` is empty (`RunWorld.cs:44-46`); `CreateFromResources` copies only that geometry (`FoundationSession.cs:319-341`); `run.json:14` "initialSiteState": "unbuilt".
  - Fixture-only threats: hostiles come only from DEBUG `RunCombatFixture` (`RunCombatFixture.cs:1, 25, 30-38`). They are stationary and act only on `fixture-attack` (`RunProjections.cs:160-164`, `RunCombatFixture.cs:54-72`). Modes are chosen through `fixture.request` (`FoundationAutomation.cs:32-58`).
  - Time skip and ownership: the headless skip `fixture-step` allows at most 180000 ms per call (`FoundationCoordinator.cs:232-241`). Zombies and portals belong to Phase 8 (06-CONTEXT.md:41).
- Required property: each plan names:
  - its source for representative threats, barriers and structures, either DEBUG fixture modes (new camp modes in `RunCombatFixture` and automation) or authored production seeding from DT-09 and `run.json`;
  - its zombie stand-in (hostile survivors plus `RunWorld.Hostile` points, kept in sync if they move);
  - its structure damage source;
  - its headless time-advance seam.

  Acceptance allows production authority over DEBUG fixture worlds, as Phase 6 did, without claiming Phase 8 zombie behavior.
- Suggested route: the first territory plan adds a `camp` fixture-mode family with walls at the DT-09 positions, representative portal blockers and stationary hostiles with a scripted trigger.

### B-09: NPC movement, route reachability and portal blocking are not delivered

- Severity: HIGH
- Affected plans: 07-03, 07-06, 07-07, 07-08, 07-09 (and worker paths in 07-10 to 07-12)
- Evidence:
  - Plans: 07-03:106 "through delivered reachability, current wall/hostile facts, real civilian movement" and "active portals block every legal jump height"; 07-06:121 "through common movement/combat"; 07-07:98 "physically visit safe stash"; 07-09:110 "walking a safe reachable route". 07-RESEARCH.md:147 and :220 "Reuse … Phase 6 reachability".
  - No NPC intents: uncontrolled survivors get `intent: null` (`FoundationSession.cs:907-939`).
  - No route model or movement blocking: movement only clamps at ±59 u (`RunLocomotion.cs:231-238`); `Reachable` is a local-access check, not a route (`RunWorld.cs:103-122`); blockers do not stop movement.
  - Snapshot constraints: validators limit `SprintFence` generations and `MovementPose` values (`RunSnapshotCodec.cs:185-186, 190-197`).
- Required property: NPC intents, route reachability and movement blocking are Phase 7-owned new work. Name the owning plan and its predecessor edits: `FoundationSession` `Step`/`MovementControl`, `RunLocomotion`, the codec validators and the public `Movement` field. Define how NPC sprint and pose state, including work and retreat poses, passes snapshot validation.
- Suggested route: 07-03 owns an NPC intent provider fed into `Step`, and adds portal blockers as movement colliders at all jump heights; later plans only supply targets.

### B-10: Plans add parallel state for facts the delivered root already owns

- Severity: MEDIUM
- Affected plans: 07-03, 07-04, 07-06, 07-08, 07-10, 07-11, 07-12
- Evidence:
  1. 07-03:92 "left/right completed-wall border" duplicates `RunWorld.Borders()` (`RunWorld.cs:199-223`), which already excludes towers and unfinished or destroyed walls. It is published as `CampLeft`/`CampRight` (`RunProjections.cs:46-47`) and drives safe rest (`RunWorld.cs:85-101`). Danger is already `RunWorld.Safety` (:78-83, inclusive).
  2. 07-06:90 "remembered role ID" duplicates `Survivor.Role` (`RunPopulation.cs:168`), which is already persisted (`RunSnapshotDocument.cs:122`).
  3. 07-08:85 "NPC food cooldown" duplicates the personal `Survivor.FoodAvailableAt` (`RunPopulation.cs:174`; `RunFood.cs:27-44`). The player value is 2 s (`survivors.json:21`) and the NPC value 6 s (`food-wildlife.json:36`).
  4. 07-10:94, 07-11:84 and 07-12:86 add structure health and completion fields next to `RunWorld.Defense` (`RunWorld.cs:249-267`), which drives borders, arrow damage and the public `Defenses` rows. The main building is only a point (`RunWorld.cs:33`).
  5. The D-09 carried money already exists as `Hud.Money` (`RunProjections.Hud.cs:30`).
- Required property: for each fact, the plan states whether it extends the delivered field (single authority) or adds a new one, and how the two stay consistent across control changes and snapshots. The 6 s NPC and 2 s player semantics on the shared personal timestamp are decided explicitly.
- Suggested route: extend `RunWorld.Defense` with tier, maximum health and frame state (or derive `Defenses` from structure state); write NPC eating into `FoodAvailableAt`; reuse `Survivor.Role`.

### B-11: Unfinished frames cannot be damaged, and structures have few damage sources

- Severity: HIGH
- Affected plans: 07-10, 07-11, 07-12 (also 07-13, 07-19 and 07-20, auditor C)
- Evidence:
  - Plans: 07-10:108 "New frame starts25% destination maximum health including fractions and is damageable."; 07-11:115 "damage just before completion"; 07-12:116 "Exercise host ordered damage/completion both ways".
  - Code: arrows hit only `Completed: true, Living: true` defenses (`RunProjectiles.cs:161-165, 189-201`), and melee targets survivors only (`RunCombat.cs:213`). There are no zombie wall attacks (Phase 8). The main building has no health (`RunWorld.cs:33`). No production presenter draws buildings or defenses (placeholder at `FoundationWorld.tscn:21-33`).
- Required property: 07-10 owns making frames damageable and giving the main building authoritative health and state. Plans 07-10 to 07-12 name the damage source their tests use (fixture hostile arrows through the trigger, or an explicit test seam) and the production presenter that renders tiers, frames and ruins.
- Suggested route: in 07-10, add frame colliders in `RunProjectiles` and a structure presenter under `game/foundation`.

### B-12: 07-05 puts view-only window state into the authoritative snapshot

- Severity: HIGH
- Affected plans: 07-05
- Evidence:
  - Plan: 07-05:91 "selected tab (view only), selected survivor ID, remembered bag positions (session view only), input-context/lifetime fence"; 07-05:107 "Add CampWindowState to the delivered coherent feature state and strict codec"; files `src/core/CampWindowState.cs` and `src/core/CampViewProjection.cs`.
  - Decision: 07-CONTEXT.md:127 "Keep focus, selection, and open bag windows as view state". The pending 07-UI-SPEC.md:18 says the same.
  - Code: bag windows and session positions live in the engine-free Godot model `FoundationInventoryInteraction` (`FoundationInventoryInteraction.cs:14-38, 113-118, 338-356, 420`), linked into the tests (`KingdomZombies.Phase1.Tests.csproj:28`). None of it is in `RunSnapshotDocument`.
- Required property: the camp window's tab, selection, scroll, bag positions and input fences stay client view state in an engine-free Godot-side model that is linked into the test project. Only authoritative eligibility, prices and counts come from the host. Nothing view-only enters the host root or the snapshot.
- Suggested route: extend `FoundationInventoryInteraction`, or add a sibling camp interaction model, and remove CampWindowState from Core.

### B-13: The camp window must bind to the delivered workspace input and composition contract

- Severity: MEDIUM
- Affected plans: 07-05 (and the 07-04 and 07-06 views that render inside it)
- Evidence:
  - Plan: 07-05:105 "delivered input capture reuses src/godot-game/foundation/FoundationInput.cs held-key clearing and release-before-fresh-press mechanics"; 07-05:106 "through the production opening/access path".
  - Code:
    - Workspace slot: there is one slot (`FoundationRoot.cs:20-32, 220`), implementing `IWorkspace` (`FoundationInput.cs:101-112`) and gated by `WorldAllowed(…, panel, …)` (:16-19).
    - Key routing: `FoundationWorldInput.cs:147-166, 218-245`. E opens the Phase 6 nearby selector, where the stash is one target (`FoundationInventoryWorkspace.cs:19-40`; 06-CONTEXT D-19, D-24).
    - Bounds and access: workspace bounds are hard-coded (`FoundationInventoryWorkspace.Layout.cs:36`). Main-building access is the stash anchor within `StashUnits` 4 u (`RunWorld.cs:15, 116-122`; `FoundationSession.CanReach`, :654-660).
- Required property: 07-05 states:
  - that the camp window is, or wraps, the `IWorkspace` held by `FoundationRoot`;
  - how E at the main building opens it relative to the Phase 6 nearby selector, without changing Phase 6 D-17, D-19 or D-24 (main-building access loss closes the whole window per Phase 7 D-05, which pre-empts the in-panel D-24 fallback);
  - how the Stash tab hosts `FoundationInventoryWorkspace` and its bounds;
  - the `FoundationRoot`, `FoundationWorldInput` and `FoundationInventoryWorkspace*.cs` edits.

  It reconciles with 07-UI-SPEC UA-1 to UA-3 once the creator decides them.
- Suggested route: follow the pending UI-SPEC: the camp window owns the workspace slot and embeds the inventory workspace in its 1232×528 content frame.

### B-14: Rendered LAN groups must follow D-49 (a host and one guest)

- Severity: MEDIUM
- Affected plans: 07-02 to 07-12
- Evidence: every T2 says "Register solo G7-SOLO and four-participant G7-LAN groups for post-review use" (for example 07-02:115, 07-12:117), and 07-RESEARCH.md:486 "P7-G3 reviewed LAN | Host plus three guests, Windows 1280×720". D-49 (06-CONTEXT.md:129-135; docs/workflow/local-testing.md:7) requires a host and one guest for rendered LAN; four-player forms are Phase 11 `<id>.four-player` variants; headless runs keep four peers; only the focused window applies world movement. The burst-delivery cause (suspected in the PublicParts path) is Phase 11-owned.
- Required property: rendered LAN groups use a host and one guest. Four-player rendered forms are planned Phase 11 variants without Phase 7 credit. Races and "both host orders" witnesses run headless with four peers. Rendered waits do not assume the 250 ms delivery bound of 03-SPEC AC-07, and the growth of the camp public world is measured.
- Suggested route: rename G7-LAN to a two-player group and add planned `.four-player` rows.

### B-15: Several witnesses depend on later Phase 7 plans

- Severity: MEDIUM
- Affected plans: 07-03, 07-04, 07-05, 07-06, 07-10
- Evidence:
  1. 07-04:132 witnesses "fireside7/8/9 and11/12/13,15/16/17" require completed main tiers 2 and 3, delivered by 07-10 in wave 9. The root has no main tier: `ReadStart` reads no `initialMainTier` (`RunDefinitions.cs:355-375`).
  2. 07-03:23 and :106 (wave 2) and 07-06:121 (wave 5) need living walls, which production cannot build before 07-10 (`run.json:14` "unbuilt").
  3. 07-10:124 rejects overlapping build/upgrade/repair, but the upgrade and repair orders are defined later in 07-11 and 07-12.
  4. D-09 has three owners with three views: 07-04:115 (CampRecruitmentView, wave 3, before the People tab exists), 07-05:37 and 07-06:34.
  5. 07-03:122 binds the D-17 "People activity/reason" before any People view exists (07-05, 07-06).
- Required property: each witness either depends on its providing plan or states the seeded fixture state it uses and which plan re-verifies it in production. Each D-decision UI element has one owning plan and file.
- Suggested route: move tier-dependent witnesses into 07-10 and give 07-05 sole ownership of the People header.

### B-16: One-order-per-structure state is split across four plan-specific types

- Severity: MEDIUM
- Affected plans: 07-09, 07-10, 07-11, 07-12 (and 07-13, auditor C)
- Evidence: 07-09:96 "site/group ID, accepted receipt, fixed total/completed worker-seconds, contributor IDs, paid/wait state"; 07-10:94 "pending destination/order, accepted work"; 07-11:84 "upgrade order and destruction disposition"; 07-12:86 "paid full-health target, accepted fixed fee/receipt". 07-SPEC.md:282 (AC-29): "A structure/site accepts one noncancelable paid order at a time; a second construction/upgrade/repair request rejects without charge." 07-13-PLAN.md:6 depends only on 07-11, not on 07-12.
- Required property: one order slot type per site or structure, with a named owning plan; later plans add order kinds (clearing, construction, upgrade, repair, rebuild) to that type; the 07-09 selector consumes it.
- Suggested route: define one order type with a kind discriminator in 07-09 or 07-10.

### B-17: Population counting and recruit creation must respect the delivered population shape

- Severity: LOW
- Affected plans: 07-04
- Evidence: 07-04:131 "total100 includes controlled and excludes structural guards". Hostile fixtures are population entries with `Hostile = true` and role "hostile" (`FoundationSession.cs:530-539`; `RunPopulation.cs:181-182`). IDs follow `survivor-{ordinal:D2}` and are created only at run start (`RunPopulation.cs:28-32`). `CreateInitialInventory` also seeds the starting stash (:39-67). `Add` exists (:125-129). Succession takes any living, non-hostile, uncontrolled survivor (:131-136).
- Required property: fireside and total counts exclude hostile and other non-survivor entries. Recruit IDs and outfit items are allocated without calling `CreateInitialInventory`. The recruit is committed through the normal publish, so `RunSuccession.Settle` serves queued Respawn requests.
- Suggested route: add an ordinary-survivor filter on `RunPopulation`, shared by the caps and the People tab.

### B-18: Snapshot restore has no production entry, and guests never receive the run snapshot

- Severity: LOW
- Affected plans: 07-02 to 07-12
- Evidence: 07-02:98-99 "through … the delivered immutable root/codec to the actual world/HUD … Its capture/install is part of this tracer"; 07-02:23 "restore cannot replay them". Capture and restore are internal (`FoundationSession.cs:407-444`) and test-only (`Phase06SnapshotTests.cs`). Save, load and late join are Phase 9 (06-CONTEXT.md:44-45). Guests receive projections (`RunProjections.cs:31-139`).
- Required property: restore is proven through the internal capture/restore seam in tests; publication is proven through the public and private projections; no Phase 9 load behavior is claimed.
- Suggested route: keep "codec round trip" and "guest publication" as separate acceptance bullets.

### B-19: NPC automatic arrow refill and fallback have no delivered operation, and COMBAT-04 stays with Phase 8

- Severity: LOW
- Affected plans: 07-08 (and the 07-06 warrior-archer guards)
- Evidence: 07-08:99 "legal automatic hand refill only from real carried reserves"; 07-08:115 fallback. Delivered refill is manual (06-06-SUMMARY "Carried reserve stacks remain available for explicit inventory transfer"). 06-CONTEXT.md:42 "automatic arrow refill/fallback … Phase 8 owns COMBAT-04/07". REQUIREMENTS.md:428 assigns COMBAT-04 to Phase 8.
- Required property: 07-08 builds the NPC refill and fallback as new, survivor-based shared Core operations (reusable by Phase 8), claims only NPC-05 and AC-20, and leaves COMBAT-04 credit with Phase 8.
- Suggested route: place the operation beside `RunCombat`.

### B-20: Claims in 07-RESEARCH and 07-PATTERNS that the plans rely on are stale

- Severity: LOW
- Affected plans: 07-01 to 07-12 (all load both documents as context)
- Evidence:
  1. 07-RESEARCH.md:76, :383-384, :547 and 07-PATTERNS.md:11 describe a movement-only FoundationSession and Phase 5/6 as "not yet established" or "required future delivery"; both phases are merged (STATE.md:5-12).
  2. 07-PATTERNS.md:51-84 quotes "src/core/FoundationSession.cs (189 lines)" TryAccept/Step; these are now `FoundationSession.cs:235-280`, with lease, projectile and succession logic.
  3. 07-PATTERNS.md:121 and 07-RESEARCH.md:139 name an unnamed "delivered root/codec"; the actual types are `RunPublication`, `RunSnapshotDocument` and `RunSnapshotCodec`.
  4. 07-PATTERNS.md:125-142 cite coordinator lines 163–199; the code is now at `FoundationCoordinator.cs:331-356` and `FoundationCoordinator.RunWire.cs:236-298`.
  5. 07-PATTERNS.md:184-197 and 07-RESEARCH.md:341 describe "movement-only" FoundationInput lines 15–45; the file now has `SetContext` at :60-67, `IWorkspace` at :101-112 and `WorldAllowed` at :16-19.
  6. 07-RESEARCH.md:147, :220, :296 refer to the Phase 6 "authored reachability model" and "representative threats/barriers"; Phase 6 delivered local access only, with threats and barriers as DEBUG fixtures (B-08, B-09).
  7. 07-RESEARCH.md:320 and :549 treat the 32768-byte frame as the payload risk; Phase 6 added world-part and view-part splitting, and the binding constraint is now the exact-shape whitelist (B-03).
  8. 07-RESEARCH.md:486 plans rendered LAN with a host and three guests (B-14).
  9. 07-PATTERNS.md:201 refers to an unnamed "delivered configuration path"; the actual path is `RunDefinitions.Load` (B-06).
  10. 07-PATTERNS.md:221-228 names FoundationMovementTests as the only test analog; the closer analogs are `Phase06*Tests.cs`.
  11. The background of 07-SPEC.md:22-24 and 07-CONTEXT.md:105 and :122 (movement-only session, Phase 4 active) is history only; the locked requirements and decisions are unaffected.
- Required property: revised plans do not cite these passages as binding; the binding source is a 07-CONTRACTS file written from the delivered code (the first section of this report).
- Suggested route: add a dated "superseded by delivered Phase 5/6" note to both documents.

## Not checked, or handed to other auditors

- No build, test or game launch was run (by instruction), so all claims come from reading the code.
- Auditor A: the testing model (proposed `tools/phase7/*` CLI, per-edge catalog cases against the 2026-11-23 rule that "edge cases are unit tests", review gate, ac-08 and asset bindings, D-50 derived-owner `release.acceptance` rows, the Phase 4 handoff `UIH.UI-FORMS-CONTROLS.*` rows) and the path relocations.
- Auditor C (plans 13–24), noticed but not audited:
  - The combat faction is binary (`RunCombat.cs:213`, `RunProjectiles.cs:174`), so hunting non-hostile wildlife (07-16) needs a faction change.
  - `RunExternalAccess.Nearby` lists every living non-hostile, uncontrolled population entry as an NPC inventory target (`RunExternalAccess.cs:27-29`), which matters if wildlife (07-15) is modeled as population.
  - B-05, B-07 and B-16 also touch 07-13 to 07-18.
- 07-COVERAGE row-level ownership was not re-derived.
- `07-UI-SPEC.md` is untracked and unapproved, so its assumptions were not treated as decisions.


---

## Auditor C Review

### Phase 7 revision audit C: plans 07-13 to 07-24 against delivered Phase 5/6

Auditor scope C. Read-only audit of `.planning/phases/07-camp-economy-and-development/07-13-PLAN.md` … `07-24-PLAN.md` (and the parts of 07-RESEARCH/07-PATTERNS they include) against the tree at `c012a6c` (identical to dev). Nothing was built, run or launched. Paths below are repository-relative; `core/` means `src/godot-game/core/`, `game/` means `src/godot-game/game/`, `tools/` means `src/godot-game/tools/`, `tests/` means `src/godot-game/tests/`.

The plans were written on 2026-11-18 against a movement-only `FoundationSession` (189 lines). Since then the workspace moved (PR #6), Phase 5 delivered one shared runner/catalog (PR #15) and Phase 6 delivered the survivor/inventory/combat authority (PR #16). The Phase 7 config, schema, text and UI JSON files are pure renames since the plans were written (`git diff -M 1a14684 HEAD` shows 0 changed lines), so the numeric baselines the plans quote (rebuild 20/80/220 and 40/130/310, plants 8/6, prey 15/40 HP, 4/4.5 u/s, 2/5 meat, cap 24, prices 1/2/4, towers 20/24/28 u, 14/20/26, 1.4 s, hauling 16 kg) still match the configs. The drift is in the code contracts.

## Delivered predecessor contracts

**Single writer and state root**
- `core/FoundationSession.cs` (1061 lines, public) is the one authority. `_publication` is an immutable `RunPublication` with exactly nine members: Snapshot, World, ElapsedMilliseconds, Definitions, Population, Inventory, Combat, Loot, Succession (`FoundationSession.cs:1034-1059`). Every commit goes through `TryPublish` (`:958-993`) or `PublishInventory` (`:995-1015`), which rerun loot reconciliation and `RunSuccession.Settle` on each publish.
- Time advances only in `Step(long elapsedMilliseconds)` (`:260-280`). It runs `RunProjectiles.Advance` → `AdvancePopulation` (`:907-926`) → `FinishStep` (`:848-877`). It captures `current` at entry and overwrites `_publication` at the end. Movement comes only from held intents of leased (player-controlled) survivors (`MovementControl`, `:928-939`; `RunLocomotion.Advance`, `RunLocomotion.cs:41-62`). There is no NPC, time-of-day or structure tick hook.
- The public game-facing surface is JSON. `DispatchRunAction(identity, key, string kind, JsonElement request)` (`:104-125`) goes to `RunProjections.Dispatch`, a kind switch (`RunProjections.cs:141-173`). `ReadRunPublic()` (`:57-60`) goes to `RunProjections.Public`, a fixed anonymous shape (`RunProjections.cs:31-78`). The other readers are `ReadRunViews(...)` (`:63-74`), `ReadRunControl`, `ReadRunViewFence` and `DispatchRunRespawns`.
- Internal seams NPC and structure code can reuse: `AttackUncontrolled(survivorId, sequence, aim)` for an unleased living attacker with per-survivor receipts (`:489-504`), `TryEditInventory(edit)` with `KeepsIdentities` + `IsValid` + saved-layout validation (`:679-701`), `TryReplaceRunWorld` (`:670-677`), and `TryAddHostile` (`:517-541`, only called by the DEBUG fixture).
- Snapshot: `CaptureRunSnapshot()` and `TryRestoreRunSnapshot(data, out error)` (`:407-444`) are internal and have no game caller. Only tests use them, and Phase 9 owns saves. `RunSnapshotCodec` is a monolithic, strict document: `Version = 1`, `UnmappedMemberHandling.Disallow` (`RunSnapshotCodec.cs:16-90`). It decodes against the live `RunDefinitions`, and definitions are not in the snapshot (`:21-57`). It has no extension registry. `RunSnapshotDocument.LocationKind` is `{Equipment, CorpseEquipment, Ground, Stash, Container}` (`RunSnapshotDocument.cs:23`).

**Gameplay operations (all `internal`)**
- Population (`core/RunPopulation.cs:148-183`): `Survivor` has `Role` (string, validated `RunSnapshotCodec.cs:172`), a binary `Hostile` flag and `EligibleForControl => !Hostile && Health > 0`. Successor candidates come from `Candidates()` (`:131-136`). Hostile fixture actors are `Survivor{Hostile=true, Role="hostile"}`, and health is capped at survivor `MaximumHealth` (100).
- Inventory locations are Equipment, CorpseEquipment, StashCell, ContainerCell and Ground (`RunInventory.cs:148-227`). Equipment accepts only slot items for a living survivor (`RunInventoryRules.cs:44-56,101-107`). New item IDs at or above `NextItemId` are allowed (`KeepsIdentities`, `:80-99`). Death moves only Equipment-rooted items to the corpse (`RunInventory.MoveToCorpse`, `RunInventory.cs:71-79`; `RunDeathAndLoot.ApplyDeath`, `RunDeathAndLoot.cs:88-119`).
- Stash: `RunStash.Deposit` places an existing item path stack-first, page by page (`RunStash.cs:33-61`), and `WithdrawToCarried` moves an existing path (`:63-79`). The only create-and-place helper is `AddStartingStack`, which throws when nothing fits (`:23-31`). `PlaceInStorage` and `FindStashCell` are private.
- Combat: melee targets only opposite-faction population rows (`RunCombat.cs:213`). `RunProjectiles.Launch(current, RunPopulation.Survivor shooter, aim, damage)` takes origin and faction from a survivor (`RunProjectiles.cs:11-33`). Only hostile arrows test and damage defenses (`:159-170,189-201`). Arrow speed 25 u/s × 2 s lifetime gives 50 u (combat.json).
- Replayable randomness exists only as `RunSuccession` seed and draw position (`RunSuccession.cs:56-82,208-215`; `ReplayRandom.MaxDrawPosition = 1_000_000`).

**World and geometry (`core/RunWorld.cs`)**
- One unit is 1000 subunits, which is "16 authored logical pixels" (`:13`; 06-01-SUMMARY:57; `FoundationInput.Aim` uses `1000 / 16`, `game/foundation/FoundationInput.cs:53-54`).
- Actor travel is clamped to ±59 000 subunits (±59 u): `RunLocomotion.cs:119,190,237`, `FoundationSnapshot.cs:68`, `RunSnapshotCodec.cs:173`, `RunWorld.cs:169`, `FoundationSession.cs:522`.
- `Defense` is {Id, Contact, Completed, Living, IsWall, Health=100}, with no tier or maximum (`:249-267`). `MainBuilding` is only a point (`:33`). Production `RunWorld.Foundation` has no defenses, hostiles or blockers (`:44-46`).
- Borders already come from the outermost completed living wall per side, falling back to the next wall and then the 12 u refuge (`:199-223`; Phase06WorldTests E003/E005). Danger means a `RunWorld.Hostiles` point within 12 u (`:78-83`). Locomotion ignores blockers.

**Wire and projection (`game/foundation/`)**
- Godot submits through `FoundationCoordinator.SubmitRunAction(kind, request)`, `SubmitRunMotion`, `ReadRunRender()`, `RequestRunWindows`, `LocalRunControl` and `RunActionFeedback (sequence, kind, status, replayed)` (`FoundationCoordinator.RunWire.cs:13-19,69,98`; `FoundationCoordinator.cs:135`; 06-09-SUMMARY "Contract").
- Protocol version 2 is strict (`FoundationProtocol.cs:17-21`):
  - The world shape is exact (`:42-61`).
  - The row shapes are exact. Actors carry no role, activity or kind. Defenses carry no health. Arrows carry no source (`:562-567`).
  - The action allowlist is `KnownAction` (`:295-300`) and the view scopes are `ValidScope` (`:302-306`).
  - A message holds at most 32 768 bytes.
- The public world is multipart (`FoundationPublicWorld.cs:14-15,83`): fixed collections Actors, Corpses, Defenses, Loot and Arrows, at most 2048 parts and 262 144 rows. Private windows allow 256 parts and 4096 rows. Phase06PublicationTests, Phase06SnapshotTests, FoundationLanProtocolTests and Phase06FixtureTests pin these shapes.

**Configuration**
- `RunDefinitions.Load` is the typed config loader. It reads six documents (`DocumentPaths`, `core/RunDefinitions.cs:51-52,73-87`): DT-06, DT-03, DT-04, DT-01, DT-05 and DT-08 (food nutrition only, `:289-306`).
- Each document passes header, version and unique-property checks and is limited to 65 536 bytes (`:18,116-142`).
- `ReadStart` ignores the DT-01 Phase 7 fields (`:355-375`). The same six files are embedded in `KingdomZombies.Core.csproj`. The native reader iterates `FoundationSession.RequiredRunResources` (`game/foundation/FoundationRoot.cs:272`).

**Boundaries**
- Core has `InternalsVisibleTo` only for `KingdomZombies.Phase1.Tests` (`core/KingdomZombies.Core.csproj`).
- R-34 permits only the public types listed in `docs/code/visibility-exemptions.json`. In Core these are FoundationSession, FoundationSnapshot, FoundationParticipantState, FoundationActorState, FoundationMovementCommand, ContentPack, AppearanceState, CharacterPresentation and ProofValue. Phase 6 added no public Core type.

**Fixtures**
- `core/RunCombatFixture.cs` is `#if DEBUG` only. Its modes are field/bow/life/far/wire, and it creates stationary hostiles through `TryAddHostile`.
- The local-binding-only `fixture-attack` trigger is DEBUG-only (`RunProjections.cs:160-163`).
- 06-13 calls these "scoped stationary combat fixtures that use production rules and preserve ordinary startup".

**Phase 5 runner and catalog**
- One shared runner: `tools/game-tests/check.cjs --list|--pr|--full|--phase-end|--case|--group|--tier|--failed [--review FILE]` (`check.cjs:14-18`).
- `catalog.cjs` `acceptanceRows` derives an A-row's owner as the highest owning phase of its requirements (`:303-322`). It assigns 12 `release.acceptance` rows to Phase 7: A-06, A-10, A-11, A-12, A-13, A-15, A-18, A-19, A-20, A-21, A-25 and A-29.
- Six Phase-7-owned planned rows come from the Phase 4 handoff: `asset-pipeline.UIH.UI-FORMS-CONTROLS.{empty,loading,error,partial,overflow,long-text}` (run group `asset-pipeline.G1-hub`).
- Edge census: `tools/game-tests/edge-check.cjs` (test methods named `PhaseNN_E###_*`, trait Tier=1).
- Content binding chain: `text-data.cjs --author|--author-documentation|--author-compat`, then `verification/asset-bindings.cjs --write`, `current-replay.cjs --write` and `ac08-bindings.cjs --write` (06-24-SUMMARY:140,217-222).

**Decisions**
- 05-CONTEXT D-41 (`:122`): each edge is a unit test named with its ID. Edges get no catalog rows. D-41 says "The Phase 7 plans … need a revision pass before execution".
- 05-CONTEXT D-43 (`:124`): new evidence needs no hash bindings.
- 05-CONTEXT D-46 (`:127`): the Phase 4 review-bound gates go to Phase 11 and stay expected-blocked.
- 06-CONTEXT D-46 (`:123`): the load HUD shows the DT-03 thresholds.
- 06-CONTEXT D-49 (`:129-135`): rendered LAN on the development PC runs a host and one guest. Four-player rendered runs move to Phase 11 as `<id>.four-player`. Headless four-peer cases stay. Walkers walk in turns under the focus gate `FoundationInput.WorldAllowed` (`FoundationInput.cs:16-19`).
- 06-CONTEXT D-50 (`:139`): the `release.acceptance` rows are carried by Phase 10, with no phase credit.
- Phase 6 deferrals (06-CONTEXT `:41-46`): zombie AI and waves go to Phase 8, as do COMBAT-04/07, the full map and day/night. Saves, late join and config changes go to Phase 9. Filtering goes to Phase 12.
- PROJECT.md:179: keep the inspection hub after release.

## Findings

### C-01: Feature state, actions and projections need edits to shared predecessor files the plans never list
- Severity: HIGH
- Affected plans: 07-13, 07-14, 07-15, 07-16, 07-17, 07-18, 07-19, 07-20, 07-21, 07-22. The same-wave conflicts are 07-15 with 07-04 (wave 3), 07-14 and 07-16 with 07-09 (wave 8), and 07-17 and 07-18 with 07-10 (wave 9).
- Evidence:
  - Every tracer says "Add <X>State to the delivered coherent feature state and strict codec through the verified extension contract" (07-13:102, 07-14:101, 07-15:100, 07-16:101, 07-17:100, 07-18:105, 07-19:99, 07-20:100, 07-21:102, 07-22:102).
  - Every `files_modified` lists only six new files (for example 07-13:7-13).
  - The binding clause says "re-slice rather than exceed five modified files in a task. Recompute waves and check same-wave ownership whenever rebinding introduces a shared predecessor file" (07-13:91 and the same line in each plan).
  - No extension contract exists. Adding any feature state requires editing:
    - `core/FoundationSession.cs`: the `RunPublication` members and constructor (`:1034-1059`), `TryPublish` (`:958-993`), `CaptureRunDocument` and `InstallRunDocument` (`:716-770`), and `Step`/`FinishStep` for anything that advances with time (`:260-280,848-877`).
    - `core/RunSnapshotDocument.cs` and `core/RunSnapshotCodec.cs` (`Capture`, `Decode`, `ValidateRun`; `:16-122`; strict `Disallow`).
  - A guest-visible action or state additionally needs edits to:
    - `core/RunProjections.cs`: the `Dispatch` switch (`:141-173`) and `Public`/`Private` (`:31-139`).
    - `game/foundation/FoundationProtocol.cs`: `KnownAction` (`:295-300`), `ValidScope` (`:302-306`), `ValidateWorld` and the row shapes (`:42-61,562-567`), and `Version = 2` (`:18`).
    - `game/foundation/FoundationPublicWorld.cs`: `_collections` and `Header` (`:83,121-131`).
  - Phase 6 tests pin these shapes: `tests/verification/Phase06SnapshotTests.cs`, `Phase06PublicationTests.cs`, `FoundationLanProtocolTests.cs` and `Phase06FixtureTests.cs`.
- Required property:
  - Each revised plan names the exact predecessor files and the scoped edit it makes to each, within the five-file task budget. Re-slice where needed.
  - One plan owns the generic integration of camp state into `RunPublication`, the codec, the projection and the protocol, including the decision whether to bump the protocol version. The other plans add only their own records.
  - Same-wave plans never edit the same predecessor file. Recompute the waves.
  - The pinned Phase 6 tests are listed as affected regressions.
- Suggested route: Give 07-02 (or a new plan right after it) a "camp root seam" task. It adds one camp aggregate to `RunPublication`, the codec, `RunProjections` and `FoundationProtocol`/`FoundationPublicWorld`. Then serialize 07-14/07-16 and 07-17/07-18 behind it, or give each wave a single integration editor.

### C-02: Godot adapters cannot call Core camp types directly; the delivered path is the FoundationSession JSON surface
- Severity: HIGH
- Affected plans: 07-13 to 07-22 (key_links) and 07-24.
- Evidence:
  - key_links name a direct adapter-to-Core link, "from: src/godot-game/camp/CampRebuildAdapter.cs to: src/core/CampRebuilding.cs via: Delivered Phase6 trusted command…" (07-13:44-46). The same link appears at 07-14:42-44, 07-15:41-43, 07-16:42-44, 07-17:42-44, 07-18:46-48, 07-19:41-43, 07-20:42-44, 07-21:38-40, 07-22:38-40 and 07-24:53-55.
  - Core exposes internals only to tests (`core/KingdomZombies.Core.csproj`, `InternalsVisibleTo Include="KingdomZombies.Phase1.Tests"`).
  - R-34 allows only the public types in `docs/code/visibility-exemptions.json`. That list has no Run* or Camp* type, and `docs/architecture/boundaries.md:15` makes public API necessity a human judgment.
  - Phase 6 kept all gameplay types internal. Godot reaches them only through `FoundationCoordinator.SubmitRunAction`, `ReadRunRender` and `RequestRunWindows` (`FoundationCoordinator.RunWire.cs:19,69,98`), which call `FoundationSession.DispatchRunAction`, `ReadRunPublic` and `ReadRunViews` (`FoundationSession.cs:57-125`).
  - Result feedback to the player is a status string only (`RunActionFeedback`, `FoundationCoordinator.RunWire.cs:15`).
- Required property:
  - Camp, Npc and structure Core types stay internal.
  - Godot adapters submit new action kinds through `FoundationCoordinator.SubmitRunAction(kind, request)`. These dispatch through `FoundationSession.DispatchRunAction` to `RunProjections.Dispatch`.
  - Adapters read state from `ReadRunRender()` and `RequestRunWindows`.
  - Rejection reasons are status codes. Current values for D-13 and D-14 arrive through the projections.
  - If a plan needs a new public type, it names the exact R-34 exemption row and flags it for human approval.
- Suggested route: Rewrite every key_link as "Adapter → `FoundationCoordinator.SubmitRunAction`/`ReadRunRender` → `FoundationSession.DispatchRunAction`/`ReadRunPublic` → internal `Camp*`", and record the action-kind and projection names in 07-CONTRACTS.

### C-03: No delivered autonomous movement or NPC action seam; mid-step publishes would be lost
- Severity: MEDIUM
- Affected plans: 07-14, 07-16, 07-17. 07-15 is covered by C-04, and 07-19/07-20 by C-06.
- Evidence:
  - The plans call for NPC movement and actions: "physically walk there" (07-14:100); "wire autonomous target selection, movement, bow shot" (07-16:100); "physically walk to reachable loot, commit pickup through common transfer" (07-17:99).
  - 07-RESEARCH:222 says "Walk and fight through common movement/combat".
  - Uncontrolled survivors never move. `AdvancePopulation` takes direction only from `MovementControl`, which returns an intent for leased bindings only (`FoundationSession.cs:907-939`; `RunLocomotion.cs:41-62`).
  - `RunLocomotion` has no blocker collision, so active portals do not block movement.
  - `Step` captures `current` and finally overwrites `_publication` (`FoundationSession.cs:266-278`). Calling `AttackUncontrolled` or `TryEditInventory` from inside `Step` would publish a revision that `FinishStep` then discards.
  - `RunSuccession.Settle` can assign any NPC to a player on every publish (`:866-867,978-979`).
  - 07-03:106 (the other range) plans "real civilian movement", but it does not name the seam.
- Required property:
  - Each autonomous plan states which plan delivers the NPC-intent path in `FoundationSession.Step`/`AdvancePopulation`/`MovementControl` (expected: 07-03) and depends on it explicitly.
  - Each plan states how NPC transfers and shots commit. Either they run between Steps through the existing locked transactions (`AttackUncontrolled`, `TryEditInventory`), or they run inside the Step frame. They never call a publishing method from inside `Step`.
  - NPC policy skips survivors with a current lease and releases its claims when `RunSuccession` assigns one.
  - Portal blocking is supplied by the plan that adds blocker-aware locomotion.
- Suggested route: In 07-03, add an internal NPC intent table that `MovementControl` consults for unleased survivors. Add a post-movement "autonomous actions" phase in `FinishStep` that builds one candidate root. Then have 07-14, 07-16 and 07-17 cite it.

### C-04: Wildlife has no delivered actor, faction, inventory or projection model
- Severity: HIGH
- Affected plans: 07-15 (owner), 07-16 and 07-19 (consumers).
- Evidence:
  - The plans assume one: "common animal admission and world presentation to persistent rabbit/deer identities with real meat inventory created at admission … Use 15/40 HP, 4/4.5 u/s flee speed and 8 u character detection through common movement/damage/corpse operations. Wildlife cannot enter recruitment, control or Respawn" (07-15:99). Also "Death transfers the already owned 2/5 meat to corpse exactly once … random state" (07-15:115), and "Exclude wildlife/portals" for towers (07-19:114).
  - Delivered faction is the binary `Survivor.Hostile` flag:
    - Friendly arrows hit only `target.Hostile != arrow.Hostile` (`RunProjectiles.cs:172-179`; melee `RunCombat.cs:213`).
    - Danger means `RunWorld.Hostiles` points (`RunWorld.cs:78-83`), and `TryAddHostile` adds such a point (`FoundationSession.cs:536-539`).
    - A non-hostile row is a control and successor candidate (`RunPopulation.cs:131-136,182`).
  - Movement has one speed set from DT-03 (walk 3, sprint 5; `RunDefinitions.Locomotion`).
  - Meat (IT-10) has no slot (`RunDefinitions.cs:96-99`), so no legal Equipment location can hold an animal's meat (`RunInventoryRules.cs:44-56,101-107`). `MoveToCorpse` moves only Equipment-rooted items (`RunInventory.cs:71-79`). `LocationKind` has no animal-owned kind (`RunSnapshotDocument.cs:23`).
  - Public `Actors` rows have no kind (`RunProjections.cs:274-296`; `FoundationProtocol.cs:562`), and population health is capped at 100.
  - The only persisted random stream belongs to succession (`RunSuccession.cs:56-82,208-215`).
- Required property: 07-15 specifies:
  - The wildlife representation: either a separate collection, or population rows with an explicit kind or third faction.
  - Exclusion from control and successor candidates, recruitment counts, the danger sources used for civilian safety, tower targeting and zombie targeting, while friendly hunter attacks can still hit wildlife.
  - Per-species speed.
  - A legal location for living-animal meat and its transfer at death (a new `Location` and `LocationKind`, or a defined use of `Ground(pileId: corpseId)`), with the codec, inventory-rule, projection and protocol edits listed.
  - A separate persisted `ReplayRandom` stream for zone placement, so successor selection stays unchanged.
  - 07-16 and 07-19 bind to that representation.
- Suggested route: Add `RunWorld`-independent `Wildlife` records with their own fixed meat `Location`. At death they move into `Ground(corpseId)` of a new corpse anchor. Extend `RunProjectiles` and `RunCombat` targeting with a target predicate rather than the bool comparison.

### C-05: Zombie-dependent behavior exists only as DEBUG stationary fixture hostiles; the plans forbid fixture credit
- Severity: HIGH
- Affected plans: 07-13, 07-19, 07-20 (structure damage and targeting); 07-14, 07-16, 07-17 (danger interruption witnesses).
- Evidence:
  - The plans need zombies: "Destroy a completed defense through common combat" (07-13:101); "to the nearest eligible zombie" (07-19:98); "then attacker of defended structure" (07-19:114); "main damage … destruction stopping both attacks" (07-20:115); "danger 12 u/night during work" (07-14:117).
  - The plans deny fixture credit: "no inspection/sample or replacement wallet is counted" (07-13:107) and "No fixture/content-only result receives gameplay … credit" (07-13:154, repeated in every plan).
  - Hostiles are created only by internal `TryAddHostile` (`FoundationSession.cs:517-541`), called only from `RunCombatFixture` under `#if DEBUG` (`RunCombatFixture.cs:1-52`, fixed names First/Second/Bowman). Attacks are triggered by the DEBUG `fixture-attack` from the local binding (`RunProjections.cs:160-163`; `RunCombatFixture.cs:54-72`).
  - Production `RunWorld.Foundation` has no hostiles or defenses (`RunWorld.cs:44-46`).
  - Defenses take damage only from hostile arrows (`RunProjectiles.cs:159-170,189-201`). Melee never targets structures (`RunCombat.cs:213`). The main building has no health (`RunWorld.cs:33`).
  - 06-CONTEXT:41 says "Seven-archetype zombie behavior, enemy pursuit, waves … — Phase 8. Stationary targets suffice here". 06-13 used these fixtures with production rules for acceptance.
- Required property:
  - One owner plan (expected: 07-03) delivers a Phase 7 hostile stand-in by extending the Phase 6 DEBUG fixture: hostiles placed at authored positions, triggered real attacks on walls, towers and the main building, and a recorded "attacker of a defended structure" fact. Plans 07-13, 07-14, 07-16, 07-17, 07-19 and 07-20 depend on it.
  - The stand-in stays out of ordinary startup.
  - The plans state the evidence rule. Fixture hostiles that use production combat rules count for Phase 7 rule acceptance, as in Phase 6. Zombie AI, waves and pursuit acceptance stay with Phase 8.
  - Reword the blanket fixture-credit sentence accordingly.
- Suggested route: Add a fixture mode, for example `camp`, to `RunCombatFixture` with a `fixture-structure-attack` trigger. Use it to create the defended-structure attacker record that `StructuralAttackState` reads.

### C-06: Structure-owned archers cannot use the delivered projectile path unchanged
- Severity: HIGH
- Affected plans: 07-19, 07-20.
- Evidence:
  - The plans assume they can: "wire one structure-owned archer at its produced socket/origin through common projectile, faction, terrain and damage paths" (07-19:98); "snapshots retain independent cooldowns" (07-19:114); "through the common structural attack path" (07-20:99). 07-RESEARCH:238 says "Each attacks independently through common projectile collision/faction rules".
  - `RunProjectiles.Launch` requires a `RunPopulation.Survivor shooter` and takes the origin, `SourceId` and `Hostile` from it (`RunProjectiles.cs:11-33`).
  - The snapshot validator rejects any arrow whose `SourceId` is not a survivor of the same faction (`RunSnapshotCodec.cs:305-319`, line 314), and any hit whose source is not a survivor (`:360`).
  - The public `Arrows` row has no source for shot animation (`FoundationProtocol.cs:567`; `RunProjections.cs:71-75`).
- Required property:
  - 07-19 lists its predecessor edits:
    - a structure-sourced launch (origin from the towers.json socket `projectileOrigin`, friendly faction, profile damage);
    - codec validation of structure sources against `StructuralAttackState` slot IDs;
    - hit and death attribution;
    - the projection and protocol fields the shot cue binds to.
  - 07-20 reuses these edits rather than repeating them.
- Suggested route: Introduce an internal arrow-source discriminator (survivor or structure slot) in `RunProjectiles.Arrow` and `RunSnapshotDocument.ArrowData`, and validate each kind separately.

### C-07: The ±59 u travel clamp and 16 px/u scale conflict with the Phase 7 site layout
- Severity: HIGH
- Affected plans: 07-13, 07-16, 07-17, 07-19, 07-20 (consumers). The owner lies in the other range (07-03 or 07-09).
- Evidence:
  - Delivered clamp ±59 000 subunits: `RunLocomotion.cs:119,190,237`; `FoundationSnapshot.cs:68`; `RunSnapshotCodec.cs:173`; `RunWorld.cs:169`; `FoundationSession.cs:522`. 06-01-SUMMARY:57 says "A unit is 1000 subunits and 16 authored logical pixels … within ±59000 subunits".
  - `game/content/config/map-sites.json` contradicts this:
    - `pixelsPerUnit: 8` (line 6) and `/edges [-320,320]`;
    - walls at x ±25/±75/±155/±245 and towers at ±21/±71;
    - portals at ±100 and wildlife zones centered at ±45/±130.
  - DT-08 `hunterBeyondBorderUnits: 60` puts targets up to ±72–85 u.
  - 07-SPEC:554 requires a "Working camp area on both sides with representative portals".
  - The plans assume these sites are reachable: wall tier sites for rebuild (07-13:117), hunting "within 60 u beyond the live border" (07-16:100), loot anywhere (07-17:99), tower sites (07-19:114).
  - No plan 07-01..07-24 mentions widening the bounds or reconciling the scale.
- Required property: The plans name the owner that does three things, and depend on it:
  - widens the actor, coordinate and codec bounds to the Phase 7 camp extent (at least the ±100 u portals, plus flee and hunting room), together with the `FoundationNativeRegression.cs:263` edges;
  - reconciles map-sites and `world/map.json` at 8 px/u with the delivered 16 px/u;
  - fixes the unit conversion of towers.json `sockets[].position`/`projectileOrigin` and `mainAttachments[].position`.
  07-19 and 07-20 state that conversion.
- Suggested route: Make this part of 07-03's "authored both-sided camp" task, with a 07-01 contract entry. Then 07-19 and 07-20 cite the converted socket origins.

### C-08: Typed configuration should extend the delivered RunDefinitions loader; 07-21/07-22 plan parallel loaders too late and omit DT-01
- Severity: MEDIUM
- Affected plans: 07-14, 07-15, 07-16, 07-17, 07-18, 07-19, 07-20 (consumers); 07-21, 07-22, 07-24 (contract).
- Evidence:
  - 07-21:100 says "CampDefinitions follows src/core/ContentPack.cs exact portable resource identity and separated byte-read/typed-validation diagnostics".
  - 07-22:100-101 plans "CampConfiguration follows src/core/ContentPack.cs … Run the real packaged DT-02,DT-07,DT-08,DT-09,DT-10,DT-11 definitions through typed validation and production startup" in wave 15.
  - 07-22:102 adds "CampConfigurationState … typed stable definition references, defaults/ranges/relationships" to the snapshot codec.
  - Consumers in earlier waves already read these values: "Read berry/fruit capacities 8/6 from source configuration" (07-14:100); 15/40 HP and 4/4.5 u/s (07-15:99, wave 3); prices 1/2/4 (07-18:104).
  - Delivered loader:
    - `RunDefinitions.Load` is the production typed loader. It does the strict header/version/unique checks and has a 64 KiB limit (`core/RunDefinitions.cs:18,51-52,73-87,116-142`).
    - It already parses DT-08 but reads only nutrition (`:289-306`). It ignores the DT-01 `recruitedSurvivorCap`, `livingWildlifeCap`, `initialMainTier`, `initialSiteState`, `initialDay` and `initialPhase` (`:355-375`).
    - Six files are embedded in `KingdomZombies.Core.csproj`, and `FoundationRoot.cs:272` reads `RequiredRunResources`.
    - `ContentPack` is the inspection census loader (R-34 reason text).
    - Definitions are not snapshotted; decode uses the live `RunDefinitions` (`RunSnapshotCodec.cs:21-57`).
  - Duplicate sources:
    - DT-01 `recruitedSurvivorCap` 100 and DT-07 `recruitment.populationCap` 100.
    - DT-01 `livingWildlifeCap` 24 and DT-08 `wildlife.livingCap` 24.
    - DT-01 `initialUncontrolledRole` and DT-07 `recruitment.initialRole`.
    - DT-03 `load.softKilograms` 20 and DT-07 `hauling.softLoadKilograms` 20 / `returnKilograms` 16. 07-17:99 uses "80% soft threshold (default 16 kg)", while the D-46 HUD uses the DT-03 thresholds.
- Required property:
  - Each domain's typed parsing is added to `RunDefinitions` (`DocumentPaths`, `Load`, csproj embedded resources) by the first plan that consumes it, and is reached through `RequiredRunResources`. 07-21 and 07-22 harden and verify that loader rather than introduce a second one.
  - The 07-22/07-24 field inventory includes the DT-01 Phase 7 fields.
  - Each duplicated value gets one authoritative source, or an equality check that fails at startup. Hauling return uses the delivered `RunLocomotion.Load` weight.
  - Accepted price, work and repair terms persist in order records, not in a configuration snapshot. Phase 9 keeps changed-configuration behavior.
- Suggested route: Make 07-22 a "complete and harden `RunDefinitions` for DT-01/02/07/08/09/10/11" plan. Move each first-use parser into the owning feature plan (or into 07-02 for all six at once).

### C-09: There are no create-and-place helpers for minted items, and NPC transfers have no controller path
- Severity: MEDIUM
- Affected plans: 07-14, 07-16, 07-17, 07-18.
- Evidence:
  - 07-18:104 says "prepares one atomic actual food removal plus physical stash-money deposit through normal paged placement". 07-14:100 says "one actual item consumes one stock if it fits".
  - `RunStash.Deposit` and `WithdrawToCarried` move only existing item paths (`RunStash.cs:33-79`). `AddStartingStack` throws when the stash is full (`:23-31`). `FindStashCell` and `PlaceInStorage` are private.
  - Minting is allowed (`RunInventoryRules.KeepsIdentities`, `:80-99`).
  - `RunItemActions` requires a player `Controller` lease, so NPC edits have only the internal `FoundationSession.TryEditInventory` (`:679-701`).
  - The delivered `ReadRunViewFence` inventory version changes on any inventory change (`FoundationSession.cs:88-92`), so it is not usable as the 07-18 per-food quote revision.
- Required property:
  - The plans name new internal helpers for stash placement and carried-storage placement of newly minted stacks (money proceeds, gathered food), and the plan that owns them. 07-04 also mints outfits.
  - NPC transfers commit through `TryEditInventory`-equivalent validation.
  - 07-18 keeps its own per-food revision and never uses the inventory fence.
- Suggested route: Add `RunStash.DepositNew(definition, quantity)` and `RunStash.PlaceNewCarried(survivorId, …)` in the first minting plan (07-04), and reuse them.

### C-10: 07-21 conflates the host snapshot with guest transport
- Severity: MEDIUM
- Affected plans: 07-21. The "host commit, coherent snapshot and actual guest projection" tracer wording in 07-13 to 07-22 has the same issue.
- Evidence:
  - 07-21:101 says "Round-trip a real production camp through delivered capture/install and host/guest transport".
  - 07-21:117 says "reuse delivered bounded transfer rather than truncating possessions". 07-RESEARCH:317-320 says "Camp snapshot grows beyond existing transport limit".
  - Guests never receive or install a snapshot. 06-09-SUMMARY "Contract" says "The full durable snapshot codec stays in Core", and capture and restore are internal with test callers only (`FoundationSession.cs:407-444`).
  - The delivered bounded transfer covers projections only:
    - multipart public world, 2048 parts, 262 144 rows, with fixed collections (`FoundationPublicWorld.cs:14-15,83`);
    - private windows, 256 parts, 4096 rows (`FoundationProtocol.cs:17-21`);
    - 32 768-byte messages.
  - An oversized world publication is skipped for that tick (06-09-SUMMARY).
- Required property: 07-21 separates three things:
  - host capture and restore through `CaptureRunSnapshot`/`TryRestoreRunSnapshot`, with no Phase 9 save claim;
  - guest convergence through `ReadRunRender`/`RequestRunWindows`, using the new camp collections and scopes from C-01;
  - size measurement of a 100-survivor, many-page camp against the `FoundationPublicWorld`/`FoundationProtocol` limits.
- Suggested route: Rename the transport witness "projection convergence" and add one measured projection-size case.

### C-11: Rendered LAN groups contradict D-49 (host plus one guest on the development PC)
- Severity: HIGH
- Affected plans: 07-23, plus the "four-participant G7-LAN groups" registration in 07-13 to 07-22.
- Evidence:
  - 07-23:28 says "Solo and actual host-plus-three-guests rendered Windows1280×720/noVM groups". 07-23:103 says "G7-LAN (host+three real guests)". 07-23:106 says "with solo and all four roles actually executed".
  - Every feature plan says "Register solo G7-SOLO and four-participant G7-LAN groups for post-review use" (07-13:118 … 07-22:118).
  - 07-RESEARCH:486 has "P7-G3 reviewed LAN | Host plus three guests, Windows 1280×720", and 07-VALIDATION:108 repeats it.
  - The decision says otherwise:
    - 06-CONTEXT:129-135 (D-49) and docs/workflow/local-testing.md:7: "Rendered on-screen LAN cases on the development PC run a host and one guest … Four-player rendered runs … belong to Phase 11 … Headless (no-window) LAN cases keep their four peers".
    - ROADMAP.md:672 repeats it.
    - The catalog already carries planned `.four-player` variants (for example `phase06.lan.population.four-player`).
- Required property:
  - Phase 7 rendered LAN groups run a host and one guest.
  - Each rendered LAN case keeps a planned `<id>.four-player` Phase 11 variant.
  - Four-participant races and conflicts required by AC-47 and E164 run headless with four peers.
  - Rendered concurrent player actions follow D-49 turn-taking and the focus gate (`FoundationInput.WorldAllowed`, `FoundationInput.cs:16-19`).
- Suggested route: Rename G7-LAN to a host-plus-guest group, and add a headless `G7-LAN4` network group for E164 and AC-47.

### C-12: 07-23 does not account for Phase-7-owned rows already in the delivered catalog (D-50 precedent and the Phase 4 handoff)
- Severity: MEDIUM
- Affected plans: 07-23.
- Evidence:
  - 07-23:102 says "Validate all original A-ID mappings". 07-23:106 says "All earlier plan truths have their concrete required rendered observations". Neither names catalog rows.
  - `tools/game-tests/catalog.cjs:303-322` assigns these `release.acceptance` rows (status `planned`) to owner 7: A-06, A-10, A-11, A-12, A-13, A-15, A-18, A-19, A-20, A-21, A-25 and A-29.
  - 06-CONTEXT:139 (D-50) treats the corresponding Phase 6 rows as carried by Phase 10 release acceptance with no phase credit. It names only Phase 6's four rows.
  - The catalog also holds six planned owner-7 rows from the Phase 4 handoff: `asset-pipeline.UIH.UI-FORMS-CONTROLS.{empty,loading,error,partial,overflow,long-text}` (group `asset-pipeline.rendered`, run group `asset-pipeline.G1-hub`, role `inspection-hub`). Their source is 04-HANDOFF.md ("7 | Exercise forms and controls with camp interactions") and ROADMAP.md:502.
- Required property: 07-23 lists all 18 rows and their treatment:
  - The six UI-FORMS-CONTROLS rows are activated and run in the kept inspection hub, or are omitted with a recorded creator-approved reason.
  - The 12 A-rows are either executed as owning-phase procedures, or recorded as Phase-7-owned pending procedures carried by Phase 10 without credit. The second option needs an explicit creator decision, because D-50 covers only Phase 6's rows.
- Suggested route: Add a 07-23 T2 step that reads `--list` for owner 7 and reconciles it in 07-SELECTION.json, and ask the creator for a D-50-style ruling.

### C-13: 07-24 edits generated, hash-bound content files without their derivation chain, and its "final Phase 4" halt conflicts with D-46
- Severity: MEDIUM
- Affected plans: 07-24. Any plan that changes a content/config JSON or a C# source inherits the same chain, which overlaps the evidence-process audit.
- Evidence:
  - files_modified lists the two field schemas, `docs/content/fields.md` and the two text files (07-24:7-16). 07-24:124 says "Update both economy and world documentation rows".
  - 07-24:100 says "Read the final Phase4 packaged resources … Missing predecessor or final resources halt execution".
  - These files are derived or bound:
    - `docs/content/fields.md:3` says it "is packaged verbatim inside content/packs/text-data.json as documentation.gzipBase64".
    - `game/content/packs/text-data.json` binds `docs/content/fields.md`, `content/text/en.json`, `expanded.json`, `fields-economy.json` and `fields-world.json` (`/documentation`, `/bindings/0,1,26,29`).
    - `game/content/pack-index.json` binds the bytes and sha256 of fields.md and of each config, schema, text and UI file (lines 18-24, 468-572, 868, 908-924).
    - asset-pipeline `data.economy` and `data.world` validate the schemas against computed shapes and spec section pins (`tools/asset-pipeline/cases/data-camp.cjs:9,59-63,98,172`).
  - 06-24-SUMMARY:140,217-222 gives the required order: `text-data.cjs --author-documentation` (also `--author`, `--author-compat`), then the hashes carried to compatibility, delivery and pack-index, then `asset-bindings.cjs --write`, then `ac08-bindings.cjs --write` for C# sources.
  - The Phase 4 acceptance gates (`asset-pipeline.runner.prelaunch`, `acceptance.artifacts`, `acceptance.judgments`, `runner.selection`) are owner 11, `planned`, under 05-CONTEXT D-46 (`:127`).
- Required property:
  - 07-24 (and any content-editing plan) lists the derived outputs in files_modified (`packs/text-data.json`, `packs/compatibility.json`, `packs/delivery.json`, `pack-index.json`) or adds a bounded binding task, using the delivered tools in that order.
  - It selects `asset-pipeline.text.catalog`, `content.census`, `data.economy`, `data.world` and `layouts.camp` as affected regressions.
  - It defines "final Phase 4 resources" as the packaged content at HEAD under the Phase 4 closure exception, without requiring the D-46-deferred gates.
- Suggested route: Add a 07-24 T3 "rederive packaged bindings" task. Its verify runs `asset-bindings.cjs --check` and the asset-pipeline cases above.

### C-14: NPC activity, cargo and structure state have several owners across plans
- Severity: MEDIUM
- Affected plans: 07-13, 07-14, 07-16, 07-17. Also 07-03, 07-06, 07-10 and 07-11 in the other range.
- Evidence:
  - Activity and cargo state appears in three of my plans: `PlantResourceState` "current carrier cargo references" (07-14:86), `HunterActivityState` "real ammunition/meat references and interrupted hunt/delivery stage" (07-16:86), and `HaulingActivityState` "carrier and physical cargo references, original source, pickup/deposit stage and role" (07-17:85). In the other range, 07-03 has `CivilianActivityState` (retreat with cargo) and 07-06 `NpcRoleState` (cargo return).
  - Structure state appears twice: 07-13:87 `CampRebuildState` "last completed defense tier, rebuild frame health", against 07-10's `CampStructureState` (frames) and 07-11's `CampUpgradeState`.
  - The delivered role record is `RunPopulation.Survivor.Role` (`RunPopulation.cs:168`, validated in `RunSnapshotCodec.cs:172`). The delivered cargo truth is the `RunInventory` ownership graph.
- Required property:
  - One plan owns the per-survivor activity record (current activity, target, stage, reason and cargo item IDs), keyed by survivor ID. Cargo references are item IDs only, never copies of ownership.
  - One plan owns structure completed tier, health and order. 07-13 extends it rather than duplicating "last completed tier".
  - Role stays on `Survivor.Role`.
- Suggested route: Make 07-03's activity record the shared NPC activity state, and make 07-10's structure state the single tier and health record. Restate 07-13/07-14/07-16/07-17 artifacts as extensions.

### C-15: Plan analog clauses and 07-RESEARCH/07-PATTERNS describe the pre-Phase 6 code
- Severity: MEDIUM
- Affected plans: 07-13 to 07-22 (binding clause), 07-18, 07-21, 07-22, 07-24 (analog paragraphs). All plans @-include 07-RESEARCH and 07-PATTERNS.
- Evidence (stale claim → delivered fact):
  - "never substitute FoundationSession movement or inspection fixtures" (07-13:91 … 07-22:90) → `FoundationSession`/`RunPublication` is now the delivered writer to extend. Only the legacy `TryAccept(FoundationMovementCommand)`/`Advance` movement path and the inspection samples are off-limits.
  - "CampSaleQuote follows src/core/FoundationSnapshot.cs detached validated publication … ExampleStateStore … FoundationMovementTests … tools/phase3/catalog.cjs" (07-18:103; also 07-21:100, 07-22:100, 07-24:111) → the delivered detached state is `RunSnapshotDocument`/`RunSnapshotCodec` (06-08 contract). The delivered commit pattern is `TryPublish`/`PublishInventory`. Unchanged-root test analogs are `tests/verification/Phase06SnapshotTests.cs`, `Phase06StashTests.cs` and others.
  - 07-PATTERNS:51-86 says "`FoundationSession.cs` (189 lines) … lines 74–85 … `_snapshot`" → the file has 1061 lines. `TryAccept` is at `:235-256` with lease checks, and `Step` at `:260-280` with the projectile, population and FinishStep pipeline.
  - 07-PATTERNS:125-142 and 07-RESEARCH:157,199,257 cite `FoundationCoordinator.cs:77-107,116-134,161-200` → the coordinator is now split into `FoundationCoordinator.cs` (542 lines) plus `.Admission`, `.GuestPublication`, `.Lifetime` and `.RunWire` partials. The run command and readback API is in `FoundationCoordinator.RunWire.cs:13-98`.
  - 07-PATTERNS:182-197 and 07-RESEARCH:339-353 give the input analog `FoundationInput.SetContext` → Phase 6 delivered `FoundationInput.WorldAllowed(alive, focused, popup, panel, guiFocused)` (`FoundationInput.cs:16-19`), fed by `FoundationWorldInput.cs:109` and workspace `CapturesWorld`.
  - 07-PATTERNS:245-256 says "No Analog Found" for NpcEquipment, HaulingReservations and NpcJobs → the Phase 6 analogs are `RunItemTransfer`, `RunStash`, `RunItemActions`, `RunExternalAccess`, `RunDeathAndLoot`, `RunCombat`, `RunProjectiles`, `RunVitals`, `RunLocomotion` and `RunSuccession`.
  - 07-PATTERNS:209 assigns food/wildlife to a new consumer → DT-08 is already parsed by `RunDefinitions.ReadFood` (C-08).
  - 07-RESEARCH:383-384 says "Current Core session is movement-only; Phase 6 status says implementation pending" → Phase 6 is complete (06-VERIFICATION passed 2026-11-30).
- Required property: The revised plans and the regenerated 07-PATTERNS/07-RESEARCH sections cite the delivered Phase 6 files and current line ranges listed in "Delivered predecessor contracts". The binding clause names FoundationSession as the writer to extend.
- Suggested route: Regenerate 07-PATTERNS from the current tree (gsd-pattern-mapper), and replace the analog paragraphs in 07-18, 07-21, 07-22 and 07-24 with references to it.

### C-16: The 07-18 wording could be read as editing the kept inspection hub's sale sample
- Severity: LOW
- Affected plans: 07-18.
- Evidence: 07-18:104 says "Override inspection quantity/confirmation behavior in production". PROJECT.md:179 says "Keep the inspection hub after release … must stay buildable and usable; no phase may plan its removal". The sale sample lives in `game/inspection/CampLayouts.cs` (unchanged since planning).
- Required property: State that the production `CampSalesView` replaces the sample behavior only in production. `game/inspection/CampLayouts.cs` and the `game/content/ui/camp-panels.json` samples stay unchanged and buildable.
- Suggested route: Reword to "Do not copy the inspection quantity/confirmation behavior into production; leave the inspection sample unchanged".

## Overlaps noted for the other audit scopes (not counted above)

- 05-CONTEXT D-41 (`:122`): edges are Tier-1 unit tests named `Phase07_E###_*`, checked by `tools/game-tests/edge-check.cjs 7`, with no per-edge catalog rows. This conflicts with the per-edge cases `camp.<feature>.E###` and `camp.acceptance.E164` (rendered) in 07-13 to 07-23 and 07-COVERAGE:326. Testing-model audit.
- Phase 5 delivered one shared runner (`tools/game-tests/check.cjs`, no `--headless`/`--rendered`/`--selection` flags). The plans use a new `tools/phase7/check.cjs` (07-01-T2). They also cite `node tools/phase3/check.cjs --case core.authority`, now `lan-checks.core.authority` and `gameplay-checks.core.authority` via game-tests. 07-24:126 cites `node tools/phase1/check.cjs --group docs`, now `node src/godot-game/tools/verification/check.cjs --group docs` (06-24-SUMMARY:189). Testing-model and relocation audits.
- `dotnet build KingdomZombies.slnx …` "invoked from repository root" (every plan's `<verification>`). The solution is at `src/godot-game/KingdomZombies.slnx`. Relocation audit.
- New-file paths `src/core/…`, `src/godot-game/camp/…` and `tests/phase1/…` lie outside the current projects. The Godot project root is now `src/godot-game/game/`, and tests are in `src/godot-game/tests/verification/`. Relocation audit.
- 05-CONTEXT D-43 (`:124`) says new evidence needs no hash bindings. Existing bound checks still fail on drift (see C-13), so the evidence-process audit should reconcile the two.

## Could not check

- `07-CONTRACTS.md` does not exist; 07-01 produces it. My findings should be recorded there if the revision keeps it as the binding record.
- Nothing was built, run or launched, so the predecessor edits implied above are not compile-checked.
- The per-edge witness content of 07-COVERAGE and 07-VALIDATION was not checked beyond the D-49 and E164 references.
- The availability of every Phase 4 produced art and audio reference named for tiers, ruins, animals and cues was not checked.
- Phase 4 closure items that are not Phase 5/6 contracts were not audited, for example named listening moved to Phase 9 (04-CLOSURE-EXCEPTION:44).


---

