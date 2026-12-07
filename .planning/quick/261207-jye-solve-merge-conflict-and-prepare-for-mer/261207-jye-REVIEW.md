---
phase: quick-261207-jye
reviewed: 2026-12-07T00:00:00Z
depth: quick
files_reviewed: 14
files_reviewed_list:
  - .planning/STATE.md
  - docs/architecture/repository-layout.md
  - docs/workflow/setup.md
  - src/godot-game/game/content/pack-index.json
  - src/godot-game/game/content/packs/delivery.json
  - src/godot-game/tools/gameplay-checks/required-cases.json
  - src/godot-game/tools/verification/required-cases.json
  - docs/code/engine-generated-spans.json
  - docs/code/generated-callsite-adaptations.json
  - src/godot-game/tests/verification/ExemptionTests.cs
  - src/godot-game/tools/asset-pipeline/content.cjs
  - src/godot-game/tools/asset-pipeline/scenarios.cjs
  - src/godot-game/tools/asset-pipeline/required-cases.json
  - src/godot-game/tools/game-tests/catalog.cjs
findings:
  critical: 0
  warning: 2
  info: 3
  total: 5
status: issues_found
---

# Quick 261207-jye: Code Review Report (merge resolutions)

**Reviewed:** 2026-12-07
**Depth:** quick (with targeted reproduction of the conflict sets and binding checks)
**Files Reviewed:** 14
**Status:** issues_found

## Summary

Scope: merges b34de0aa (a0b92a91 + dev af70f558) and 8de9d2a8 (d0db0dfa + dev 805db186), and the rebind commits 90a23e44, d0db0dfa and c0393d08. Only content those commits created was judged. Dev's own code is out of scope.

None of the merge resolutions is wrong. What was checked independently:

- **Conflict sets.** `git merge-tree --write-tree` gives the same files the commit messages and the PR describe. Merge 1 has 7 files, and `verification/required-cases.json` has 12 conflict blocks. Merge 2 has 3 files (STATE.md and both catalogs), and `verification/required-cases.json` has 6 blocks.
- **No evil merges.** I diffed each auto-merge tree (25a1024d and e2057f68) against its committed merge. Only the conflicted files differ. The auto-merged overlap files were not touched by hand.
- **Overlap files keep both sides.** For `content.cjs`, `catalog.cjs`, `ExemptionTests.cs`, `scenarios.cjs`, `gameplay-checks/required-cases.json` and `asset-pipeline/required-cases.json`, `git diff origin/dev HEAD` shows only the PR's own changes:
  - `feedPath` is removed and `godotFeed` is handled as a legacy record.
  - The setup wording is "a restored package folder".
  - `baselineHash` is `c5ddb21a…`. Dev did not change the first 18 `local` callsite rows, so this value still holds.
  - The `export.layout` module hash is updated.
- **Dev intent kept.**
  - Dev's `childMs: 75000` values are kept in both catalogs.
  - Dev's csproj `sourceInputs` hash `a1a1131d…` is in `generated-callsite-adaptations.json` and matches the current file.
  - Dev's `tools/` and `downloads/` layout rows are kept.
  - Dev's "Shared Python and PowerShell" section is kept.
  - Dev's `docs/workflow/unattended-decisions.md` outside-validator row is kept.
- **Register hashes.**
  - `engine-generated-spans.json` hashes to `96fb3599…`, which appears 3 times.
  - `generated-callsite-adaptations.json` hashes to `6c775660…`, which appears 4 times.
  - No stale register hash from either side remains anywhere (`dc43a4cf`, `3b3939cc`, `4e5b07f6`, `52b295fc`).
  - No retired package hash remains (`ce2beb0b`, `75aad61e`, `3d1ed30c`, `16b6ca68`).
- **File hashes in the verification catalog.** All 407 `{path, sha256}` pairs in `verification/required-cases.json` match the current file bytes.
- **Asset cascade.**
  - `delivery.json` hashes to `abf226a2…`, which matches `pack-index.json`.
  - The asset catalog hashes to `84ae5d57…` (691440 bytes), which matches `fixtureCatalog` in `delivery.json`.
- **Binding tools reproduced at c0393d08.**
  - `PASS ac08-bindings … rows=718 checked=396 sourceStages=25 callers=6 repositorySha256=f801b383…`
  - `PASS asset-bindings modules=423 valid=180`
  - `PASS current-replay 57 historical, 30 changed, 41 added`
- **STATE.md.**
  - The 261203-j2s row appears exactly once, before the 261205-vad and 261207-kwt rows.
  - The `261207-kwt` folder exists.
  - Dropping the PR's older frontmatter, `state_head` and "Last activity" in favour of dev's newer Phase 7 values is correct.
- **Docs.**
  - The anchors `#nuget-packages`, `#shared-python-and-powershell`, `#shared-node`, `#workspace-folder` and `#moving-a-checkout-to-the-local-folder` all resolve.
  - The retired wording `verified/authenticated engine feed`, `Godot package feed`, `managedPackageArchive` and `verified package feed` does not come back in docs or code.

Not reproduced:
- `rebind-gates.cjs --base origin/dev …`: the auto-mode classifier blocked running it.
- The 160 Node tests and the docs and pins groups: skipped at quick depth.

## Warnings

### WR-01: The PR and SUMMARY say the 33 cases were not rerun because "their inputs did not change", which is false

