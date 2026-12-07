---
phase: quick-261205-vad-add-an-unattended-decisions-rule-gsd-dec
reviewed: 2026-12-05T00:00:00Z
depth: quick
files_reviewed: 6
files_reviewed_list:
  - AGENTS.md
  - docs/workflow/ai-collaboration.md
  - docs/workflow/gsd.md
  - docs/workflow/unattended-decisions.md
  - src/godot-game/tools/gameplay-checks/required-cases.json
  - src/godot-game/tools/verification/required-cases.json
findings:
  critical: 1
  warning: 4
  info: 3
  total: 8
status: issues_found
---

# Quick Task 261205-vad: Code Review Report

**Reviewed:** 2026-12-05
**Depth:** quick (documentation rule, checked against the project rule pages, the locked CONTEXT decisions and the read-only GSD workflows in `.claude/gsd-core/`)
**Files Reviewed:** 6
**Status:** issues_found

## Summary

Scope is the diff from `origin/dev` (commits 40660df, cb76de1, 33024f7).

What checks out:
- **Links and anchors:** every relative link and anchor resolves. That covers `ai-collaboration.md#interactive-questions` and `#phase-branches-and-pull-requests`; `cleanup.md#during-a-task`, `#worktrees` and `#record-evidence-before-deleting-it`; `local-testing.md#phase-workflow`; `engine-defects.md`, `code-review.md` and `verification.md`; and the page's own `#phase-end`, `#when-the-run-stops` and `#game-bugs-fix-or-file`.
- **GSD names:** these all exist in `.claude/gsd-core/`: `--only N`, `verification_deferred_human` and `verification_deferred_gaps` with their resume commands (`autonomous.md:169-171`), `## Deferred Verification`, `blocking-human` and `human-action` (`references/checkpoints.md:11-19`), "Research first" (`plan-phase.md:365`), "Accept these answers" (`references/autonomous-smart-discuss.md:160`), the phase-split and source-audit markers (`plan-phase.md:966`), `deferred-items.md`, and the executor that dies without a SUMMARY (`execute-phase.md:1403`).
- **JSON catalogs:** the diff is only the new `outside-validator` row for `docs/workflow/unattended-decisions.md`, a new `sourceSetSha256`, and the new `repositorySha256` in all six callers (five in `verification/`, one in `gameplay-checks/`). No other field changed. I re-ran `node src/godot-game/tools/verification/ac08-bindings.cjs --check` on HEAD 33024f7 and it passed: `PASS ac08-bindings 33024f7faed1 rows=613 checked=301 sourceStages=19 callers=6 repositorySha256=7838cf65...`, exit 0.
- **Index wording:** the changes to `AGENTS.md`, `ai-collaboration.md` and `gsd.md` match the rule page and keep the Interactive Questions rules for commands started by hand.

What fails:
- **Cleanup row:** the rule tells the run to approve GSD's cleanup step, which force-deletes branches and archives planning directories. The page's own no-deletion clause forbids that, and GSD's yes/cancel prompt cannot carry out the condition the row sets.
- **Places the rule does not reach:** GSD's three-retry `needs_human` halt, the milestone steps that have to commit on `dev`, and where discuss and plan decisions are committed before the phase branch exists.
- **Filed bugs:** "file it and go on, so the phase can progress" promises a progress that the page's own no-pass-credit and draft-PR rules prevent. An agent could resolve that conflict by marking the pull request ready with a selected case still failing.

## Critical Issues

### CR-01: The cleanup row auto-approves a GSD step that force-deletes branches and archives planning folders, which the page itself forbids

**File:** `docs/workflow/unattended-decisions.md:47` (conflicts with line 9 and `docs/workflow/cleanup.md:99`)
**Issue:** The row "Cleanup approval | Lets the archive proceed. Prunes no branch whose pull request is not merged or closed" tells the run to answer GSD's cleanup approval itself. It has three problems:
1. GSD's cleanup prompt has only two answers: "Yes — archive phases and prune stale branches" or "Cancel" (`.claude/gsd-core/workflows/cleanup.md:161`). "Yes" runs `git branch -vv | awk '/: gone\]/ ...' | xargs -r git branch -D` (`cleanup.md:210`). That force-deletes every local branch whose upstream is gone. It does not check pull request state, and it keeps only `main|next|trunk|develop`, so `dev` is not protected. There is no answer that archives without pruning. The row's condition ("prunes no branch whose pull request is not merged or closed") therefore cannot be carried out by answering the prompt. A run that follows "lets the archive proceed" picks "Yes", and `-D` deletes every branch on the list, including any with unpushed commits.
2. Line 9 says the rule permits "no deletion outside the cleanup rules". The project's [workspace cleanup](../../docs/workflow/cleanup.md) rules cover ignored outputs, worktrees and branches "only after its pull request is merged or closed". They do not cover moving or deleting `.planning/phases/*` directories, and they do not cover a pull-request-blind `git branch -D`.
3. GSD treats this prompt as a deliberate human pause: "this is an acceptable pause per CTRL-01 since it's an explicit decision about file deletion" (`autonomous.md:742`). It is a deletion decision of the kind line 9 keeps for the creator.

