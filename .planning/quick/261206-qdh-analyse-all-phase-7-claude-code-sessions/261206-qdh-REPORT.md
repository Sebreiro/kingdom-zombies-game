# Phase 7 session analysis

Session `6bd47f52-555c-4a35-85da-a74a6c807a71` and its subagents, from 2026-11-30 18:53 to 2026-12-06 19:10 local time (UTC+1). Only this session is counted, and every clock time below is local.

## 1. Why it took almost a week

**Where the clock time went**

| Cause | Hours | First pass | Rework | Share of window |
| --- | --- | --- | --- | --- |
| Agents working: model | 32.6 | 17.5 | 15.1 | 22.6% |
| Agents working: tools | 26.1 | 8.6 | 17.6 | 18.1% |
| Waiting for test runs | 26.8 | 5.0 | 21.8 | 18.6% |
| Orchestrator | 1.8 | 1.0 | 0.8 | 1.3% |
| Waiting for the creator, app open | 36.5 | 4.6 | 32.0 | 25.3% |
| App closed | 12.8 | 7.5 | 5.3 | 8.9% |
| Usage limits | 7.7 | 3.1 | 4.6 | 5.3% |
| **Total** | **144.3** | **47.2** | **97.1** | **100.0%** |

Each clock hour of the window is counted once, in the row of what the session was doing or waiting for. First pass and Rework split the hours of each row by the kind of run they belong to; section 2 gives the rule, and section 8 says what each row holds.

Not counted: after the window the session waited 9.1 h on one question and then did the closing work of the phase on 2026-12-07.

### Stops that waited for the creator

One row per stop, in time order. Blocked h is the time in which nothing ran while the stop waited; section 2 says what counts as a stop and defines the three classes.

| When (local) | Blocked h | Reason | Class | Fix ID |
| --- | --- | --- | --- | --- |
| 11-30 19:27 | 0.0 | Accept four groups of UI contract assumptions | avoidable: rule not in force | - |
| 11-30 19:47 | 0.5 | Replan every old plan after the drift audit; move 12 acceptance rows to Phase 10 | needed | - |
| 11-30 20:39 | 0.2 | Survivor names, where UI text lives, where six handoff rows are verified | needed | - |
| 11-30 22:05 | 1.7 | Creator paused the planners; the session waited for the word to continue | needed | - |
| 12-01 01:52 | 2.8 | Five-hour usage limit | needed | - |
| 12-01 06:54 | 4.1 | Usage limit: the session wrapped up and stopped | needed | - |
| 12-02 03:14 | 4.9 | Which fix for idle survivors that cannot get a job | avoidable: rule not in force | - |
| 12-02 08:25 | 1.0 | Should idle survivors at the fire take stash gear and food | needed | - |
| 12-02 14:56 | 0.5 | Four review questions: roster order, close on death, early key press, repair sound | needed | - |
| 12-02 18:03 | 0.5 | Five-hour usage limit | needed | - |
| 12-02 20:01 | 1.0 | May the pinned PowerShell and Python be downloaded into the shared tools folder | avoidable: rule not in force | - |
| 12-02 21:00 | 1.2 | Repin Python to another build, or reinstall the runtime of another app | needed | - |
| 12-03 05:32 | 7.5 | App closed | needed | - |
| 12-03 14:23 | 0.0 | Test limits: first frame of the idle-poll check, 75 s for three proof suites | needed | - |
| 12-03 17:36 | 0.4 | Test limit: 75 s for one more check | needed | - |
| 12-03 18:43 | 1.0 | F38 hunter range: fix the test script or change the game | avoidable: rule not in force | - |
| 12-03 19:45 | 0.0 | F38 asked again after the creator wrote a message in place of an answer | avoidable: rule not in force | - |
| 12-03 23:52 | 0.5 | Permission check blocked an executor's commit: commit and review, or discard | needed | - |
| 12-04 01:48 | 8.6 | Stale-sale case has no in-game proof: accept the tests without a game window | needed | - |
| 12-04 10:59 | 0.4 | Tab order fix; may the full run start while an overlay program runs | needed | - |
| 12-04 16:38 | 0.2 | F57: how to get two scroll checks through | avoidable: rule not in force | - |
| 12-04 18:05 | 0.2 | Rescope backlog item 999.3, which the creator had just ordered | needed | - |
| 12-05 02:07 | 5.3 | App closed | needed | - |
| 12-05 13:24 | 2.8 | F60: extend the workaround, or record the bug and rerun the row | avoidable: rule not in force | - |
| 12-05 18:41 | 1.8 | Accept more memory use of the inspection screen for the F60 workaround | avoidable: rule not in force | - |
| 12-05 23:38 | 0.0 | F61 size-limit fix; delete old reports to make room on D: | needed | - |
| 12-06 03:33 | 7.3 | D: too full for Run 13: delete reports that records cite, or free space by hand | needed | - |
| 12-06 16:39 | 2.2 | Creator judgment of the Run 13 screenshots | needed | - |

