---
phase: quick-261217-wdh
plan: 01
subsystem: workflow-docs
tags: [docs, local-testing, phase-workflow, roadmap-backlog]
status: complete
requires: []
provides:
  - "Eight-step phase workflow with a focused step 4 (4a no-window tests, 4b new or changed game-window cases)"
  - "Phase-end procedure aligned to local-testing steps 4, 5 and 8"
  - "Backlog without item 999.6"
affects:
  - docs/workflow/local-testing.md
  - docs/workflow/shared-game-tests.md
  - .planning/ROADMAP.md
tech-stack:
  added: []
  patterns: ["Edit workflow text in place; no dated amendment note"]
key-files:
  created: []
  modified:
    - docs/workflow/local-testing.md
    - docs/workflow/shared-game-tests.md
    - .planning/ROADMAP.md
decisions:
  - "Step 5 skips only the cases that passed in step 4; a step 4 case with a recorded-cause failure runs again in step 5"
  - "Step 8 runs repair-affected cases first, then all other selected cases including step 4 cases; the single-game-run preference is removed"
  - "When step 5 passes without repairs, the step 4 passes plus the step 5 run on the same build supply the final selected-set pass"
  - "The phase-end procedure names the remaining cases with --case because the runner has no option that leaves cases out"
metrics:
  started: 2026-12-17T22:45:52Z
  completed: 2026-12-17T22:52:29Z
  duration: 7 min
actuals:
  tokens: 2600
  tasks: 2
  commits: 2
commits: 2
plan_head_before: 094408dd3e3b2173660f238fde3157d9046e74b5
plan_head_after: 5c1f07fc7ac6ee4ddafd398e91f9fec3d5ee768d
---

# Quick Task 261217-wdh: Focused first run (new step 4) and retiring backlog 999.6 Summary

The phase workflow now runs the new or changed code's no-window tests (4a) and new or changed game-window cases (4b) before the first selected-set run. Step 5 skips the step 4 passes, and step 8 reruns the repair-affected cases first and then everything else. The phase-end command procedure follows the same order, and backlog 999.6 is removed from the roadmap.

## Commits

| Task | Commit | Files |
| --- | --- | --- |
| 1. Rewrite the phase workflow (focused step 4, steps 5 to 8, amendment references) | `449bdbd5` | docs/workflow/local-testing.md |
| 2. Align the phase-end procedure and delete backlog 999.6 | `5c1f07fc` | docs/workflow/shared-game-tests.md, .planning/ROADMAP.md |

## New text

**local-testing.md step 4:**

