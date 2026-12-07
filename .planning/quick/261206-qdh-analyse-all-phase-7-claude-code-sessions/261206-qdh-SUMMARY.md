---
phase: quick-261206-qdh
plan: 01
subsystem: workflow-analysis
tags: [session-analysis, phase-7, scoring, gsd-workflow, proposals]
requires:
  - Phase 7 session logs (main session and its subagents), read-only
  - Phase 7 branch history up to the cutoff commit b51ac9b
provides:
  - Phase 7 session analysis report with hours by cause, stage, plan and cycle scores, the model score, three answers and five proposals
affects:
  - A follow-up task in which the creator picks which of P-01 to P-05 to apply
tech-stack:
  added: []
  patterns:
    - One windowed extract of the logs; every number from scripts; reconciliation checks and a lint with self-test gate the report
key-files:
  created:
    - .planning/quick/261206-qdh-analyse-all-phase-7-claude-code-sessions/261206-qdh-REPORT.md
  modified: []
decisions:
  - The four borderline stop labels were kept; the report gives O1 and the hours of P-01 under both readings
  - E2 and P5 are measured as the plan defines them (not met); the other readings stand in the Measured cells
  - No proposal is applied; all five keep the fresh subagent per plan and heavy step and do not touch the inspection hub
  - Gap closure: P-04 covers only rounds whose findings are all of class IN, the set its hours were measured on
  - Gap closure: O5 stays met as the plan words it (a message names the round count before round 20); the report gives the scores 8 and 6 under the other readings of O5 and O1
  - Gap closure: P-05 was added with an untried upper bound of 5.2 h that overlaps P-02 in full, so the sum of the fixes stays 35.9 h
metrics:
  duration: three executor segments and one gap-closure segment on 2026-12-07 (segment 3 about 25 min)
  completed: 2026-12-07
status: complete
actuals:
  tokens: 13523
  tasks: 3
  commits: 6
plan_head_before: c012a6c61a92c899384c9d49ddd3c6c96fdfa445
plan_head_after: 16cf4e42d14bb7748122813c3e10059b38c582cd
---

# Phase quick-261206-qdh Plan 01: Phase 7 session analysis Summary

One committed report explains where the 144.3 h of the Phase 7 session went, scores 10 stages, 32 plans, 13 test-run cycles and the model from measured values, answers the creator's three questions and proposes five changes with their hours saved. Nothing was applied.

Written by segment 3 from the three hand-over notes in `.local/temp/261206-qdh/`, and updated by the gap-closure segment from `handover-4.md` after the verification.

## Commits (the report is the only committed file)

| Task | Commit | Subject |
| --- | --- | --- |
| 1 | `428e643` | docs(quick-261206-qdh): add the Phase 7 time split and method checks |
| 2 | `7b44a9c` | docs(quick-261206-qdh): score the Phase 7 stages, plans and repair cycles |
| 3 | `993795d` | docs(quick-261206-qdh): add the model score, answers and proposals |
| Gap closure | `6b7f95a` | docs(quick-261206-qdh): close the verification gaps in the report |
| Re-verification fixes (orchestrator) | `f65b4be` | docs(quick-261206-qdh): correct two statements found by the re-verification |
| Last verification fix (orchestrator) | `16cf4e4` | docs(quick-261206-qdh): narrow one statement found by the last verification |

`actuals.tokens` is characters ÷ 4 of the committed report (488 lines at commit `6b7f95a`; 489 lines after commit `f65b4be`; 491 lines after commit `16cf4e4`). `commits` is measured: `git rev-list --count c012a6c..HEAD` = 6.

## Log snapshot and cutoff

- Main log: 31,571 lines, 28,867,959 bytes. Subagent logs: 212 (205 start inside the window, 7 after it). Snapshot taken 2026-12-07 06:09 local; the extract was built again at 07:23 local in the gap closure from the same 31,571 lines and 212 files, and the report shows that time.
- Window: 2026-11-30T17:53:36Z to 2026-12-06T18:10:50Z (144.29 h). Cutoff commit `b51ac9b3266b838a9fcd6d16579cd3de61beaea7`; 450 commits since `c012a6c`.

## Reconciliation checks (all pass on the final committed text)

| Check | Measured |
| --- | --- |
| token-total | To the cost-state line of 12-05 02:07 local: output -0.31%, cache read -1.04%, cache creation -0.11%. Not tested (orchestrator decision): uncached input -71.75% (36,156 against 127,995) |
| time-classes | 206 of 206 logs sum to their span; section 1 rows sum to 144.29 h |
| join | 206 Agent calls, 205 subagent logs that start in the window, 1 call whose log starts after the window; 0 and 0 unmatched |
| plan-table | 32 plan rows; 152 agent runs in the plan rows and in the four stage rows; 81.03 active agent-hours and 57.54 M tokens on both sides |
| stage-windows | 12 windows of 10 stages; gaps and overlaps 0 s; sum 144.29 h |
| commits | 33 scopes agree with a fresh git count; 450 commits; 85 fix commits |
| scores | 55 scored rows recomputed by the lint, 0 differ |