## 2. Scoring scale

Every stage, plan and test-run cycle gets four scores from 1 to 10 and an overall score. Each score is the band of one measured value, and that value stands in brackets next to the score.

| Criterion | Metric | How it is measured |
| --- | --- | --- |
| Speed | Stretch = wall hours ÷ first-pass hours | Wall hours: for a stage, the length of its windows; for a plan, first to last entry of its execution-side agents; for a cycle, the launch of its test run to the launch of the next. First-pass hours: the clock hours in which at least one first-pass agent of the row, or its first test run, was active. |
| Rework | Rework events per unit | Events, each counted once: an agent run classed as rework; a commit of type `fix` in the row's scope; a test run after the row's first; an undo command that threw away work. Units: Planning 32, Plan check 32, Execution 30, every other row 1. |
| Waste | Wasted calls ÷ tool calls of the row's agents | A wasted call is: the same Bash command again with no Edit or Write between; the same Read (path, offset, limit) again with no edit of that file between; a waiting command (`sleep`, a wait loop, the wait script); every call of a discarded run; every call of a fix run and of the review round that followed a round with notes only. A failed call is not a wasted call. |
| Autonomy | K avoidable stops and B blocked hours | A stop is a question to the creator, or a wait of more than 20 minutes that ended with a creator message while nothing was running. Class `needed`: a usage limit, the app closed, a machine state only the creator can change, a question that changes scope, a requirement or an acceptance result and that no Phase 7 document answers, or a creator judgment that a project rule requires. Class `avoidable: own choice`: a rule or record in force answered it, or the turn ended while work remained, or it was a status report with no question. Class `avoidable: rule not in force`: none of these, and the unattended decisions rule on its branch tells the run to decide and continue. K counts both avoidable classes in the row's window; B is the hours with nothing running while they waited. |

Bands:

| Score | Speed: stretch | Rework: events per unit | Waste: wasted share | Autonomy: K | Autonomy: B (h) |
| --- | --- | --- | --- | --- | --- |
| 10 | ≤ 1.1 | 0 | ≤ 2% | 0 | 0 |
| 9 | ≤ 1.25 | ≤ 1 | ≤ 4% |  | ≤ 0.25 |
| 8 | ≤ 1.5 | ≤ 2 | ≤ 6% | 1 | ≤ 0.5 |
| 7 | ≤ 2 | ≤ 4 | ≤ 8% | 2 | ≤ 1 |
| 6 | ≤ 3 | ≤ 6 | ≤ 10% | 3 | ≤ 2 |
| 5 | ≤ 4 | ≤ 9 | ≤ 13% | 4-5 | ≤ 4 |
| 4 | ≤ 6 | ≤ 14 | ≤ 16% | 6-8 | ≤ 8 |
| 3 | ≤ 10 | ≤ 24 | ≤ 20% | 9-12 | ≤ 16 |
| 2 | ≤ 20 | ≤ 49 | ≤ 30% | 13-20 | ≤ 32 |
| 1 | > 20 | > 49 | > 30% | > 20 | > 32 |

