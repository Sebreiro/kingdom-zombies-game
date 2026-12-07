# Quick Task 261207-jye: Solve merge conflict and prepare for merge PR 20 (feature/261203-j2s-nuget-auto-restore into dev) - Context

**Gathered:** 2026-12-07
**Status:** Ready for planning

<domain>
## Task Boundary

Resolve the merge conflicts between `origin/dev` (now containing Phase 7, squash-merged as #18, commit af70f558) and PR 20's head branch `feature/261203-j2s-nuget-auto-restore` (https://github.com/Sebreiro/kingdom-zombies-game/pull/20), so the PR becomes mergeable with green CI. Merge base: c012a6c6.

A trial `git merge --no-commit origin/dev` (aborted) conflicted in 7 files:

- `.planning/STATE.md` (2 hunks)
- `docs/architecture/repository-layout.md` (1)
- `docs/workflow/setup.md` (1)
- `src/godot-game/game/content/pack-index.json` (2)
- `src/godot-game/game/content/packs/delivery.json` (1)
- `src/godot-game/tools/gameplay-checks/required-cases.json` (1)
- `src/godot-game/tools/verification/required-cases.json` (12)

Auto-merged but touched by both sides (must be checked for semantic breakage): `docs/code/engine-generated-spans.json`, `docs/code/generated-callsite-adaptations.json`, `src/godot-game/tests/verification/ExemptionTests.cs`, `src/godot-game/tools/asset-pipeline/content.cjs`, `required-cases.json`, `scenarios.cjs`, `src/godot-game/tools/game-tests/catalog.cjs`.

</domain>

<decisions>
## Implementation Decisions

### Integration strategy
- Merge `origin/dev` INTO the PR branch with one merge commit. No rebase, no force-push. Existing 24 PR commits stay as they are.

### Local proof
- Run only the affected checks: hash/register consistency (required-cases registers, ac source-set bindings, baseline hashes), content-pack/pack-index checks, and the NuGet restore + hook-launcher tests touched by the PR. CI covers the rest.
- Hash-bearing files (pack-index.json, delivery.json, required-cases.json registers) must be regenerated/recomputed with the project's own tools, never hand-edited to a guessed hash.

### Push
- After the merge commit and passing checks, push `feature/261203-j2s-nuget-auto-restore` to origin so GitHub re-evaluates mergeability and CI. Do NOT merge the PR (merging stays with the creator).

### Claude's Discretion
- How each docs/STATE.md hunk is combined (keep both sides' intent; STATE.md should reflect dev's Phase 7 completion plus the j2s quick-task row and this task's row).
- Exact check commands, chosen from docs/workflow/local-testing.md and verification.md.

</decisions>

<specifics>
## Specific Ideas

- Working tree is the session worktree `D:\GitWorktrees\KingdomZombies\kz-07-camp-economy-and-development`, now switched to `feature/261203-j2s-nuget-auto-restore` (clean, up to date with origin).
- The PR's own commits record how its hashes were recomputed (e.g. edb433d6 "recompute the register baseline hashes", 7b8c52de / 5f797efa "rebind ac-08 source sets", 26bb0122 "rebind the asset catalog") — reuse those procedures.

</specifics>

<canonical_refs>
## Canonical References

- AGENTS.md; docs/workflow/ai-collaboration.md (PR rules: never merge without instruction); docs/workflow/cleanup.md
- docs/workflow/local-testing.md, docs/workflow/verification.md
- .planning/quick/261203-j2s-*/ (PR 20's plan and summary)

</canonical_refs>
