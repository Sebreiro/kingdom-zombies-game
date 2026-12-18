---
phase: quick-261218-h68
verified: 2026-12-18T00:00:00Z
status: passed
score: 9/9 must-haves verified
covered_files: [".github/workflows/basic-checks.yml",".planning/quick/261218-h68-fix-audio-feasibility-and-media-conversi/261218-h68-01-PLAN.md",".planning/quick/261218-h68-fix-audio-feasibility-and-media-conversi/261218-h68-01-SUMMARY.md",".planning/quick/261218-h68-fix-audio-feasibility-and-media-conversi/261218-h68-02-PLAN.md",".planning/quick/261218-h68-fix-audio-feasibility-and-media-conversi/261218-h68-02-SUMMARY.md",".planning/quick/261218-h68-fix-audio-feasibility-and-media-conversi/261218-h68-03-PLAN.md",".planning/quick/261218-h68-fix-audio-feasibility-and-media-conversi/261218-h68-03-SUMMARY.md",".planning/quick/261218-h68-fix-audio-feasibility-and-media-conversi/261218-h68-04-PLAN.md",".planning/quick/261218-h68-fix-audio-feasibility-and-media-conversi/261218-h68-04-SUMMARY.md",".planning/quick/261218-h68-fix-audio-feasibility-and-media-conversi/261218-h68-05-PLAN.md",".planning/quick/261218-h68-fix-audio-feasibility-and-media-conversi/261218-h68-05-SUMMARY.md",".planning/quick/261218-h68-fix-audio-feasibility-and-media-conversi/261218-h68-PLAN.md","AGENTS.md","docs/architecture/repository-layout.md","docs/code/README.md","docs/content/README.md","docs/content/fields.md","docs/content/production.md","docs/workflow/cleanup.md","docs/workflow/foundation-checks.md","docs/workflow/lan-foundation-checks.md","docs/workflow/local-testing.md","docs/workflow/phase4-layout-integration.md","docs/workflow/setup.md","docs/workflow/verification.md","specs/0.1/assets-and-resources.md","src/godot-game/core/content/CompletedIndexReader.cs","src/godot-game/core/content/PackLinkCheck.cs","src/godot-game/game/content/config/local-preferences.json","src/godot-game/game/content/config/portals-assaults.json","src/godot-game/game/content/config/presentation.json","src/godot-game/game/content/config/session-save.json","src/godot-game/game/content/fixtures/crowds.json","src/godot-game/game/content/fixtures/world-states.json","src/godot-game/game/content/pack-index.json","src/godot-game/game/content/packs/compatibility.json","src/godot-game/game/content/packs/delivery.json","src/godot-game/game/content/packs/guards.json","src/godot-game/game/content/packs/player-identities.json","src/godot-game/game/content/packs/text-data.json","src/godot-game/game/content/packs/ui-kit.json","src/godot-game/game/content/schema/fields-foundation.json","src/godot-game/game/content/schema/fields-items-combat.json","src/godot-game/game/content/schema/fields-zombies.json","src/godot-game/production/assets/export-profile.json","src/godot-game/production/assets/export-toolchain.json","src/godot-game/tests/verification/ContentNativePermissionTests.cs","src/godot-game/tests/verification/EngineRun.cs","src/godot-game/tests/verification/FoundationLanRunnerTests.cs","src/godot-game/tests/verification/WorkspacePaths.cs","src/godot-game/tools/README.md","src/godot-game/tools/asset-pipeline/case-support.cjs","src/godot-game/tools/asset-pipeline/cases/animation.cjs","src/godot-game/tools/asset-pipeline/cases/audio.cjs","src/godot-game/tools/asset-pipeline/cases/bodies-a.cjs","src/godot-game/tools/asset-pipeline/cases/bow-work.cjs","src/godot-game/tools/asset-pipeline/cases/census.cjs","src/godot-game/tools/asset-pipeline/cases/corpses.cjs","src/godot-game/tools/asset-pipeline/cases/data-camp.cjs","src/godot-game/tools/asset-pipeline/cases/data-campaign.cjs","src/godot-game/tools/asset-pipeline/cases/data-foundation.cjs","src/godot-game/tools/asset-pipeline/cases/export-portability.cjs","src/godot-game/tools/asset-pipeline/cases/export-profile.cjs","src/godot-game/tools/asset-pipeline/cases/hub.cjs","src/godot-game/tools/asset-pipeline/cases/integration.cjs","src/godot-game/tools/asset-pipeline/cases/items.cjs","src/godot-game/tools/asset-pipeline/cases/main-buildings.cjs","src/godot-game/tools/asset-pipeline/cases/provenance.cjs","src/godot-game/tools/asset-pipeline/cases/runner.cjs","src/godot-game/tools/asset-pipeline/cases/text-data.cjs","src/godot-game/tools/asset-pipeline/cases/ui-inventory.cjs","src/godot-game/tools/asset-pipeline/cases/ui-kit.cjs","src/godot-game/tools/asset-pipeline/cases/world.cjs","src/godot-game/tools/asset-pipeline/check.cjs","src/godot-game/tools/asset-pipeline/content.cjs","src/godot-game/tools/asset-pipeline/evidence.cjs","src/godot-game/tools/asset-pipeline/export.cjs","src/godot-game/tools/asset-pipeline/python.cjs","src/godot-game/tools/asset-pipeline/required-cases.json","src/godot-game/tools/asset-pipeline/scenarios.cjs","src/godot-game/tools/asset-pipeline/shared-files.test.cjs","src/godot-game/tools/game-tests/catalog.cjs","src/godot-game/tools/game-tests/catalog.json","src/godot-game/tools/gameplay-checks/check.cjs","src/godot-game/tools/gameplay-checks/evidence.cjs","src/godot-game/tools/gameplay-checks/runner-fixture.cjs","src/godot-game/tools/godot-engine.cjs","src/godot-game/tools/godot-engine.test.cjs","src/godot-game/tools/lan-checks/catalog.cjs","src/godot-game/tools/lan-checks/check.cjs","src/godot-game/tools/lan-checks/evidence.cjs","src/godot-game/tools/lan-checks/network.cjs","src/godot-game/tools/lan-checks/runner-fixture.cjs","src/godot-game/tools/verification/bootstrap.cjs","src/godot-game/tools/workspace-paths.test.cjs"]
covered_digest: "v4:sha256:4d4c357e71d32f5f6f2c9fec9c3cd0401e61584ebad137465a7b10903b1ea5f2"
behavior_unverified: 0
overrides_applied: 0
---

