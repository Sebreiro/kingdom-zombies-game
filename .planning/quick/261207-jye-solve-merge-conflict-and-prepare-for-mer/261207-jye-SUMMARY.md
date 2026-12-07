---
phase: quick-261207-jye
plan: 01
subsystem: repository-integration
tags: [merge, pr-20, ac-08, asset-bindings, register-hashes]
status: complete
requires: [origin/dev af70f558 (Phase 7, #18), origin/dev 805db186 (#23, #21)]
provides: [merges of af70f558 and 805db186 into feature/261203-j2s-nuget-auto-restore, rebound asset cascade and ac-08 catalogs, PR 20 MERGEABLE with green CI]
affects: [PR 20]
key-files:
  modified:
    - .planning/STATE.md
    - docs/architecture/repository-layout.md
    - docs/workflow/setup.md
    - src/godot-game/game/content/pack-index.json
    - src/godot-game/game/content/packs/delivery.json
    - src/godot-game/tools/gameplay-checks/required-cases.json
    - src/godot-game/tools/verification/required-cases.json
decisions:
  - "The first run stopped before declaring PR 20 mergeable: dev advanced to 805db186 during the run and conflicted again in STATE.md and both required-cases catalogs. A follow-up executor then did the second merge."
  - "Removed one stale user PATH entry under the deleted kz-261203-j2s worktree, per docs/workflow/cleanup.md (first run)"
  - "Second merge: STATE.md conflict block resolved as the union of both sides (the PR's 261203-j2s row, then dev's 261205-vad and 261207-kwt rows). The rest of the file is dev's side."
  - "Second merge: the 33-case Tier C was not rerun, because the docs/code registers, their hashes and the asset catalog did not change. The second merge did change the ac-08 sourceSetSha256 and six caller repositorySha256 values those cases read; ac08-bindings --check and the ac08 rebind gate cover those digests (review WR-01)."
metrics:
  started: 2026-12-07T13:42:49Z
  completed: 2026-12-07T16:15:00Z
actuals:
  tasks: 3
  commits: 8
  commits_first_parent: 5
plan_head_before: a0b92a9109a9932010449455430527a745ea4131
plan_head_after: c0393d08d6bbb0c7a436b6928a8733040ba33602
---

# Quick 261207-jye Plan 01: Merge origin/dev into PR 20 Summary

origin/dev was merged into feature/261203-j2s-nuget-auto-restore twice, both times with plain merge commits.
- The first merge brought in af70f558 (Phase 7, #18).
- The second brought in 805db186 (#23, #21), because dev moved during the first run.

After each merge, the hash chains were rebound with the project tools. Tier A, B and C pass. The branch was pushed without force. **PR 20 is OPEN, MERGEABLE and CLEAN at c0393d08, with green CI on Ubuntu and Windows.** PR 20 is not merged.

## Commits

| SHA | Subject |
| --- | --- |
| b34de0aa | Merge origin/dev into feature/261203-j2s-nuget-auto-restore (parents a0b92a91, af70f558) |
| 90a23e44 | build(quick-261207-jye): rebind the asset catalog cascade after merging dev |
| d0db0dfa | build(quick-261207-jye): rebind the ac-08 stages and caller hashes after merging dev |
| 8de9d2a8 | Merge origin/dev into feature/261203-j2s-nuget-auto-restore (parents d0db0dfa, 805db186) |
| c0393d08 | build(quick-261207-jye): rebind the ac-08 stages after the second dev merge |

`git rev-list --count a0b92a91..HEAD` = 8: the five commits above plus dev's af70f558, 7a9e19e5 and 805db186, which the merges brought in. No current-replay commit was needed in either round.

## First merge (Task 1)

- origin/dev at merge time: af70f558ad9293d621400fbb64b4388f09b78192, the expected value.
- Live `--diff-filter=U` list: exactly the expected seven files.
  - `src/godot-game/tools/verification/required-cases.json`: 12 blocks resolved to dev's side at hunk level with `take-theirs.cjs`.
  - `src/godot-game/tools/gameplay-checks/required-cases.json`: 1 block resolved to dev's side, which keeps `childMs: 75000`.
  - `src/godot-game/game/content/packs/delivery.json`: 1 block resolved to dev's side, then rebound by asset-bindings.
  - `src/godot-game/game/content/pack-index.json`: 2 blocks resolved to dev's side, then rebound by asset-bindings.
  - `docs/architecture/repository-layout.md`: dev's `tools/` and `downloads/` rows plus the PR's `nuget/` row.
  - `docs/workflow/setup.md`: the PR's hook-launcher paragraph, a blank line, then dev's whole `## Shared Python and PowerShell` section.
  - `.planning/STATE.md`: dev's side for both blocks (Phase 7 complete, `status: completed`). The `| 261203-j2s |` row appears exactly once.
- Manual register hashes, computed as sha256 of the merged files with `rebind-registers.cjs`:
  - spans `docs/code/engine-generated-spans.json`: 3b3939cc…887b (x3) and 52b295fc…1174 (x0) became **96fb3599ce6919b58b7812d27bc69ac080a1588cd4dec5015d49548bceb3cd1e** (3 occurrences).
  - callsite `docs/code/generated-callsite-adaptations.json`: dc43a4cf…598d (x4) and 4e5b07f6…260c (x0) became **6c77566063973a37ac4d34e1c5ea0ba3d47920197134c6b715069a6a80d6f754** (4 occurrences).
  - Both values equal the research's expected merged values.
- Task 1 gates passed:
  - no conflict markers, and all four JSON files parse;
  - register hash counts spans=3, callsite=4;
  - the layout, setup and STATE gates hold, and the retired-feed wording is absent;
  - `node --check` passes for catalog.cjs, content.cjs and scenarios.cjs;
  - the merge has two parents, and a0b92a91 is an ancestor.

## Rebind and Tier A (Task 2), at d0db0dfa

- Free space before: D: 121.9 GiB, C: 10.3 GiB.
- `PASS current-replay 57 historical, 30 changed, 41 added; sourceInputsSha256 6216b65b057a34e7646ed1c7439ba6610ce21da024282baa6a31f6f73d576c10`. No `--write` was needed.
- asset-bindings `--write`: `WROTE …delivery.json …pack-index.json`, `PASS asset-bindings modules=423 valid=180`. Only those two files changed.
- ac08-bindings `--write`: `WROTE ac08-bindings rows=717 callers=6 repositorySha256=b8a87fed0b8f5a2c862bbda43408017f9187a8dc5bdb1878d6559a8e665fda39`. The first `--check` passed: `PASS ac08-bindings d0db0dfa9efb rows=717 checked=396 sourceStages=25 callers=6`.
- rebind-gates `--base origin/dev` (base was af70f558 then):
  - `PASS ac08 current, callers=6 staged=9 registries=4`
  - `PASS assets modules=423 base=423 check passed`
  - `PASS history 611 records unchanged`
- Register hash recheck: `PASS register hashes spans=3 callsite=4`.
- `node --test`, eleven files: tests 160, pass 160, fail 0.

## Tier B and Tier C (Task 3), at d0db0dfa

- `check.cjs --group docs`: `PASS 36/36 selected obligations`, nonce af34658b-fccd-4b60-9c98-ed2b1ebb9be1.
- `check.cjs --group pins`: `PASS 27/27 selected obligations`, nonce 236d5c6e-9762-4def-9a23-d0c777b03a94.
- The 33 cases, first run (13:50Z-14:42Z): `FAIL 32/33`, nonce 49d9e549-d043-4bea-8da9-923e60651684.
  - The only failure was engine.generated-boundary CHILD_TIMEOUT in stage boundary-reproduction-changed, after 50 earlier stages had passed.
  - There was no assertion failure. Idle MSBuild nodes from another session were present.
- The 33 cases, full rerun (14:42Z-15:33Z): `PASS 33/33 selected obligations`, nonce 8fadc381-d217-4930-9103-7dc43b8adec9.
- `dotnet build-server shutdown` ran.
- User PATH: one stale entry was found and removed, per docs/workflow/cleanup.md. It was not created by this task, and the entry had pointed at the deleted worktree `kz-261203-j2s-nuget-auto-restore` (`…\.local\temp\cli-home\.dotnet\tools`). No KingdomZombies entries remain.
- First push: `git push origin feature/261203-j2s-nuget-auto-restore` fast-forwarded a0b92a91..d0db0dfa without force.
  - PR 20 then showed `DIRTY`/`CONFLICTING`, because dev had advanced af70f558 → 7a9e19e5 (#23) → 805db186 (#21) during the run.
  - The first executor stopped and reported, as the plan requires.

## Second merge (follow-up), dev 805db186

- `git fetch origin`; origin/dev = 805db186a0a5cbcb7e6dfeee99be1a9ba40467b9. HEAD and origin's branch were both d0db0dfa before the merge.
- `git merge --no-ff --no-commit origin/dev`. The live `--diff-filter=U` list held exactly the three expected files:
  - `src/godot-game/tools/verification/required-cases.json`: 6 blocks resolved to dev's side per hunk with `take-theirs.cjs`. They were ac-08 caller `repositorySha256` (b8a87fed… vs 37dda316…) and one `sourceSetSha256`.
  - `src/godot-game/tools/gameplay-checks/required-cases.json`: 1 block resolved to dev's side (caller `repositorySha256`).
  - `.planning/STATE.md`: the 1 block was resolved as both sides, in order: ours `| 261203-j2s |`, then dev's `| 261205-vad |` and `| 261207-kwt |`.
    - `git diff origin/dev -- .planning/STATE.md` now shows only the added 261203-j2s row. Everything else is dev's side, including frontmatter, Last activity and `state_head`.
    - No 261207-jye row was added.
- Dev's auto-merged additions came in cleanly: ROADMAP 999.6/999.7, `docs/workflow/unattended-decisions.md`, the AGENTS.md, ai-collaboration.md and gsd.md edits, and the 261205-vad and 261207-kwt planning folders.
- `git diff --stat d0db0dfa -- docs/code src/godot-game/game/content` was empty, so the registers and the asset catalog are unchanged.
  - Register hashes are still spans 96fb3599… x3 and callsite 6c775660… x4, and both JSON files parse.
  - No `rebind-registers.cjs` run was needed.
- Merge commit **8de9d2a8**, with parents d0db0dfa and 805db186.
- `PASS current-replay 57 historical, 30 changed, 41 added; sourceInputsSha256 6216b65b…` and `PASS asset-bindings modules=423 valid=180`. No `--write` was needed.
- `ac08-bindings --write`: `WROTE ac08-bindings rows=718 callers=6 repositorySha256=f801b383e2aa5cf9d65155ca09ddbf4d8a9fa366d0895ff8c86cd0ff35e0ec0c`.
  - Only the two catalogs changed (7 lines).
  - Committed as **c0393d08**.
- `--check`: `PASS ac08-bindings c0393d08d6bb rows=718 checked=396 sourceStages=25 callers=6 repositorySha256=f801b383…`.

### Tier A and Tier B at c0393d08

- `PASS current-replay …`, `PASS asset-bindings modules=423 valid=180`, `PASS ac08-bindings c0393d08d6bb rows=718 …` (all exit 0).
- rebind-gates `--base origin/dev` (805db186):
  - `PASS ac08 current, callers=6 staged=9 registries=4`
  - `PASS assets modules=423 base=423 check passed`
  - `PASS history 625 records unchanged`
- `PASS register hashes spans=3 callsite=4`.
- `node --test`, eleven files: tests 160, pass 160, fail 0.
- `check.cjs --group docs` (15:42:48Z): `PASS 36/36 selected obligations`, nonce 594ffc94-752c-47d1-9964-a3843b52767d.
- `check.cjs --group pins` (15:44:17Z): `PASS 27/27 selected obligations`, nonce 0d8bce70-e15e-4dee-9a39-bdd5f5ee6c49.
- Tier C (33 cases): not rerun. The registers, their hashes and the asset catalog did not change in this merge. The second merge did change the ac-08 sourceSetSha256 and six caller repositorySha256 values those cases read; ac08-bindings --check and the ac08 rebind gate cover those digests (review WR-01). The last result is `PASS 33/33 selected obligations` at d0db0dfa, nonce 8fadc381-d217-4930-9103-7dc43b8adec9.
- Free space: D: 108.7 GiB, C: 10.3 GiB.
- `dotnet build-server shutdown`: both servers shut down. The user PATH has no KingdomZombies or worktree entries.

### Push, PR state and CI

- After a second `git fetch origin`, origin/dev was still 805db186, so no third merge was needed.
- `git push origin feature/261203-j2s-nuget-auto-restore` fast-forwarded `d0db0dfa..c0393d08` without force.
- `gh pr view 20` first returned UNKNOWN. The re-query returned `{"headRefOid":"c0393d08d6bbb0c7a436b6928a8733040ba33602","mergeStateStatus":"UNSTABLE","mergeable":"MERGEABLE","state":"OPEN"}`, with checks pending.
- After CI finished: `{"headRefOid":"c0393d08d6bbb0c7a436b6928a8733040ba33602","mergeStateStatus":"CLEAN","mergeable":"MERGEABLE","state":"OPEN"}`. headRefOid equals the local HEAD.
- `gh pr checks 20` (exit 0), run 47858178647:
  - `Basic game checks (ubuntu-24.04)`: pass, 3m6s.
  - `Basic game checks (windows-2025)`: pass, 3m59s.
- The PR description got a `### Merge with dev (quick 261207-jye)` section.
  - It sits after the existing Notes and before the attribution line. The existing body was kept intact.
  - It covers both merges, each resolution, the result lines with nonces, the CI result and a How to reproduce block.
  - Draft/ready state unchanged (ready). PR 20 was not merged.

## Deviations

1. [Rule 2 / cleanup rule] Removed a stale user PATH entry that points into a deleted task folder (first run). Another task left it.
2. [Tier C timeout-only] The first 33-case run had one CHILD_TIMEOUT (engine.generated-boundary). The full rerun passed 33/33, so the timed-out id did not need to run alone.
3. [Stop and report, first run] Dev moved during the first run. The follow-up executor completed the second merge under orchestrator instructions.
4. [Second merge] Tier C was not rerun after the second merge (orchestrator rule: only if registers or their hashes changed; they did not). The second merge did change the ac-08 sourceSetSha256 and six caller repositorySha256 values those cases read; ac08-bindings --check and the ac08 rebind gate cover those digests (review WR-01).
5. [Second merge] The STATE.md block was resolved as a union of both sides, not pure dev's side. A pure dev's side would have dropped the PR's 261203-j2s row, which must stay exactly once.

## Next steps

1. The orchestrator's docs commit (this SUMMARY and the 261207-jye STATE row) stays local until a further plain `git push origin feature/261203-j2s-nuget-auto-restore`, without force. That push adds only `.planning/` changes, so CI reruns. Recheck `gh pr checks 20` afterwards.
2. The creator merges PR 20.
3. The creator still has the manual real-editor check from the PR description (open `project.godot` in Godot 4.7.2 and build).

## How to reproduce

From the checkout root, in Git Bash:

```sh
eval "$(sh src/godot-game/tools/node-setup/setup.sh --check)"
node src/godot-game/tools/verification/current-replay.cjs --check
node src/godot-game/tools/verification/asset-bindings.cjs --check
node src/godot-game/tools/verification/ac08-bindings.cjs --check
node src/godot-game/tools/verification/rebind-gates.cjs --base origin/dev ac08 assets history
node --test src/godot-game/tools/verification/bindings.test.cjs src/godot-game/tools/node-setup/hook.test.cjs src/godot-game/tools/node-setup/session-path.test.cjs src/godot-game/tools/game-tests/basic.test.cjs src/godot-game/tools/game-tests/catalog.test.cjs src/godot-game/tools/workspace-paths.test.cjs src/godot-game/tools/workspace-migrate.test.cjs src/godot-game/tools/workspace-cleanup.test.cjs src/godot-game/tools/asset-pipeline/prerequisites.test.cjs src/godot-game/tools/asset-pipeline/export-guards.test.cjs src/godot-game/tools/asset-pipeline/shared-files.test.cjs
unset PHASE1_PACKAGE_CACHE && eval "$(node src/godot-game/tools/workspace-paths.cjs --print-env sh)"
node src/godot-game/tools/verification/check.cjs --group docs
node src/godot-game/tools/verification/check.cjs --group pins
node src/godot-game/tools/verification/check.cjs --cases ac-08.complete,edge.rule-03.adjacency,edge.rule-03.empty,R-50.positive,R-50.negative,rules.xunit-producer-root,rules.xunit-producer-relocation,rules.xunit-producer-seed,rules.xunit-producer-bypass,rules.xunit-producer-shape,rules.xunit-producer-hash,rules.suppression-pragma,rules.suppression-semantic,rules.suppression-duplicate,rules.suppression-configuration,rules.suppression-effective,rules.generated-claims,rules.exemption-executable-positive,rules.exemption-executable-negative,rules.godot-companion-positive,rules.godot-companion-negative,rules.exemptions,rules.generated-callsite-origin,rules.generated-callsite-boundary,rules.generated-layout-origin,rules.generated-layout-boundary,rules.line.invalid-utf8,rules.generated-syntax-origin,rules.generated-syntax-boundary,engine.generated-origin,engine.generated-boundary,engine.handwritten-partial,engine.fake-generated
(cd src/godot-game && dotnet build-server shutdown)
gh pr view 20 --repo Sebreiro/kingdom-zombies-game --json state,mergeable,mergeStateStatus,headRefOid
gh pr checks 20 --repo Sebreiro/kingdom-zombies-game
```

The register hash check: sha256 of `docs/code/engine-generated-spans.json` occurs 3 times in `src/godot-game/tools/verification/required-cases.json`, and sha256 of `docs/code/generated-callsite-adaptations.json` occurs 4 times.

## Cleanup

Run at task end, after `git fetch --prune`. Following docs/workflow/cleanup.md, the dry run was checked first. `--apply` ran without `--remove-worktree`, because this worktree stays.

- Deleted: `.local/locks`, `.local/runs`, and `.local/temp`, which held the scratch helpers, run logs and PR body drafts.
- Kept: `.local/nuget`, the shared toolchain and NuGet cache. Both worktrees (the main checkout and this one) were also kept.
- `Free space after cleanup: checkout drive 121.9 GiB, user profile drive 10.3 GiB`.
- No build server is running (shut down earlier). The user PATH has no KingdomZombies entry, and this run made no PATH or system setting change.

## Self-Check: PASSED

- Commits b34de0aa, 90a23e44, d0db0dfa, 8de9d2a8 and c0393d08 are ancestors of HEAD and pushed (HEAD = origin branch = c0393d08).
- The modified files exist and were committed. The tree is clean apart from the 261207-jye planning folder.
- PR 20: OPEN, MERGEABLE, CLEAN; CI 2/2 pass; not merged.