- Autonomy is the lower of its two bands. Overall is the mean of the four scores, rounded to a whole number; 0.5 rounds up.
- Each metric is rounded to the precision shown, and the shown value is banded.
- Cap for the 29 ordinary plans (07-01 to 07-28 and 07-32): Speed is capped by first-pass hours ÷ the median first-pass hours of the 29, and Waste by Tokens M ÷ the median Tokens M of the 29. A ratio up to 1.5 gives no cap, up to 2 at most 8, up to 3 at most 6, up to 5 at most 4, and above 5 at most 2.
- First pass is the first agent run for each planned unit of work, the environment repin and Run 1 of the phase-end tests; every later run for the same unit, every revision, repair round, later review round, later test run and debugger run is rework.
- In a cycle row, first pass means the cycle's test run, its first repair round and that round's first review.
- Speed uses the wall hours of a row, and these hold all of its idle hours: needed stops, usage limits and the app closed. Rework runs also lengthen the wall time, so Speed and Rework move together.
- A stop with several questions is classed `needed` when one of its questions is.
- The discuss stage is not scored and has no row.

## 3. Stages

| Stage | Window (local) | Wall h | First-pass h | Idle h (creator, app closed, limit) | Tokens M | Speed | Rework | Waste | Autonomy | Overall |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Drift audit of the old plans | 11-30 19:26 to 19:47 | 0.3 | 0.5 | 0.0 | 2.2 | 10 (0.7x) | 10 (0) | 10 (0.0%) | 8 (1 stop; 0 h) | 10 |
| UI spec | 11-30 18:53 to 19:26; 11-30 19:47 to 20:20 | 1.1 | 0.2 | 0.5 | 0.6 | 3 (6.1x) | 8 (2) | 10 (0.0%) | 10 (0 stops; 0 h) | 8 |
| Research | 11-30 20:20 to 20:55 | 0.6 | 0.4 | 0.2 | 1.2 | 8 (1.5x) | 10 (0) | 10 (0.0%) | 10 (0 stops; 0 h) | 10 |
| Planning | 11-30 20:55 to 12-01 06:52 | 9.9 | 4.8 | 4.5 | 26.3 | 6 (2.1x) | 9 (0.1) | 8 (4.2%) | 10 (0 stops; 0 h) | 8 |
| Plan check | 12-01 06:52 to 11:19 | 4.4 | 0.1 | 4.1 | 1.0 | 1 (84.6x) | 9 (0.1) | 7 (6.9%) | 10 (0 stops; 0 h) | 7 |
| Execution | 12-01 11:19 to 12-02 14:04; 12-02 19:22 to 19:29 | 26.9 | 17.1 | 6.2 | 19.9 | 7 (1.6x) | 9 (0.5) | 10 (1.0%) | 4 (1 stop; 4.9 h) | 8 |
| Code review | 12-02 14:04 to 19:22 | 5.3 | 0.9 | 0.9 | 6.8 | 3 (6.2x) | 2 (45) | 5 (11.9%) | 10 (0 stops; 0 h) | 5 |
| Environment repin | 12-02 19:29 to 12-03 00:10 | 4.7 | 2.4 | 2.2 | 1.4 | 7 (2.0x) | 7 (3) | 8 (5.0%) | 7 (1 stop; 1.0 h) | 7 |
| Repair loops | 12-03 00:10 to 12-06 18:59 | 90.8 | 5.3 | 38.3 | 29.4 | 2 (17.0x) | 1 (147) | 5 (12.0%) | 4 (5 stops; 5.8 h) | 3 |
| Verification | 12-06 18:59 to 19:10 | 0.2 | 0.2 | 0.0 | 0.3 | 10 (1.0x) | 10 (0) | 10 (0.0%) | 10 (0 stops; 0 h) | 10 |

- Added rows: `Drift audit of the old plans` and `Environment repin` are not in the creator's list of stages. The log shows both as separate work, so they have their own rows.
- Research includes the pattern map. Execution covers 07-01 to 07-28, 07-32 and 07-30, which ran after the code review. Code review is plan 07-29, and Environment repin and Repair loops are the two parts of plan 07-31.
- Windows: a stage window runs from the first agent call of the stage to the first agent call of the next stage, so the windows tile the analysis window. Where agents of two stages were active at the same time, the time goes to the stage of the agent that started first; idle time stays with the stage before it.
- Split windows: the drift audit and the UI spec ran at the same time, so the UI spec has two windows and the drift audit holds only the minutes in which no earlier UI agent was active. Its wall time is therefore shorter than its first-pass hours, and the UI contract question of 11-30 19:27 falls in its window.
- The second Execution window is short, because the last review round of 07-29 was still active when 07-30 started.
- Repin window: the repin was its own executor run with its own review. Its window starts at the first 07-31 executor, which stopped at the missing pinned Python and PowerShell (a hand label), and ends when the agent of Run 1 started.
- Plan check: almost all of its wall time is the usage-limit stop of 12-01 06:54 (see the stops table).
- Tokens M is output plus cache-creation tokens of the stage's subagents, in millions. The orchestrator's own tokens are in no row.