# Quick task 261218-h68: Verification Report

**Goal (creator):** tests reproduce on a fresh clone and never depend on previous-phase resources; the failing backlog 999.13
cases are deleted (not fixed); the 14 source zips and everything linked to them are removed; no test or gate pins a Git
commit; Godot is found through `KZ_GODOT` or `PATH` with a version check; release-build tests are kept with an export-template
setup step; the rule is documented in `docs/workflow/local-testing.md` and linked; lost proof is recorded in REQUIREMENTS.md;
ROADMAP 999.13 retired.

**Verified at:** branch `feature/261218-h68-fresh-clone-asset-tests`, HEAD `9c617695` (base `origin/dev` `0f449542`), worktree
`D:/GitWorktrees/KingdomZombies/kz-261218-h68-fresh-clone-asset-tests`.
**Status:** passed
**Re-verification:** No (initial verification)

## Goal Achievement

### Observable Truths

| # | Truth | Status | Evidence |
| --- | --- | --- | --- |
| 1 | Tests reproduce on a fresh clone and read no previous-phase resources (`.phase*`, `.local/temp`, `.local/runs` of earlier runs, `04-23-current-model`, donor folders, `production/phase4` archives) | VERIFIED | Searches of `src/godot-game` (non-JSON) for `.phaseN/`, `04-23-current-model`, `KindomCrown`, `D:/Work` return only the three allowed kinds: the `PUBLICATION_ROOT_DENIED` negative control (`provenance.cjs:241`), the export trace denial regex and its test (`export.cjs:369`, `export-guards.test.cjs`), and the workspace cleanup and migration maps and fixtures. No read of `.local/temp/asset-pipeline`, `checkpoints/` or `normalized-index` remains. Shared-root reads are only setup-provided items: pwsh, the pinned Python, the export templates file, the optional Linux VM. `ContentNativePermissionTests.cs` reads only the strict-build output and tracked game files. Independent evidence: GitHub Actions run 50359672612, on a fresh runner checkout of head `9c617695`, passed both jobs (windows-2025, ubuntu-24.04) |
| 2 | The nine backlog 999.13 cases are deleted, not fixed | VERIFIED | `asset-pipeline/check.cjs --list` gives 54 cases. None of `export.layout`, `audio.feasibility`, `media.conversion`, `media.scale`, `bodies.b-wide`, `bodies.complete-fit`, `buildings.defense-state`, `export.profile`, `runner.prelaunch-source` (or the other 12 deleted ids) appears anywhere in `src`, `docs`, `AGENTS.md` or `README.md`. Case modules `export-layout.cjs`, `media.cjs`, `audio-feasibility.cjs`, `bodies-b.cjs`, `defenses.cjs` and `export-feasibility.cjs` are deleted. The only `runner.selection` hit is an unrelated verification-runner C# case in `RunnerContractTests.cs` |
| 3 | The 14 source zips and everything linked to them are removed | VERIFIED | `git ls-files '*.zip'` returns nothing. `git diff --name-status` shows all 14 `production/assets/*.zip` deleted, plus the extractor scripts `extract-media.py`, `extract-audio.py`, `run-extractor.py` and `run-pinned-recipe.py`, and the orphan records `audio-feasibility.json`, `listening-route.md` and `export-layout-origin.json`. No `.zip` reference remains in tool or test code apart from generic file-extension lists. `pack-index.json` has 0 `.zip` entries; its three `authoring` rows are the tracked JSON records. No `"sourceBundle"`, `"sourceArchive"` or `"commonBundle"` field remains (`commonBundleSha256` stays as a recorded hash, as the plan intends). The `PackLinkCheck.cs` authoring arm and the 64 MiB audio-zip size exception in `CompletedIndexReader.cs` are removed. The authoring commands (`--prepare`, `--approve-actions`, `--prepare-interface`, `--export-tracer`, `--replay-tracer`) are gone from code and docs |
| 4 | No test or gate pins a Git commit | VERIFIED | `sourceRevision` has 0 hits. `ef9e58c` has 0 hits. No 40-hex or 7–12-hex string literal in tool or test code is a commit. The one 40-hex JSON value is `toolchain.json` `provenance.commit`, the Godot upstream source commit; no code reads it. The remaining `git show`, `ls-tree` and `merge-base` uses take HEAD, the merge-base of a user-given `--base`, or an explicit `--base` argument (`catalog.cjs`, `game-tests/check.cjs`, `rebind-gates.cjs`, `evidence.cjs`): these are allowed runner gates. `--verify-completion`, `--verify-platforms`, `--record-interruption`, `WHOLE_PHASE_REVIEW`, `revisions.cjs` and `inherited.cjs` are all gone. The `data.*` cases read `specs/0.1/initial-spec.md` from the checkout |
| 5 | Godot is found through `KZ_GODOT` or `PATH` with a version check; no bootstrap download or hash check | VERIFIED | `tools/godot-engine.cjs` checks `KZ_GODOT` (absolute path of an existing file) first, then `godot` or `godot.exe` on `PATH`, and accepts the build only when `--headless --version` prints `4.7.2.stable.mono.official` (optionally followed by a dot and a build id). Every Node Godot user goes through it: asset-pipeline check, evidence, scenarios and export; the cases audio, census, export-portability, export-profile, hub and items; gameplay-checks; lan-checks/network; bootstrap. `EngineRun.cs` applies the same rule in C#. No non-test `.tools('godot')`, `.local/tools/godot` or Godot exe-hash lookup remains. `bootstrap.cjs` has no Godot download. `node --test godot-engine.test.cjs`: 11/11 pass |
| 6 | The release-build tests are kept, with an export-template setup step | VERIFIED | `phase06.packaged` is in `game-tests/catalog.json` (tier 2). `export.portability`, `export.hub-consumer` and `export.profile-boundaries` are in the asset case list. `godot-engine.cjs exportTemplates()` reads `.local/downloads/export-templates/Godot_v4.7.2-stable_mono_export_templates.tpz` from the shared root, and `export.cjs templates()` checks `templates/version.txt`. setup.md "Export templates" gives the official download URL, the destination folder and an optional SHA-512 check |
| 7 | The fresh-clone rule is documented in `docs/workflow/local-testing.md` and linked | VERIFIED | The section "Test inputs on a fresh clone" (local-testing.md lines 77–87) says there is no exception, lists the three allowed input kinds and forbids `.phase*`, `.local/temp`, earlier `.local/runs`, donor folders, old archives and commits outside the current history. It is linked from `AGENTS.md:22`, `docs/code/README.md:20`, `docs/workflow/verification.md:11` and `docs/workflow/cleanup.md:64` |
| 8 | The lost proof is recorded in REQUIREMENTS.md, and the spec says the published assets are the source of truth, with no commit cited | VERIFIED | `REQUIREMENTS.md:361-370` has the "Amended 2026-12-18 (quick 261218-h68)" bullet. It lists the ASSET-01 trace, the 21 deleted cases, H16 and D-02/13–18/21–23/31/32, the AC-15/AC-12 losses, the commit-pinned gates, the zip-only controls, the Phase 2 and 3 completion commands, the 89 C# cases and the Godot hash checks. ASSET-01 (line 61) and its traceability row (line 402) are amended. In `specs/0.1/assets-and-resources.md`, the assets text and DT-19 say the published assets are the source of truth and the originals remain only in Git history. The added lines contain no commit hash |
| 9 | ROADMAP 999.13 is retired | VERIFIED | `ROADMAP.md:813` reads "Phase 999.13: … (RETIRED)". It gives the outcome (four stale zip paths, five missing Phase 4 inputs, all nine deleted) and the note that the hub title's "ù" is a console code-page rendering of the em dash. 999.16 is removed |