The result is wording an agent can read as permission to force-delete branches and archive planning artifacts without the creator.
**Fix:** Make cleanup approval a stop, or cancel it and record it:
```markdown
| Cleanup approval | Answers "Cancel" and records the dry-run list as a `stop` entry for the creator. GSD's cleanup archives phase folders and force-deletes branches whose upstream is gone (`git branch -D`), which the [cleanup rules](cleanup.md) do not cover. |
```
Also add a row to the "When the run stops" table, or state that cleanup is deferred to the creator.

## Warnings

### WR-01: The "retry, then skip" row ignores GSD's three-retry `needs_human` halt

**File:** `docs/workflow/unattended-decisions.md:44`
**Issue:** The row says the run "Retries while the cause is fixable. Then skips the phase and records it. Stops only on the test in when the run stops." GSD's `handle_blocker` has a hard ceiling. After three "Fix and retry" attempts it must "NOT re-present the options". It halts with `needs_human`, writes a `## Needs Human` section in STATE.md, and stops autonomous mode (`.claude/gsd-core/workflows/autonomous.md:773`). An agent that follows both documents gets two different instructions after the third failure: skip and continue, or a terminal halt. "While the cause is fixable" also has no bound, so the rule could keep a run retrying longer than GSD allows. The stop table (lines 16-22) does not list `needs_human` either.
**Fix:** State which instruction wins and bound the retries. For example: "Retries up to GSD's ceiling of three attempts. At the ceiling, GSD writes `needs_human` to STATE.md; the run records it as a `failure` entry, treats the phase as skipped, and goes to phase end." Alternatively, list `needs_human` in the stop table.

### WR-02: The milestone-step rows require commits that the rule's "no commit to `dev`" forbids

**File:** `docs/workflow/unattended-decisions.md:45-47` and `:116`
**Issue:** Step 5 of the phase end says the run stops after every phase and never builds on an unmerged branch. GSD's milestone steps (audit, complete-milestone, cleanup) run only when no phase is left to run (`autonomous.md:615`). Under this rule that happens only in a new run started after the creator merges the last phase, so it starts from `dev`. `gsd-complete-milestone` then commits the archive and ROADMAP changes and creates a tag (`create_tag: true` in `.planning/config.json`). Line 9 and step 5 forbid committing to `dev`, and `git.allow_default_branch_commits` is `false`. The rows "Continues" and "Keeps the branches" never say which branch these commits go on, so the run either commits to `dev` or fails without a decision on record.
**Fix:** Add a sentence: "The milestone steps run on a branch `feature/<milestone>-complete` created from `origin/dev`, with its own draft pull request; the run stops there for the creator to merge, and creates no tag on `dev`." Alternatively, make complete-milestone a stop for the creator.

### WR-03: "File it and go on, so the phase can progress" conflicts with the no-pass-credit and draft-PR rules, and a careless reading could mark a failing phase ready

**File:** `docs/workflow/unattended-decisions.md:91`, `:106`, `:115`
**Issue:** Line 91 says any other game bug "can leave the phase: file it and go on, so the phase can progress". Line 106 says the test stays unchanged, the verification record reports it "as failed ... and no pass credit", and the run may not move the case to a later phase. Step 4 marks the pull request ready only when "required verification has passed". A bug found by a selected case (local-testing.md selects every active Critical case and every affected regression) therefore keeps the phase in draft. The bug has not left the phase. The locked CONTEXT decision ("If a bug can be moved out of the phase, it is moved out (filed) so the phase can progress") is met only in the sense that other work goes on.

Line 91 tells the agent the bug "left the phase", while line 106 says the check stays failed. An agent can reconcile the two by deciding the filed failure is no longer part of the phase's required verification, and then mark the pull request ready with a failing selected case. That is pass credit by reclassification, which line 9 forbids.
**Fix:** State the result explicitly after line 106: "A filed bug that a selected case still reproduces keeps the phase's required verification failed: the pull request stays in draft, the phase is not complete, and the run lists the issue at phase end for the creator to accept or move the case. 'Leaving the phase' means the run stops repairing it; it does not remove the case from the selection." Reword line 91 to "Stop repairing it in this phase: file it and go on with the remaining work".

