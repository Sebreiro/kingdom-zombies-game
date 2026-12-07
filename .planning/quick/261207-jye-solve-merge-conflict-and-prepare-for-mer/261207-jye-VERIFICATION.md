---
phase: quick-261207-jye
verified: 2026-12-07T16:02:24Z
status: human_needed
score: 6/7 must-haves verified
covered_files:
  - .planning/STATE.md
  - .planning/quick/261207-jye-solve-merge-conflict-and-prepare-for-mer/261207-jye-PLAN.md
  - .planning/quick/261207-jye-solve-merge-conflict-and-prepare-for-mer/261207-jye-SUMMARY.md
  - docs/architecture/repository-layout.md
  - docs/code/engine-generated-spans.json
  - docs/code/generated-callsite-adaptations.json
  - docs/workflow/setup.md
  - src/godot-game/game/content/pack-index.json
  - src/godot-game/game/content/packs/delivery.json
  - src/godot-game/tools/asset-pipeline/required-cases.json
  - src/godot-game/tools/gameplay-checks/required-cases.json
  - src/godot-game/tools/verification/required-cases.json
covered_digest: "v4:sha256:cee1710c9ec4e30d8596e09bc10cefae61e9b11967967698b0ce256d49333eaa"
behavior_unverified: 0
overrides_applied: 0
re_verification:
  previous_status: passed
  previous_score: 7/7
  reason: "Previous report went stale: the SUMMARY's Tier C wording was changed per review WR-01, and the PR 20 body got the same change"
  gaps_closed: []
  gaps_remaining: []
  regressions: []
  status_change: "Truth 5 moved from VERIFIED (with a note) to UNCERTAIN. The corrected wording now says plainly that Tier C did not run at the pushed HEAD, so the truth as written is not shown and a human must decide."
human_verification:
  - test: "Decide on truth 5 (Tier C on the final merged and rebound HEAD). Either accept the documented skip with the override below, or rerun the caller cases at c0393d08: check.cjs --cases ac-08.complete,R-50.positive,rules.godot-companion-positive,rules.godot-companion-negative,rules.exemptions,rules.godot-callsite-boundary, plus the gameplay-checks core.permissions caller."
    expected: "Override: an `overrides:` entry is added to this file's frontmatter. Rerun: PASS with a recorded nonce, added to the SUMMARY and the PR 20 body."
    why_human: "Tier C 33/33 last ran at d0db0dfa. The second merge rewrote the ac-08 sourceSetSha256 and six caller repositorySha256 values. ac08-bindings --check computes the same digests and passes at c0393d08, but no case has executed at that HEAD. The verifier was told not to rerun Tier C, so whether this substitute is enough is a project decision. The 261205-vad precedent and the orchestrator rule point toward accepting it."
---

# Quick 261207-jye: Merge dev into PR 20, Verification Report (re-verification)

**Task goal:** Solve the merge conflict and prepare PR 20 (feature/261203-j2s-nuget-auto-restore into dev) for merge.
**Verified:** 2026-12-07T16:02:24Z
**Status:** human_needed
**Re-verification:** Yes. The previous report (passed, 7/7) went stale after the SUMMARY's Tier C wording was changed per review WR-01.

The branch has two merge commits because dev moved during the task: b34de0aa (dev af70f558) and 8de9d2a8 (dev 805db186). As instructed, the must-haves are judged against the latest dev, 805db186. After `git fetch origin` in this run, origin/dev is still 805db186a0a5cbcb7e6dfeee99be1a9ba40467b9.

## Goal Achievement

### Observable Truths

