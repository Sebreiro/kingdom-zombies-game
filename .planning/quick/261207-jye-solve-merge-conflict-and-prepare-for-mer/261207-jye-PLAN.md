---
phase: quick-261207-jye
plan: 01
type: execute
wave: 1
depends_on: []
files_modified:
  # Task 1: the merge commit (the live conflict list decides the resolved set; these are the expected seven)
  - .planning/STATE.md
  - docs/architecture/repository-layout.md
  - docs/workflow/setup.md
  - src/godot-game/game/content/pack-index.json
  - src/godot-game/game/content/packs/delivery.json
  - src/godot-game/tools/gameplay-checks/required-cases.json
  - src/godot-game/tools/verification/required-cases.json
  # Task 2: tool-written rebind commits (engine-generated-spans.json only if current-replay --check fails)
  - src/godot-game/tools/asset-pipeline/required-cases.json
  - docs/code/engine-generated-spans.json
  # Task 3: evidence record (the orchestrator commits it in its Step 8 docs commit)
  - .planning/quick/261207-jye-solve-merge-conflict-and-prepare-for-mer/261207-jye-SUMMARY.md
autonomous: true
requirements: [QUICK-261207-JYE]

estimate:
  tokens: 110000
  raw_tokens: 110000
  tasks: 3
  confidence: low
  # estimate-calibration: factor 1, 0 samples. Tier B+C wall time is about 55-65 min in the background and CI about
  # 15-25 min; neither costs context beyond reading the result lines.

must_haves:
  truths:
    - "feature/261203-j2s-nuget-auto-restore contains origin/dev through exactly one new merge commit whose parents are the PR head and origin/dev; the PR's existing commits (ending at a0b92a91) are unchanged, nothing was rebased and nothing was force-pushed (CONTEXT: Integration strategy)."
    - "No conflict markers remain; the four hash-bearing JSON files parse; every JSON hunk took dev's side at hunk level, so the PR's auto-merged rows (node-setup outside-validator rows, observationsSha256 cohorts, layout and engine-adaptations bindings) survive."
    - "Every hash-bearing value is tool-derived or computed from the merged register bytes, never typed: asset-bindings --check, ac08-bindings --check and current-replay --check pass, and rebind-gates --base origin/dev ac08 assets history passes (it compares every producer registry sha256 and callerAuthority with the file) (CONTEXT: Local proof)."
    - "The docs keep both sides: repository-layout.md has dev's CPython/PowerShell tools and downloads rows plus the PR's global-packages nuget row; setup.md has the PR's hook-launcher paragraph and dev's whole Shared Python and PowerShell section; the retired-feed wording stays absent; STATE.md shows dev's Phase 7 completion and keeps the 261203-j2s quick-task row."
    - "Tier A (binding checks, rebind gates, node tests), Tier B (check.cjs docs PASS 36/36, pins PASS 27/27) and Tier C (the 33 exemption, generated-adapter and engine-generated cases PASS 33/33) pass on the merged and rebound HEAD before the push."
    - "The branch is pushed to origin without force; gh reports PR 20 OPEN and MERGEABLE (no longer CONFLICTING) with headRefOid equal to the local HEAD; the PR's CI result is recorded; PR 20 is not merged."
    - "Task-end cleanup ran: evidence recorded in the SUMMARY first, then workspace-cleanup --apply deleted this checkout's .local/runs and .local/temp; the worktree itself stays; no user PATH entry points into a task folder."
  artifacts:
    - path: src/godot-game/tools/verification/required-cases.json
      provides: "dev's ac-08/caller/timeout values, the merged spans and callsite register hashes in producerStages and callerAuthority, and tool-rebound ac-08 bindings"
      contains: "callerAuthority"
    - path: src/godot-game/game/content/pack-index.json
      provides: "pack index rebuilt by asset-bindings --write over the merged delivery pack"
      contains: "delivery"
    - path: docs/workflow/setup.md
      provides: "PR hook-launcher paragraph followed by dev's Shared Python and PowerShell section"
      contains: "## Shared Python and PowerShell"
    - path: docs/architecture/repository-layout.md
      provides: "dev's tools/downloads rows and the PR's global-packages nuget row"
      contains: "CPython, PowerShell 7 and the Linux VM"
    - path: .planning/quick/261207-jye-solve-merge-conflict-and-prepare-for-mer/261207-jye-SUMMARY.md
      provides: "merge, rebind and check evidence, push and PR state, How to reproduce"
      contains: "How to reproduce"
  key_links:
    - from: src/godot-game/tools/verification/required-cases.json
      to: docs/code/engine-generated-spans.json
      via: "producerStages.registries spans sha256 (2) and the ac-08 spans binding equal sha256 of the merged file"
      pattern: "engine-generated-spans\\.json"
    - from: src/godot-game/tools/verification/required-cases.json
      to: docs/code/generated-callsite-adaptations.json
      via: "producerStages.registries calls sha256 (2), callerAuthority.sha256 and the ac-08 callsite binding equal sha256 of the merged file"
      pattern: "generated-callsite-adaptations\\.json"
    - from: src/godot-game/game/content/packs/delivery.json
      to: src/godot-game/tools/asset-pipeline/required-cases.json
      via: "fixtureCatalog = gzip(level 9, OS byte 10) of the merged asset catalog, written by asset-bindings --write"
      pattern: "fixtureCatalog"
    - from: src/godot-game/game/content/pack-index.json
      to: src/godot-game/game/content/packs/delivery.json
      via: "index bytes and sha256 rebuilt by asset-bindings --write through content.normalizeCurrent"
      pattern: "packs/delivery\\.json"
    - from: src/godot-game/tools/verification/required-cases.json
      to: src/godot-game/tests/verification/ExemptionTests.cs
      via: "ac08-bindings --write derives the source rows and caller repositorySha256 from HEAD blobs; theory rows repository-sources-0..24 must match the derived stages"
      pattern: "repositorySha256"