**File:** `src/godot-game/tools/verification/required-cases.json:7042,10664,13961,18380,18498,18651`; `src/godot-game/tools/gameplay-checks/required-cases.json:44`. The claim itself is in the PR 20 body ("They were not rerun after the second merge, because their inputs did not change") and in `261207-jye-SUMMARY.md` lines 23 and 135.

**Issue:** c0393d08 rewrote inputs of cases in the 33-case list:
- It changed `ac-08.complete`'s `sourceSetSha256` (`9a5d7f54…` → `b277e1fd…`).
- It changed `callerStages.repositorySha256` (`b8a87fed…` → `f801b383…`) for `R-50.positive`, `rules.godot-companion-positive`, `rules.godot-companion-negative` and `rules.exemptions`.

`check.cjs:340` rejects a caller with `CALLER_PLAN` when that hash differs, and `ExemptionTests.cs:666` asserts it at execution. Two more callers were rebound in both merges but never executed in this task, because they are not in the 33-case list: `rules.godot-callsite-boundary` and the gameplay-checks `core.permissions`.

The actual risk is low: `ac08-bindings --check` passes, and it computes the same digest. Even so, the evidence statement is inaccurate, and an execution result at d0db0dfa does not cover the rebound rows at c0393d08.

**Fix:** Do one of these:
- Rerun the caller cases at c0393d08 (`check.cjs --cases ac-08.complete,R-50.positive,rules.godot-companion-positive,rules.godot-companion-negative,rules.exemptions,rules.godot-callsite-boundary`, plus the gameplay-checks `core.permissions` caller), and record the nonce in the PR and SUMMARY.
- Or reword the claim: "the second merge changed only the ac-08 `sourceSetSha256` and the caller `repositorySha256` bindings, and `ac08-bindings --check` reproduces them; the 33 cases were not re-executed".

### WR-02: Retired feed wording is still in live case metadata, but the PR says the feed was retired everywhere

**File:** `src/godot-game/tools/game-tests/catalog.json:788` (also `src/godot-game/tools/asset-pipeline/required-cases.json:24,65`)

**Issue:** The `basic.strict-build` setup still says "Use the pinned SDK and an authenticated Godot package feed." The asset catalog's `export.layout` environment still says "pinned local Godot feed/cache".

The merges did not cause this: the same text is at a0b92a91, before either merge. But it contradicts the PR 20 body ("The verified-archive feed is retired from NuGet.config, the bootstrap, toolchain.json, the asset pipeline and the docs"). `basic.strict-build` runs on every PR, and since this PR it restores from nuget.org into `global-packages`, so the setup text describes something that no longer exists. The PR's own edit to the sibling row in `catalog.cjs:151` ("a restored package folder") shows that this one was missed.

**Fix:**
- Change `catalog.json:788` to `"Use the pinned SDK and a locked restore from nuget.org into the shared package folder."`, then run whatever catalog or binding rebind `catalog.json` needs.
- Leave the asset-catalog text as a historical environment description if it is hash-bound evidence. Otherwise narrow the PR wording to "retired from the build and restore path".

## Info

### IN-01: The NuGet isolation and restore paragraphs now sit under the "Shared Python and PowerShell" heading

**File:** `docs/workflow/setup.md:93-126`

**Issue:** Dev inserted `## Shared Python and PowerShell` before the engine-defects, bootstrap, isolation-variables and restore paragraphs. The PR's rewritten `NUGET_PACKAGES` / global-packages paragraph (line 97) and its restore paragraph (lines 117-124) therefore fall under a heading about CPython and PowerShell. The merge resolution matches the commit message ("the PR's hook-launcher paragraph, then dev's Shared Python and PowerShell section"), so the structure is dev's. Still, a reader who follows `#nuget-packages` or `#shared-python-and-powershell` gets confusing nesting.

**Fix:** Add a heading such as `## Engine bootstrap and restore` before line 93. Keep the existing anchors.

### IN-02: Two lines in the PR description are out of date after the Phase 7 merge

**File:** PR 20 body, under "What changes, Phase 7 and older branches" and "Notes"

**Issue:** The body says the global-packages name "keeps branches on the old locks (Phase 7) working" and that "the main checkout and the Phase 7 branch keep the old setup until they merge dev". Phase 7 (#18, af70f558) is now in dev and in this branch. The branch on the old locks is dev itself, together with the main checkout on dev, until PR 20 merges.

**Fix:** Replace "the Phase 7 branch" with "dev (and branches cut from it before this PR)". Say that `.local/nuget/packages` and `.local/nuget/feed` can be deleted once PR 20 has merged and no open branch predates it.

### IN-03: The 261207-jye task record is not committed and has no STATE.md row

**File:** `.planning/STATE.md:391-393`; `.planning/quick/261207-jye-solve-merge-conflict-and-prepare-for-mer/` (untracked)

**Issue:** The PR head c0393d08 contains the merge and rebind commits, but not the 261207-jye CONTEXT/PLAN/RESEARCH/SUMMARY files. It also has no Quick Tasks row, although the 261207-kwt row records the same kind of work for PR 21. The PR body points readers to "the 261207-jye SUMMARY" for the case id list, and that file is not on the branch.

**Fix:** After the review, commit the 261207-jye artifacts and add a `| 261207-jye | Merge dev into PR 20 twice and rebind … | 2026-12-07 | c0393d08 | … |` row after 261207-kwt. Commits that touch only `.planning/` do not change any binding, because the ac-08 caller repository hash covers no `.planning/` files. Running `ac08-bindings --check` afterwards would confirm this.

---

_Reviewed: 2026-12-07_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: quick_