| # | Truth | Status | Evidence (rerun by this verifier unless noted) |
| --- | --- | --- | --- |
| 1 | The branch contains origin/dev through merge commits; the PR's commits up to a0b92a91 are unchanged; no rebase and no force-push | VERIFIED | `git rev-list --parents`: b34de0aa = a0b92a91 + af70f558, and 8de9d2a8 = d0db0dfa + 805db186 (= origin/dev). The first-parent chain `a0b92a91..HEAD` has exactly the 2 merges and 3 `build(quick-261207-jye)` commits. HEAD = origin/feature/261203-j2s-nuget-auto-restore = c0393d08d6bb. Since a0b92a91 is a first parent in the chain, both pushes were fast-forwards. |
| 2 | No conflict markers remain; the hash-bearing JSON files parse; each JSON hunk took dev's side, so the PR's auto-merged rows survive | VERIFIED | A conflict-marker search over the 8 resolved and hash-bearing files finds 0. The binding tools below parse every catalog and pass. `git diff d0db0dfa c0393d08` changes only the 7 tool-written lines: one `outside-validator` row, `sourceSetSha256` and six caller `repositorySha256`. |
| 3 | Every hash value is tool-derived or computed from register bytes; asset-bindings, ac08-bindings and current-replay `--check` pass; rebind-gates passes | VERIFIED | Run at c0393d08: `PASS current-replay 57 historical, 30 changed, 41 added`; `PASS asset-bindings modules=423 valid=180`; `PASS ac08-bindings c0393d08d6bb rows=718 checked=396 sourceStages=25 callers=6 repositorySha256=f801b383…`; `PASS ac08 current, callers=6 staged=9 registries=4`; `PASS assets modules=423 base=423 check passed`; `PASS history 625 records unchanged`. sha256sum of the spans register = 96fb3599… (3 occurrences in verification/required-cases.json), callsite register = 6c775660… (4 occurrences). |
| 4 | The docs keep both sides; the retired feed wording is absent; STATE shows dev's Phase 7 completion plus the j2s row | VERIFIED | Under docs/, the layout row, `nuget/global-packages/` and the `## Shared Python and PowerShell` heading are present. The retired-wording search over docs/ finds 0. STATE.md has `status: completed` and exactly one each of the 261203-j2s, 261205-vad and 261207-kwt rows. `git diff --stat origin/dev HEAD -- .planning/STATE.md` shows a 1-line addition. |
| 5 | Tier A, Tier B and Tier C pass on the merged and rebound HEAD before the push | UNCERTAIN (human decision) | Tier A was rerun at c0393d08 (see truth 3). The 160 node tests are cited from the SUMMARY. Tier B at c0393d08 is cited from the SUMMARY: docs 36/36 (nonce 594ffc94-…), pins 27/27 (nonce 0d8bce70-…). **Tier C did not run at c0393d08.** Its last result is 33/33 at d0db0dfa (nonce 8fadc381-…). The SUMMARY and the PR body now say this accurately (see below). The truth as written is not shown for the final HEAD. See Human Verification. |
| 6 | Pushed without force; PR 20 OPEN and MERGEABLE with headRefOid = local HEAD; CI recorded; not merged | VERIFIED | `gh pr view 20`: state OPEN, mergeable MERGEABLE, mergeStateStatus CLEAN, headRefOid c0393d08d6bbb0c7a436b6928a8733040ba33602 (= local HEAD), isDraft false, base dev. `gh pr checks 20` exits 0: ubuntu-24.04 pass (3m6s), windows-2025 pass (3m59s), run 47858178647. |
| 7 | Task-end cleanup ran; the worktree stays; no user PATH entry points into a task folder | VERIFIED | `.local/` contains only `nuget`. A user PATH filter for Kingdom, Worktree or `.local` finds 0 entries. The worktree exists. `git status` shows only the untracked 261207-jye task folder. |

**Score:** 6/7 truths verified. One is UNCERTAIN and needs a human decision. 0 are present but behavior-unverified.

### WR-01 wording fix, checked

The review's finding was that "they were not rerun because their inputs did not change" is false. Both places have been reworded.