---

<objective>
Make PR 20 (feature/261203-j2s-nuget-auto-restore into dev) mergeable again by merging origin/dev (Phase 7, squash-merged as #18, af70f558) into the PR branch with one merge commit. Resolve the conflicts at hunk level and regenerate every hash binding with the project's own tools. Then prove the merged tree with the affected checks, push without force and confirm that GitHub no longer reports a conflict. Never merge the PR.

Purpose: PR 20 is CONFLICTING against dev. The creator merges it once it is conflict-free with green CI.
Output: one merge commit plus tool-written rebind commits on feature/261203-j2s-nuget-auto-restore, pushed; the SUMMARY with evidence and How to reproduce; an appended verification section in PR 20's description.

Execution: one sequential executor on this worktree (the session is worktree-isolated). Run every git command as a plain, separate command from the checkout root: no loops, pipes or command substitution around git, and no `git -C`. In Git Bash, MSYS rewrites `rev:path` arguments such as `origin/dev:<file>`, so this plan never needs `git show <rev>:<path>`. Where a stage or revision blob is needed, prefix the command with `MSYS_NO_PATHCONV=1`.

Source coverage audit (every item maps to a task):

| Source | Item | Task |
| --- | --- | --- |
| GOAL | PR 20 mergeable with green CI, not merged | 1, 2, 3 |
| REQ | QUICK-261207-JYE | 1, 2, 3 |
| CONTEXT | One merge commit into the PR branch, no rebase and no force-push | 1 (merge), 3 (plain push) |
| CONTEXT | Hash files regenerated with project tools, never hand-guessed | 1 (computed register hashes), 2 (asset-bindings, ac08-bindings, current-replay) |
| CONTEXT | Affected checks only: registers, bindings, baseline hashes, content packs, NuGet restore, hook launcher | 2 (Tier A), 3 (Tier B pins/docs, Tier C 33 cases per orchestrator) |
| CONTEXT | Push, do not merge | 3 |
| CONTEXT discretion | STATE: dev's Phase 7 completion plus the j2s row; this task's row added by the orchestrator | 1 |
| RESEARCH | Per-file resolution table, the manual (tool-less) register hashes, tool order with ac-08 last, A3 current-replay fallback, pitfalls 1-8 | 1, 2, 3 |
| Orchestrator | A1: follow-up rebind commits after the merge commit are allowed | 2 |
| Orchestrator | Tier C after a free-space dry run, in the background | 3 |
| Orchestrator | Push, then gh pr view mergeable/mergeStateStatus | 3 |
| Orchestrator | Task-end cleanup without removing the worktree | 3 |
</objective>

<execution_context>
@D:/Work/Games/KingdomZombies/.claude/gsd-core/workflows/execute-plan.md
@D:/Work/Games/KingdomZombies/.claude/gsd-core/templates/summary.md
</execution_context>

<context>
@.planning/STATE.md
@AGENTS.md
@.planning/quick/261207-jye-solve-merge-conflict-and-prepare-for-mer/261207-jye-CONTEXT.md
@.planning/quick/261207-jye-solve-merge-conflict-and-prepare-for-mer/261207-jye-RESEARCH.md
@src/godot-game/tools/README.md
@docs/workflow/cleanup.md

Precedent (read only the named parts when needed): `.planning/quick/261203-j2s-download-pinned-nuget-packages-automatic/261203-j2s-PLAN.md` (Task 3 step 5, the register hash replacement; the Task 3 verify, the 33-case list and the env setup) and `261203-j2s-EVIDENCE.md` lines 210-235 (CHILD_TIMEOUT under load and how it was rerun).

Facts measured at planning (PR head a0b92a91, origin/dev af70f558, merge base c012a6c6):
- Expected conflicts (a trial merge and `git merge-tree`): `.planning/STATE.md` (2 hunks), `docs/architecture/repository-layout.md` (1), `docs/workflow/setup.md` (1), `src/godot-game/game/content/pack-index.json` (2), `src/godot-game/game/content/packs/delivery.json` (1), `src/godot-game/tools/gameplay-checks/required-cases.json` (1), `src/godot-game/tools/verification/required-cases.json` (12). This list guides the work. The live `git diff --name-only --diff-filter=U` after starting the merge authorizes it.
- Register hashes in `src/godot-game/tools/verification/required-cases.json` (no tool writes the producerStages and callerAuthority ones):
  - spans register `docs/code/engine-generated-spans.json`: dev 3b3939ccfe9dd70773c22f47bc0e82bbccc585ef9efabaaa62cae71e775a887b, PR 52b295fc89bb52d704f154753f751a153ebb242ea68dd1f4bceee00cb3aa1174. Three occurrences: the ac-08 binding and two producerStages registries.
  - callsite register `docs/code/generated-callsite-adaptations.json`: dev dc43a4cf774f46c635e4f5d82e393476e8a4150eaf6c46eea98bbf862d15598d, PR 4e5b07f68ff974aa008f362f4a531a2a9b2e203585062ad57219e7043c8e260c. Four occurrences: the ac-08 binding, two producerStages registries and callerAuthority.
  - Expected merged values (from the simulated merge tree): spans 96fb3599ce6919b58b7812d27bc69ac080a1588cd4dec5015d49548bceb3cd1e, callsite 6c77566063973a37ac4d34e1c5ea0ba3d47920197134c6b715069a6a80d6f754. Always compute them from the working files. These values are only a sanity check while origin/dev is still af70f558.
- check.cjs group sizes are identical on both sides: docs 36 and pins 27. All 33 Tier C ids exist in the catalog.
- Gate baselines at a0b92a91. Positive gates fail before the merge, so they discriminate: `CPython, PowerShell 7 and the Linux VM` in repository-layout.md 0, `## Shared Python and PowerShell` heading in setup.md 0, `status: completed` in STATE.md 0. Preservation gates: the setup.md hook paragraph 1, `nuget/global-packages/` in layout 2, the `| 261203-j2s |` STATE row 1. The retired-wording grep over the six docs finds nothing at a0b92a91 but matches on origin/dev, so it guards against taking dev's side of a docs hunk.
- Node: `eval "$(sh src/godot-game/tools/node-setup/setup.sh --check)"` puts the shared Node 24.22.1 on PATH. Before any check.cjs or dotnet run, also run `unset PHASE1_PACKAGE_CACHE` and `eval "$(node src/godot-game/tools/workspace-paths.cjs --print-env sh)"`.
- `asset-bindings.cjs --write` and `ac08-bindings.cjs --write` derive from HEAD. They refuse a dirty tree outside their own outputs and the `.planning`, `.claude`, `.codex` and `.agents` folders, so commit first, then write, then commit the bindings alone, with ac-08 last.
- The quick workflow forbids the executor to commit docs artifacts. The one exception is `.planning/STATE.md`: its conflict resolution belongs to the merge commit, because Git cannot commit a merge that has unresolved paths. The SUMMARY is left for the orchestrator's Step 8 commit.
</context>

<tasks>

<task type="auto">
  <name>Task 1: Merge origin/dev into the PR branch and commit one merge with every live conflict resolved at hunk level</name>
  <files>.planning/STATE.md, docs/architecture/repository-layout.md, docs/workflow/setup.md, src/godot-game/game/content/pack-index.json, src/godot-game/game/content/packs/delivery.json, src/godot-game/tools/gameplay-checks/required-cases.json, src/godot-game/tools/verification/required-cases.json</files>
  <precondition>The current branch is feature/261203-j2s-nuget-auto-restore. `git status --porcelain` shows nothing except the untracked `.planning/quick/261207-jye-solve-merge-conflict-and-prepare-for-mer/` folder, or nothing at all if the orchestrator already committed it. No tracked file is modified. Otherwise halt and report; never discard changes you did not make.</precondition>
  <read_first>.planning/quick/261207-jye-solve-merge-conflict-and-prepare-for-mer/261207-jye-RESEARCH.md (Per-file resolution table and Pitfalls); src/godot-game/tools/README.md line 48</read_first>
  <action>
This is the tracer. It is the one path from a conflicted merge to a committed merged tree whose tool-less register hashes are already correct. Tasks 2 and 3 build on this commit.

1. Run `git fetch origin`, then `git rev-parse origin/dev`. Record the SHA. If it is not af70f558ad9293d621400fbb64b4388f09b78192, dev has moved on. Continue, but treat every count and expected hash in this plan as a sanity check only, and note the new base in the SUMMARY.
2. Create the scratch folder `.local/temp/jye/` (ignored; task-end cleanup deletes it).
3. Run `git merge --no-ff origin/dev` (per CONTEXT: one merge commit, no rebase, no `-X` strategy option). It stops with conflicts. Run `git diff --name-only --diff-filter=U`. That live list is the only authority for which files you resolve. Record it in `.local/temp/jye/notes.md`.
   - Every listed file covered by steps 4-6 is resolved as described there.
   - If the list names a file not covered by steps 4-6, run `git merge --abort` and stop with a checkpoint. Name the file and paste its conflict hunks. Do not guess.
   - Expected files that the list does not name need no resolution.
4. Hash-bearing JSON files: `src/godot-game/tools/verification/required-cases.json`, `src/godot-game/tools/gameplay-checks/required-cases.json`, `src/godot-game/game/content/packs/delivery.json` and `src/godot-game/game/content/pack-index.json`. Take dev's side (the theirs side, origin/dev) for every hunk, at hunk level only.
   - Never use whole-file `git checkout --theirs`/`--ours` or `-X theirs`. They drop the PR's auto-merged node-setup rows, observationsSha256 cohorts and layout and engine-adaptations bindings (RESEARCH pitfall 1).
   - Use the Write tool to create `.local/temp/jye/take-theirs.cjs`. This Node script takes file paths as arguments. In each file it replaces every Git conflict block with the block's theirs lines: the lines after the separator line of seven equals signs, up to the closing marker line of seven greater-than signs. It drops the ours lines and any diff3 base section, which starts with seven vertical bars. It fails with exit 1 on a malformed block. It writes the file back with LF endings and no BOM, and prints the number of blocks resolved per file.
   - Run it on the live-listed files of these four. Expected block counts are 12, 1, 1 and 2.
   - Taking dev's side keeps dev's `childMs: 75000` (RESEARCH pitfall 5). It also puts dev's stale ac-08, caller, register and asset hashes in place. Step 7 fixes the register hashes now; Task 2's tools rewrite the rest.
5. Docs (hand edit with the Edit tool; keep both sides' intent):
   - `docs/architecture/repository-layout.md` (the `.local` table): keep dev's `tools/` row (Node, the Godot editor, CPython, PowerShell 7 and the Linux VM) and dev's `downloads/` row (with the CPython and PowerShell archives). Then keep the PR's `nuget/` row, which names `nuget/global-packages/` and the retired `nuget/packages/` and `nuget/feed/` folders. Do not keep dev's `nuget/` row: it still carries the retired-feed wording that the PR removed.
   - `docs/workflow/setup.md` (after "Both hooks do nothing until the shared Node is installed…"): first the PR's paragraph that starts "Hook processes do not receive that session `PATH`.", then one blank line, then dev's whole `## Shared Python and PowerShell` section, heading unchanged. The layout policy links `setup.md#shared-python-and-powershell`.
   - `.planning/STATE.md` (both hunks, frontmatter and Current Position): take dev's side, which shows Phase 7 complete, `status: completed` and Phase 8 next. Keep the auto-merged Quick Tasks row `| 261203-j2s |` exactly once. Leave dev's wording unchanged, including `state_head` and the PR #18 text. The orchestrator adds this task's row and restamps the `last_*` and `state_head` fields after execution (CONTEXT discretion; a STATE write restamps `state_head` anyway).
6. Auto-merged files touched by both sides: run `node --check` on `src/godot-game/tools/game-tests/catalog.cjs`, `src/godot-game/tools/asset-pipeline/content.cjs` and `src/godot-game/tools/asset-pipeline/scenarios.cjs`. Their semantics, and those of `ExemptionTests.cs` and the docs/code registers, are proven by Tasks 2 and 3. Do not edit them here.
7. Manual register hashes. No tool writes them, so compute them from the merged bytes (RESEARCH pitfall 3; CONTEXT: never a guessed hash).
   - Use the Write tool to create `.local/temp/jye/rebind-registers.cjs`. Its usage is `node .local/temp/jye/rebind-registers.cjs <register-path> <old-sha256>...`. It computes sha256 of the working register file's bytes. In `src/godot-game/tools/verification/required-cases.json` it replaces every exact occurrence of each old value with that sha256. It prints `old -> new xN` per old value and the total, writes LF bytes, and exits 1 when the total is 0.
   - Run it for `docs/code/engine-generated-spans.json` with dev's and the PR's spans hashes from the context facts. Expect a total of 3.
   - Run it for `docs/code/generated-callsite-adaptations.json` with dev's and the PR's callsite hashes. Expect a total of 4.
   - Compare the new values with the expected merged values in the context facts. If they differ while origin/dev is af70f558, stop and report.
   - The layout and engine-adaptations registry hashes keep the PR's values, because dev did not change those registers.
8. Stage exactly the resolved files with `git add <file>`, one plain command per file; never `git add -A` or `git add .`. Then run `git diff --name-only --diff-filter=U` again; it must print nothing. Write the commit message with the Write tool to `.local/temp/jye/merge-msg.txt`:
   - Subject: `Merge origin/dev into feature/261203-j2s-nuget-auto-restore`.
   - Body: `quick-261207-jye:` and one line per resolved file saying which side was kept, plus a note that the manual register hashes were recomputed from the merged registers.
   - Last line: `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.
   Commit with `git commit -F .local/temp/jye/merge-msg.txt`. Do not stage or commit the `261207-jye` planning folder.
9. Record in `.local/temp/jye/notes.md`: origin/dev SHA, the live conflict list, block counts per file, the old and new register hashes, and the merge commit SHA.
  </action>
  <verify>
    <automated>eval "$(sh src/godot-game/tools/node-setup/setup.sh --check)" && node -e "const fs=require('fs');const bad=[];for(const f of process.argv.slice(1)){const t=fs.readFileSync(f,'utf8');t.split('\n').forEach((l,i)=>{if(l.startsWith('<'.repeat(7))||l.startsWith('>'.repeat(7))||l==='='.repeat(7))bad.push(f+':'+(i+1))});if(f.endsWith('.json'))JSON.parse(t)}if(bad.length){console.error('FAIL markers '+bad.join(' '));process.exit(1)}console.log('PASS no conflict markers and JSON parses')" .planning/STATE.md docs/architecture/repository-layout.md docs/workflow/setup.md src/godot-game/game/content/pack-index.json src/godot-game/game/content/packs/delivery.json src/godot-game/tools/gameplay-checks/required-cases.json src/godot-game/tools/verification/required-cases.json && node -e "const c=require('crypto'),fs=require('fs');const t=fs.readFileSync('src/godot-game/tools/verification/required-cases.json','utf8');const h=f=>c.createHash('sha256').update(fs.readFileSync(f)).digest('hex');const n=s=>t.split(s).length-1;const s=n(h('docs/code/engine-generated-spans.json')),k=n(h('docs/code/generated-callsite-adaptations.json'));if(s!==3||k!==4){console.error('FAIL register hashes spans='+s+' callsite='+k);process.exit(1)}console.log('PASS register hashes spans=3 callsite=4')" && grep -q 'CPython, PowerShell 7 and the Linux VM' docs/architecture/repository-layout.md && grep -q 'nuget/global-packages/' docs/architecture/repository-layout.md && grep -q '^## Shared Python and PowerShell$' docs/workflow/setup.md && grep -q '^Hook processes do not receive that session' docs/workflow/setup.md && ! grep -q -i -E 'engine-feed|verified engine feed|authenticated engine feed|Godot package feed|Godot feed|managedPackageArchive|archive packages are unsigned|verified package feed' README.md docs/workflow/setup.md docs/workflow/verification.md docs/workflow/cleanup.md docs/architecture/repository-layout.md src/godot-game/README.md && grep -q '^status: completed$' .planning/STATE.md && test "$(grep -c '^| 261203-j2s |' .planning/STATE.md)" -eq 1 && node --check src/godot-game/tools/game-tests/catalog.cjs && node --check src/godot-game/tools/asset-pipeline/content.cjs && node --check src/godot-game/tools/asset-pipeline/scenarios.cjs</automated>
    Then run each of these as its own plain command from the checkout root:
    - `git diff --name-only --diff-filter=U` prints nothing.
    - `git rev-list --parents -n 1 HEAD` prints three SHAs: the merge commit, the pre-merge PR head and the origin/dev SHA recorded in step 1.
    - `git merge-base --is-ancestor a0b92a9109a9932010449455430527a745ea4131 HEAD` exits 0 (the PR's commits are kept).
    - `git merge-base --is-ancestor origin/dev HEAD` exits 0.
    - `git status --porcelain` shows nothing outside `.planning/quick/261207-jye-solve-merge-conflict-and-prepare-for-mer/`.
    <fails_when>Any conflict marker or JSON parse error; register hash counts other than spans=3 and callsite=4; a docs gate or STATE gate missing; the retired-feed wording present; a .cjs syntax error; HEAD not a two-parent merge containing both a0b92a91 and origin/dev; or a tracked file left uncommitted.</fails_when>
  </verify>
  <done>HEAD is one merge commit with parents being the PR head and origin/dev. Every live-listed conflict is resolved at hunk level (dev's side for the four JSON files, both sides combined for the docs, dev's side for STATE.md with the j2s row kept). The spans and callsite register hashes in the verification catalog equal sha256 of the merged registers (3 and 4 occurrences). The working tree is clean apart from the 261207-jye planning folder.</done>
</task>

<task type="auto">
  <name>Task 2: Rebind the hash chains with the project tools (replay check, asset cascade, ac-08 last) and pass Tier A</name>
  <files>src/godot-game/tools/asset-pipeline/required-cases.json, src/godot-game/game/content/packs/delivery.json, src/godot-game/game/content/pack-index.json, src/godot-game/tools/verification/required-cases.json, src/godot-game/tools/gameplay-checks/required-cases.json, docs/code/engine-generated-spans.json</files>
  <precondition>HEAD is Task 1's merge commit and `git status --porcelain` shows nothing outside the 261207-jye planning folder (both --write modes refuse otherwise and derive from HEAD).</precondition>
  <read_first>src/godot-game/tools/README.md line 48 (write order); .planning/quick/261207-jye-solve-merge-conflict-and-prepare-for-mer/261207-jye-RESEARCH.md (Tools and what their hashes cover; Recommended sequence steps 6-8)</read_first>
  <action>
Follow-up rebind commits after the merge commit are expected (orchestrator decision A1). Each tool writes only its own outputs, and every hash comes from a tool (CONTEXT: Local proof). Put Node on PATH first with `eval "$(sh src/godot-game/tools/node-setup/setup.sh --check)"` in each shell.

1. Free space: run `node src/godot-game/tools/workspace-cleanup.cjs` (dry run only) and read the free-space line. You need at least 20 GiB on the checkout drive and 10 GiB on the user profile drive. Below either, delete only the payload entries that docs/workflow/cleanup.md "During a task" lists, with `--apply --path`. If that cannot reach the minimum, stop and report both numbers.
2. Replay (RESEARCH A3): run `node src/godot-game/tools/verification/current-replay.cjs --check`. A PASS line means continue.
   - If it reports a replay difference (not an environment error), run `node src/godot-game/tools/verification/current-replay.cjs --write`.
   - Then rerun Task 1's `.local/temp/jye/rebind-registers.cjs docs/code/engine-generated-spans.json <previous merged spans sha>`, because the spans file bytes changed. Expect a total of 3.
   - Stage `docs/code/engine-generated-spans.json` and `src/godot-game/tools/verification/required-cases.json` and commit with subject `build(quick-261207-jye): rederive the current producer replay after merging dev` plus the Co-Authored-By line. Then `--check` again; it must pass.
3. Asset cascade: run `node src/godot-game/tools/verification/asset-bindings.cjs --write`. It must print a WROTE line and `PASS asset-bindings modules=423 valid=180`; per research, only delivery.json and pack-index.json change, since 0 module hashes are stale.
   - Run `git status --porcelain` and confirm that only cascade files changed.
   - Stage those files and commit with subject `build(quick-261207-jye): rebind the asset catalog cascade after merging dev` plus the Co-Authored-By line.
   - Then run `node src/godot-game/tools/verification/asset-bindings.cjs --check`; it must pass.
4. ac-08, last: run `node src/godot-game/tools/verification/ac08-bindings.cjs --write`. It must print `WROTE ac08-bindings rows=… callers=6 …`.
   - Stage only `src/godot-game/tools/verification/required-cases.json` and `src/godot-game/tools/gameplay-checks/required-cases.json` and commit with subject `build(quick-261207-jye): rebind the ac-08 stages and caller hashes after merging dev` plus the Co-Authored-By line.
   - Run `node src/godot-game/tools/verification/ac08-bindings.cjs --check`. If it still fails, repeat the write, commit and check, at most 3 rounds in total (PR 20 precedent).
   - If the tool rejects an `overallMs` or theory-row mismatch, which no write fixes, apply exactly the value or row the tool's message derives (overallMs = 180000 + stages × 48000; theory rows `repository-sources-0..N-1` in `src/godot-game/tests/verification/ExemptionTests.cs`). Commit that code change on its own first, then rerun the write.
   - Never type a hash by hand.
5. Run the Tier A checks in the automated verify below. On a failure:
   - Use systematic debugging: compare with origin/dev and with a0b92a91 to decide whether the merge resolution caused it.
   - If it did, fix the resolution in a new commit (stale binding: rerun the owning tool; wrong docs or JSON side: edit the hunk), then rerun Tier A.
   - If the failure also occurs on origin/dev or a0b92a91 alone, stop and report it as pre-existing; do not paper over it.
   - At most 2 repair rounds, then a checkpoint.
6. Append to `.local/temp/jye/notes.md`: each tool's printed PASS or WROTE line, the commit SHAs, and the rebind-gates and node --test summaries (pass, fail and total counts).
  </action>
  <verify>
    <automated>eval "$(sh src/godot-game/tools/node-setup/setup.sh --check)" && node src/godot-game/tools/verification/current-replay.cjs --check && node src/godot-game/tools/verification/asset-bindings.cjs --check && node src/godot-game/tools/verification/ac08-bindings.cjs --check && node src/godot-game/tools/verification/rebind-gates.cjs --base origin/dev ac08 assets history && node -e "const c=require('crypto'),fs=require('fs');const t=fs.readFileSync('src/godot-game/tools/verification/required-cases.json','utf8');const h=f=>c.createHash('sha256').update(fs.readFileSync(f)).digest('hex');const n=s=>t.split(s).length-1;const s=n(h('docs/code/engine-generated-spans.json')),k=n(h('docs/code/generated-callsite-adaptations.json'));if(s!==3||k!==4){console.error('FAIL register hashes spans='+s+' callsite='+k);process.exit(1)}console.log('PASS register hashes spans=3 callsite=4')" && node --test src/godot-game/tools/verification/bindings.test.cjs src/godot-game/tools/node-setup/hook.test.cjs src/godot-game/tools/node-setup/session-path.test.cjs src/godot-game/tools/game-tests/basic.test.cjs src/godot-game/tools/game-tests/catalog.test.cjs src/godot-game/tools/workspace-paths.test.cjs src/godot-game/tools/workspace-migrate.test.cjs src/godot-game/tools/workspace-cleanup.test.cjs src/godot-game/tools/asset-pipeline/prerequisites.test.cjs src/godot-game/tools/asset-pipeline/export-guards.test.cjs src/godot-game/tools/asset-pipeline/shared-files.test.cjs</automated>
    Then, as plain separate commands: `git status --porcelain` shows nothing outside the 261207-jye planning folder, and `git log --oneline origin/feature/261203-j2s-nuget-auto-restore..HEAD` lists the merge commit followed only by `build(quick-261207-jye)` commits (and the orchestrator's plan commit if it made one).
    <fails_when>Any --check exits non-zero; a rebind gate prints FAIL (ac08 covers every producer registry sha256 and callerAuthority, assets requires modules=423 equal to base, history requires unchanged .planning/phases, .planning/quick, .planning/debug and provenance records); the register hash counts differ from 3 and 4; node --test reports fail above 0; or uncommitted tracked changes remain.</fails_when>
  </verify>
  <done>current-replay, asset-bindings and ac08-bindings --check pass on the committed HEAD. rebind-gates ac08, assets and history pass against origin/dev. The register hashes still equal the merged files. All eleven node test files pass. Every binding change is a tool-written build commit after the merge commit, and the tree is clean.</done>
</task>

<task type="auto">
  <name>Task 3: Pass Tier B and Tier C, push without force, confirm PR 20 is mergeable and CI is green, record evidence and clean up</name>
  <files>.planning/quick/261207-jye-solve-merge-conflict-and-prepare-for-mer/261207-jye-SUMMARY.md</files>
  <precondition>Task 2's verify passed on the current HEAD, and the tree is clean apart from the 261207-jye planning folder. `gh auth status` succeeds for github.com; on an auth error, stop at an auth checkpoint.</precondition>
  <read_first>docs/workflow/cleanup.md ("During a task", "Record evidence before deleting it", "Processes and environment", "Cleanup command"); .planning/quick/261203-j2s-download-pinned-nuget-packages-automatic/261203-j2s-EVIDENCE.md lines 210-235</read_first>
  <action>
1. Free space before the heavy step: `node src/godot-game/tools/workspace-cleanup.cjs` (dry run), with the same minimums and handling as Task 2 step 1.
2. Tier B and Tier C (CONTEXT: Local proof; orchestrator: Tier C included because the merged spans and callsite registers changed). Use one background Bash command (`run_in_background`) and do not poll; you are notified when it exits. In one shell it runs:
   - setup: `eval "$(sh src/godot-game/tools/node-setup/setup.sh --check)"`, `unset PHASE1_PACKAGE_CACHE`, `eval "$(node src/godot-game/tools/workspace-paths.cjs --print-env sh)"`;
   - then, separated by `;` so each runs regardless of the previous result: `node src/godot-game/tools/verification/check.cjs --group docs > .local/temp/jye/docs.txt 2>&1`, `node src/godot-game/tools/verification/check.cjs --group pins > .local/temp/jye/pins.txt 2>&1`, and `node src/godot-game/tools/verification/check.cjs --cases <ids> > .local/temp/jye/cases.txt 2>&1`.
   - The ids are the 33 below, comma-separated with no spaces: ac-08.complete, edge.rule-03.adjacency, edge.rule-03.empty, R-50.positive, R-50.negative, rules.xunit-producer-root, rules.xunit-producer-relocation, rules.xunit-producer-seed, rules.xunit-producer-bypass, rules.xunit-producer-shape, rules.xunit-producer-hash, rules.suppression-pragma, rules.suppression-semantic, rules.suppression-duplicate, rules.suppression-configuration, rules.suppression-effective, rules.generated-claims, rules.exemption-executable-positive, rules.exemption-executable-negative, rules.godot-companion-positive, rules.godot-companion-negative, rules.exemptions, rules.generated-callsite-origin, rules.generated-callsite-boundary, rules.generated-layout-origin, rules.generated-layout-boundary, rules.line.invalid-utf8, rules.generated-syntax-origin, rules.generated-syntax-boundary, engine.generated-origin, engine.generated-boundary, engine.handwritten-partial, engine.fake-generated.
   - Expect about 55-65 minutes. Required lines: `PASS 36/36 selected obligations`, `PASS 27/27 selected obligations` and `PASS 33/33 selected obligations`. Record each summary nonce.
   - On TOOLCHAIN_LOCKED, wait for the other run to finish and rerun; never delete a lock you did not create.
   - Timeout-only failures in the 33 cases: CHILD_TIMEOUT with no assertion failure, as seen under load in PR 20. Rerun the full 33-case selection once when no other heavy run is active on the machine. If only CHILD_TIMEOUT failures remain, run the timed-out ids alone, record both results and write the SUMMARY line `Tier C timeout-only: <full result> then <ids> alone PASS n/n`. Report this as a deviation.
   - Any assertion failure: debug as in Task 2 step 5 (merge-caused means a fix commit, rerunning Tier A and the failed cases; pre-existing means stop and report). Do not push on an unexplained failure.
3. Stop the processes the checks started: from `src/godot-game`, after the print-env setup, run `dotnet build-server shutdown`. Check the user PATH with `powershell -NoProfile -Command "[Environment]::GetEnvironmentVariable('Path','User')"`; no entry may point into this worktree's `.local` folder. Remove and report any that does.
4. Push (CONTEXT: push, never merge): `git push origin feature/261203-j2s-nuget-auto-restore`. Never use `--force` or `--force-with-lease`. A non-fast-forward rejection means someone else pushed: stop and report, do not overwrite. Then `git fetch origin` and compare `git rev-parse HEAD` with `git rev-parse origin/feature/261203-j2s-nuget-auto-restore`; they must be equal.
5. Mergeability: `gh pr view 20 --repo Sebreiro/kingdom-zombies-game --json state,mergeable,mergeStateStatus,headRefOid`. Required: state OPEN, mergeable MERGEABLE and mergeStateStatus not DIRTY; headRefOid must equal the local HEAD. GitHub computes mergeability asynchronously. If the result is UNKNOWN, re-query a few times about 30 seconds apart; use a Monitor until-loop rather than a foreground sleep. Record the final JSON.
6. CI: in the background, run `gh pr checks 20 --repo Sebreiro/kingdom-zombies-game --watch --interval 60` and wait for the notification, typically 15-25 minutes for both OSes.
   - Record every check's name and conclusion.
   - On a failure, read `gh run view <run-id> --repo Sebreiro/kingdom-zombies-game --log-failed`. If the merge caused it, fix it in a new commit, rerun Tier A and the affected Tier B or C cases, push again without force and rewatch. If it is unrelated or infrastructure, rerun the failed job once with `gh run rerun <run-id> --failed`, then report.
   - At most 2 rounds.
7. PR description. Run `gh pr view 20 --repo Sebreiro/kingdom-zombies-game --json body --jq .body > .local/temp/jye/pr-body.md`. Use the Edit tool to append, unchanged above, a section `### Merge with dev (quick 261207-jye)` with:
   - the origin/dev SHA merged, the merge commit and the build commit SHAs;
   - one line per conflicted file saying how it was resolved;
   - the Tier A, B and C result lines with nonces, and the CI conclusion;
   - a **How to reproduce** list with the exact Tier A, B and C commands from the checkout root, including the Node and print-env setup.
   Write no machine paths, user names or @-mentions. Apply it with `gh pr edit 20 --repo Sebreiro/kingdom-zombies-game --body-file .local/temp/jye/pr-body.md`. Do not change the PR's draft or ready state, and never run `gh pr merge`.
8. Write `.planning/quick/261207-jye-solve-merge-conflict-and-prepare-for-mer/261207-jye-SUMMARY.md` from the summary template, using the notes. It holds:
   - the live conflict list and each resolution;
   - the old and new register hashes;
   - every commit SHA;
   - every tool and check command with its revision, exit status, counts and nonces (the `PASS 36/36 selected obligations`, `PASS 27/27 selected obligations` and `PASS 33/33 selected obligations` lines verbatim, or the timeout-only line);
   - the push result, the final gh JSON and the CI conclusions;
   - deviations;
   - a **How to reproduce** section;
   - Next steps: the orchestrator's Step 8 docs commit (SUMMARY and the STATE row) stays local until a further plain `git push origin feature/261203-j2s-nuget-auto-restore`, without force; the creator merges PR 20.
   Do not commit the SUMMARY; the orchestrator does.
9. Task-end cleanup (docs/workflow/cleanup.md), only after the SUMMARY records everything:
   - Run `git fetch --prune`, then `node src/godot-game/tools/workspace-cleanup.cjs`. Inspect the list: only this checkout's `.local/runs`, `.local/temp` and other `.local` outputs may say delete; the shared tools, downloads and nuget roots must say keep.
   - Then run `node src/godot-game/tools/workspace-cleanup.cjs --apply`. Do not pass `--remove-worktree`; this worktree stays (orchestrator instruction).
   - Add the deleted and kept summary lines and the free-space line to the SUMMARY's cleanup section.
  </action>
  <verify>
    <automated>grep -Eq 'PASS 36/36 selected obligations' .planning/quick/261207-jye-solve-merge-conflict-and-prepare-for-mer/261207-jye-SUMMARY.md && grep -Eq 'PASS 27/27 selected obligations' .planning/quick/261207-jye-solve-merge-conflict-and-prepare-for-mer/261207-jye-SUMMARY.md && grep -Eq 'PASS 33/33 selected obligations|Tier C timeout-only: ' .planning/quick/261207-jye-solve-merge-conflict-and-prepare-for-mer/261207-jye-SUMMARY.md && grep -q 'How to reproduce' .planning/quick/261207-jye-solve-merge-conflict-and-prepare-for-mer/261207-jye-SUMMARY.md && test "$(gh pr view 20 --repo Sebreiro/kingdom-zombies-game --json state,mergeable --jq '.state + " " + .mergeable')" = "OPEN MERGEABLE" && gh pr checks 20 --repo Sebreiro/kingdom-zombies-game > /dev/null</automated>
    Then, as plain separate commands: `git fetch origin`; `git rev-parse HEAD` and `git rev-parse origin/feature/261203-j2s-nuget-auto-restore` print the same SHA; `gh pr view 20 --repo Sebreiro/kingdom-zombies-game --json headRefOid,mergeStateStatus` shows that SHA and a status other than DIRTY; `gh pr view 20 --repo Sebreiro/kingdom-zombies-game --json state` is OPEN (not MERGED).
    <fails_when>The SUMMARY lacks a Tier B or Tier C result line or How to reproduce; PR 20 is not OPEN and MERGEABLE; any PR check failed (gh pr checks exits non-zero, including 8 while still pending); local HEAD differs from the pushed branch; or the PR was merged.</fails_when>
  </verify>
  <done>Tier B passes 36/36 and 27/27. Tier C passes 33/33, or a reported timeout-only deviation is recorded with the cases passing alone. The branch is pushed by fast-forward with no force. PR 20 is OPEN and MERGEABLE, headRefOid equals the local HEAD, and its CI checks have all passed. The PR description has an appended merge-verification section with How to reproduce. The SUMMARY holds all evidence and next steps. This checkout's ignored outputs are cleaned up and the worktree is kept. No build server or task PATH entry remains. PR 20 is not merged.</done>
</task>

</tasks>

<threat_model>
## Trust Boundaries

| Boundary | Description |
|----------|-------------|
| local branch -> origin remote | The push publishes the merged history to the PR branch other people review |
| origin/dev -> PR branch | Dev's content and hashes enter the PR through the merge |
| check runner -> nuget.org | The pins group restores pinned packages over the network |
| agent -> GitHub API (gh) | Reads PR state, edits the PR description, watches CI |

## STRIDE Threat Register

| Threat ID | Category | Component | Severity | Disposition | Mitigation Plan |
|-----------|----------|-----------|----------|-------------|-----------------|
| T-jye-01 | Tampering | PR branch history (push) | high | mitigate | Task 3 step 4: only a plain `git push origin feature/261203-j2s-nuget-auto-restore`, never `--force`/`--force-with-lease`; a non-fast-forward rejection stops the task. Task 1 verify proves a0b92a91 is an ancestor of HEAD. |
| T-jye-02 | Tampering | hash-bearing registers (required-cases.json, delivery.json, pack-index.json) | high | mitigate | Hashes come only from asset-bindings/ac08-bindings/current-replay --write or from sha256 of the merged register bytes (rebind-registers.cjs); rebind-gates ac08 compares every producer registry sha256 and callerAuthority with the file; Tier C exercises them through C#. |
| T-jye-03 | Tampering | hunk-level conflict resolution | medium | mitigate | take-theirs.cjs resolves per conflict block only (no whole-file side selection), keeping the PR's auto-merged rows; the live `--diff-filter=U` list authorizes the scope and an unexpected file aborts the merge. |
| T-jye-04 | Elevation of Privilege | PR 20 merge authority | high | mitigate | No `gh pr merge`, no draft/ready change; Task 3 verify asserts state OPEN; ai-collaboration.md leaves merging to the creator. |
| T-jye-05 | Information Disclosure | PR description and SUMMARY | low | mitigate | Task 3 step 7 writes no machine paths, user names or @-mentions into the PR body; scratch lives in ignored `.local/temp/jye/` and is deleted at task end. |
| T-jye-06 | Denial of Service | disk space during Tier B/C | low | mitigate | Cleanup dry run and the 20 GiB / 10 GiB minimums before the rebind gates and before Tier B/C; task-end `--apply`. |
| T-jye-SC | Tampering | NuGet restore in the pins group | medium | mitigate | No npm/pip/cargo install and no new package or lock change in this plan; the pins group performs locked restore against the committed lock-file content hashes and toolchain.json pins reviewed in PR 20, so a substituted package fails the check. |
</threat_model>

<verification>
- Task 1: one two-parent merge commit; no markers; the JSON parses; the docs and STATE gates hold; register hashes are 3 and 4 against the merged files.
- Task 2: current-replay, asset-bindings and ac08-bindings --check pass; rebind-gates --base origin/dev ac08 assets history pass; the eleven node test files pass.
- Task 3: check.cjs docs PASS 36/36, pins PASS 27/27 and the 33 cases PASS 33/33; fast-forward push; gh reports OPEN and MERGEABLE with the matching headRefOid; CI checks pass; the PR is not merged; cleanup is done after the evidence is recorded.
</verification>

<success_criteria>
- PR 20 no longer shows CONFLICTING. GitHub reports it MERGEABLE on a head that contains origin/dev via one merge commit plus tool-written rebind commits, with green CI.
- Every hash in the merged tree is reproducible by the project's tools or by sha256 of the merged register files. No hash was hand-guessed.
- The SUMMARY and the PR description carry the evidence and How to reproduce. The creator alone merges PR 20.
</success_criteria>

<output>
Create `.planning/quick/261207-jye-solve-merge-conflict-and-prepare-for-mer/261207-jye-SUMMARY.md` when done; the orchestrator commits it (with this task's STATE row) in its Step 8 docs commit, and that commit then needs a plain `git push origin feature/261203-j2s-nuget-auto-restore` (no force).
</output>
