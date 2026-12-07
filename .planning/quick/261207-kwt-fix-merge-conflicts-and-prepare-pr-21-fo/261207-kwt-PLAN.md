---
phase: quick-261207-kwt
plan: 01
type: execute
wave: 1
depends_on: []
# Conflict-resolution scope is authorized only by the live merge index observed after
# `git merge --no-ff --no-commit origin/dev` (`git diff --name-only --diff-filter=U`).
# Research observed exactly the three conflicted paths below; Task 1 step 3 rules cover any other live list.
files_modified:
  - .planning/STATE.md
  - src/godot-game/tools/gameplay-checks/required-cases.json
  - src/godot-game/tools/verification/required-cases.json
  - .planning/quick/261207-kwt-fix-merge-conflicts-and-prepare-pr-21-fo/261207-kwt-SUMMARY.md
autonomous: true
requirements: [QUICK-261207-KWT]

estimate:
  tokens: 110000
  raw_tokens: 110000
  tasks: 3
  confidence: low

must_haves:
  truths:
    - "The PR head 4f0a6c99 stays an ancestor of the new head. The branch gains exactly one merge commit on its first-parent chain, and that commit's second parent is origin/dev as fetched (expected 7a9e19e5). Only linear commits follow it. No rebase, amend of the merge or force-push happens (CONTEXT: Integration method)."
    - "Every path in the live unmerged list is resolved with no conflict markers. .planning/STATE.md differs from dev's file by exactly three diff lines: dev's Phase 7 frontmatter and position are kept, the PR's 261205-vad row is kept, and one Last activity line keeps the 261205-vad entry and dev's 07-21 entry (CONTEXT discretion: STATE.md)."
    - "Both ac-08 catalogs are re-derived by ac08-bindings.cjs --write from the committed merge, never by hand. --check passes with rows=715 checked=396 sourceStages=25 callers=6, or dev's rows plus one if origin/dev moved. The only catalog change after the merge is the unattended-decisions.md sources row plus new sourceSetSha256 and repositorySha256 values (CONTEXT discretion: derived inventories)."
    - "The CI failure is reproduced locally before the fix: basic.repository fails 0/1 on the two Documentation tests with DOC_TARGET for the 261205-vad row. After the 261205-vad row links its tracked SUMMARY.md file, basic.repository passes 1/1 (CONTEXT domain and discretion: DOC_TARGET fix)."
    - "At the executor's final commit, node src/godot-game/tools/game-tests/check.cjs --pr prints PASS 4/4 objective checks and the docs group passes N/N. The branch is pushed without force. PR #21 is MERGEABLE, its head equals the pushed commit, both hosted Basic game checks jobs succeed, and the PR stays open and unmerged (CONTEXT: CI scope)."
    - "PR #21's description records the dev merge, the new check results and a How to reproduce section that includes check.cjs --pr. It contains no pre-merge inventory count and no machine paths."
    - "The 261207-kwt SUMMARY exists with status complete and the post-docs handoff, and it is not committed. Every executor commit and every command ran in the task worktree; the 261207-kwt row and docs commit are left to the orchestrator (CONTEXT: Where the work happens)."
  artifacts:
    - path: .planning/STATE.md
      provides: "Dev's Phase 7 state plus the PR's 261205-vad quick-task row linking a tracked file"
      contains: "261205-vad-add-an-unattended-decisions-rule-gsd-dec/261205-vad-SUMMARY.md)"
    - path: src/godot-game/tools/verification/required-cases.json
      provides: "ac-08 source inventory and caller hashes derived from the merged tree"
      contains: "\"path\": \"docs/workflow/unattended-decisions.md\""
    - path: src/godot-game/tools/gameplay-checks/required-cases.json
      provides: "core.permissions caller repositorySha256 derived from the merged tree, dev's childMs and overallMs"
      contains: "\"repositorySha256\""
    - path: .planning/quick/261207-kwt-fix-merge-conflicts-and-prepare-pr-21-fo/261207-kwt-SUMMARY.md
      provides: "Uncommitted record of the merge, checks, hosted runs and the post-docs handoff"
      contains: "status: complete"
  key_links:
    - from: .planning/STATE.md
      to: .planning/quick/261205-vad-add-an-unattended-decisions-rule-gsd-dec/261205-vad-SUMMARY.md
      via: "Relative link checked by DocumentationLinks.CheckTarget, which accepts only tracked files (a folder target reports DOC_TARGET)"
      pattern: "261205-vad-SUMMARY\\.md\\)"
    - from: src/godot-game/tools/verification/required-cases.json
      to: "merged HEAD tree"
      via: "ac08-bindings.cjs derive(root, 'HEAD') writes sources, sourceSetSha256 and every caller repositorySha256"
      pattern: "repositorySha256"
    - from: .github/workflows/basic-checks.yml
      to: src/godot-game/tools/game-tests/check.cjs
      via: "node src/godot-game/tools/game-tests/check.cjs --pr runs basic.repository, which runs DocumentationTests and DocumentationProjectTests"
      pattern: "check.cjs --pr"