## 4. Plans

| Plan | Wall h | Active h | Tokens M | Executor runs | Fix commits | Speed | Rework | Waste | Autonomy | Overall |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 07-01 | 0.5 | 0.5 | 0.5 | 1 | 0 | 10 (1.0x; 0.9x median) | 10 (0) | 10 (0.4%; 1.0x median) | 10 (0 stops; 0 h) | 10 |
| 07-02 | 0.4 | 0.4 | 0.4 | 1 | 0 | 10 (1.0x; 0.7x median) | 10 (0) | 10 (0.0%; 0.8x median) | 10 (0 stops; 0 h) | 10 |
| 07-03 | 0.4 | 0.4 | 0.4 | 1 | 1 | 10 (1.0x; 0.8x median) | 9 (1) | 10 (0.7%; 0.7x median) | 10 (0 stops; 0 h) | 10 |
| 07-04 | 0.1 | 0.1 | 0.2 | 1 | 0 | 10 (1.0x; 0.2x median) | 10 (0) | 10 (0.0%; 0.4x median) | 10 (0 stops; 0 h) | 10 |
| 07-05 | 0.5 | 0.5 | 0.5 | 1 | 0 | 10 (1.0x; 0.9x median) | 10 (0) | 10 (0.4%; 1.0x median) | 10 (0 stops; 0 h) | 10 |
| 07-06 | 0.3 | 0.3 | 0.3 | 1 | 0 | 10 (1.0x; 0.6x median) | 10 (0) | 10 (0.0%; 0.6x median) | 10 (0 stops; 0 h) | 10 |
| 07-07 | 0.5 | 0.5 | 0.5 | 1 | 0 | 10 (1.0x; 0.9x median) | 10 (0) | 10 (1.2%; 0.9x median) | 10 (0 stops; 0 h) | 10 |
| 07-08 | 0.4 | 0.4 | 0.4 | 1 | 0 | 10 (1.0x; 0.7x median) | 10 (0) | 10 (0.0%; 0.7x median) | 10 (0 stops; 0 h) | 10 |
| 07-09 | 0.7 | 0.7 | 0.6 | 2 | 0 | 10 (1.1x; 1.1x median) | 9 (1) | 10 (0.0%; 1.1x median) | 10 (0 stops; 0 h) | 10 |
| 07-10 | 0.6 | 0.6 | 0.6 | 1 | 0 | 10 (1.0x; 1.1x median) | 10 (0) | 10 (0.0%; 1.2x median) | 10 (0 stops; 0 h) | 10 |
| 07-11 | 0.4 | 0.4 | 0.4 | 1 | 1 | 10 (1.0x; 0.7x median) | 9 (1) | 10 (1.0%; 0.7x median) | 10 (0 stops; 0 h) | 10 |
| 07-12 | 0.5 | 0.5 | 0.5 | 1 | 0 | 10 (1.0x; 1.0x median) | 10 (0) | 10 (0.4%; 1.0x median) | 10 (0 stops; 0 h) | 10 |
| 07-13 | 0.6 | 0.6 | 0.5 | 1 | 0 | 10 (1.0x; 1.1x median) | 10 (0) | 10 (1.0%; 1.0x median) | 10 (0 stops; 0 h) | 10 |
| 07-14 | 0.5 | 0.5 | 0.5 | 1 | 0 | 10 (1.0x; 1.0x median) | 10 (0) | 10 (0.0%; 1.0x median) | 10 (0 stops; 0 h) | 10 |
| 07-15 | 0.9 | 0.9 | 0.9 | 2 | 0 | 8 (1.3x; 1.3x median) | 9 (1) | 8 (0.0%; 1.8x median) | 10 (0 stops; 0 h) | 9 |
| 07-16 | 0.5 | 0.5 | 0.6 | 1 | 0 | 10 (1.0x; 1.0x median) | 10 (0) | 10 (0.0%; 1.1x median) | 10 (0 stops; 0 h) | 10 |
| 07-17 | 0.6 | 0.6 | 0.5 | 1 | 0 | 10 (1.0x; 1.1x median) | 10 (0) | 10 (0.0%; 1.0x median) | 10 (0 stops; 0 h) | 10 |
| 07-18 | 0.7 | 0.7 | 0.7 | 1 | 0 | 10 (1.0x; 1.4x median) | 10 (0) | 10 (0.8%; 1.3x median) | 10 (0 stops; 0 h) | 10 |
| 07-19 | 0.8 | 0.8 | 0.8 | 1 | 0 | 10 (1.0x; 1.4x median) | 10 (0) | 10 (0.4%; 1.5x median) | 10 (0 stops; 0 h) | 10 |
| 07-20 | 0.5 | 0.5 | 0.5 | 1 | 0 | 10 (1.0x; 0.9x median) | 10 (0) | 10 (0.0%; 0.9x median) | 10 (0 stops; 0 h) | 10 |
| 07-21 | 0.4 | 0.4 | 0.4 | 1 | 0 | 10 (1.0x; 0.7x median) | 10 (0) | 10 (0.0%; 0.7x median) | 10 (0 stops; 0 h) | 10 |
| 07-22 | 0.6 | 0.6 | 0.6 | 2 | 0 | 10 (1.1x; 1.0x median) | 8 (2) | 10 (0.5%; 1.1x median) | 10 (0 stops; 0 h) | 10 |
| 07-23 | 0.6 | 0.6 | 0.6 | 1 | 0 | 10 (1.0x; 1.2x median) | 10 (0) | 10 (1.0%; 1.2x median) | 10 (0 stops; 0 h) | 10 |
| 07-24 | 0.9 | 0.9 | 0.7 | 1 | 0 | 8 (1.0x; 1.7x median) | 10 (0) | 10 (1.1%; 1.4x median) | 10 (0 stops; 0 h) | 10 |
| 07-25 | 1.0 | 1.0 | 0.8 | 1 | 0 | 8 (1.0x; 1.9x median) | 10 (0) | 9 (2.7%; 1.5x median) | 10 (0 stops; 0 h) | 9 |
| 07-26 | 0.4 | 0.4 | 0.4 | 1 | 0 | 10 (1.0x; 0.7x median) | 10 (0) | 10 (0.0%; 0.8x median) | 10 (0 stops; 0 h) | 10 |
| 07-27 | 10.1 | 4.2 | 3.6 | 4 | 4 | 2 (12.2x; 1.5x median) | 5 (9) | 2 (2.3%; 6.9x median) | 4 (1 stop; 4.9 h) | 3 |
| 07-28 | 0.6 | 0.6 | 0.8 | 1 | 0 | 10 (1.0x; 1.2x median) | 10 (0) | 8 (0.0%; 1.6x median) | 10 (0 stops; 0 h) | 10 |
| 07-29 | 5.3 | 5.6 | 6.8 | 7 | 33 | 3 (6.2x) | 2 (45) | 5 (11.9%) | 10 (0 stops; 0 h) | 5 |
| 07-30 | 0.3 | 0.3 | 0.2 | 1 | 1 | 10 (1.0x) | 9 (1) | 10 (2.0%) | 10 (0 stops; 0 h) | 10 |
| 07-31 | 95.5 | 54.7 | 30.8 | 51 | 45 | 2 (12.3x) | 1 (150) | 5 (11.7%) | 4 (6 stops; 6.8 h) | 3 |
| 07-32 | 1.4 | 1.2 | 1.4 | 1 | 0 | 6 (1.2x; 2.2x median) | 10 (0) | 6 (3.3%; 2.6x median) | 10 (0 stops; 0 h) | 8 |