**Score:** 9/9 truths verified (0 present, behavior-unverified)

### Required Artifacts

| Artifact | Expected | Status | Details |
| --- | --- | --- | --- |
| `src/godot-game/tools/godot-engine.cjs` | One Godot locator for the Node tools | VERIFIED | Substantive (108 lines), used by 15 call sites, has its own test (11/11) |
| `src/godot-game/tests/verification/EngineRun.cs` | The same rule in C# | VERIFIED | `LocateEngine`, `SearchPath`, `ConsoleOf`, `VersionLine` |
| `src/godot-game/tools/asset-pipeline/case-support.cjs` | Helpers moved out of deleted modules | VERIFIED | Used by `text-data.cjs` and others (`isolated()`) |
| `docs/workflow/local-testing.md` | Fresh-clone rule | VERIFIED | Section at line 77 |
| `docs/workflow/setup.md` | Godot and export-templates steps | VERIFIED | Sections "Godot" and "Export templates" |
| `.github/workflows/basic-checks.yml` | CI installs Godot, checks SHA-512, sets `KZ_GODOT` | VERIFIED | "Install Godot" step; CI run 50359672612 green on `9c617695` |
| `.planning/REQUIREMENTS.md`, `.planning/ROADMAP.md`, `specs/0.1/assets-and-resources.md` | Records | VERIFIED | See truths 8 and 9 |

