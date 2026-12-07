---
phase: quick-261207-kwt
plan: 01
subsystem: workflow
tags: [git-merge, pull-request, ci, ac-08, documentation-links]
status: complete

requires:
  - phase: quick-261205-vad
    provides: "PR #21 branch feature/261205-vad-unattended-decisions at 4f0a6c99"
provides:
  - "PR #21 branch updated by merging origin/dev 7a9e19e5 by merge commit b289b20a, conflict-free and MERGEABLE"
  - "ac-08 catalogs re-derived from the merged tree (rows=715 checked=396 sourceStages=25 callers=6)"
  - "261205-vad STATE row links its tracked SUMMARY.md, fixing DOC_TARGET in basic.repository"
affects: [pr-21, STATE.md, ac-08 catalogs]

actuals:
  tokens: 9000
  tasks: 3
  commits: 5
plan_head_before: 4f0a6c9918a995a55f81a5c8ea0569a7622f44de
plan_head_after: 64dccff036c07bd33f7dd048b7d8005144b7d76a

tech-stack:
  added: []
  patterns:
    - "Merge first with dev's derived catalogs, commit the merge, then re-derive with ac08-bindings.cjs --write"

key-files:
  created: []
  modified:
    - .planning/STATE.md
    - src/godot-game/tools/gameplay-checks/required-cases.json
    - src/godot-game/tools/verification/required-cases.json

key-decisions:
  - "STATE.md resolved on dev's base: dev frontmatter and Current Position, plus the PR's 261205-vad row and one Last activity line with both histories"
  - "Both catalogs taken from dev during the merge, then re-derived only by ac08-bindings.cjs --write"
  - "The 261205-vad row link changed from the task folder to its tracked SUMMARY.md"

requirements-completed: [QUICK-261207-KWT]

duration: 45min
completed: 2026-12-07
---

# Quick Task 261207-kwt: Fix merge conflicts and prepare PR 21 for merge Summary

**PR #21 now merges `dev` 7a9e19e5 by merge commit b289b20a, re-derives the ac-08 catalogs to rows=715, and fixes the folder link in STATE.md that failed basic.repository. It passes `check.cjs --pr` 4/4 locally and both jobs (windows-2025, ubuntu-24.04) on the hosted runners. It is MERGEABLE, open and not merged.**

## Commits