- Rows cover execution-side agents only: executors, debuggers and code reviewers. Planning and plan-check work is in the stage table.
- Active h sums the active hours of all agents of the plan, so it is above Wall h where reviewers ran in parallel (07-29).
- Executor runs counts executor agents. Fix commits counts the commits of type `fix` with the plan's scope.

### Plan 07-31 by cycle

| Cycle | Start (local) | Wall h | Test run (type; minutes; passed of run) | Why it ran (with its source) | Repair rounds | Review rounds (clean / notes only / with findings) | Fix commits | Tokens M | Speed | Rework | Waste | Autonomy | Overall |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | 12-02 19:29 | 20.9 | Run 1: full; 310 min; 155 of 196 | First run of the whole selected set (docs/workflow/local-testing.md steps 3 to 5; 07-31 plan Task 1) | 5 | 5 (1 / 3 / 1) | 14 | 8.0 | 5 (3.1x) | 3 (18) | 3 (19.1%) | 7 (1 stop; 1.0 h) | 5 |
| 2 | 12-03 16:22 | 4.7 | Run 2: focused; 66 min; 19 of 41 | Focused rerun of the failed and blocked cases after repairs (docs/workflow/local-testing.md step 6) | 3 | 3 (1 / 1 / 1) | 7 | 2.9 | 6 (2.6x) | 5 (9) | 8 (5.0%) | 7 (2 stops; 1.0 h) | 7 |
| 3 | 12-03 21:02 | 2.5 | Run 3: focused; 59 min; 24 of 41 | Focused rerun of the failed and blocked cases after repairs (docs/workflow/local-testing.md step 6) | 3 | 3 (1 / 1 / 1) | 5 | 2.0 | 8 (1.5x) | 6 (6) | 7 (8.0%) | 10 (0 stops; 0 h) | 8 |
| 4 | 12-03 23:30 | 11.2 | Run 4: focused; 5 min; 2 of 17 | Focused rerun of the failed and blocked cases after repairs (docs/workflow/local-testing.md step 6) | 4 | 4 (1 / 1 / 2) | 5 | 2.0 | 1 (22.8x) | 4 (10) | 10 (0.8%) | 10 (0 stops; 0 h) | 6 |
| 5 | 12-04 10:39 | 5.8 | Run 5: focused; 9 min; 3 of 15 | Focused rerun of the failed and blocked cases after repairs (docs/workflow/local-testing.md step 6) | 4 | 4 (1 / 1 / 2) | 7 | 3.0 | 5 (3.3x) | 4 (10) | 3 (16.8%) | 10 (0 stops; 0 h) | 6 |
| 6 | 12-04 16:28 | 2.3 | Run 6: focused; 5 min; 1 of 12 | Focused rerun of the failed and blocked cases after repairs (docs/workflow/local-testing.md step 6) | 5 | 5 (1 / 0 / 4) | 2 | 2.6 | 5 (3.4x) | 5 (9) | 10 (0.0%) | 8 (1 stop; 0.2 h) | 7 |
| 7 | 12-04 18:48 | 0.1 | Run 7: focused; 4 min; 2 of 11 | Focused rerun of the failed and blocked cases after repairs (docs/workflow/local-testing.md step 6) | 0 | 0 (0 / 0 / 0) | 0 | 0.1 | 7 (1.6x) | 10 (0) | 9 (2.9%) | 10 (0 stops; 0 h) | 9 |
| 8 | 12-04 18:54 | 12.6 | Run 8: full; 329 min; 175 of 196 | Full rerun of the selected set after the focused reruns (docs/workflow/local-testing.md step 7) | 7 | 9 (1 / 4 / 4) | 3 | 3.0 | 6 (2.2x) | 3 (16) | 2 (28.9%) | 10 (0 stops; 0 h) | 5 |
| 9 | 12-05 07:29 | 0.3 | Run 9: focused; 14 min; 12 of 21 | Focused rerun of the failed and blocked cases after repairs (docs/workflow/local-testing.md step 6) | 0 | 0 (0 / 0 / 0) | 0 | 0.3 | 8 (1.3x) | 10 (0) | 10 (0.0%) | 10 (0 stops; 0 h) | 10 |
| 10 | 12-05 07:47 | 13.1 | Run 10: full; 330 min; 186 of 196 | Full rerun again, because Run 8 found new failures (docs/workflow/local-testing.md step 7, repeat of the final pass) | 3 | 6 (1 / 3 / 2) | 1 | 3.1 | 7 (1.7x) | 5 (8) | 9 (4.0%) | 4 (2 stops; 4.5 h) | 6 |
| 11 | 12-05 20:53 | 0.1 | Run 11: focused; 5 min; 1 of 10 | Focused rerun of the failed and blocked cases after repairs (docs/workflow/local-testing.md step 6) | 0 | 0 (0 / 0 / 0) | 0 | 0.0 | 10 (1.1x) | 10 (0) | 6 (9.1%) | 10 (0 stops; 0 h) | 9 |
| 12 | 12-05 20:59 | 14.0 | Run 12: focused; 154 min; 75 of 76 | Rerun of the cases newly affected by the F60 repair (docs/workflow/local-testing.md step 6) | 3 | 3 (1 / 1 / 1) | 1 | 3.3 | 6 (2.8x) | 6 (5) | 5 (11.4%) | 10 (0 stops; 0 h) | 7 |
| 13 | 12-06 10:58 | 8.0 | Run 13: full; 333 min; 187 of 196 | Full rerun again, because Runs 10 and 12 found new failures (docs/workflow/local-testing.md step 7, repeat of the final pass) | 0 | 0 (0 / 0 / 0) | 0 | 0.6 | 8 (1.4x) | 9 (1) | 10 (0.7%) | 10 (0 stops; 0 h) | 9 |