### Key Link Verification

| From | To | Via | Status |
| --- | --- | --- | --- |
| Asset, gameplay and LAN tools, bootstrap | `godot-engine.cjs` | `require('../godot-engine.cjs').locate()` | WIRED (15 call sites) |
| `export.cjs templates()` | Shared downloads export templates | `godot-engine.cjs exportTemplates(ROOT)` | WIRED |
| AGENTS.md, code index, verification.md, cleanup.md | local-testing.md#test-inputs-on-a-fresh-clone | Markdown links | WIRED |
| CI workflow | `toolchain.json archives` | node reads url/sha512; `KZ_GODOT` written to `GITHUB_ENV` | WIRED |

### Behavioral Spot-Checks

| Behavior | Command | Result | Status |
| --- | --- | --- | --- |
| Godot locator rules | `node --test src/godot-game/tools/godot-engine.test.cjs` | 11 pass, 0 fail | PASS |
| Asset bindings agree after removals | `node src/godot-game/tools/verification/asset-bindings.cjs --check` | `PASS asset-bindings valid=180` | PASS |
| Asset case count, no deleted id | `node src/godot-game/tools/asset-pipeline/check.cjs --list` | 54 cases; 0 of 21 deleted ids present | PASS |
| Catalog and floors consistent (shrink guard) | `node --test src/godot-game/tools/game-tests/catalog.test.cjs` | 42/42 pass; `FLOORS` unchanged (`rules 365, engine 13, runner 32, pins 25, docs 40, state 44, control 4`) | PASS |
| Verification runner and workspace paths | `node --test verification/check.test.cjs workspace-paths.test.cjs asset-pipeline/export-guards.test.cjs` | 26/26 pass | PASS |
| Fixed case tables name only live cases | `integration.cjs --self-test`, `export-profile.cjs --self-test` | 1/1 each | PASS |
| Fresh-clone CI on final head | `gh run view 50359672612` | success on windows-2025 and ubuntu-24.04, head `9c617695` | PASS |
| Full suite (`--pr`, tier 1, tier 2, `verification --all`, node sweep) | Not run (by instruction) | Executor-reported in 05-SUMMARY: run ids 9e3b98c2, f5ad5188, bf095779 then 1c35a6ee (`--failed`), 5ced268d, cd194e1d then 64bb98b1, 6483c30b | SKIP (executor evidence; the run folders were deleted by task-end cleanup) |