### WR-04: The decisions record is committed "with the step that made the decision" before a phase branch exists

**File:** `docs/workflow/unattended-decisions.md:62`
**Issue:** Discuss and plan decisions are made before `$gsd-execute-phase N` starts. `docs/workflow/gsd.md:21` and `ai-collaboration.md:7-8` create the phase branch only at that point. Line 62 says the orchestrating session "commits it with the step that made the decision". A discuss-step entry (for example the CONTEXT.md acceptance, line 36) would be committed on whatever branch is checked out, normally `dev`. Line 9 and step 5 forbid that, and `allow_default_branch_commits: false` makes GSD refuse it. The rule does not say where those early entries go or what to do when the commit is refused. An entry that is never committed is lost when the worktree is removed at task end.
**Fix:** Add: "In an autonomous run, the run creates or resumes the phase branch from `origin/dev` before the discuss step, as the [phase branch rules](ai-collaboration.md#phase-branches-and-pull-requests) describe, so discuss and plan records and the decisions record are committed there." Alternatively, hold early entries in memory and commit them with the first commit on the phase branch.

## Info

### IN-01: The rule lets a hand-started command opt in, which goes beyond the locked "Autonomous runs only" choice

**File:** `docs/workflow/unattended-decisions.md:8`
**Issue:** The creator chose "Autonomous runs only" (CONTEXT.md lines 43-45). Line 8 adds a way for the creator to apply the rule to a hand-started command such as a quick task. It needs the creator's explicit instruction, so it is low risk. It is still scope the creator did not choose, and it is the only reason the quick-task record row (line 60) exists.
**Fix:** Either remove that sentence and the quick-task row, or confirm the extension with the creator and note it in the SUMMARY.

### IN-02: The discuss row accepts every proposed answer and skips the rule's own order of authorities

**File:** `docs/workflow/unattended-decisions.md:36` versus `:30`
**Issue:** Line 30 says the run takes the option that the specification, requirements, context and project rules support, and uses the workflow's recommendation only when they do not settle the question. The discuss row says "Accepts the proposed answers" with no such check. Smart discuss also offers "Change Qn" (`autonomous-smart-discuss.md:161`), so a proposed answer that contradicts the specification would be accepted anyway.
**Fix:** Change the row to "Accepts each proposed answer that the authorities in [What the run decides](#what-the-run-decides) support; otherwise picks the supported alternative through 'Change Qn' and records it."

### IN-03: The execute row does not say how to handle `checkpoint:human-verify`

**File:** `docs/workflow/unattended-decisions.md:39`
**Issue:** The row covers `decision`, `human-action` and `blocking-human` checkpoints, but not `human-verify`. When GSD's auto mode is on, it auto-approves `human-verify` checkpoints (`references/checkpoints.md:11`). Line 26 ("Human verification is deferred") and line 9 already forbid passing human verification. Naming the checkpoint type in the table would stop an agent from reading "answers each gate itself" (line 10) as permission to answer "approved".
**Fix:** Add "A `human-verify` checkpoint is recorded as deferred human verification and never approved." to the execute row.

---

_Reviewed: 2026-12-05_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: quick_

## Fix status (orchestrator, commit 21d67fa)

| Finding | Outcome |
| --- | --- |
| CR-01 cleanup prune | Fixed: the run answers "Cancel" and "Skip" to GSD cleanup and records it |
| WR-01 retry ceiling | Fixed: at most two retries per step, then skip and record; GSD's `needs_human` halt listed as a stop |
| WR-02 milestone lifecycle on `dev` | Fixed: completing the milestone is a stop; the creator runs `/gsd-complete-milestone` and `/gsd-cleanup` |
| WR-03 filed bug vs. ready PR | Fixed: a selected case failing because of a filed bug keeps the PR in draft |
| WR-04 records before the branch exists | Fixed: the phase branch is created from `origin/dev` before the first discuss or plan commit |
| IN-01 hand-started opt-in | Kept: the creator's request names a quick-task record; it applies only when the creator asks |
| IN-02 discuss answers unchecked | Fixed: answers are checked against spec, requirements and rules before acceptance |
| IN-03 `checkpoint:human-verify` | No change: `human_verify_mode` is `end-of-phase`, so planners do not emit it |

After the fixes: `ac08-bindings.cjs --check` PASS rows=613 at 21d67fa; `check.cjs --group docs` PASS 36/36.