- **SUMMARY** (decisions frontmatter; Tier A and B at c0393d08, line 135; deviation 4): it now says the 33 cases were not rerun; that the second merge changed the ac-08 `sourceSetSha256` and six caller `repositorySha256` values; that `ac08-bindings --check` and the ac08 rebind gate cover those digests; and that the last result is `PASS 33/33` at d0db0dfa with nonce 8fadc381-…. **Accurate.**
- **PR 20 body**, from a fresh `gh pr view`: "The 33 affected cases passed 33/33 at d0db0dfa (nonce 8fadc381-…). They were not rerun after the second merge. That merge changed the ac-08 `sourceSetSha256` and six caller `repositorySha256` values those cases read. `ac08-bindings --check` and the ac08 rebind gate, which compute the same digests, pass at c0393d08." **Accurate.** The old "inputs did not change" wording is gone.
- `git diff d0db0dfa c0393d08` confirms the description: two catalogs, 13 insertions and 7 deletions. It adds one `docs/workflow/unattended-decisions.md` outside-validator row (`sha256: null`), changes `sourceSetSha256` 9a5d7f54… → b277e1fd…, and changes six `repositorySha256` values b8a87fed… → f801b383…. Nothing under docs/code, src/godot-game/tests or src/godot-game/game/content changed.

Minor precision (Info, not a gap): "six caller values those cases read" is slightly too broad. Only four of the six rebound callers are in the 33-case list: EXEMPTIONS_EXACT, GODOT_COMPANION_COMPILED, GODOT_HANDWRITTEN_SCR0001 and UNREGISTERED_REAL_BUILD_SUPPRESSION. The other two, `rules.godot-callsite-boundary` (GODOT_CALLSITE_BOUNDARY_REJECTED) and gameplay-checks `core.permissions` (EXACT_PRODUCTION_EVENT_GUARD), never ran in this task. The wording overstates what changed rather than hiding it, so it is not misleading.

### Required Artifacts

| Artifact | Expected | Status | Details |
| --- | --- | --- | --- |
| `src/godot-game/tools/verification/required-cases.json` | dev's ac-08, caller and timeout values; merged register hashes; tool-rebound ac-08 | VERIFIED | The register hashes appear 3 and 4 times; ac08 `--check` and rebind-gates ac08 pass |
| `src/godot-game/game/content/pack-index.json` | Rebuilt by asset-bindings | VERIFIED | asset-bindings `--check` passes |
| `docs/workflow/setup.md` | Hook paragraph and the Shared Python and PowerShell section | VERIFIED | Heading present |
| `docs/architecture/repository-layout.md` | dev's rows plus the PR's global-packages row | VERIFIED | Both present |
| `261207-jye-SUMMARY.md` | Evidence and How to reproduce | VERIFIED | Has How to reproduce, every SHA and nonce, and the corrected Tier C wording |

### Key Link Verification

| From | To | Via | Status | Details |
| --- | --- | --- | --- | --- |
| verification/required-cases.json | docs/code/engine-generated-spans.json | sha256 x3 | WIRED | sha256sum 96fb3599… matches at lines 7050, 19679 and 20740 |
| verification/required-cases.json | docs/code/generated-callsite-adaptations.json | sha256 x4 incl. callerAuthority | WIRED | sha256sum 6c775660… matches at lines 7046, 20147, 21208 and 23002 |
| packs/delivery.json | asset-pipeline/required-cases.json | fixtureCatalog | WIRED | asset-bindings `--check` and rebind-gates assets pass |
| pack-index.json | packs/delivery.json | index bytes and sha256 | WIRED | asset-bindings `--check` passes |
| verification/required-cases.json | tests/verification/ExemptionTests.cs | caller repositorySha256, theory rows | WIRED (by binding check) | ac08 `--check` passes with sourceStages=25, callers=6 and repositorySha256=f801b383…. No test execution at this HEAD (truth 5) |

### Behavioral Spot-Checks

| Behavior | Command | Result | Status |
| --- | --- | --- | --- |
| dev has not moved | `git fetch origin`; `git rev-parse origin/dev` | 805db186a0a5 | PASS |
| Pushed head = local head | `git rev-parse HEAD origin/feature/261203-j2s-nuget-auto-restore` | both c0393d08d6bb | PASS |
| Replay current | `current-replay.cjs --check` | PASS 57/30/41 | PASS |
| Asset cascade bound | `asset-bindings.cjs --check` | PASS modules=423 valid=180 | PASS |
| ac-08 bound at HEAD | `ac08-bindings.cjs --check` | PASS c0393d08d6bb rows=718 | PASS |
| Registries and callerAuthority | `rebind-gates.cjs --base origin/dev ac08 assets history` | 3 PASS lines | PASS |
| PR state and CI | `gh pr view 20`, `gh pr checks 20` | OPEN, MERGEABLE, CLEAN; 2/2 pass | PASS |

