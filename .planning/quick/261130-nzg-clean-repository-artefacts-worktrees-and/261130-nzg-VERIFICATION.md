---
phase: quick-261130-nzg
verified: 2026-11-30T17:20:00Z
status: gaps_found
score: 7/8 must-haves verified
covered_files:
  - ".planning/quick/261130-nzg-clean-repository-artefacts-worktrees-and/261130-nzg-PLAN.md"
  - ".planning/quick/261130-nzg-clean-repository-artefacts-worktrees-and/261130-nzg-SUMMARY.md"
  - "docs/workflow/ai-collaboration.md"
  - "docs/workflow/cleanup.md"
  - "docs/workflow/local-testing.md"
  - "docs/workflow/setup.md"
  - "docs/workflow/verification.md"
  - "src/godot-game/tools/README.md"
  - "src/godot-game/tools/asset-pipeline/check.cjs"
  - "src/godot-game/tools/workspace-cleanup.cjs"
  - "src/godot-game/tools/workspace-cleanup.test.cjs"
  - "src/godot-game/tools/workspace-paths.cjs"
  - "src/godot-game/tools/workspace-paths.test.cjs"
covered_digest: "v4:sha256:7c805a6dba8d1d0763e77a2c6938c48140f3f6ec97cc9ce751bdf21c279b0b6d"
behavior_unverified: 0
overrides_applied: 0
re_verification:
  previous_status: passed
  previous_score: 8/8
  reason: "Review-fix commits fa1d847 and 3104ca4 landed after the previous report"
  gaps_closed: []
  gaps_remaining: []
  regressions:
    - "Truth 7: the latest-run-per-check rule was removed from cleanup.md, local-testing.md and verification.md by the WR-01 fix (3104ca4)"
gaps:
  - truth: "`docs/workflow/cleanup.md` has a `## During a task` section with free-space thresholds before heavy steps, deletion of superseded runs and temporary copies after each plan, wave or repair iteration once the evidence is recorded, the latest-run-per-check rule, CLI-home deletion and the no-persistent-environment rule with the dotnet cause. `ai-collaboration.md` and `local-testing.md` link to it. `local-testing.md` and `verification.md` carry the dated creator-approved amendment. The docs check group passes."
    status: partial
    reason: "Commit 3104ca4 (the WR-01 fix) replaced the latest-run-per-check rule with a different one. Superseded runs now keep every report, summary, log, observation and image until task end, and only named bulky payload is deleted. The removed rule was a creator decision recorded in 261130-nzg-CONTEXT.md: 'never keep more than the latest run per check unless a record cites it'. The plan's done criterion required that neither amended doc keep the old preserve-until-task-end wording, but local-testing.md:70 now begins 'Preserve original reports ... until the task ends'. The amendment text in local-testing.md:9 and verification.md:15 was reworded to the new rule and still says 'creator-approved on 2026-11-30', with no record that the creator approved the new content. The change looks deliberate and technically correct: gameplay-checks --complete, the LAN checks and game-tests --failed read superseded reports. Only the creator can accept it."
    artifacts:
      - path: "docs/workflow/cleanup.md"
        issue: "The 'Keep only the latest run per check' rule and the 'superseded run folders: delete' row are gone (lines 26-56 now keep all reports and delete named payload only)"
      - path: "docs/workflow/local-testing.md"
        issue: "Lines 9 and 70: the amendment, labelled creator-approved, now states a keep-all-reports rule that differs from the CONTEXT decision. Line 70 restores the preserve-until-task-end wording"
      - path: "docs/workflow/verification.md"
        issue: "Line 15: the amendment, labelled creator-approved, now says 'Preserve the reports of earlier attempts' instead of 'Keep the latest run per check'"
    missing:
      - "A creator decision. Either accept the keep-reports/delete-payload rule (add the override below and confirm the reworded 2026-11-30 amendment text) or choose another rule. Do NOT simply restore the removed sentence: that reintroduces review finding WR-01 (it breaks gameplay-checks --complete, the LAN-check failed-report rule and game-tests --failed)."
