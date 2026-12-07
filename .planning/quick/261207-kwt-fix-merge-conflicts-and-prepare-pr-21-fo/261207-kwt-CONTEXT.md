# Quick Task 261207-kwt: Fix merge conflicts and prepare PR 21 for merge - Context

**Gathered:** 2026-12-07
**Status:** Ready for planning

<domain>
## Task Boundary

Pull request https://github.com/Sebreiro/kingdom-zombies-game/pull/21 (head `feature/261205-vad-unattended-decisions`, base `dev`) is CONFLICTING with `dev` and its "Basic game checks" CI (both windows-2025 and ubuntu-24.04) fails in `basic.repository`. Make it mergeable and green.

Known facts at discussion time:
- `dev` gained two commits since the PR branched (merge base c012a6c6): `af70f558` Phase 7 camp economy (#18) and `7a9e19e5` backlog items 999.6/999.7 (#23).
- Files changed on both sides: `.planning/STATE.md`, `src/godot-game/tools/gameplay-checks/required-cases.json`, `src/godot-game/tools/verification/required-cases.json` (the last two are derived inventories; the PR re-derived the ac-08 source inventory for its new rule page `docs/workflow/unattended-decisions.md`).
- CI failure on the PR head (run 47578468984): `DocumentationProjectTests.Check_ActualProjectPages_MatchesEvaluatedReferences` reports `DOC_TARGET .planning/STATE.md:274 .planning/quick/261205-vad-add-an-unattended-decisions-rule-gsd-dec`. A second failing test in the same run was cut off in the log and must be reproduced locally.

</domain>

<decisions>
## Implementation Decisions

### Integration method
- Merge `origin/dev` into the PR branch with a merge commit and push normally. No rebase, no force-push.

### CI scope
- Make CI green: after resolving conflicts, run the basic checks locally (the same `node src/godot-game/tools/game-tests/check.cjs --pr` path CI runs, or its `basic.repository` part) and fix every failure on the PR branch.

### Where the work happens
- All work, including this quick task's own artifacts (PLAN, SUMMARY, REVIEW, VERIFICATION, STATE.md row), happens in the dedicated worktree `D:/GitWorktrees/KingdomZombies/kz-261207-kwt-pr21-merge` on branch `feature/261205-vad-unattended-decisions`, so the main checkout (another session on `feature/261206-qdh-phase-7-session-analysis`) is not disturbed. Never switch branches or write files in `D:/Work/Games/KingdomZombies`.
- Remove the worktree at task end per docs/workflow/cleanup.md (delete `.local/runs` and `.local/temp` first; then `workspace-cleanup.cjs --apply --worktrees-only --remove-worktree <path>` from the main checkout).

### Claude's Discretion
- How to resolve `STATE.md`: take dev's content as the base and re-add the PR's quick-task row(s) and "Last activity" information so both sides survive.
- Derived inventories: regenerate with the project's own derivation tools rather than hand-merging JSON.
- Fix for the DOC_TARGET failure (e.g., correct link form or target).

</decisions>

<specifics>
## Specific Ideas

- Pushing to the PR branch is authorized by the user's request ("prepare PR for merge"). Do not merge the PR itself.

</specifics>

<canonical_refs>
## Canonical References

- docs/workflow/ai-collaboration.md (phase branches and PRs, task worktrees)
- docs/workflow/cleanup.md (worktree removal)
- docs/workflow/code-review.md, docs/workflow/verification.md, docs/workflow/local-testing.md

</canonical_refs>