- A cycle runs from the launch of its test run to the launch of the next. Cycle 1 starts when 07-31 starts, so it holds the environment repin, and the last cycle ends when 07-31 ends.
- Test run: the minutes run from the launch to the completion notice in the log, and the passed count comes from the run's section of the test record. Run 1 was polled in the foreground, so its end is the end of the last poll.
- Why it ran: every full run was required by a step of `docs/workflow/local-testing.md`, named in the cell.
- Repair rounds counts the executor runs of the cycle that fixed something and did not launch a test run. The model's own record groups them into fewer numbered rounds.
- Review rounds are classed from the finding headings of the review record: clean (no finding), notes only (every finding has severity IN), with findings (any CR or WR).
- Tokens M and the tool calls of a cycle are those of the 07-31 agents inside its window.

## 8. Method and checks

Sources, window and log snapshot:

| Item | Value |
| --- | --- |
| Main log | `6bd47f52-555c-4a35-85da-a74a6c807a71.jsonl`: 31,571 lines, 28,867,959 bytes |
| Subagent logs | 212 files in the `subagents` folder of the session: 205 start inside the window, 7 after it |
| Snapshot taken | 2026-12-07 06:09 local; the session was still open, and entries written after this time are not in the snapshot |
| Window | 2026-11-30 18:53:36 to 2026-12-06 19:10:50 local (UTC+1), 144.29 h; entries outside it are dropped |
| Phase 7 branch | `feature/07-camp-economy-and-development` read with git at the cutoff commit `b51ac9b`, the last commit inside the window; 450 commits since the base `c012a6c` |
| Not read | the copy of this session in the project folder of the Phase 7 worktree (a subset of the main log) and the four-minute side fork `a53ca512` |