---

# Quick Task 261130-nzg: Verification Report

**Task goal:** Clean repository artefacts, worktrees and agent temp data; add a during-implementation disk cleanup rule
**Verified:** 2026-11-30 (local 18:05-18:20 +0100), at HEAD 3104ca4 on `feature/261130-nzg-disk-cleanup`
**Status:** gaps_found (one creator decision; no code defect)
**Re-verification:** Yes. The previous report (passed, 8/8) predates the review-fix commits fa1d847 and 3104ca4. Every truth was re-checked against the current tree and machine state.

## Goal Achievement

### Observable Truths

| # | Truth (PLAN must_haves) | Status | Evidence (checked live) |
| --- | --- | --- | --- |
| 1 | No legacy `.phase1`-`.phase4`, no `bin/obj/.godot`, no `.planning/tmp/`, no empty `src/core`, `src/multiplayer-abstractions`, `tests`, `tools`; `.local/tools`, `.local/downloads`, `.local/nuget` remain; the `--build` dry run reports 0 outputs | VERIFIED (equivalent observation) | Before any verifier run: `ls -d` on all 11 paths returned "No such file or directory". `.local` held only `downloads`, `nuget` and `tools`. `find` showed no `bin`/`obj`/`.godot` outside `.git`/`.local` except the tracked `.claude/gsd-core/bin` and `.codex/gsd-core/bin`. `git status --ignored` listed only `.gsd/`, `.local/` and `.planning/state.json`, all on the command's keep list. The permission classifier blocked the cleanup dry run itself, so the "0 outputs" line was not observed in this pass. Every location the command plans to delete was observed absent instead |
| 2 | `git worktree list` shows only the main checkout; hopeful-austin, eager-ellis and the orphan are gone, with no `--force` and no lost work | VERIFIED (regression check) | `git worktree list --porcelain` lists one entry, `D:/Work/Games/KingdomZombies` at 3104ca4. `.claude/worktrees` and `D:/GitWorktrees/KingdomZombies` are empty. The "no lost work" evidence from the previous pass is unchanged (PR #10 `headRefOid`, `origin/dev` ancestry) |
| 3 | Local branches are exactly `dev`, `main`, `archive/05-scope-amendment`, `feature/261130-nzg-disk-cleanup`; containment gate; no remote branch deleted | VERIFIED (regression check) | `git branch --list` shows exactly those 4. `git branch -r` still lists `origin/feature/261123-orf-*` and `origin/feature/261123-tfx-*` |
| 4 | User Path holds exactly the 3 real entries; backup outside the repo; still 3 after the docs check ran `dotnet` in a never-run CLI home | VERIFIED | `reg query HKCU\Environment /v Path`: `REG_EXPAND_SZ`, 3 entries, the same before and after the verifier's docs run. Before that run `.local/temp/cli-home` did not exist. The run created `.local/temp/cli-home/.dotnet/10.0.404.dotnetFirstUseSentinel` and no `*.toolpath.sentinel`. The backup `D:\EnvVariables\path-backup-2026-11-30.txt` begins with `ExpandString` and then the raw old value |
| 5 | `isolationEnv`, `--print-env` and the asset-pipeline `environment()` set the three opt-outs even when the parent says otherwise; tests cover it | VERIFIED | `workspace-paths.cjs:114-131`: the keys now come after both `...process.env` and `...extra`, so a caller cannot override them (IN-01). `ISOLATION_KEYS` (line 255) includes them. `check.cjs:154` sets them after the `DOTNET_` strip. The test "isolationEnv and the asset-pipeline environment turn off the first-run PATH and certificate writes" passes opposing values through both the parent and `extra`, and it passes. No `isolationEnv` caller sets these keys to other values (grep of all 15 callers) |
| 6 | The cleanup command's first lines report free space on both drives; tests check the line | VERIFIED | `freeSpace(root)` is logged right after the header in `execute()` and in `executePaths()`. `--apply` also logs `Free space after cleanup` (lines 601, 689). The tests assert both lines (`workspace-cleanup.test.cjs:69`, `:321`) and pass |
| 7 | `cleanup.md ## During a task` has thresholds, per-iteration deletion of superseded runs and temp copies, **the latest-run-per-check rule**, CLI-home deletion, the no-persistent-env rule with the dotnet cause; links; dated creator-approved amendments; the docs check passes | FAILED (partial; looks intentional, creator decision needed) | Present: the 20/10 GiB threshold table, record-then-delete after each plan/wave/repair, a deletion table (payload of superseded runs, temp control copies with their CLI homes, per-case `home` CLI homes), the `#processes-and-environment` dotnet cause, links from ai-collaboration.md:20 and local-testing.md:9/18/70, dated amendments at local-testing.md:9 and verification.md:15, and `PASS 36/36` from the docs group. **Missing:** the latest-run-per-check rule. 3104ca4 replaced it with "keep every report ... including those of superseded runs, until task end", which contradicts the CONTEXT decision and the plan's done criterion. The amendments still say "creator-approved" over the new wording. See the gap and the override suggestion |
| 8 | SUMMARY records deletions with sizes, kept items and reasons, and free space on C: and D: before and after | VERIFIED | The SUMMARY "Free space" table and per-step tables are present. Live free space now: C: 13.0 GiB, D: 123.1 GiB (PowerShell `Get-PSDrive`), matching the SUMMARY final row |

**Score:** 7/8 truths verified (0 present but behavior-unverified)

### Override suggestion for truth 7

**This looks intentional.** The WR-01 review showed that deleting superseded reports breaks `gameplay-checks --complete` (it rejects missing repair baselines), the LAN-check rule to preserve failed reports until task end, and `game-tests --failed REPORT`. Reports are small, and the disk-heavy payload (`export`, `publish`, `source`, `imported-game`, per-case homes and package caches, control copies) is still deleted during the task, so the disk-saving intent holds. If the creator accepts the new rule and its "creator-approved 2026-11-30" amendment wording, add this to this file's frontmatter and re-run verification:

```yaml
overrides:
  - must_have: "`docs/workflow/cleanup.md` has a `## During a task` section with free-space thresholds before heavy steps, deletion of superseded runs and temporary copies after each plan, wave or repair iteration once the evidence is recorded, the latest-run-per-check rule, CLI-home deletion and the no-persistent-environment rule with the dotnet cause."
    reason: "Review WR-01: superseded reports are read by gameplay-checks --complete, the LAN checks and game-tests --failed, so the during-task rule keeps all reports until task end and deletes only named bulky payload with workspace-cleanup --path. The creator approved the reworded 2026-11-30 amendment."
    accepted_by: "<creator>"
    accepted_at: "<ISO timestamp>"
```

### Review findings (fa1d847, 3104ca4)

| Finding | Resolved? | Evidence |
| --- | --- | --- |
| WR-01 report chains | Yes | `cleanup.md:26-33` keeps every report, summary, log, observation, image and completion file until task end and names the readers. It now agrees with `lan-foundation-checks.md:56` ("Preserve failed reports until task end"), `shared-game-tests.md:24` step 4 and `foundation-checks.md:63-71`. Side effect: truth 7 regression (gap above) |
| WR-02 hand deletion and lock scopes | Yes | New `--path` mode (`workspace-cleanup.cjs:244-269` `planPaths`, `:569-603` `executePaths`). It accepts only entries strictly inside `.local/runs` or `.local/temp` and reuses `linkedComponent`, `lstat`, `hasTrackedFiles`, `isIgnored` and `keepReason`. After planning it checks `findLock(root) ?? findSharedLock(root)`, and one refusal deletes nothing. `removeInside` re-checks the containment and the links. It cannot be combined with `--build`, `--worktrees-only` or the worktree options. `cleanup.md:47-54` names all three lock scopes, and the `fs.rmSync` advice is gone. Tests: "--path deletes only the named entries ..." and "--path refuses unsafe or missing entries and any lock ..." cover the local, shared (from a linked worktree) and legacy locks, the outside/missing/nested-repository refusals and the all-or-nothing rule |
| WR-03 local-testing.md contradiction | Yes | `local-testing.md:70` is now 3 ordered steps (preserve until task end; during the task delete only payload; at task end record and delete), with no duplicate sentence. Links use recorded identities (revision, invocation, report hash) |
| IN-01 overridable guards | Yes | `...extra` comes before the three keys; the test passes opposing `extra` values; the title is narrowed to the two builders it checks |
| IN-02 free-space timing | Yes | `Free space after cleanup` is logged after `--apply` in both modes. USAGE (`workspace-cleanup.cjs:25-26`) and `cleanup.md:116` say "after its header ... again after deleting" |
| IN-03 vague rows | Yes, with a minor attribution slip | Folder names match the tool code: `templates`/`source`/`export`/`publish`/`portable`/`proof-build` in `export.cjs:46,517,537,539,563,568`; `imported-game` in `network.cjs:32`; per-case `home`/`temp`/`cache`/`packages`/`http-cache` in `check.cjs:148-151`; `lifecycle-red`, `compiled-proof` in `hub.cjs:553,564`; `tdd`, `audio-*` in `audio.cjs` and `runner.cjs`. Slip: the `*-package` folders (`hub-package`, `negative-package`) are written by `cases/export-portability.cjs`, not `export.cjs` as the table's "Written by" column says (Info) |

### Required Artifacts

| Artifact | Expected | Status | Details |
| --- | --- | --- | --- |
| `src/godot-game/tools/workspace-paths.cjs` | opt-outs in `isolationEnv` and `ISOLATION_KEYS` | VERIFIED | lines 127-129 and 255; cannot be overridden |
| `src/godot-game/tools/asset-pipeline/check.cjs` | opt-outs in `environment()` after the `DOTNET_` strip | VERIFIED | line 154 |
| `src/godot-game/tools/workspace-paths.test.cjs` | env-builder test | VERIFIED | passes, with opposing parent and `extra` values |
| `src/godot-game/tools/workspace-cleanup.cjs` | `statfsSync` free-space line | VERIFIED | `freeSpace(root, label)`, logged in both execution paths |
| `docs/workflow/cleanup.md` | `## During a task` | VERIFIED (exists, anchor resolves) | Content gap recorded under truth 7 |

### Key Link Verification

| From | To | Via | Status |
| --- | --- | --- | --- |
| `verification/check.cjs` | `workspace-paths.cjs` | `{ ...workspace.isolationEnv(root), ...}` (line 131); its extra keys do not touch the 3 opt-outs | WIRED |
| `lan-checks/revisions.test.cjs` | `workspace-paths.cjs` | `check.environment(project)` -> `lan-checks/check.cjs:38` spreads `isolationEnv` | WIRED (unchanged since the previous pass) |
| `workspace-paths.cjs` | `--print-env` shells | `printEnv` maps `ISOLATION_KEYS`, which includes the 3 keys; the test asserts the export lines | WIRED |
| `ai-collaboration.md` | `cleanup.md#during-a-task` | line 20 | WIRED |
| `local-testing.md` | `cleanup.md#during-a-task` | lines 9, 18, 70 | WIRED |

### Behavioral Spot-Checks

| Behavior | Command | Result | Status |
| --- | --- | --- | --- |
| Tools tests | `node --test src/godot-game/tools/workspace-paths.test.cjs src/godot-game/tools/workspace-cleanup.test.cjs` (Node 24.22.1) | tests 45, pass 45, fail 0, exit 0 | PASS |
| `--path` tests by name | the cleanup test file again with the spec reporter | both `--path` tests and the after-planning lock test pass | PASS |
| Docs group | `node src/godot-game/tools/verification/check.cjs --group docs` | `PASS 36/36 selected obligations`, exit 0 | PASS |
| Real-SDK Path control | user Path after the docs run in a fresh CLI home | 3 entries, unchanged; first-use sentinel, no toolpath sentinel | PASS |
| Cleanup dry run (`--build`) | `node src/godot-game/tools/workspace-cleanup.cjs --build` | blocked by the session's permission classifier; not run | SKIP (truth 1 shown by direct observation) |
| C: caches still gone | `ls -d` of the 6 cache targets | all absent | PASS |
| `git diff --check 16163c9..HEAD` | - | clean | PASS |

### Probe Execution

Not applicable: no probe scripts are declared.

### Requirements Coverage

| Requirement | Source Plan | Status | Evidence |
| --- | --- | --- | --- |
| QUICK-261130-NZG | 261130-nzg-PLAN.md | PARTIAL | Truths 1-6 and 8 hold; truth 7 needs the creator decision |

### Anti-Patterns Found

| File | Line | Pattern | Severity | Impact |
| --- | --- | --- | --- | --- |
| added lines in 16163c9..HEAD | - | TBD/FIXME/XXX/TODO/HACK | none | - |
| `docs/workflow/local-testing.md`, `docs/workflow/verification.md` | 9, 15 | The amendment, labelled "creator-approved on 2026-11-30", was reworded after approval to a different rule | Warning (part of the truth 7 gap) | Provenance claim not backed by a record |
| `docs/workflow/cleanup.md` | 39 | "Written by" for `*-package` names `export.cjs`; the folders come from `cases/export-portability.cjs` | Info | Attribution only |
| `261130-nzg-SUMMARY.md` | frontmatter | `plan_head_after: 18845f6` predates the review-fix commits | Info | Metadata only; the "Review fixes" section names fa1d847 and 3104ca4 |

### Info (non-blocking)

- **Outputs created by this verifier's runs (the orchestrator must clean them; the verifier is read-only):**
  - `.local/runs/` (holds `verification/fcd0e101-51a9-46bd-851e-d664075f57c8`)
  - `.local/temp/` (`cli-home` with a fresh `.dotnet`, `docs-cddb12a9-*`, `docs-e76b159a-*`, `MSBuildTemp*`, `VBCSCompiler`, random-name folders, about 80 `graph-*.log`, 3 `Microsoft.NET.Workload_*.log`)
  - `.local/locks/` (empty)
  - `src/godot-game/core/{bin,obj}`, `src/godot-game/tests/verification/{bin,obj}`, `src/godot-game/tools/code-rules/{bin,obj}`
  - Live processes started at 18:08:56/58 by the docs run: MSBuild node `dotnet.exe` PID 32344 and `VBCSCompiler.exe` PID 23588. Their TEMP is `.local/temp`, so stop them first (`dotnet build-server shutdown` under `--print-env` isolation), then run `node src/godot-game/tools/workspace-cleanup.cjs --apply --build`. The tools tests created no `.local` output. Nothing new appeared under `C:\Users\User\.dotnet`, `.nuget` or `AppData\Local\NuGet`.
- `--path` with two nested named entries works, because `rmSync` runs with `force: true`. A dry run that finds a lock but no refused path exits 0, the same as the full dry run. Neither is a defect.

### Human Verification Required

None beyond the creator decision recorded as the gap.

### Gaps Summary

The cleanup itself (truths 1-4, 8) and the tool hardening (truths 5, 6) hold at HEAD 3104ca4, and all six review findings are resolved. The tests pass 45/45 and the docs group passes 36/36.

One gap remains. It is a contract mismatch, not a code defect. The WR-01 fix replaced the creator-decided "latest run per check" rule with "keep every report until task end, delete only bulky payload with `--path`", and kept the "creator-approved 2026-11-30" label on the reworded amendments. The new rule is consistent with the tools and the other workflow docs, and reverting it would reintroduce WR-01. The resolution is for the creator to accept the override above, or to choose another rule. It does not need a gap-closure plan that restores the old sentence.

---

_Verified: 2026-11-30_
_Verifier: Claude (gsd-verifier)_
