# Quick Task 261207-kwt: Fix merge conflicts and prepare PR 21 for merge - Research

**Researched:** 2026-12-07
**Domain:** Git merge of `origin/dev` into `feature/261205-vad-unattended-decisions`, derived ac-08 catalogs, documentation link checker
**Confidence:** HIGH (everything below was observed this session in the worktree, unless tagged otherwise)

<user_constraints>
## User Constraints (from CONTEXT.md)

### Locked Decisions
- Integration method: merge `origin/dev` into the PR branch with a merge commit and push normally. No rebase, no force-push.
- CI scope: make CI green. After resolving conflicts, run the basic checks locally (the same `node src/godot-game/tools/game-tests/check.cjs --pr` path CI runs, or its `basic.repository` part) and fix every failure on the PR branch.
- Where the work happens: everything, including this quick task's own artifacts (PLAN, SUMMARY, REVIEW, VERIFICATION, STATE.md row), happens in the worktree `D:/GitWorktrees/KingdomZombies/kz-261207-kwt-pr21-merge` on branch `feature/261205-vad-unattended-decisions`. Never switch branches or write files in `D:/Work/Games/KingdomZombies`.
- Remove the worktree at task end per docs/workflow/cleanup.md (delete `.local/runs` and `.local/temp` first; then `workspace-cleanup.cjs --apply --worktrees-only --remove-worktree <path>` from the main checkout).
- Pushing to the PR branch is authorized. Do not merge the PR itself.

### Claude's Discretion
- How to resolve `STATE.md`: take dev's content as the base and re-add the PR's quick-task row(s) and "Last activity" information so both sides survive.
- Derived inventories: regenerate with the project's own derivation tools rather than hand-merging JSON.
- Fix for the DOC_TARGET failure (e.g., correct link form or target).

### Deferred Ideas (OUT OF SCOPE)
None listed.
</user_constraints>

## Summary

A throwaway `git merge --no-commit --no-ff origin/dev` (then `git merge --abort`; the tree is clean again) conflicts in exactly three files: `.planning/STATE.md` (two hunks) and the two ac-08 catalogs (1 hunk and 6 hunks). Every catalog hunk is only a hash or time-limit line: the PR rewrote `repositorySha256`/`sourceSetSha256` for its new page, and dev rewrote the same lines (and `childMs` 45000 -> 75000 on two callers) for Phase 7. The correct catalog values for the merged tree exist in neither side, so take dev's catalogs, commit the merge, then re-derive with `ac08-bindings.cjs --write`.

The CI failure has one cause that fails two tests. `basic.repository` runs four xUnit methods; two of them, `DocumentationTests.Check_RepositoryIndex_ResolvesAuthority` and `DocumentationProjectTests.Check_ActualProjectPages_MatchesEvaluatedReferences`, both call `DocumentationValidator.Check(..., Authored).ShouldBeEmpty()` and both report the same single error, `DOC_TARGET .planning/STATE.md:274 .planning/quick/261205-vad-add-an-unattended-decisions-rule-gsd-dec`. The PR's quick-task row in STATE.md links to the folder (`./quick/261205-vad-.../`), and the checker accepts only tracked files. Every other row links to the task's `-SUMMARY.md`.

Dev adds no documentation check that the PR's new page or links must also pass. Dev did not change `Documentation*.cs`, `AGENTS.md` or any `docs/workflow` page the PR links to, apart from `engine-defects.md` and `setup.md`. The PR links `engine-defects.md` only as a whole page, with no anchor. The only extra work the merge causes is the ac-08 re-derivation.

**Primary recommendation:** Merge, resolve STATE.md by hand on dev's base, take `--theirs` for both catalogs, and commit the merge. Then run `ac08-bindings.cjs --write`, check the result with `--check` and commit the catalogs. Fix the folder link in STATE.md to point at the SUMMARY.md. Run `game-tests/check.cjs --pr`, which must show 4/4, then push.

## 1. Conflict hunks and resolutions