---

<objective>
Make pull request #21 (head `feature/261205-vad-unattended-decisions`, base `dev`) mergeable and green, then hand it back ready for the creator to merge.

Merge `origin/dev` (Phase 7 #18 and backlog items #23) into the PR branch with a merge commit. Resolve the conflicts named by the live merge index, re-derive the two ac-08 catalogs with the project's own tool, and fix the folder link in `.planning/STATE.md` that fails `basic.repository`. Prove it with the same `check.cjs --pr` command CI runs, push without force, confirm the hosted jobs and update the PR description.

Purpose: PR #21 is CONFLICTING with `dev`, and both hosted "Basic game checks" jobs fail on `DOC_TARGET .planning/STATE.md … 261205-vad-…`.
Output: one merge commit and up to two linear fix commits on the PR branch, pushed. An updated PR description. An uncommitted `261207-kwt-SUMMARY.md` that gives the orchestrator the post-docs steps.

Decision traceability: CONTEXT.md has no D-NN IDs. Tasks cite its sections: Integration method, CI scope, Where the work happens, and the three Claude's Discretion items (STATE.md, derived inventories, DOC_TARGET fix).
</objective>

<execution_context>
@.claude/gsd-core/workflows/execute-plan.md
@.claude/gsd-core/templates/summary.md
</execution_context>

<context>
@.planning/STATE.md
@AGENTS.md
@.planning/quick/261207-kwt-fix-merge-conflicts-and-prepare-pr-21-fo/261207-kwt-CONTEXT.md
@.planning/quick/261207-kwt-fix-merge-conflicts-and-prepare-pr-21-fo/261207-kwt-RESEARCH.md
@docs/workflow/ai-collaboration.md

Facts observed while planning (worktree root, 2026-12-07):
- HEAD is 4f0a6c9918a995a55f81a5c8ea0569a7622f44de, equal to origin's PR branch. The tree is clean apart from the untracked 261207-kwt quick folder, and `.local/` does not exist yet.
- origin/dev is 7a9e19e5. The merge base is c012a6c61a92c899384c9d49ddd3c6c96fdfa445.
- The PR changed only `.planning/STATE.md`, `AGENTS.md`, `docs/workflow/ai-collaboration.md`, `docs/workflow/gsd.md`, `docs/workflow/unattended-decisions.md`, the two `required-cases.json` catalogs and its own quick folder. Dev changed none of the four docs pages.
- `ac08-bindings.cjs` excludes `.claude/ .codex/ .agents/ .planning/` from the inventory, so STATE.md edits and quick-task records do not stale the catalogs.
- Runner summary lines: `PASS|FAIL <passed>/<selected> objective checks. Report <path>/summary.json` (game-tests) and `PASS <n>/<m> selected obligations; [summary](…)` (verification docs group).
- Git Bash mangles `rev:path` arguments such as `git show origin/dev:.planning/STATE.md` unless `MSYS_NO_PATHCONV=1` is set.
- Gate baselines at HEAD: the STATE folder-link count is 1 and the SUMMARY-link count is 0. No conflict markers exist under `.planning/STATE.md` or `src/godot-game/tools`. The PR body names the pre-merge inventory count twice and has no machine paths.

## Source audit

| Source | ID | Item | Covered by | Status |
| --- | --- | --- | --- | --- |
| GOAL | — | PR #21 conflict-free, CI green, prepared for merge (not merged) | Tasks 1-3, post-docs steps | COVERED |
| REQ | QUICK-261207-KWT | Quick task requirement | Tasks 1-3 | COVERED |
| RESEARCH | §1 | Three conflicts; take dev's catalogs, then commit the merge before `--write` | Task 1 steps 2-6 | COVERED |
| RESEARCH | §2 | DOC_TARGET cause and SUMMARY.md link fix | Task 1 steps 7-9 | COVERED |
| RESEARCH | §3 | No extra obligations from dev beyond the re-derivation | Task 1 step 5 diff scope, Task 2 full checks | COVERED |
| RESEARCH | §4 | Reproduce CI with `check.cjs --pr`, focused `--case basic.repository`, ac-08 check, docs group | Tasks 1-2 | COVERED |
| RESEARCH | Pitfalls 1-5 | Order of `--write`, no hand edits, file links only, dev's frontmatter, hosted confirmation | Tasks 1-2, post-docs steps | COVERED |
| CONTEXT | Integration method | Merge commit, normal push, no rebase or force | Task 1 steps 2-4, Task 2 step 4 | COVERED |
| CONTEXT | CI scope | Run the basic checks locally and fix every failure on the PR branch | Task 1 steps 7-9, Task 2 | COVERED |
| CONTEXT | Where the work happens | All work in the task worktree; never the main checkout | All tasks (shared-cache rule in Task 1) | COVERED |
| CONTEXT | Discretion: STATE.md | Dev base plus the PR's row and Last activity | Task 1 step 3b | COVERED |
| CONTEXT | Discretion: derived inventories | Regenerate with the project tool | Task 1 step 5 | COVERED |
| CONTEXT | Discretion: DOC_TARGET fix | Correct the link target | Task 1 step 8 | COVERED |
| CONTEXT | Domain | Reproduce the cut-off second failing test locally | Task 1 step 7 | COVERED |

Excluded by the orchestrator's constraints, not gaps: the 261207-kwt STATE row, the docs commit, the post-docs check and push, and worktree removal and end-of-task cleanup.
</context>

<tasks>

<task type="tracer">
  <name>Task 1: Merge origin/dev, re-derive the ac-08 catalogs, then reproduce and fix the basic.repository failure end to end</name>
  <precondition>The worktree root is on branch feature/261205-vad-unattended-decisions at 4f0a6c9918a995a55f81a5c8ea0569a7622f44de, which equals origin/feature/261205-vad-unattended-decisions after `git fetch origin`. `git status --porcelain` lists only the untracked 261207-kwt quick folder.</precondition>
  <reversibility rating="reversible">The merge and fix commits stay local until Task 2 pushes. A bad commit is followed by a new commit, never by amending the merge.</reversibility>
  <read_first>
    - .planning/quick/261207-kwt-fix-merge-conflicts-and-prepare-pr-21-fo/261207-kwt-CONTEXT.md (locked decisions)
    - .planning/quick/261207-kwt-fix-merge-conflicts-and-prepare-pr-21-fo/261207-kwt-RESEARCH.md sections 1 and 2 and Common Pitfalls
    - src/godot-game/tools/verification/ac08-bindings.cjs lines 1-30, read after the merge (usage, EXCLUDED_ROOTS)
  </read_first>
  <files>.planning/STATE.md, src/godot-game/tools/gameplay-checks/required-cases.json, src/godot-game/tools/verification/required-cases.json, and any other path that the live merge index lists as unmerged (handled only under step 3 rules c and d)</files>
  <action>
Ground rules (CONTEXT: Where the work happens):
- Work only from the worktree root. The runners may write the shared tool, download and NuGet caches that `workspace-paths.cjs` resolves inside the main checkout. That is the only allowed write outside the worktree. Never run git or an editor with the main checkout as the working directory.
- In Git Bash, set `MSYS_NO_PATHCONV=1` for any command that passes a `rev:path` argument.
- Send every runner's output to a log under `.local/temp/quick-261207-kwt/`. Read only the last lines and the failure briefs.
- End every commit message with the trailer `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.
- Stage by explicit path only. Never stage anything under `.planning/quick/261207-kwt-fix-merge-conflicts-and-prepare-pr-21-fo/`.

1. Setup. Check the precondition. If the PR head is no longer 4f0a6c99, stop and report that someone else pushed. Run `git fetch origin`. Record `git rev-parse origin/dev` for the SUMMARY; research saw 7a9e19e5. Create `.local/temp/quick-261207-kwt/`. If origin/dev has moved, continue: the live index still decides, and step 6 replaces the expected counts.
2. Merge (CONTEXT: Integration method). Run `git merge --no-ff --no-commit origin/dev`. It is expected to stop with conflicts. Save the output of `git diff --name-only --diff-filter=U` to `.local/temp/quick-261207-kwt/conflicts.txt`. This live list alone decides what you resolve. Research expects exactly `.planning/STATE.md` and the two `required-cases.json` catalogs. Record any difference for the SUMMARY.
3. Resolve each listed path:
   a. Each `required-cases.json` catalog under `src/godot-game/tools/` (CONTEXT discretion: derived inventories). Take dev's whole file with `git checkout --theirs -- <path>`, then `git add <path>`. Never merge hash or time-limit lines by hand: neither side's hashes fit the merged tree, and step 5 recomputes them. Keep dev's `childMs` and `overallMs` values.
   b. `.planning/STATE.md` (CONTEXT discretion: STATE.md). Do not take a whole side, because that drops the PR's auto-merged 261205-vad row. The resolved file must equal dev's file except for exactly two things:
      - The PR's `| 261205-vad |` quick-task row, byte for byte, after the `| 261130-nzg |` row where git placed it. Its link is fixed in step 8, not here.
      - One `Last activity:` line in Current Position that keeps both histories. Start with the PR's line unchanged (`Last activity: 2026-12-05 — Completed quick task 261205-vad: …` through `gsd.md.`). Then add ` Earlier: 2026-12-01 — ` followed by dev's text after its date and dash, verbatim. Put no markdown links in this line.
      Every other conflicted line takes dev's side. This covers the frontmatter hunk (current_plan, status, stopped_at, last_updated, last_activity, last_activity_desc, state_head) and the Phase, Current Plan, Total Plans in Phase and Status lines, so STATE keeps dev's Phase 7 completion. Do not add a 261207-kwt row or mention 261207-kwt; the orchestrator adds both after this plan. Then run `git add .planning/STATE.md`.
   c. `AGENTS.md`, `docs/workflow/ai-collaboration.md`, `docs/workflow/gsd.md` or `docs/workflow/unattended-decisions.md`. These are not expected, because dev did not touch them. If one is listed, keep both sides' text (dev's edits and the PR's rule text) and record the hunk resolution for the SUMMARY.
   d. Any other path: stop and report. The PR changed only the paths above and its own quick folder, so any other conflict means the branch or dev is not what research saw.
4. Check that `git diff --name-only --diff-filter=U` prints nothing and that no conflict markers remain in the resolved files. Commit the merge with the subject `Merge origin/dev (Phase 7 #18, backlog #23) into feature/261205-vad-unattended-decisions`. In the body, give one line per conflicted path naming its resolution. Make no other content change in the merge commit, and never amend it later.
5. Re-derive (CONTEXT discretion: derived inventories; RESEARCH "Why a merge commit has to come before --write").
   - Run `node src/godot-game/tools/verification/ac08-bindings.cjs --write`. It derives from HEAD and refuses a dirty tree outside `.planning/`. Expect `WROTE ac08-bindings rows=715 callers=6 repositorySha256=<new>`.
   - `git diff --stat` must list only the two catalogs. The diff may contain only three kinds of change: one added `sources` row for `docs/workflow/unattended-decisions.md` (kind outside-validator, empty owners, null sha256), a new `sourceSetSha256`, and new `repositorySha256` values in the callers.
   - If `--write` fails (for example with `AC08_THEORY`), or any `childMs`, `overallMs`, stage id or other key changes, stop and report. Never edit a catalog by hand.
   - Run `node src/godot-game/tools/verification/ac08-bindings.cjs --check` and expect `PASS ac08-bindings <head12> rows=715 checked=396 sourceStages=25 callers=6 …`.
   - Commit the two catalogs as `chore(quick-261207-kwt): re-derive the ac-08 source inventory after merging dev`.
6. Only if origin/dev was not 7a9e19e5 in step 1: run `node src/godot-game/tools/verification/ac08-bindings.cjs --check --rev origin/dev`. The expected merged counts are dev's rows plus one, with checked, sourceStages and callers unchanged. Use those numbers in place of 715/396/25/6 in this task's verify, and record them.
7. Reproduce the CI failure (CONTEXT domain: reproduce the cut-off second test locally).
   - Write the output of `git rev-parse HEAD` to `.local/temp/quick-261207-kwt/repository-red.rev`.
   - Run `node src/godot-game/tools/game-tests/check.cjs --case basic.repository` with output to `.local/temp/quick-261207-kwt/repository-red.log`. The first run in this worktree prepares and builds from cold and can take several minutes. Run it in the background if it may exceed the shell timeout.
   - Expect `FAIL 0/1 objective checks`. From the report it prints (`summary.json` and the basic.repository test results beside it), record each failing xUnit test and its message for the SUMMARY.
   - Research expects exactly `DocumentationTests.Check_RepositoryIndex_ResolvesAuthority` and `DocumentationProjectTests.Check_ActualProjectPages_MatchesEvaluatedReferences`. Both should report the single DOC_TARGET error for the 261205-vad row in `.planning/STATE.md`.
   - Any other failure is in scope (CONTEXT: CI scope). Fix it after step 8 under the Task 2 repair rules, and record it.
8. Fix (CONTEXT discretion: DOC_TARGET fix). In `.planning/STATE.md`, the 261205-vad row's Directory link points at the task folder (it ends in a slash). `DocumentationLinks.CheckTarget` accepts only tracked files. Change only that link target to `./quick/261205-vad-add-an-unattended-decisions-rule-gsd-dec/261205-vad-SUMMARY.md`. That file is tracked, and every other row links its summary this way. Keep the link text. Commit as `docs(quick-261207-kwt): link the 261205-vad quick-task row to its summary file`.
9. Prove the path. Write the output of `git rev-parse HEAD` to `.local/temp/quick-261207-kwt/repository.rev`. Rerun `node src/godot-game/tools/game-tests/check.cjs --case basic.repository` with output to `.local/temp/quick-261207-kwt/repository.log`, and expect `PASS 1/1 objective checks`. If anything still fails, repair it under the Task 2 rules, then repeat this step and this task's verify.
  </action>
  <verify>
    <automated>export MSYS_NO_PATHCONV=1 && T=.local/temp/quick-261207-kwt && C1=src/godot-game/tools/gameplay-checks/required-cases.json && C2=src/godot-game/tools/verification/required-cases.json && PR0=4f0a6c9918a995a55f81a5c8ea0569a7622f44de && M=$(git rev-list --first-parent --merges -n1 HEAD) &&
test -z "$(git diff --name-only --diff-filter=U)" &&
{ git grep -n -e '^<<<<<<<' -e '^>>>>>>>' -- .planning/STATE.md src/godot-game/tools; test $? -eq 1; } &&
git merge-base --is-ancestor "$PR0" HEAD && git merge-base --is-ancestor origin/dev HEAD &&
test "$(git rev-parse "$M^2")" = "$(git rev-parse origin/dev)" &&
test "$(git rev-list --first-parent --merges --count "$PR0"..HEAD)" = 1 &&
git show origin/dev:.planning/STATE.md > $T/dev-STATE.md && { diff $T/dev-STATE.md .planning/STATE.md > $T/state.diff; test $? -eq 1; } &&
grep -q '^< Last activity: ' $T/state.diff &&
grep -q '^> Last activity: 2026-12-05 .*261205-vad.* Earlier: 2026-12-01 .*07-21 paid tree clearing' $T/state.diff &&
grep -q '^> | 261205-vad |' $T/state.diff &&
! grep '^[<>]' $T/state.diff | grep -q -v -E '^< Last activity: |^> Last activity: |^> \| 261205-vad \|' &&
test -z "$(grep -n '^Last activity: ' .planning/STATE.md | sed -n 2p)" &&
grep -q '261205-vad-add-an-unattended-decisions-rule-gsd-dec/261205-vad-SUMMARY.md)' .planning/STATE.md &&
! grep -q 'rule-gsd-dec/)' .planning/STATE.md &&
git ls-files --error-unmatch .planning/quick/261205-vad-add-an-unattended-decisions-rule-gsd-dec/261205-vad-SUMMARY.md >/dev/null &&
node src/godot-game/tools/verification/ac08-bindings.cjs --check > $T/ac08.log &&
grep -q -E '^PASS ac08-bindings [0-9a-f]{12} rows=715 checked=396 sourceStages=25 callers=6 ' $T/ac08.log &&
git diff -U0 "$M" HEAD -- "$C1" "$C2" > $T/catalog.diff &&
grep -q '^+ *"path": "docs/workflow/unattended-decisions.md",' $T/catalog.diff &&
test -z "$(grep -n '^+ *"path": "docs/workflow/unattended-decisions.md",' $T/catalog.diff | sed -n 2p)" &&
! grep -E '^[-+] ' $T/catalog.diff | grep -v -E '"(repositorySha256|sourceSetSha256)": "[0-9a-f]{64}",?$' | grep -q -v -E '^\+ +(\{|\},?|"path": "docs/workflow/unattended-decisions\.md",|"kind": "outside-validator",|"owners": \[\],|"sha256": null)$' &&
git merge-base --is-ancestor "$(cat $T/repository-red.rev)" HEAD && test "$(cat $T/repository-red.rev)" != "$(git rev-parse HEAD)" && grep -q '^FAIL 0/1 objective checks' $T/repository-red.log &&
test "$(cat $T/repository.rev)" = "$(git rev-parse HEAD)" && grep -q '^PASS 1/1 objective checks' $T/repository.log</automated>
  </verify>
  <done>
- One merge commit sits on the first-parent chain. Its second parent is origin/dev, and only linear commits follow it.
- No unmerged entry and no conflict marker remain.
- STATE.md differs from dev's file by exactly three diff lines: the combined Last activity line and the 261205-vad row, which now links its tracked SUMMARY.md.
- The catalogs are re-derived and `ac08-bindings.cjs --check` passes with rows=715, or the step 6 counts. The catalog diff since the merge holds only the new sources row and hash values.
- basic.repository failed 0/1 before the link fix, with the failing tests recorded, and passes 1/1 at HEAD.
  </done>
</task>

<task type="auto">
  <name>Task 2: Run the full CI-equivalent checks, repair any failure, push without force and confirm the hosted checks</name>
  <reversibility rating="costly">The push publishes the merge on the shared PR branch. Force-push is forbidden, so any later correction has to be a new commit. The creator authorized the push (CONTEXT: Integration method, Specific Ideas).</reversibility>
  <read_first>
    - .local/temp/quick-261207-kwt/repository.log (the Task 1 green run)
    - .planning/quick/261207-kwt-fix-merge-conflicts-and-prepare-pr-21-fo/261207-kwt-RESEARCH.md section 4 (Reproducing CI locally)
    - docs/workflow/cleanup.md section "During a task"
  </read_first>
  <files>No planned file change. Repair commits only if a check fails, each limited to the failing cause (CONTEXT: CI scope).</files>
  <action>
1. Full CI equivalent (CONTEXT: CI scope). Write the output of `git rev-parse HEAD` to `.local/temp/quick-261207-kwt/pr.rev`. Run `node src/godot-game/tools/game-tests/check.cjs --pr` with output to `.local/temp/quick-261207-kwt/pr.log`. The hosted workflow runs this command on windows-2025 and ubuntu-24.04: strict build, repository, pure and headless smoke. Expect `PASS 4/4 objective checks`. Record the report path it prints, relative to the repository.
2. The PR's own reproduction. Write HEAD to `.local/temp/quick-261207-kwt/docs.rev`. Run `node src/godot-game/tools/verification/check.cjs --group docs` with output to `.local/temp/quick-261207-kwt/docs.log`. Expect `PASS N/N selected obligations`. It was 36/36 before the merge; dev may have changed N, so record the number. Then rerun `node src/godot-game/tools/verification/ac08-bindings.cjs --check`.
3. Repair rules, for any failure in steps 1-2, in Task 1, or on the hosted runs:
   - Read the failure brief in the run's `summary.json` before changing anything. Reproduce it with the runner's `--case <id>` replay.
   - Fix the cause on this branch in a new commit named `fix(quick-261207-kwt): <what>`. Never amend or rewrite the merge, never weaken a test, validator, pin, exemption or expected count, and never hand-edit a catalog.
   - A repair that changes a tracked file outside `.planning/` changes the ac-08 inputs. Rerun `ac08-bindings.cjs --write` and then `--check`, and commit the catalogs as in Task 1 step 5.
   - A docs-group failure that CI does not run, and that neither the PR's pages nor this task's STATE edit causes, is an outside finding. Record it for the SUMMARY and do not widen scope to fix it.
   - After each repair, rerun steps 1 and 2 so that pr.rev and docs.rev name the final HEAD. Delete the bulky payload of superseded run folders as `docs/workflow/cleanup.md` "During a task" describes, and keep their reports.
4. Push (CONTEXT: Integration method). Run `git push origin feature/261205-vad-unattended-decisions` with no force option of any kind. Then run `git fetch origin` and confirm the remote branch equals HEAD.
5. Hosted confirmation.
   - GitHub computes mergeability asynchronously. Poll `gh pr view 21 --json mergeable,headRefOid,state` with a bounded loop until `mergeable` is no longer UNKNOWN. It must be MERGEABLE, headRefOid must equal HEAD, and state must be OPEN.
   - Watch the "Basic game checks" runs for this head with `gh pr checks 21 --watch`, in the background if needed; each job has an 18-minute timeout. Both jobs, windows-2025 and ubuntu-24.04, must succeed.
   - If a hosted job fails, read `gh run view <run-id> --log-failed`. If the log is cut off, download the run artifact into `.local/temp/quick-261207-kwt/`. Apply the repair rules, rerun steps 1-2, push again and watch again.
   - Record the hosted run IDs and results for the SUMMARY. Never run `gh pr merge`, and never change the PR's draft state.
  </action>
  <verify>
    <automated>T=.local/temp/quick-261207-kwt && PR0=4f0a6c9918a995a55f81a5c8ea0569a7622f44de &&
test "$(cat $T/pr.rev)" = "$(git rev-parse HEAD)" && grep -q '^PASS 4/4 objective checks' $T/pr.log &&
test "$(cat $T/docs.rev)" = "$(git rev-parse HEAD)" && grep -q -E '^PASS ([0-9]+)/\1 selected obligations' $T/docs.log &&
node src/godot-game/tools/verification/ac08-bindings.cjs --check > $T/ac08-final.log && grep -q '^PASS ac08-bindings ' $T/ac08-final.log &&
git fetch origin && test "$(git rev-parse HEAD)" = "$(git rev-parse origin/feature/261205-vad-unattended-decisions)" &&
git merge-base --is-ancestor "$PR0" HEAD &&
test "$(gh pr view 21 --json headRefOid -q .headRefOid)" = "$(git rev-parse HEAD)" &&
test "$(gh pr view 21 --json mergeable -q .mergeable)" = MERGEABLE &&
test "$(gh pr view 21 --json state -q .state)" = OPEN &&
gh pr checks 21</automated>
  </verify>
  <done>
- `check.cjs --pr` prints PASS 4/4 and the docs group passes N/N, both at HEAD. `ac08-bindings.cjs --check` passes.
- HEAD is pushed without force and equals the remote PR branch, which still contains 4f0a6c99.
- PR #21 is OPEN and MERGEABLE, and its head is HEAD. Both hosted Basic game checks jobs succeed on it.
  </done>
</task>

<task type="auto">
  <name>Task 3: Update the PR #21 description and write the uncommitted SUMMARY with the post-docs handoff</name>
  <reversibility rating="reversible">GitHub keeps the description's edit history. The SUMMARY is local and uncommitted.</reversibility>
  <read_first>
    - docs/workflow/ai-collaboration.md sections "Phase Branches and Pull Requests" and "Workspace Cleanup" (PR description and How to reproduce rules)
    - .claude/gsd-core/templates/summary.md
    - the current PR body, from `gh pr view 21 --json body -q .body`
  </read_first>
  <files>.planning/quick/261207-kwt-fix-merge-conflicts-and-prepare-pr-21-fo/261207-kwt-SUMMARY.md (written, never staged or committed); the PR #21 description on GitHub, edited through a body file under .local/temp/quick-261207-kwt/</files>
  <action>
1. PR description. Save the current body to `.local/temp/quick-261207-kwt/pr-body.md` and edit that file:
   - Keep the Summary, Creator decisions and "Decisions made without the creator" sections unchanged, and keep the closing attribution line.
   - Add a `## Merge of dev (quick 261207-kwt)` section before Checks, in short plain sentences. Say that origin/dev at its short SHA (Phase 7 #18 and backlog items #23) was merged with a merge commit (give its short SHA), with no rebase or force-push. List the conflicted paths and their resolutions from `conflicts.txt`. Say the catalogs were re-derived with `ac08-bindings.cjs --write` and give the row count. Describe the hosted failure, where both Documentation tests reported DOC_TARGET because the 261205-vad STATE row linked a folder, and the fix: the row now links its SUMMARY.md.
   - In the Checks table, replace the rows from the pre-merge inventory and docs runs with the new results and the tested short SHA: `ac08-bindings.cjs --check` (rows and checked), `game-tests/check.cjs --pr` (PASS 4/4), `verification/check.cjs --group docs` (PASS N/N), and hosted Basic game checks on both runners. Keep the plan checker, code review and verifier rows, labelled as quick task 261205-vad at 21d67fa.
   - In How to reproduce, add `node src/godot-game/tools/game-tests/check.cjs --pr` with its expected `PASS 4/4 objective checks`. Replace the old expected inventory and docs-group numbers with the new ones. No pre-merge inventory count may remain anywhere in the body.
   - Use repository-relative paths and symbolic locations only: no drive letters, user folders or other machine paths.
   Apply the file with `gh pr edit 21 --body-file .local/temp/quick-261207-kwt/pr-body.md`. Do not change the title, draft state, reviewers or labels, and do not merge.
2. SUMMARY. Write `.planning/quick/261207-kwt-fix-merge-conflicts-and-prepare-pr-21-fo/261207-kwt-SUMMARY.md` from the summary template, with frontmatter `status: complete`. Do not stage or commit it, the PLAN or any 261207-kwt STATE row; the orchestrator commits them. Include:
   - the merge commit SHA with both parents, origin/dev's SHA and the linear commits that follow;
   - a resolution table with one row per path in `conflicts.txt`, and any difference from research;
   - the red run's failing tests and messages, and the green run;
   - a results table (command | tested revision | exit | counts | report path) for the ac-08 check, both focused basic.repository runs, `--pr`, the docs group and the hosted jobs with their run IDs;
   - any repairs made, and any outside findings left unfixed;
   - the ignored paths this task created, for the orchestrator's end-of-task cleanup: `.local/runs`, `.local/temp` and the build outputs (`bin`, `obj`, `.godot`) in this worktree;
   - a `## Post-docs steps (orchestrator)` list copied from this plan's verification section;
   - `## How to reproduce`, with the commands run from the worktree root.
   Use repository-relative paths and symbolic locations only.
  </action>
  <verify>
    <automated>T=.local/temp/quick-261207-kwt && S=.planning/quick/261207-kwt-fix-merge-conflicts-and-prepare-pr-21-fo/261207-kwt-SUMMARY.md &&
gh pr view 21 --json body -q .body > $T/pr-body-live.md &&
grep -q '^## How to reproduce' $T/pr-body-live.md &&
grep -q -F 'game-tests/check.cjs --pr' $T/pr-body-live.md &&
grep -q -F '261207-kwt' $T/pr-body-live.md &&
! grep -q 'rows=613' $T/pr-body-live.md &&
! grep -q -E '(^|[^A-Za-z])[A-Za-z]:[\\/]' $T/pr-body-live.md &&
test "$(gh pr view 21 --json state,isDraft -q '.state+" "+(.isDraft|tostring)')" = "OPEN false" &&
test -f "$S" && grep -q '^status: complete' "$S" && grep -q '^## How to reproduce' "$S" && grep -q '^## Post-docs steps (orchestrator)' "$S" &&
! grep -q -E '(^|[^A-Za-z])[A-Za-z]:[\\/]' "$S" &&
! git ls-files --error-unmatch "$S" >/dev/null 2>&1 &&
test -z "$(git log --format=%H 4f0a6c9918a995a55f81a5c8ea0569a7622f44de..HEAD -- .planning/quick/261207-kwt-fix-merge-conflicts-and-prepare-pr-21-fo/)" &&
git status --porcelain > $T/status.txt &&
test -z "$(grep -v '^?? .planning/quick/261207-kwt-fix-merge-conflicts-and-prepare-pr-21-fo/$' $T/status.txt)"</automated>
  </verify>
  <done>
- The PR #21 description has the dev-merge section, the new Checks results, and a How to reproduce section that includes `check.cjs --pr`. It has no pre-merge inventory count and no machine paths. The PR is open, not a draft, and not merged.
- The SUMMARY exists with status complete, the results table, How to reproduce and the post-docs steps, and it is untracked.
- No 261207-kwt record is committed. The working tree is clean apart from the 261207-kwt quick folder.
  </done>
</task>

</tasks>

<threat_model>
## Trust Boundaries

| Boundary | Description |
|----------|-------------|
| origin/dev to PR branch | Incoming Phase 7 and backlog bytes are merged into a published review branch |
| Executor edits to hash-bound catalogs | Derived ac-08 hashes that a hand edit could silently weaken |
| Local session to GitHub | Push and PR description edits on a shared remote |
| Task records to repository | SUMMARY and PR text could leak machine paths |

## STRIDE Threat Register

| Threat ID | Category | Component | Severity | Disposition | Mitigation Plan |
|-----------|----------|-----------|----------|-------------|-----------------|
| T-261207-kwt-01 | Tampering | both `required-cases.json` catalogs | high | mitigate | Take dev's catalogs and commit the merge first. Write values only with `ac08-bindings.cjs --write` derived from HEAD. The Task 1 verify allows only the unattended-decisions.md sources row and 64-hex hash lines in the catalog diff since the merge, and requires `--check` PASS with fixed counts. Any childMs, overallMs or stage change stops the task. |
| T-261207-kwt-02 | Repudiation | PR branch history | high | mitigate | Use one `--no-ff` merge commit (second parent origin/dev) followed by linear commits. Never amend the merge, never rebase, and push with no force option. Task 1 and Task 2 verify that 4f0a6c99 stays an ancestor and that exactly one first-parent merge exists. |
| T-261207-kwt-03 | Tampering | `.planning/STATE.md` | medium | mitigate | Resolve on dev's base. The verify requires a three-line diff against dev, dev's frontmatter and position byte-identical, the 261205-vad row present and linked to a tracked file, and both Last activity histories. |
| T-261207-kwt-04 | Elevation of privilege | PR #21 merge, main checkout | high | mitigate | No `gh pr merge` and no draft-state change; the Task 3 verify requires OPEN and not draft. Every command runs from the worktree root. The only writes outside it are the shared caches that `workspace-paths.cjs` resolves. |
| T-261207-kwt-05 | Information disclosure | PR description, SUMMARY | medium | mitigate | Use repository-relative paths and symbolic locations only. The Task 3 verify rejects drive-letter paths in both. CI logs are summarized, not pasted. |
| T-261207-kwt-06 | Denial of service | hosted CI, local disk | low | accept | `--pr` is not a heavy step under cleanup.md; research measured 120 GB free. Superseded run payloads are deleted after repairs, and each hosted job has an 18-minute timeout. |
| T-261207-kwt-SC | Tampering | package installs | low | accept | No npm, pip or cargo install. The build restores NuGet packages in locked mode from the shared verified caches. |
</threat_model>

<verification>
Executor gates: the three task `<automated>` blocks, run in order from the worktree root.

Gate notes:
- The conflict-marker check and the working-tree check are guards; they already pass at HEAD.
- The detecting gates fail at HEAD before the work, as they should: merge ancestry and the second parent, the three-line STATE diff, the SUMMARY-link count of 1 and the folder-link count of 0, ac-08 rows=715, the red and green run logs, MERGEABLE, the PR body free of the pre-merge inventory count and mentioning 261207-kwt.

## Post-docs steps (orchestrator, after this plan; not executor work)

1. Add the 261207-kwt quick-task row with `quick-tasks-append`. Its derived permalink links the task folder, which is the form that broke CI. Change that row's Directory target to `./quick/261207-kwt-fix-merge-conflicts-and-prepare-pr-21-fo/261207-kwt-SUMMARY.md`. Update the Last activity line by putting the 261207-kwt entry first and keeping the existing text after ` Earlier: `, so the merged histories survive.
2. Commit the PLAN, the SUMMARY, the other task records that exist (CONTEXT, RESEARCH, REVIEW, VERIFICATION) and `.planning/STATE.md` in one docs commit. The linked SUMMARY must be tracked in the same commit as its row.
3. At that commit, rerun `node src/godot-game/tools/game-tests/check.cjs --pr` (expect PASS 4/4) and `node src/godot-game/tools/verification/ac08-bindings.cjs --check` (expect PASS; `.planning/` is outside the ac-08 inventory, so the counts do not change).
4. Run `git push origin feature/261205-vad-unattended-decisions` with no force option. Confirm that both hosted Basic game checks jobs pass on the final head and that `gh pr view 21 --json mergeable` is MERGEABLE. If the PR's Checks table names the executor's head, update it to the final head with `gh pr edit 21 --body-file`. Do not merge the PR.
5. End-of-task cleanup belongs to the orchestrator and is outside this plan.
</verification>

<success_criteria>
- PR #21 is MERGEABLE against dev, with one merge commit and linear fix commits, pushed without force.
- `node src/godot-game/tools/game-tests/check.cjs --pr` prints PASS 4/4 at the pushed head, and both hosted Basic game checks jobs succeed.
- The ac-08 catalogs are re-derived by the tool and `--check` passes. STATE.md keeps dev's Phase 7 state, the PR's row and both Last activity histories, and no folder link is left in it.
- The PR description and the uncommitted SUMMARY record the merge, the checks and How to reproduce. The post-docs steps are handed to the orchestrator, and the PR is not merged.
</success_criteria>

<output>
Create `.planning/quick/261207-kwt-fix-merge-conflicts-and-prepare-pr-21-fo/261207-kwt-SUMMARY.md` (frontmatter `status: complete`) and leave it uncommitted. The orchestrator commits it together with this PLAN and the 261207-kwt STATE row, then runs the post-docs steps.
</output>