### Probe Execution

Not applicable: the task declares no `probe-*.sh`.

### Requirements Coverage

| Requirement | Description | Status | Evidence |
| --- | --- | --- | --- |
| QUICK-261218-H68 | Every test reproducible on a fresh clone (backlog 999.13) | SATISFIED | Truths 1–9 |
| ASSET-01 (amended) | Published assets are the source of truth; source-bundle proof retired | SATISFIED | REQUIREMENTS.md lines 61, 362, 402 |

### Anti-Patterns Found

| File | Line | Pattern | Severity | Impact |
| --- | --- | --- | --- | --- |
| `src/godot-game/production/assets/export-toolchain.json` | 8, 11 | `archive.path` still names `.phase1/cache/phase4-exports/...tpz` | Info | Stale record text. Only `workspace-migrate.cjs` reads `archive` (legacy move map); the export checks use `godot-engine.cjs exportTemplates()`. No test reads the path |
| `src/godot-game/production/assets/tracer-source.json` | 22 | `preservation.locator` names the donor folder `D:\Work\Games\KindomCrown\...` | Info | Recorded origin text; no code reads `locator` |
| Game data (`animation/*.json`, `delivery.json`, `ui-identity.json`, `guards.json`) | — | Text that names `production/phase4/*.zip` as origin (`retainedSources`, `retainedArchive`) | Info | Kept on purpose (plan 3 "Kept"); no code reads these fields as files |
| `src/godot-game/core/content/CompletedIndexReader.cs` | 113 | `authoring` role still requires the `production/phase4/` prefix | Info | This is the logical name of `production/assets/` (`layout.cjs`); the three remaining authoring rows are tracked JSON records |

No `TBD`, `FIXME` or `XXX` markers in the added lines.

### Human Verification Required

None required for the verdict. Optional: the tier 2 and full-suite results come from the executor's run (the run folders were deleted by cleanup). An independent tier 2 run on a literal fresh clone would also exercise the 1.2 GB export-templates setup step from scratch.

### Gaps Summary

No gaps. Every part of the goal is in the code:

- The forbidden inputs are gone from tools and tests.
- The 21 cases (including all nine from 999.13) are deleted everywhere.
- The zips and their dependents are removed.
- No commit is pinned.
- Godot is found through `KZ_GODOT` or `PATH` with a version check, in both Node and C#.
- The release-build tests remain, with a documented templates step.
- The rule is written and linked.
- The lost proof and the 999.13 retirement are recorded.

Independent CI on a fresh runner checkout of the final head passed on Windows and Linux. The remaining items are informational: stale origin text in two production records and in game data, which no code reads.

---

_Verified: 2026-12-18_
_Verifier: Claude (gsd-verifier)_