Merge base `c012a6c6`. Dev is ahead by `af70f558` (Phase 7, #18) and `7a9e19e5` (backlog 999.6/999.7, #23). PR head `4f0a6c99`. [VERIFIED: `git log HEAD..origin/dev`, `git merge-base`]

Conflicted files (`git diff --name-only --diff-filter=U`): `.planning/STATE.md`, `src/godot-game/tools/gameplay-checks/required-cases.json`, `src/godot-game/tools/verification/required-cases.json`. Everything else auto-merges. 157 files are added, 142 modified and 2 deleted; the two deletions, `07-COVERAGE.md` and `07-PLAN-CHECK.md`, are dev's own removals of files that exist at the merge base. [VERIFIED: throwaway merge, `git status --porcelain`]

### .planning/STATE.md (2 hunks)

| Hunk | HEAD (PR) | origin/dev | Resolution |
|------|-----------|------------|------------|
| Frontmatter lines 7-13 (`current_plan`, `status`, `stopped_at`, `last_updated`, `last_activity`, `last_activity_desc`, `state_head`) | Phase 6 values, `last_activity: 2026-11-30`, `state_head: 21d67fa…` | Phase 7 complete: `status: completed`, `last_activity: 2026-12-07`, `state_head: f3ff7239…` | Take **dev** wholesale. The `progress:` block auto-merged to dev's values (7/12, 124/124, 58%). |
| `## Current Position` (Phase / Current Plan / Total Plans / Status / Last activity) | Phase 07 NOT STARTED …; `Last activity: 2026-12-05 — Completed quick task 261205-vad: added the unattended-decisions rule for /gsd-autonomous (docs/workflow/unattended-decisions.md), indexed from AGENTS.md, ai-collaboration.md and gsd.md.` | Phase 07 COMPLETE …; one very long `Last activity: 2026-12-01 — 07-21 paid tree clearing: …` line | Take **dev's** Phase/Current Plan/Total Plans/Status lines. Rewrite `Last activity:` so it starts with this task and keeps both histories, for example: `Last activity: 2026-12-07 — Completed quick task 261207-kwt: merged dev (Phase 7, #18 and #23) into PR #21 and fixed its CI. Earlier: 2026-12-05 — quick task 261205-vad added the unattended-decisions rule for /gsd-autonomous (docs/workflow/unattended-decisions.md), indexed from AGENTS.md, ai-collaboration.md and gsd.md. Earlier: 2026-12-01 — <dev's text unchanged>`. Keep the line free of markdown links, as both sides are. |

The PR's quick-task table row (`| 261205-vad | … |`) is **not** in conflict. It auto-merges and sits at merged line 409, but it still needs the link fix in section 2. Add this task's own `261207-kwt` row after it, linking `./quick/261207-kwt-fix-merge-conflicts-and-prepare-pr-21-fo/261207-kwt-SUMMARY.md`, a file that must be committed before the push. [VERIFIED: merged file, `grep -n '^| 26'`]

### src/godot-game/tools/gameplay-checks/required-cases.json (1 hunk)

Caller `core.permissions`: HEAD has `"repositorySha256": "7838cf65…"`, `"childMs": 45000`. Dev has `"repositorySha256": "a4fde740…"`, `"childMs": 75000`, and its `"overallMs": 5796000` merged cleanly. **Resolution: take dev (`--theirs`).** The hash is recomputed in the next step.

### src/godot-game/tools/verification/required-cases.json (6 hunks)

Merged-file line numbers: 7024 (`sourceSetSha256`: HEAD `c2da814a…` vs dev `3934a862…`); 10650, 13951, 18374 and 18654 (`repositorySha256`: HEAD `7838cf65…` vs dev `a4fde740…`); 18496 (`repositorySha256` plus `childMs` 45000 vs 75000, caller `GODOT_HANDWRITTEN_SCR0001`). The PR's new `sources` row for `docs/workflow/unattended-decisions.md` auto-merged at line 2169. **Resolution: take dev (`--theirs`).** This drops the auto-merged row, which is fine because `--write` adds it back from the tracked file list.

### Why a merge commit has to come before `--write`

`ac08-bindings.cjs --write` "derives from HEAD" and refuses a dirty tree. It allows only the two catalogs and paths under `.claude/ .codex/ .agents/ .planning/` to be modified. [VERIFIED: ac08-bindings.cjs on origin/dev, lines 5-6, 20, `dirtyEntries`/`refuseDirty`/`write`: `refuseDirty(git(root, ['status', '--porcelain=v1'])…)`, `const derived = derive(root, 'HEAD', declared);`] While the merge is in progress, every merged file is staged and HEAD is still the PR head. `--write` would therefore refuse, and even without the refusal it would derive from the wrong tree. Commit the merge with dev's catalogs, then re-derive.

### Exact recipe

```bash
cd D:/GitWorktrees/KingdomZombies/kz-261207-kwt-pr21-merge
git fetch origin
git merge --no-ff origin/dev                       # 3 conflicts, as above
# edit .planning/STATE.md as in the table above (dev base + new Last activity + link fix + 261207-kwt row if ready)
git checkout --theirs -- src/godot-game/tools/gameplay-checks/required-cases.json src/godot-game/tools/verification/required-cases.json
git add .planning/STATE.md src/godot-game/tools/gameplay-checks/required-cases.json src/godot-game/tools/verification/required-cases.json
git commit                                          # merge commit; end message with the Co-Authored-By trailer
node src/godot-game/tools/verification/ac08-bindings.cjs --write
#   expect: WROTE ac08-bindings rows=715 callers=6 repositorySha256=<new>
git diff --stat                                     # only the two catalogs
node src/godot-game/tools/verification/ac08-bindings.cjs --check
#   expect: PASS ac08-bindings <head12> rows=715 checked=396 sourceStages=25 callers=6 repositorySha256=<new>
git add src/godot-game/tools/gameplay-checks/required-cases.json src/godot-game/tools/verification/required-cases.json
git commit -m "chore(quick-261207-kwt): re-derive the ac-08 source inventory after merging dev"
```

Expected numbers: on `origin/dev`, `--check --rev origin/dev` printed `PASS ac08-bindings 7a9e19e5a0c3 rows=714 checked=396 sourceStages=25 callers=6 repositorySha256=a4fde740…`. On the PR head it printed `rows=613 checked=301 sourceStages=19 callers=6 repositorySha256=7838cf65…`. [VERIFIED: commands run this session] After the merge the inventory gains exactly one `outside-validator` row (`.md` rows are not hashed and do not count toward `checked`). Expect `rows=715` with `checked=396`, `sourceStages=25` and `callers=6` unchanged, so the `ExemptionTests` `[InlineData]` theory rows do not change. The expected `git diff` is the one new `sources` row, a new `sourceSetSha256` and a new `repositorySha256` in all six callers. No `childMs`, `overallMs` or stage change should appear. If one does, stop; never edit the catalogs by hand. This mirrors the PR's own cb76de19 diff. [VERIFIED: `git show cb76de19`; ASSUMED for the exact post-merge counts, because `--write` was not run here (it needs a commit)]

## 2. The CI failure (run 47578468984) and its two failing tests

The `basic.repository` step runs `node --test` on three runner-control files and then these four xUnit methods [VERIFIED: origin/dev `src/godot-game/tools/game-tests/basic.cjs` lines 13-19]:

```
'GraphTests.Evaluate_DeclaredProjectsAndTypes_Accepted',
'DocumentationTests.Check_RepositoryIndex_ResolvesAuthority',
'DocumentationProjectTests.Check_ActualProjectPages_MatchesEvaluatedReferences',
'ArchitectureRuleTests.Rule34_DeclaredVisibility_Accepted',
```

The artifact `basic-game-checks-ubuntu-24.04-1`, downloaded to `C:/Users/User/AppData/Local/Temp/claude/s/358160754502/scratchpad/ci-artifact/game-tests/dd40826f-e76a-423a-a23f-ea8d7a3a7c37/basic.repository/tests.json`, shows the following. The Windows job failed the same way: its log shows `DocumentationTests.cs:50` for the second test. [VERIFIED]

| Test | Status | Message |
|------|--------|---------|
| GraphTests.Evaluate_DeclaredProjectsAndTypes_Accepted | passed | — |
| **DocumentationTests.Check_RepositoryIndex_ResolvesAuthority** | **failed** | `["DOC_TARGET .planning/STATE.md:274 .planning/quick/261205-vad-add-an-unattended-decisions-rule-gsd-dec"]` (via `CheckRepository()` DocumentationTests.cs:366) |
| **DocumentationProjectTests.Check_ActualProjectPages_MatchesEvaluatedReferences** | **failed** | same single error (DocumentationProjectTests.cs:16) |
| ArchitectureRuleTests.Rule34_DeclaredVisibility_Accepted | passed | — |

**Why it fails.** `DocumentationLinks.CheckTarget` resolves each relative link and reports `DOC_TARGET` when the target is not in the inventory of exact tracked paths. [VERIFIED: src/godot-game/tests/verification/DocumentationLinks.cs:101-105: `if (!inventory.Contains(value: target, comparer: StringComparer.Ordinal))` … `? "DOC_CASE" : "DOC_TARGET";`] The inventory contains files only, so a folder never matches. `.planning/STATE.md` is an owned page whose links get checked [VERIFIED: DocumentationValidator.cs:92-94, `".planning/ROADMAP.md" or ".planning/STATE.md" or ".planning/research/SUMMARY.md"`]. The `.planning/quick/*` files themselves are not owned pages, so links inside this task's PLAN or SUMMARY are not checked. The 261205-vad row links `[261205-vad-add-an-unattended-decisions-rule-gsd-dec](./quick/261205-vad-add-an-unattended-decisions-rule-gsd-dec/)`, which is a folder. Every other row links a file, for example `(./quick/261130-nzg-clean-repository-artefacts-worktrees-and/261130-nzg-SUMMARY.md)`. [VERIFIED: `git show HEAD:.planning/STATE.md` lines 264-274] The PR's docs-group pass, `PASS 36/36` at 21d67fa, came before commit 4f0a6c99 added the row, which is how the broken link got through.

**Fix:** change the link target to `./quick/261205-vad-add-an-unattended-decisions-rule-gsd-dec/261205-vad-SUMMARY.md`. That file is tracked. One edit fixes both tests. Apply the same rule to the new 261207-kwt row: link the SUMMARY.md file, and commit it before CI runs.

## 3. Additional checks introduced by dev

- No change to `src/godot-game/tests/verification/Documentation*.cs`, `AGENTS.md`, `ai-collaboration.md`, `gsd.md`, `cleanup.md`, `local-testing.md`, `verification.md` or `code-review.md` between the merge base and dev. [VERIFIED: `git diff --stat c012a6c6 origin/dev -- …`]
- Dev changed `docs/workflow/engine-defects.md` and `docs/workflow/setup.md`. The new page links `engine-defects.md` only as a whole page, with no anchor, so it is unaffected. All the page's other link targets and anchors are on unchanged pages. [VERIFIED: link list grepped from `docs/workflow/unattended-decisions.md`]
- Dev's new `catalog.test.cjs` and `runner.test.cjs` tests, which run inside `basic.repository` as runner controls, concern the Phase 7 catalog rows and drivers, not docs. Dev's `ExemptionTests.cs` adds `repository-sources-19..24` theory rows, which already match `sourceStages=25`; one more unhashed `.md` row adds no stage. [VERIFIED: diffs read this session]
- Dev's `check.cjs` `callerPlan` now pins `childMs` per case (`stagedChildMs`, 75000 for `ac-08.complete`, `rules.godot-companion-negative`, `core.permissions`) and `overallMs = 180000 + stages × (childMs + 3000)`. Taking dev's `childMs`/`overallMs` and letting `--write` recompute only the hashes satisfies this. [VERIFIED: `git diff c012a6c6 origin/dev -- src/godot-game/tools/verification/check.cjs`]

Net result: after the merge, the only extra obligations are the ac-08 re-derivation and the STATE.md link rule.

## 4. Reproducing CI locally

| Purpose | Command (from the worktree root) |
|---------|----------------------------------|
| Exact CI equivalent (strict build, repository, pure, headless smoke) | `node src/godot-game/tools/game-tests/check.cjs --pr` (must print 4/4) |
| Focused: the failing step only | `node src/godot-game/tools/game-tests/check.cjs --case basic.repository`, which still prepares and builds first (`basic.cjs`: `prepare()` runs before any selected id) |
| ac-08 inventory (not run by CI, but a stale inventory fails the next Phase 1 rule-suite run) | `node src/godot-game/tools/verification/ac08-bindings.cjs --check` (under 1 s) |
| Optional docs group | `node src/godot-game/tools/verification/check.cjs --group docs` |

CI runs `node src/godot-game/tools/game-tests/check.cjs --pr` on `windows-2025` and `ubuntu-24.04` with Node 24.22.1 and .NET from `global.json`, with `PHASE1_IGNORE_DOWNLOADS=1`. [VERIFIED: origin/dev `.github/workflows/basic-checks.yml`]

**Runtime.** The Phase 6 run recorded `Exit 0, 4/4 in 52.168 s` warm [CITED: .planning/phases/06-survivors-inventory-and-combat/06-10-SUMMARY.md:92]. Phase 7 added roughly 30 test files, and this worktree has no `bin/` or `obj/`, so expect a few minutes for the first run, mostly the strict build and restore. [ASSUMED] On CI the failing run took about 1.5 minutes from selection to failure.

**Setup for this fresh worktree.** The worktree has no `.local/` yet; the runner creates `.local/runs` and `.local/temp` in it. `workspace-paths.cjs --print-roots` resolves `shared = D:\Work\Games\KingdomZombies\.local` through Git, so Node, Godot 4.7.2 mono and NuGet packages are reused from the main checkout. Nothing is written to the main checkout except the shared caches, which the docs allow. Node v24.22.1 is already on PATH from the shared root. `core.longpaths=true` is set. D: has 120 GB free. [VERIFIED: commands run this session] No `KZ_SHARED_LOCAL` is needed. Run the merge first: the post-merge tree is the one to test, and dev's `catalog.json` and test project are needed for a correct `--pr`.

**At task end** (cleanup.md): record the run IDs in the SUMMARY, delete the worktree's `.local/runs` and `.local/temp`, then remove the worktree from the main checkout with `node src/godot-game/tools/workspace-cleanup.cjs --apply --worktrees-only --remove-worktree D:/GitWorktrees/KingdomZombies/kz-261207-kwt-pr21-merge`. Also delete the scratch artifact folder `C:/Users/User/AppData/Local/Temp/claude/s/358160754502/scratchpad/ci-artifact`.

## Common Pitfalls

1. **Running `--write` during the merge.** It refuses (`AC08_DIRTY_TREE`), or it derives from the PR head. Commit the merge first.
2. **Hand-merging catalog hashes.** Neither side's hash is right for the merged tree. Use only `--write`.
3. **Linking a folder from STATE.md.** This was the original failure. The new 261207-kwt row must link a tracked `-SUMMARY.md` that is committed in the pushed range.
4. **Keeping the PR's frontmatter or Current Position.** That would roll STATE back to "Phase 7 not started". Dev's values are authoritative.
5. **After pushing,** confirm both hosted jobs succeed on the new head, using `gh pr checks 21` or `gh run list --branch feature/261205-vad-unattended-decisions`, and that `mergeable` is no longer `CONFLICTING`. The PR is already ready for review (`isDraft:false`); do not merge it.

## Validation Architecture

| Check | Command | Expected |
|-------|---------|----------|
| No conflict markers | `git grep -n -E '^(<<<<<<<\|>>>>>>>)' -- .planning/STATE.md src/godot-game/tools` | no output |
| Inventory | `ac08-bindings.cjs --check` | `PASS … rows=715 checked=396 sourceStages=25 callers=6` |
| STATE link | `grep -n '261205-vad-SUMMARY.md' .planning/STATE.md` | one hit in the quick table |
| CI equivalent | `game-tests/check.cjs --pr` | 4/4 pass, exit 0 |
| Hosted | `gh pr view 21 --json mergeable,statusCheckRollup` | `MERGEABLE`, both jobs `SUCCESS` |

## Security Domain

No auth, input or crypto surface is involved; this is a docs and derived-catalog merge. The only relevant control is integrity: never edit the catalogs by hand, and re-derive them from the committed tree (the tampering risk T-261205-vad-06 in the prior PLAN).

## Assumptions Log

| # | Claim | Risk if wrong |
|---|-------|---------------|
| A1 | After the merge, `--write` gives `rows=715` with checked, sourceStages and callers unchanged, and changes no `childMs`/`overallMs` | Low. If stages change, the theory rows in ExemptionTests.cs need edits. `--write` would then fail with `AC08_THEORY` and name them |
| A2 | The first local `--pr` in this worktree takes a few minutes | Timing only |

## Sources

- Worktree reads: `DocumentationLinks.cs:85-114`, `DocumentationValidator.cs:85-130`, `DocumentationTests.cs:355-370`, `DocumentationProjectTests.cs:1-30`, origin/dev `ac08-bindings.cjs` and `check.cjs` and `basic.cjs` and `.github/workflows/basic-checks.yml`, `docs/workflow/setup.md`, `cleanup.md`, `ai-collaboration.md`, `verification.md`, `shared-game-tests.md`.
- Commands: throwaway merge plus `git merge --abort`, `gh run view 47578468984 --log-failed`, `gh run download` (artifact above), `ac08-bindings.cjs --check` on both revisions, `gh pr view 21`, `workspace-paths.cjs --print-roots`.