`checks.json` `report_sha256` equals the SHA-256 of the committed report (`a536d592…`, the text of commit `16cf4e4`).

## Lint and gates

- Task 1, Task 2 and Task 3 `<automated>` gates: exit status 0, 0 and 0 on the text of commit `16cf4e4`, run by the orchestrator. The lint with `--self-test` also exits 0 there (twelve rules, twelve self-tests; 491 lines; 19 prose figures); the lint still equals the seed.
- Lint stage 3 with `--self-test`, by rule: scores pass (55 rows), length pass (491 lines), paragraphs pass, sections pass, repeats pass (19 prose figures), tables pass (9 script tables), model-score pass (5/5, 5/12, 10/17), model-events pass (O2 0, O3 0, O4 0, P3 1, E3 2), proposal-ids pass (5), saves pass, targets pass, preferences pass. All twelve self-tests ok.
- **Changes to the lint: none.** `lint-report.cjs` is byte-identical to the planner's seed (SHA-256 `b092cc0678d56eb0e0ff080f1f763060f3c27e243e82049dd62def429b45204a`).

## Model scores

| Scored | Checks met | Checks measured | Score |
| --- | --- | --- | --- |
| Orchestrator (medium effort) | 5 | 5 | 10 |
| Work agents (high and xhigh effort) | 5 | 12 | 5 |
| Model overall | 10 | 17 | 6 |

Checks not met: P3 (1 event: 25 note-driven follow-up runs, 2.5 h), P4 (86.2%, 25 of 29), P5 (1: 07-28), E1 (11.7%, 23 of 196; 10.7% without the two limit failures F29 and F30), E2 (57.0%, 139 of 244), E3 (2), E5 (4 of 5). Checks that could not be measured: none. R1 now reads 0 of 128 findings (was 127). Other readings stated in the report: the orchestrator score is 8 with O5 or O1 read the other way, and 6 with both.

## Proposals (none applied)

| ID | Title | Target | Source | Hours saved in Phase 7 |
| --- | --- | --- | --- | --- |
| P-01 | Adopt the unattended decisions rule | new file `docs/workflow/unattended-decisions.md` (from branch `feature/261205-vad-unattended-decisions`) | project rule | 11.7 (stops classed `avoidable: rule not in force`; upper reading 25.3 in 17 stops; 5.8 with the borderline labels read the other way) |
| P-02 | Do not repeat the final full run after a repair that changes no game code | `docs/workflow/local-testing.md` | project rule | 11.0 |
| P-03 | Run the plans of one wave in parallel worktrees | `workflow.use_worktrees` in `.planning/config.json` | config setting | 10.7 (upper bound, not tried) |
| P-04 | Close a review round that has notes only (every finding of class IN) without a new review round | `docs/workflow/code-review.md` | plan text | 2.5 |
| P-05 | Run the new game-window cases alone before the first full run | `docs/workflow/local-testing.md` | project rule | 5.2 (upper bound, not tried; overlaps P-02 in full) |

P-01 to P-04 sum to 35.9 h without overlap. Of the 90.8 h of the Repair loops stage the fixes reach 18.3 h (29.7 h with the upper reading of P-01); 72.6 h have no measured fix.

## Hand labels (`labels.json`, each with a reason)

| Kind | Count |
| --- | --- |
| stops (class and reason) | 28 |
| undo_commands | 43 (4 discard work) |
| cycle_why | 13 |
| agent_tags | 2 |
| discarded_runs | 3 |
| note_driven_exceptions | 3 |
| not_repair_runs | 2 |
| failure_origins set by hand | 15 of 69 (54 by a text rule) |
| model_checks examined items | 72 (O2 21, O3 41, O4 4, P3 4, E3 2) |
| same_value_different_fact | 0 entries |
| p01_upper_reading (decide, defer or stop for each needed question) | 13 |
| case_groups (run group of a failing Run 1 case that the shared catalog does not list) | 12 |

Failure-origin spot check: 6 fix commits compared, 6 agree.

## Deviations from Plan

No auto-fix under Rules 1 to 3 was needed in segment 3. Deviations of definition and scope, by segment:

**Segment 1**
- Flags added to the extract beyond the plan's list (`case`, `launch_min`, `sleep_s`, `timeout_wait`, `wait_loop`, `wait_only`, `wait_script`).
- Compact-summary entries are not gap boundaries. Usage-limit row holds gaps after a limit error, gaps that end at the resume prompt, and the wait after the wrap-up note.
- `token-total` tests three token classes (plan edit after the first executor stopped; uncached input is reported, not tested).
- Failure origins: the eight declared rows were added as K1 to K8; six spot checks, not five; four limit failures are classed `test script` as the nearest class.
- Step A's cleanup dry run was not repeated; three probe scripts and a `git show` copy of the test record stayed in scratch.

**Segment 2**
- Section 1: 8.84 h of background waits that were not a numbered test run moved to "Agents working: tools"; 5.14 h of foreground polling for Run 1 moved to "Waiting for test runs". The total is unchanged.
- Stage windows: the earliest-started active agent decides the stage; idle time stays with the stage before.
- First-pass executor is the earliest executor run of a plan. The first 07-31 executor is tagged Environment repin by hand.
- "Repair rounds" in the cycle table counts 37 executor runs that fixed something (the model's record numbers 30).
- A stop with several questions is `needed` when one question is. Usage-limit and app-closed gaps over 20 minutes are rows of the stops table.
- SUMMARY durations: 28 parse; 5 differ by more than 20% (07-04, 07-08, 07-11, 07-14, 07-19).

**Segment 3**
- E2 and P5 are measured as defined and are not met. The other readings stand in their Measured cells and under the Scores table: E2 is 80.8% without the 9 declared rows that each of the 8 reruns of failed rows repeats (66.7% without Run 12 too); P5 counts a one-line edit of 07-28-PLAN.md by a repair commit. No definition, band or target was moved.
- O5 is met by a status message that names the review round by number (12-04 13:00, round 17); no message warned about the loop size. The cell says so.
- P3 examines four plan-text steps; the deep review depth and the full copy of reviewer output are examined and not counted, because their cost cannot be separated in the logs.
- E5 picks five plans by the SHA-256 of the plan number and compares `actuals.commits` with `git rev-list --count plan_head_before..plan_head_after`.
- The 6.2 and 6.3 tables come from `model.cjs`; section 8 got a hand-label table and a limits list; proposal blocks carry extra lines (other reading, how calculated, fresh subagent).
- Borderline stop labels (12-02 03:14, 12-02 20:01, 12-03 23:52, 12-04 01:48) were kept, as the log evidence does not clearly contradict them. The report names them in the limits list, gives O1 = 3 and an orchestrator score of 8 under the other reading (section 5), and 5.8 h for P-01 with 14.1 h as own choice under the other reading (block P-01).
- No general statement about effort levels was made: `model-profiles.md` lines 222 to 243 hold only where effort is set.
- The failing hook commands (73,297 calls, 1.7 h summed) have Fix `none`: a repair restores the guards and saves no time.

**Gap closure after verification (commit `6b7f95a`)**
- Gap 1: the pasted rule of P-04 now names the reviewer class Info (finding IDs with -IN-), not priority P3.
- Gap 2: `score.cjs` counted finding headings with a pattern that missed the form `ID (Pn): title`; fixed, each ID counts once. 127 became 128; no round class and no score moved.
- Gap 3: the O5 reading stands under the Scores table and in 6.1. The Met cell is unchanged, because the plan defines O5 by the first message that names the round count.
- Gap 4: 6.2 and the 6.3 row no longer show the needed questions as out of reach; block P-01 gives the upper reading from 13 hand labels.
- Largest cost: `prerun.cjs` measured that 0 of the 23 model-caused failing cases of Run 1 had run before Run 1 (14 need a game window, which `docs/workflow/local-testing.md` step 1 forbids before the phase end; 9 belong to suites that run at phase end). 6.2 and 6.3 state what the fixes reach.
- The extract was rebuilt with the same window after `extract.cjs` got captured values for test cases, groups, check tools and scripts (plan Task 1 Step B). Its entries equal the earlier extract.
- The report is 488 lines at this commit (489 after commit `f65b4be`, 491 after commit `16cf4e4`), above the 450 target and under the 600 limit: the P-05 block and the lines the gaps asked for.
- Lint: unchanged.

## Targeted raw-log lookups (working rule 13; read-only, inside the window)

| Segment | Script | What it read |
| --- | --- | --- |
| 2 | `lookup-asks.cjs` | Question texts, options and answers of the AskUserQuestion calls |
| 2 | `lookup-tails.cjs` | The last 700 characters of the orchestrator text before each creator wait over 20 minutes |
| 3 | `lookup3.cjs` | First try, superseded: prompt starts and last texts of 15 agent runs |
| 3 | `lookup4.cjs` | Orchestrator texts and questions that name a review round (O5) |
| 3 | `lookup5.cjs` | Hand-back messages of the plan checkers (P1) and of 14 runs examined for O2 |
| 3 | `lookup6.cjs` | Failing hook entries: count and summed duration |
| Gap closure | `extract.cjs` (rebuild, same window) | Test cases, groups, check tools and scripts of every Bash command, captured on the full command text |

## Known Stubs

None. The report has no placeholder; every table is filled from the scripts.

## Scratch and free space

- Scratch folder `.local/temp/261206-qdh/` (38 MB with the backups of the gap closure, named `*.before-gap*`) is kept for the verifier: extract, scripts, `data/`, `tables/`, `labels.json`, `checks.json`, the lint and its unchanged seed, four hand-over notes. It awaits the orchestrator's task-end cleanup (`--path .local/temp/261206-qdh`, dry run first). `seed/` and `prototypes/` were not changed.
- Free space, start and end of each segment: segment 1 D: 26.2 and 26.2 GiB, C: 10.3 and 10.4 GiB; segment 2 D: 26.2 and 26.2 GiB, C: 10.3 and 10.3 GiB; segment 3 D: about 27 (from `df -h`) and 26.2 GiB, C: about 11 and 10.4 GiB; gap closure D: 27 and 27 GiB, C: 11 and 11 GiB (`df -h`).
- The session logs and the Phase 7 worktree were only read. No process started by the task was left running. Nothing was pushed.

## For the creator and the orchestrator

- Finding outside the speed question: the Node-based GSD hook commands of `.claude/settings.local.json` failed with exit 127 at nearly every tool call of the Phase 7 session, so those guards did not run (report 6.3).
- P-03 is an upper bound that was not tried; its block states what it gives up. P-05 is also an untried upper bound, and it adds no hours when P-02 is adopted.
- Verification gaps: the four gaps and the largest-cost advisory of the first verification are closed in commit `6b7f95a`. The re-verification confirmed that and found two statements in the new text that did not hold; the orchestrator corrected them by hand in commit `f65b4be` (three prose lines and one line of the P-05 paste-ready text; no script table, score or hour changed):
  - 6.2: the count "in 63 runs" of the driver self-tests before Run 1 was an undercount (the re-verifier counted 80) and is removed; "had passed" is now "had run".
  - Block P-05, `Not reached`: "would save nothing" is replaced by the split the test record supports. Six of the nine failing cases without a game window, with three of the four game-code failures, sit in three suites that took about 12 minutes together in Run 1 (`gameplay-checks.headless`, `lan-checks.headless`, `verification.state`); the other three sit in suites that took 3.6 h.
  - Block P-05, `Overlap`: reworded to match (step 7 requires the final pass; with the short suites run first, at most F28 of the four game-code failures remains).
  - Block P-05, paste-ready text: one line added that names those short suites.
- Third verification round (scoped to commit `f65b4be`): both gaps of the second round are closed, and the new statements of block P-05 hold against the Run 1 record. It found one gap and three new advisories; the orchestrator applied them by hand in commit `16cf4e4` (prose and the P-05 paste-ready text only; no script table, score or hour changed):
  - Gap, 6.2: "the Phase 7 drivers" was too wide. Two headless Phase 7 drivers had run against the game before Run 1 (38 calls); the line now says "the Phase 7 drivers of the game-window cases", the wording the verifier gave.
  - Advisory, block P-05 `Not reached`: the three groups took about 12 minutes in Run 1 because one stopped at its failures; the line now also gives about 30 minutes for Run 8 (1,782 s by the verifier's reading of the test record).
  - Advisory, block P-05 paste-ready text: two of the three names were labels of the test record and not catalog groups, and the sentence about implementation time stood in text placed after step 3. The sentence now stands as an addition to step 1 and names the checks by catalog terms.
  - Advisories left as they are: the citation of steps 3 to 5 in the Source line of P-05, the ranked table of 6.2 showing the untried P-05 bound above the measured P-04 (the table is written by a script; the lead of 6.2 states the bound), and 18.3 h + 72.6 h = 90.9 h against 90.8 h from rounding.

## Self-Check: PASSED

- FOUND: `.planning/quick/261206-qdh-analyse-all-phase-7-claude-code-sessions/261206-qdh-REPORT.md` (committed, clean in `git status`)
- FOUND: commits `428e643`, `7b44a9c`, `993795d`, `6b7f95a`, `f65b4be`, `16cf4e4` are ancestors of HEAD
- FOUND: `.local/temp/261206-qdh/handover-1.md`, `handover-2.md`, `handover-3.md`, `handover-4.md`, `checks.json`, `labels.json`