> 4. Before the first run of the selected set, run the tests of the phase's new or changed code in two parts, first 4a and then 4b. Fix and rerun failures as steps 6 and 7 describe, until every step 4 case passes or each remaining failure has a recorded cause. If a fix changes code that an already-passed step 4 case covers, rerun that case in step 4. Step 4 ends only when every step 4 case passes on the current code, except a case whose remaining failure has a recorded cause.
>    - **4a.** Run the tests without a game window that cover the code the phase added or changed, and the new or changed tests themselves: pure tests, headless cases and the verification groups whose declared inputs changed.
>    - **4b.** Run the selected game-window cases that are new or changed in the phase, in their game-run groups as step 5 describes, with the code review file of the [phase-end procedure](shared-game-tests.md#phase-end-procedure).

**Step 5, first sentence:** "Run the rest of the selected set: skip the cases that passed in step 4 and run every other selected case, including a step 4 case that ended with a recorded-cause failure." The rest of the old step 4 text follows unchanged.

**Step 8:** "After the focused repair checks pass, rerun the **entire selected scenario set** on the repaired build. First run the cases the repairs affect; when they pass, run all the other selected cases, the step 4 cases included. Use the declared compatible groups and as few game runs as practical. If this final pass finds another problem, repeat the repair cycle and final selected-set pass. The final regression pass is required after repairs; combining earlier passes with focused repair results alone does not replace it."

**No-repairs paragraph:** "When the step 5 run passes without repairs, the step 4 passes and the step 5 run together supply the final selected-set pass, because both ran on the same build; do not launch the selected set again merely to duplicate the result. Keep builds and prerequisite checks separate from game-window runs."

**Amendment references:** the D-49 paragraph now reads "Where step 5 or the Critical definition below names more participants", and the 2026-11-30 paragraph reads "The amended passages are step 7 and the first evidence paragraph." No amendment paragraph was added (still 3).

**Evidence paragraph:** "Link the step 4 focused runs, the initial selected-set run of step 5, the focused repair runs and the final selected-set runs in the record by their recorded identities …"

**shared-game-tests.md Phase-end procedure step 2:** "Run the selection in the order of [local testing](local-testing.md#phase-workflow) steps 4 and 5, with the case IDs declared in its step 3. First run the step 4 cases: the checks without a game window (4a), then the new or changed game-window cases with `--case ID[,ID] --review FILE` (4b). Fix and rerun step 4 failures with `--failed REPORT` or `--case` until step 4 ends. Then run every other selected case with `--case ID[,ID] --review FILE`, leaving out only the cases that passed in step 4, because the runner has no option that leaves cases out. When no case passed in step 4, `--phase-end --review FILE` runs the whole selection. The runner records its selection, reasons and omissions before work starts. Read the resulting `summary.json` and linked logs, observations, images and suite reports under `.local/runs/`. Per-case failures include exact replay arguments."

**Procedure step 4:** "If a failure requires a repair, keep its original report. Run `--failed REPORT`, plus any newly affected cases, against the repaired build. When those checks pass, run the final selected-set pass of local testing step 8 on the repaired, reviewed commit: first `--case ID[,ID] --review FILE` with the cases the repairs affect, then, when they pass, `--case ID[,ID] --review FILE` with every other selected case, the step 4 cases included. When the step 5 run passes without repairs, the step 4 passes and that run supply the final pass, and nothing is launched again."

## Verification

| Gate | Result |
| --- | --- |
| Task 1 grep gate | `LOCAL_TESTING_OK` |
| Task 1 docs group (tree of commit 449bdbd5) | `PASS 40/40 selected obligations; [summary](.local/runs/verification/d6891d51-cb44-46e6-89e2-bf906131f428/summary.json)` |
| Task 2 procedure gate | `SHARED_OK` |
| Task 2 roadmap gate | `ROADMAP_OK` (13 backlog headings, numstat `0 10`, one removed heading) |
| Task 2 scope gate | `SCOPE_OK` |
| Final docs group, tested revision `5c1f07fc7ac6ee4ddafd398e91f9fec3d5ee768d` | `PASS 40/40 selected obligations; [summary](.local/runs/verification/710fb672-26d6-410a-bc28-fb7b24ebe97a/summary.json)` |

No `--pr`, phase-end, full or game-window run (docs-only change).

## Cleanup dry run

`Free space: checkout drive 295.4 GiB (D:\GitWorktrees\KingdomZombies\kz-261217-wdh-focused-first-run), user profile drive 17.0 GiB (C:\Users\User)`. It would delete `.local/locks`, `.local/runs` and `.local/temp` (regenerable output), and keep the main checkout and the current worktree. `--apply` was not run; the orchestrator does task-end cleanup.

## Deviations from Plan

None that change the result. The roadmap deletion took two Edit calls instead of one: the first replaced the 999.6 heading and Goal line with a temporary marker, and the second removed the marker through the blank line before 999.7. The net diff is exactly the 10 base lines 783 to 792, as `ROADMAP_OK` confirms (numstat `0 10`). For Task 2, the final docs group ran after the commit, so its tested revision is the commit itself. The gates compare the base with the working tree, so they give the same result on either side of the commit.

## Notes

- The creator discarded every other part of 999.6, including part (2), which ran earlier phases' no-window checks during step 1. Those parts are not deferred.
- Editing local-testing.md changes the input hash of the legacy `lan-checks` route. The stale Phase 3 review (backlog 999.16) already blocks that route. The `game-tests` route is unaffected.
- The runner has no option that leaves cases out, so the procedure names the remaining cases with `--case`. This is an observation only, and no backlog item is filed.
- For the orchestrator's STATE row: link this SUMMARY file, not the folder.

## Self-Check: PASSED

- FOUND: docs/workflow/local-testing.md, docs/workflow/shared-game-tests.md, .planning/ROADMAP.md
- FOUND: 449bdbd5, 5c1f07fc (ancestors of HEAD; 2 commits since plan_head_before)