`commits: 5` is `git rev-list --count 4f0a6c99..HEAD`. It counts the two dev commits that the merge brings in (af70f558 #18 and 7a9e19e5 #23). The executor made three commits on the first-parent chain:

| Commit | Kind | Content |
| --- | --- | --- |
| b289b20a | merge | `Merge origin/dev (Phase 7 #18, backlog #23) into feature/261205-vad-unattended-decisions`. Parent 1 is 4f0a6c99 (PR head), parent 2 is 7a9e19e5 (origin/dev as fetched, same as research). |
| cbdbc47e | linear | `chore(quick-261207-kwt): re-derive the ac-08 source inventory after merging dev` |
| 64dccff0 | linear | `docs(quick-261207-kwt): link the 261205-vad quick-task row to its summary file` |

Pushed to `origin/feature/261205-vad-unattended-decisions` as a fast-forward (4f0a6c99..64dccff0), with no force option. Nothing was rebased or amended.

## Conflict resolution

The live list (`.local/temp/quick-261207-kwt/conflicts.txt`) matched research exactly:

| Path | Resolution |
| --- | --- |
| `.planning/STATE.md` | Built from dev's file. Inserted the PR's `| 261205-vad |` row, byte-identical to 4f0a6c99, after the `| 261130-nzg |` row. Replaced dev's `Last activity:` line with the PR's line followed by ` Earlier: 2026-12-01 — ` and dev's text verbatim. The line has no markdown links. Every other line, including frontmatter and the Phase, Current Plan, Total Plans and Status lines, is dev's. Diff against dev is three lines. |
| `src/godot-game/tools/gameplay-checks/required-cases.json` | `git checkout --theirs` (dev), then re-derived. |
| `src/godot-game/tools/verification/required-cases.json` | `git checkout --theirs` (dev), then re-derived. |

No difference from research.

## Re-derivation

`ac08-bindings.cjs --write` at b289b20a printed `WROTE ac08-bindings rows=715 callers=6 repositorySha256=37dda316…`. The diff touched only the two catalogs: one added `sources` row (`docs/workflow/unattended-decisions.md`, outside-validator, empty owners, null sha256), a new `sourceSetSha256` and new `repositorySha256` values. No `childMs`, `overallMs` or stage value changed. The counts matched the plan (origin/dev had not moved), so step 6 did not apply.

## CI failure reproduced and fixed

Red run at cbdbc47e, `check.cjs --case basic.repository`: `FAIL 0/1 objective checks`. tests.json lists 2 passed and 2 failed:

| Test | Status | Message |
| --- | --- | --- |
| DocumentationTests.Check_RepositoryIndex_ResolvesAuthority | failed | `["DOC_TARGET .planning/STATE.md:391 .planning/quick/261205-vad-add-an-unattended-decisions-rule-gsd-dec"]` |
| DocumentationProjectTests.Check_ActualProjectPages_MatchesEvaluatedReferences | failed | same single error |
| GraphTests.Evaluate_DeclaredProjectsAndTypes_Accepted | passed | — |
| ArchitectureRuleTests.Rule34_DeclaredVisibility_Accepted | passed | — |

These are the two tests research expected. The line number is now 391 because the row moved during the merge; it was 274 on the PR head. Fix in 64dccff0: the row's link target changed from `./quick/261205-vad-add-an-unattended-decisions-rule-gsd-dec/` to `./quick/261205-vad-add-an-unattended-decisions-rule-gsd-dec/261205-vad-SUMMARY.md`, a tracked file. Green run at 64dccff0: `PASS 1/1 objective checks`.

## Results

| Command | Tested revision | Exit | Counts | Report |
| --- | --- | --- | --- | --- |
| `node src/godot-game/tools/verification/ac08-bindings.cjs --check` | cbdbc47e and 64dccff0 | 0 | PASS rows=715 checked=396 sourceStages=25 callers=6 | stdout (`.local/temp/quick-261207-kwt/ac08.log`) |
| `node src/godot-game/tools/game-tests/check.cjs --case basic.repository` (red) | cbdbc47e | 1 | FAIL 0/1 (xUnit 2/4) | `.local/runs/game-tests/9541cac1-68ce-45a3-a6c2-81d40761be4f/summary.json` |
| `node src/godot-game/tools/game-tests/check.cjs --case basic.repository` (green) | 64dccff0 | 0 | PASS 1/1 | `.local/runs/game-tests/c08b7006-1aa4-469c-b421-be83bb0c446b/summary.json` |
| `node src/godot-game/tools/game-tests/check.cjs --pr` | 64dccff0 | 0 | PASS 4/4 objective checks | `.local/runs/game-tests/8e52a003-7551-42a7-8833-3bc85e9d1e63/summary.json` |
| `node src/godot-game/tools/verification/check.cjs --group docs` | 64dccff0 | 0 | PASS 36/36 selected obligations | `.local/runs/verification/3f4f6b03-694d-4cb9-b72f-45531177e6f5/summary.json` |
| Hosted Basic game checks, run 47843595276 | 64dccff0 | success | ubuntu-24.04 success (job 146713387496), windows-2025 success (job 146713388246) | GitHub Actions |

PR #21 after the push: `mergeable` MERGEABLE, `headRefOid` 64dccff0, state OPEN, not a draft. The PR description was updated with a "Merge of dev (quick 261207-kwt)" section, the new Checks table and `check.cjs --pr` in How to reproduce. The pre-merge inventory count is gone from it.

## Deviations from Plan

None. The plan executed as written. No repairs were needed beyond the planned link fix, and there were no outside findings.

## Ignored paths created by this task (for end-of-task cleanup)

In this worktree: `.local/runs`, `.local/temp` (including `.local/temp/quick-261207-kwt` logs, kept for the verifier), and the build outputs `bin`, `obj` and `.godot` under `src/godot-game`. The shared tool, download and NuGet caches in the main checkout's `.local` were reused.

## Post-docs steps (orchestrator)

1. Add the 261207-kwt quick-task row with `quick-tasks-append`. Its derived permalink links the task folder, which is the form that broke CI. Change that row's Directory target to `./quick/261207-kwt-fix-merge-conflicts-and-prepare-pr-21-fo/261207-kwt-SUMMARY.md`. Update the Last activity line by putting the 261207-kwt entry first and keeping the existing text after ` Earlier: `, so the merged histories survive.
2. Commit the PLAN, the SUMMARY, the other task records that exist (CONTEXT, RESEARCH, REVIEW, VERIFICATION) and `.planning/STATE.md` in one docs commit. The linked SUMMARY must be tracked in the same commit as its row.
3. At that commit, rerun `node src/godot-game/tools/game-tests/check.cjs --pr` (expect PASS 4/4) and `node src/godot-game/tools/verification/ac08-bindings.cjs --check` (expect PASS; `.planning/` is outside the ac-08 inventory, so the counts do not change).
4. Run `git push origin feature/261205-vad-unattended-decisions` with no force option. Confirm that both hosted Basic game checks jobs pass on the final head and that `gh pr view 21 --json mergeable` is MERGEABLE. If the PR's Checks table names the executor's head, update it to the final head with `gh pr edit 21 --body-file`. The Checks table names 64dccff0 now. Do not merge the PR.
5. End-of-task cleanup belongs to the orchestrator and is outside this plan.

## How to reproduce

From the worktree root:

```sh
git log --first-parent --oneline 4f0a6c99..HEAD
git rev-parse HEAD^2   # on b289b20a: 7a9e19e5…
node src/godot-game/tools/verification/ac08-bindings.cjs --check
node src/godot-game/tools/game-tests/check.cjs --case basic.repository
node src/godot-game/tools/game-tests/check.cjs --pr
node src/godot-game/tools/verification/check.cjs --group docs
gh pr view 21 --json mergeable,headRefOid,state,isDraft
gh pr checks 21
```

Expected: `PASS ac08-bindings … rows=715 checked=396 sourceStages=25 callers=6`, `PASS 1/1`, `PASS 4/4 objective checks`, `PASS 36/36 selected obligations`, MERGEABLE and OPEN, and both Basic game checks jobs passing.

## Self-Check: PASSED

- Commits b289b20a, cbdbc47e and 64dccff0 are ancestors of HEAD, which equals the remote PR branch.
- The Task 1, Task 2 and Task 3 automated verify blocks all passed at 64dccff0.
- This SUMMARY is untracked, and no 261207-kwt record is committed.