Not rerun, as instructed: Tier C, the check.cjs groups and the node tests.

### Probe Execution

Not applicable. The plan declares no `probe-*.sh` scripts.

### Requirements Coverage

| Requirement | Source Plan | Description | Status | Evidence |
| --- | --- | --- | --- | --- |
| QUICK-261207-JYE | 261207-jye-PLAN | PR 20 conflict-free, mergeable with green CI, not merged | SATISFIED (pending the truth 5 decision) | Truths 1-4, 6 and 7 verified; truth 5 needs a decision |

### Anti-Patterns Found

None. There are no conflict markers in the resolved files, and the retired feed wording is absent from docs/.

### Info

- The STATE.md row for 261207-jye is not yet added. The orchestrator adds it after this report, so this is not a gap.
- After the orchestrator's docs commit, a plain push without force is still needed, followed by another `gh pr checks 20`. Review IN-03 notes that `.planning/`-only commits do not change the ac-08 caller repository hash.
- Review WR-02 (retired feed wording in `catalog.json:788` and the asset-catalog environment text) predates both merges and is out of scope for this merge task.

### Human Verification Required

#### 1. Accept or close the Tier C gap at c0393d08

**Test:** Choose one:
- (a) Accept the documented skip by adding the override below.
- (b) Rerun the caller cases at c0393d08 and record the nonce in the SUMMARY and the PR body: `check.cjs --cases ac-08.complete,R-50.positive,rules.godot-companion-positive,rules.godot-companion-negative,rules.exemptions,rules.godot-callsite-boundary`, plus the gameplay-checks `core.permissions` caller.

**Expected:** Either the override is in the frontmatter, or the rerun reports PASS with a nonce.

**Why human:** Plan truth 5 requires Tier C on the merged and rebound HEAD. It last ran at d0db0dfa, and the second merge changed digests those cases check (`check.cjs:340` CALLER_PLAN; `ExemptionTests.cs:666`). `ac08-bindings --check` derives the same digests and passes, so the risk is low. The orchestrator rule (rerun Tier C only when the registers change) and dev's own 261205-vad precedent support accepting the skip. Still, replacing an execution with a binding check is a deviation that a person has to accept. Note also that `rules.godot-callsite-boundary` and `core.permissions` never ran in this task at any head.

**This looks intentional.** To accept it, add to this file's frontmatter:

```yaml
overrides:
  - must_have: "Tier A, Tier B and Tier C pass on the merged and rebound HEAD before the push"
    reason: "Tier C 33/33 passed at d0db0dfa (nonce 8fadc381-d217-4930-9103-7dc43b8adec9). The second merge changed only ac08-bindings-derived digests (sourceSetSha256 and six caller repositorySha256). ac08-bindings --check and rebind-gates ac08 pass at c0393d08. The registers, tests and asset catalog are byte-identical. This matches the 261205-vad precedent."
    accepted_by: "{name}"
    accepted_at: "{ISO timestamp}"
```

### Gaps Summary

There are no FAILED truths. PR 20 contains dev 805db186 through plain merge commits, and dev has not moved since. Every hash chain passes its `--check` at the pushed HEAD c0393d08. The docs keep both sides. GitHub reports the PR OPEN, MERGEABLE and CLEAN, with green CI on both operating systems, and it is not merged. The SUMMARY and the PR body now describe the Tier C evidence accurately. That accuracy also makes clear that Tier C never ran at the final HEAD. Accepting that skip is a human decision, so the status is human_needed rather than passed.

---

_Verified: 2026-12-07T16:02:24Z_
_Verifier: Claude (gsd-verifier)_