How the numbers are derived:

- **One extract.** A script reads the two sources once, keeps the entries inside the window and writes a compact extract. Every number comes from that extract or from git with the same cutoff.
- **Gaps.** The entries of each log are sorted by timestamp, and each gap between two entries is classed by the later entry. A gap that ends in a model reply is model time, one that ends in a tool result is tool time, and one that ends in a creator message is waiting for the creator.
- **Tokens.** Token usage is summed once per message id, because every line of a message repeats the usage of the whole message.
- **One hour, one row.** While a subagent is active, the clock time goes to what that subagent is doing. With several subagents active, the one that started first decides.
- **First pass and rework hours.** An hour with an active subagent follows that run. An hour with no active subagent follows the run that was started last before it.
- **Attribution.** Each subagent run gets its stage, plan and first pass or rework from its agent type and description. A run without a plan number in its description takes the plan by time (07-29, then 07-31) or the first plan number of its prompt; two stage tags are hand labels.
- **First executor.** The dispatch marker stands on more than one run of some plans, so the first-pass executor of a plan is its earliest executor run. A follow-up message to a running agent is part of that run.
- **Test runs.** The numbered runs are found from their launch commands and joined to the completion notice by the tool-use id.
- **Commits.** Counted with git at the cutoff, by the type and scope in the subject line.
- **Wasted calls.** Commands are compared by a hash of the full text. Discarded runs, the undo commands that threw away work and the review follow-ups that were not caused by notes alone are hand labels.
- **Stops.** Each stop is classed by hand from the question text, its options and the answer. Two lookups in the main log, inside the window, supplied the full question texts and the end of the last message before each long wait.
- **Record cross-check.** The SUMMARY files give a duration that can be parsed for 28 plans. For 5 of them (07-04, 07-08, 07-11, 07-14, 07-19) it differs from the first executor run in the log by more than a fifth; the tables use the log.
- **Rounding.** Columns are rounded separately, so First pass plus Rework can differ from Hours by 0.1.

What each row of section 1 holds:

| Row | What it holds |
| --- | --- |
| Agents working: model | A subagent was active and waited for a model reply. |
| Agents working: tools | A subagent was active and waited for a tool call: in the foreground, or for a background command that was not a numbered test run. |
| Waiting for test runs | The agent that launched one of the numbered test runs (Run 1 to Run 13) waited for it: in the background for Runs 2 to 13, by polling in the foreground for Run 1. The two short background checks of the orchestrator are in this row too. |
| Orchestrator | No subagent was active: the model time and tool time of the main session, its permission prompts, and the short lag between a subagent's end and the next step. |
| Waiting for the creator, app open | Nothing was running and the session waited for a message or an answer. |
| App closed | The two gaps in which the main log holds the app's exit record. |
| Usage limits | A gap after a usage-limit error, a gap that ends at the app's resume prompt, and the creator wait after the one wrap-up note. The log holds no reset time for that last wait, so its length is the whole wait. |

Reconciliation checks:

| Check | Pass condition | Measured | Result |
| --- | --- | --- | --- |
| Token total | output, cache-read and cache-creation sums each within 2% of the cost-state line; uncached input reported, not tested | difference to the cost-state line of 12-05 02:07 local: output -0.31%, cache read -1.04%, cache creation -0.11%; not tested: uncached input -71.75% (36,156 in the logs, 127,995 in the line) | pass |
| Time classes | in the main log and in every subagent log the gap classes sum to last minus first timestamp; the rows of section 1 sum to the window, 144.29 h | 206 of 206 logs sum to their span; the rows of section 1 sum to 144.29 h | pass |
| Join | every Agent call in the window has exactly one subagent log, and every subagent log that starts in the window has exactly one call | 206 Agent calls, 205 subagent logs that start in the window (the log of 1 call starts after the window end); 0 calls without exactly one log, 0 logs without exactly one call | pass |
| Plan table | the plan table has 32 rows, and its sums of active agent-hours and tokens equal the sums of the same agents in the Execution, Code review, Environment repin and Repair loops rows | 32 plan rows; 152 agent runs in the plan rows and 152 in the four stage rows; active agent-hours 81.03 and 81.03; tokens 57.54 M and 57.54 M | pass |
| Stage windows | the stage windows cover the analysis window with no gap and no overlap | 12 windows of 10 stages from 11-30 18:53 to 12-06 19:10; gaps and overlaps sum to 0 s; the windows sum to 144.29 h | pass |
| Commits | the commit counts per scope used in the tables equal a fresh git count with the cutoff for each scope | 33 scopes: 33 agree with a fresh count of all commits and of fix commits; 450 commits in the tables and 450 in git; 85 fix commits | pass |
| Scores | every score in the report equals the band of the metric in its brackets, with the caps for the 29 ordinary plans, and every overall score equals the rounded mean of its four | 55 scored rows recomputed by the lint from the report text, 0 differ; the self-test changed one score and the lint caught it | pass |

The token check tests three of the four token classes. The logs hold 36,156 uncached input tokens up to the cost-state line, and the line counts 127,995. The cause is not confirmed; this class is under 0.01% of all tokens, so it is shown and not tested.
