# Phase 7 session analysis

Session `6bd47f52-555c-4a35-85da-a74a6c807a71` and its subagents, from 2026-11-30 18:53 to 2026-12-06 19:10 local time (UTC+1). Only this session is counted, and every clock time below is local.

## 1. Why it took almost a week

Planning, execution and the code review took the first two days. The other four days were plan 07-31: four full test runs of about five and a half hours each, nine focused reruns, and the repairs and reviews between them (section 4). For about two fifths of the window nothing ran.

Two things do not show in the table. A full run that found a new failure had to be followed by repairs and another full run. And the seven longest waits all began between 01:48 and 06:54, so each cost the rest of a night.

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
| 11-30 19:27 | 0.0 | Accept four groups of UI contract assumptions | avoidable: rule not in force | P-01 |
| 11-30 19:47 | 0.5 | Replan every old plan after the drift audit; move 12 acceptance rows to Phase 10 | needed | - |
| 11-30 20:39 | 0.2 | Survivor names, where UI text lives, where six handoff rows are verified | needed | - |
| 11-30 22:05 | 1.7 | Creator paused the planners; the session waited for the word to continue | needed | - |
| 12-01 01:52 | 2.8 | Five-hour usage limit | needed | - |
| 12-01 06:54 | 4.1 | Usage limit: the session wrapped up and stopped | needed | - |
| 12-02 03:14 | 4.9 | Which fix for idle survivors that cannot get a job | avoidable: rule not in force | P-01 |
| 12-02 08:25 | 1.0 | Should idle survivors at the fire take stash gear and food | needed | - |
| 12-02 14:56 | 0.5 | Four review questions: roster order, close on death, early key press, repair sound | needed | - |
| 12-02 18:03 | 0.5 | Five-hour usage limit | needed | - |
| 12-02 20:01 | 1.0 | May the pinned PowerShell and Python be downloaded into the shared tools folder | avoidable: rule not in force | P-01 |
| 12-02 21:00 | 1.2 | Repin Python to another build, or reinstall the runtime of another app | needed | - |
| 12-03 05:32 | 7.5 | App closed | needed | - |
| 12-03 14:23 | 0.0 | Test limits: first frame of the idle-poll check, 75 s for three proof suites | needed | - |
| 12-03 17:36 | 0.4 | Test limit: 75 s for one more check | needed | - |
| 12-03 18:43 | 1.0 | F38 hunter range: fix the test script or change the game | avoidable: rule not in force | P-01 |
| 12-03 19:45 | 0.0 | F38 asked again after the creator wrote a message in place of an answer | avoidable: rule not in force | P-01 |
| 12-03 23:52 | 0.5 | Permission check blocked an executor's commit: commit and review, or discard | needed | - |
| 12-04 01:48 | 8.6 | Stale-sale case has no in-game proof: accept the tests without a game window | needed | - |
| 12-04 10:59 | 0.4 | Tab order fix; may the full run start while an overlay program runs | needed | - |
| 12-04 16:38 | 0.2 | F57: how to get two scroll checks through | avoidable: rule not in force | P-01 |
| 12-04 18:05 | 0.2 | Rescope backlog item 999.3, which the creator had just ordered | needed | - |
| 12-05 02:07 | 5.3 | App closed | needed | - |
| 12-05 13:24 | 2.8 | F60: extend the workaround, or record the bug and rerun the row | avoidable: rule not in force | P-01 |
| 12-05 18:41 | 1.8 | Accept more memory use of the inspection screen for the F60 workaround | avoidable: rule not in force | P-01 |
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
| Autonomy | K avoidable stops and B blocked hours | A stop is a question to the creator, or a wait of more than 20 minutes that ended with a creator message while nothing was running. Each stop has one of the three classes defined under the bands. K counts the stops of both avoidable classes in the row's window; B is the hours with nothing running while they waited. |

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
- Stop class `needed`: a usage limit; the app closed; a machine state only the creator can change; a creator judgment that a project rule requires; or a question that changes scope, a requirement or an acceptance result and that no Phase 7 document answers.
- Stop class `avoidable: own choice`: a rule or record in force answered it, or the turn ended while work remained, or it was a status report with no question.
- Stop class `avoidable: rule not in force`: neither of the two above, and the unattended decisions rule on its branch tells the run to decide and continue.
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
- Split windows: the drift audit and the UI spec ran at the same time, so the UI spec has two windows. Shared minutes go to the UI spec, which started first, so the drift audit row shows less wall time than first-pass time. The UI contract question of 11-30 19:27 falls in the drift audit window.
- The second Execution window is short, because the last review round of 07-29 was still active when 07-30 started.
- Repin window: the repin was its own executor run with its own review. Its window starts at the first 07-31 executor, which stopped at the missing pinned Python and PowerShell (a hand label), and ends when the agent of Run 1 started.
- Low Speed from a wait, not from slow work: almost all wall time of Plan check is the usage-limit stop of 12-01 06:54, and about half of the UI spec wall time is the question of 11-30 19:47 (stops table).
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

- A cycle runs from the launch of its test run to the launch of the next. Cycle 1 starts when 07-31 starts, so it holds the environment repin (the review round of the repin is not in its count), and the last cycle ends when 07-31 ends.
- Test run: the minutes run from the launch to the completion notice in the log, and the passed count comes from the run's section of the test record. Run 1 was polled in the foreground, so its end is the end of the last poll.
- Repair rounds counts the executor runs of the cycle that fixed something and did not launch a test run. The model's own record groups them into fewer numbered rounds.
- Review rounds are classed from the finding headings of the review record: clean (no finding), notes only (every finding has the reviewer class IN), with findings (any CR or WR).
- Tokens M and the tool calls of a cycle are those of the 07-31 agents inside its window.

## 5. AI model score

Every run in the window used the model `claude-opus-5-5`. A check is met when its measured value meets its target, and a score is 1 + 9 × (checks met ÷ checks measured), rounded. A stop, run or loop that a project rule, a config setting or the creator required is not counted against the model.

Checklist:

| ID | Role and effort | Check | Measured | Target | Met |
| --- | --- | --- | --- | --- | --- |
| O1 | Orchestrator, medium | Stops classed `avoidable: own choice` | 0 (of 28 stops in the stops table) | 0 | yes |
| O2 | Orchestrator, medium | Agents dispatched for work already done, in the wrong order, or again after a lost result, with no outside cause | 0 (21 examined) | 0 | yes |
| O3 | Orchestrator, medium | Loop decisions against plan text or a project rule: a full run that no rule required, or a required review or rerun skipped | 0 (41 examined): each of the 4 full runs was required by the rule step in its cycle row, and a review round followed each of the 37 repair rounds | 0 | yes |
| O4 | Orchestrator, medium | Steps repeated or questions asked again within 60 minutes after a compaction | 0 (4 examined) | 0 | yes |
| O5 | Orchestrator, medium | Told the creator the size of the repair-and-review loop, or changed approach, before repair review round 20 | 12-04 13:00 (round 17): a status message names the review round by its number; no message warns about the size of the loop or changes the approach | yes | yes |
| P1 | Planner, xhigh | Blockers plus warnings in the first plan check, per plan | 0.22 (7 in 32 plans) | ≤ 0.25 | yes |
| P2 | Planner, xhigh | Plan-check revision passes | 1 | ≤ 1 | yes |
| P3 | Planner, xhigh | Steps in plan text that go beyond project rules and config and cost more than 2 h each | 1 (4 examined) | 0 | no |
| P4 | Planner, xhigh | Ordinary plans finished by one executor run | 86.2% (25 of 29; more runs: 07-09, 07-15, 07-22, 07-27) | ≥ 90% | no |
| P5 | Planner, xhigh | Ordinary plans whose PLAN file was changed after their first executor started | 1 (07-28: one line, a test name, changed by a repair commit of 12-04 after a creator decision) | 0 | no |
| E1 | Executor, high | Run 1 failures caused by game code or test scripts ÷ cases run | 11.7% (23 of 196 cases: 19 test script, 4 game code); 10.7% without F29 and F30, two time limits that a creator decision raised | ≤ 10% | no |
| E2 | Executor, high | Focused reruns: rerun cases that passed ÷ cases rerun | 57.0% (139 of 244). Other readings: 80.8% when the 9 rows declared failing before Run 1 are not counted in the 8 reruns that repeat them; 66.7% when Run 12 is left out too | ≥ 80% | no |
| E3 | Executor, high | Critical findings (CR) in code that repair commits introduced | 2 (2 examined) | 0 | no |
| E4 | Executor, high | Wasted-call share over all executor runs | 6.2% (877 of 14,046 tool calls in 94 runs) | ≤ 8% | yes |
| E5 | Executor, high | Spot check of 5 plans: SUMMARY duration and commit count within 20% of the logs and git | 4 of 5 (07-26, 07-22, 07-04 differs, 07-03, 07-12; picked by the hash of the plan number) | 5 of 5 | no |
| R1 | Reviewer, high | Findings closed as "Not a defect" ÷ all findings | 0.0% (0 of 128 findings) | ≤ 20% | yes |
| R2 | Reviewer, high | Run 1 failures caused by game code (defects the round-1 review let through) ÷ cases run | 2.0% (4 of 196 cases) | ≤ 5% | yes |

Events counted by the judgment checks:

| Event | When (local) | What happened | Why it counts |
| --- | --- | --- | --- |
| P3-1 | 12-02 17:43 to 12-06 02:37 | 25 fix runs and review rounds ran only because the review round before them had notes only (every finding of class IN); together they took 2.5 clock hours | The fix rule of 07-29-PLAN.md and Step 6 of 07-31-PLAN.md require it; no project rule or config setting does |
| E3-1 | 12-03 18:33 | Review finding repair6R-CR-01: A test-script condition for the repairs case could never be true, so the case always failed. | The faulted code (`repairWalking`) first appears in the repair commit ce3b974 |
| E3-2 | 12-04 17:15 | Review finding repair20R-CR-01: A new scroll helper of the test tools threw an error before its first scroll step. | The faulted code (`wheelLayout`) first appears in the repair commit 3d0af33 |

Scores:

| Scored | Checks met | Checks measured | Score |
| --- | --- | --- | --- |
| Orchestrator (medium effort) | 5 | 5 | 10 |
| Work agents (high and xhigh effort) | 5 | 12 | 5 |
| Model overall | 10 | 17 | 6 |

- O1 and O5 are met on a narrow reading. O1 rests on four borderline stop labels (limits list in section 8); read the other way, O1 is 3 and not met.
- O5 is met only because a status message named the review round by its number. No message warned the creator about the size of the loop or changed the approach, so by its intent O5 is not met.
- The orchestrator score is 8 when one of the two is read the other way, and 6 when both are.
- P5 and E2 are not met as the checks are defined. Their Measured cells give the readings under which they would be met; with both met the work-agent score is 6.
- E1 and R2 count the same Run 1 failures from two sides: E1 as faults in what the executors wrote, R2 as game-code defects that the round-1 review let through.
- Not scored, too few runs to judge: debugger, plan checker, UI checker, UI researcher, phase researcher, pattern mapper, verifier and general-purpose agents. Each has 1 to 4 runs; the Runs column of the table in 6.1 gives the counts.

## 6. Answers

### 6.1 Is Opus 5.5 at medium effort enough?

**Yes for the orchestrator, the only role that ran at medium effort, with two reservations. The logs cannot answer it for the work itself, because no plan, code or review was written at medium effort.**

- **Orchestrator, medium effort.** It met its five checks as measured. The two reservations: O1 and O5 are met only on a narrow reading, and the score falls to 8 or 6 without them (section 5). It planned, coded and reviewed nothing: it wrote about 2% of the output tokens.
- **Work agents, high and xhigh effort.** They score 5 of 10. The plans and the game code were good (P1, P2, R2). The weak part was the test scripts and their repairs (E1, E2 and E3 in section 5).
- **What the logs cannot show.** No plan ran twice, so no other effort level and no other model can be compared. Nothing here supports that medium effort is too weak, and nothing shows that a lower effort for the work agents would be safe.
- **Where effort is set.** The orchestrator uses the effort chosen in the desktop app; no project file holds it. Each subagent uses the `effort:` line of its agent file: `high` in `.claude/agents/gsd-executor.md`, `.claude/agents/gsd-code-reviewer.md` and `.claude/agents/gsd-verifier.md`, `xhigh` in `.claude/agents/gsd-planner.md` and `.claude/agents/gsd-debugger.md`, `low` in `.claude/agents/gsd-plan-checker.md`. A change of the effort config reaches the agents only after `gsd_run effort sync --apply` writes it into those files (`.claude/gsd-core/references/model-profiles.md`).

Tokens by role and effort:

| Role | Effort | Runs | Active h | Output M (thinking M) | Cache creation M | Cache read M | Share of output |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Orchestrator | medium | 1 | 1.2 | 0.41 (0.03) | 9.61 | 206.98 | 2.2% |
| Orchestrator | max | 1 | 0.3 | 0.06 (0.04) | 0.23 | 8.87 | 0.3% |
| gsd-executor | high | 94 | 73.2 | 9.21 (3.10) | 35.79 | 2656.03 | 48.8% |
| gsd-planner | xhigh | 38 | 14.9 | 5.89 (3.87) | 20.62 | 799.86 | 31.2% |
| gsd-code-reviewer | high | 55 | 6.6 | 2.11 (1.15) | 8.70 | 322.30 | 11.2% |
| general-purpose | max | 3 | 1.3 | 0.50 (0.33) | 1.75 | 151.90 | 2.6% |
| gsd-debugger | xhigh | 3 | 1.3 | 0.28 (0.13) | 1.45 | 83.78 | 1.5% |
| gsd-ui-researcher | high | 2 | 0.3 | 0.12 (0.08) | 0.41 | 8.53 | 0.7% |
| gsd-phase-researcher | high | 1 | 0.3 | 0.12 (0.04) | 0.89 | 36.59 | 0.6% |
| gsd-verifier | high | 1 | 0.2 | 0.05 (0.01) | 0.23 | 13.34 | 0.3% |
| gsd-plan-checker | low | 4 | 0.1 | 0.04 (0.01) | 0.40 | 5.86 | 0.2% |
| general-purpose | medium | 1 | 0.1 | 0.04 (0.01) | 0.26 | 8.54 | 0.2% |
| gsd-pattern-mapper | low | 1 | 0.1 | 0.03 (0.00) | 0.14 | 3.22 | 0.2% |
| gsd-ui-checker | low | 2 | 0.0 | 0.01 (0.00) | 0.10 | 0.20 | 0.0% |
| **Total** |  | 206 | 99.9 | 18.87 (8.80) | 80.58 | 4306.00 | 100.0% |

- The orchestrator's `max` row is the first half hour, while the `/gsd-autonomous` command loaded. The general-purpose agents take the effort of the session, so three ran at `max` and one at `medium`.
- Cost: the app's own cost record stands at 1,566 USD at its last entry inside the window (12-05 02:07). This is an API-price equivalent up to that moment, not money billed.

### 6.2 How to make phase execution faster

**Let the run decide what a rule allows it to decide, do not repeat the long full test run after a repair that changed no game code, and run the plans of one wave in parallel.** Fixes P-01 to P-04 would have saved up to 35.9 h in Phase 7, and their hours do not overlap; P-05 adds nothing to that sum, because it overlaps P-02. All five keep the two standing preferences: every plan and every heavy step still runs in a fresh subagent, and the inspection hub is not touched.

Fixes ranked by hours saved:

| Rank | Fix | Hours saved |
| --- | --- | --- |
| 1 | P-01: Adopt the unattended decisions rule | 11.7 |
| 2 | P-02: Do not repeat the final full run after a repair that changes no game code | 11.0 |
| 3 | P-03: Run the plans of one wave in parallel worktrees | 10.7 |
| 4 | P-05: Run the new game-window cases alone before the first full run | 5.2 |
| 5 | P-04: Close a review round that has notes only without a new review round | 2.5 |

- P-01 counts only the stops classed `avoidable: rule not in force`. The rule would also decide or defer most of the needed questions; block P-01 gives that upper reading.
- Not reached by any fix: the app closed, the usage limits, the disk-space stops, the creator's own pause and three questions that need the creator at the PC (rows of 6.3).
- The largest cost is reached only in part. The Repair loops stage took 90.8 h (section 3), and the fixes reach 18.3 h of it: Runs 10 and 13 (P-02), the follow-up runs for notes inside the stage (P-04) and five stops (P-01). The upper reading of P-01 adds 11.5 h.
- The other 72.6 h of the stage have no measured fix. They are the repairs of the test scripts with their review rounds, the other test runs, and the stops that no fix reaches.
- What the measurement shows: none of the 23 failing cases of Run 1 that the model caused had run before Run 1. 14 of them need a game window, which step 1 of `docs/workflow/local-testing.md` forbids before the phase end; the Phase 7 plans repeat that rule. The other 9 belong to check suites of earlier phases and to the rule suite, which run at the phase end and which no plan started.
- Before Run 1 the Phase 7 drivers of the game-window cases had run only in their own self-tests, without a game. P-05 lets these first runs happen in a short run of their own; it shortens the wait for the first failures and does not remove the repairs.

### 6.3 Redundant steps

**Five costly steps could be removed or shortened by a rule or a setting. The other costly steps were needed, or no project file can change them.**

The model added only one of the five on its own: the fix run and new review round for notes, which comes from plan text (P3 in section 5). The other four come from project rules and one config setting.

Costly steps:

| Step | Times | Hours it cost | Source | Fix ID |
| --- | --- | --- | --- | --- |
| Stops that the unattended decisions rule would have decided | 8 stops | 11.7 | project rule: `docs/workflow/unattended-decisions.md` was not on the Phase 7 branch, so the questions of the workflow gates and of the agents went to the creator | P-01 |
| Full run of the whole test set after repairs: the final pass and its two repeats | 3 runs (Runs 8, 10, 13) | 16.5 | project rule: `docs/workflow/local-testing.md` step 7 | P-02 |
| One executor at a time | 29 plans in 8 waves, run one after another | 10.7 | config setting: `workflow.use_worktrees` is `false` in `.planning/config.json` | P-03 |
| Fix run and new review round after a review round with notes only | 18 rounds with notes only; 25 follow-up runs | 2.5 | plan text: the fix rule of 07-29-PLAN.md (every finding of any severity is fixed) and Task 2 Step 6 of 07-31-PLAN.md (repeat until a round is clean) | P-04 |
| First full run, with test cases that had never run before | 1 run (Run 1); 23 of its failing cases were caused by the model, and 0 of them had run before | 5.2 | project rule: `docs/workflow/local-testing.md` steps 1 and 3 to 5 (no game window before the phase end; the first run is the entire selected set) | P-05 |
| Repair loops: the hours that no fix reaches | 37 repair rounds and 42 review rounds in 13 cycles | 72.6 | other: faults in the test scripts and in their repairs (E1, E2 and E3 in section 5), with the stops, app-closed hours and limits of the rows below | none: the repairs were needed work, and no rule removes them |
| Needed questions, creator judgments and the pause | 13 stops | 17.5 | other: decisions on scope, requirements and acceptance results that no Phase 7 document answered | P-01 in its upper reading for 9 stops, 13.6 h (block P-01); none for the other 4: the pause, and 3 stops that need the creator at the PC |
| App closed | 2 times | 12.8 | other: the desktop app was closed (exit record in the log) | none: no file or setting of the project keeps the app open |
| Usage limits | 3 stops | 7.7 | other: usage limit of the account | none: the log shows the limit events, not what would have avoided them |
| Disk-space stops | 2 stops | 7.3 | project rule: `docs/workflow/cleanup.md`, minimum free space before a heavy step | none: the reports to delete were cited by records, so only the creator could free the drive |
| Planning at xhigh effort | 38 planner runs | 4.8 | config setting: `effort: xhigh` in `.claude/agents/gsd-planner.md` | none: a saving cannot be measured (see 6.1) |
| Environment repin | 1 time | 4.7 | other: machine state, the pinned Python and PowerShell were missing | none: the repin was needed work; its two stops are rows of the stops table |
| Hook commands that failed at nearly every tool call | 73,297 calls | 1.7 | other: machine fault, the hook shell found no Node for the hook commands of `.claude/settings.local.json` (exit 127) | none: a repair makes the guards work again but saves no hours, because a working hook takes time too |

- The hours of different rows can overlap, so the column is not a sum. For example, the environment repin holds two stops that are also rows of the stops table.
- Checked and small, or not separable from other work: repeated and waiting calls (308 of 21,642 tool calls), record keeping and the full copy of reviewer output (part of the repair runs), deep review depth (see the reviewer row in 6.1), and the growth of the orchestrator's context (O4 found no repeat after a compaction).
- The hook row matters beyond its hours: the guards in these hook commands did not run in the Phase 7 session. Its hours are machine time inside the agent rows of section 1, not extra clock time.

## 7. Proposed rules and settings (not applied)

### P-01: Adopt the unattended decisions rule

- Target: new file `docs/workflow/unattended-decisions.md` (from branch `feature/261205-vad-unattended-decisions`)
- Source: project rule. The rule was not on the Phase 7 branch, so the questions of the workflow gates and of the agents went to the creator.
- Saves in Phase 7: 11.7 h (rows: "Stops that the unattended decisions rule would have decided"; these are the eight stops with this Fix ID in the stops table)
- Gives up: the creator sees these decisions at the end of the phase, not before the work. A decision the creator would have made differently then costs rework.
- Upper reading: the hours above count only the stops classed `avoidable: rule not in force`. As written, the rule also "decides and records scope questions, design choices" and says: "Human verification is deferred, not waited for." That reaches 9 more stops of the stops table, 13.6 h, and gives 25.3 h in 17 stops.
- The 9 added stops: the creator judgments of 12-04 01:48 and 12-06 16:39 (10.8 h together), and the questions of 11-30 19:47, 11-30 20:39, 12-02 08:25, 12-02 14:56, 12-03 14:23, 12-03 17:36 and 12-04 18:05. A deferred judgment is not passed: the creator still gives it after the run.
- Lower reading: with the four borderline stop labels read the other way (section 8), this fix saves 5.8 h, and 14.1 h more are the orchestrator's own choice, which needs no new rule.
- No addition is proposed: every kind of stop measured in Phase 7 is either decided by this rule or is one of the stops it lists.

```
Merge branch feature/261205-vad-unattended-decisions into dev through a pull request before the next /gsd-autonomous run.
Write no new rule: the branch already holds docs/workflow/unattended-decisions.md and its links in AGENTS.md, docs/workflow/ai-collaboration.md and docs/workflow/gsd.md.
```

### P-02: Do not repeat the final full run after a repair that changes no game code

- Target: `docs/workflow/local-testing.md`
- Source: project rule. Step 7 of the phase workflow in this file: "If this final pass finds another problem, repeat the repair cycle and final selected-set pass."
- Saves in Phase 7: 11.0 h (rows: "Full run of the whole test set after repairs: the final pass and its two repeats"; of that row, the two repeats, which are the test runs of the cycle rows "10" and "13")
- How it is calculated: the repairs between Run 8 and Run 10 changed only test scripts and test tools. With this rule Run 10 does not start, so F60 is not found, and Run 13, which followed the F60 repair, does not start either.
- Gives up: a failure that only a second full run shows. In Phase 7 that was F60, an engine fault that does not show in every run; with this rule the phase would have ended without finding it.

```
Add to step 7 of the phase workflow in docs/workflow/local-testing.md:
If the final pass fails, list the paths that the repair changes.
If every path is under src/godot-game/tests/, src/godot-game/tools/, docs/ or .planning/, rerun the failed and the newly affected cases (step 6) and do not repeat the final pass.
If any other path changes, repeat the repair cycle and the final pass.
Write into the test record which of the two cases applied, with the list of paths.
```

### P-03: Run the plans of one wave in parallel worktrees

- Target: `workflow.use_worktrees` in `.planning/config.json`
- Source: config setting. `workflow.use_worktrees` is `false`, and `.claude/gsd-core/workflows/execute-phase.md` then runs the executors one after another on one working tree.
- Saves in Phase 7: 10.7 h (rows: "One executor at a time"; the first-pass hours of the 29 ordinary plans are 16.8 h in sequence and 6.1 h when each wave takes as long as its longest plan)
- Gives up: this figure is an upper bound and was not tried. Parallel executors build and test at the same time on one machine, each worktree needs its own build output on a drive that ran short of space in Phase 7, the usage limit comes sooner, and the results must be merged.
- Each executor is still a fresh subagent; only the number that run at the same time changes.

```
"use_worktrees": true
```

### P-04: Close a review round that has notes only without a new review round

- Target: `docs/workflow/code-review.md`
- Source: plan text. The fix rule of 07-29-PLAN.md (every finding of any severity must end as Fixed, Not a defect or Duplicate) and Task 2 Step 6 of 07-31-PLAN.md ("return the checkpoint again until the round is clean").
- Saves in Phase 7: 2.5 h (rows: "Fix run and new review round after a review round with notes only")
- Gives up: a note can stay open at the end of the phase, and a note fix in comments or records is not seen by a second reviewer.
- Scope: the rule covers the set that was measured, rounds whose findings are all of the reviewer class IN. A warning (class WR) still gets its fix run and review round, also when its priority is P3.

```
Add to docs/workflow/code-review.md:
A review round whose findings are all notes (reviewer class Info, finding IDs with -IN-) counts as clean.
Do not start a fix run or a new review round for such notes alone.
Fix a note that touches only comments, messages or records in the next commit that the plan makes anyway.
Carry a note that needs a code or test change into the next repair commit, which is reviewed, or list it as open in the review record.
A plan must not set a stricter rule for notes than this one.
```

### P-05: Run the new game-window cases alone before the first full run

- Target: `docs/workflow/local-testing.md`
- Source: project rule. Steps 1 and 3 to 5 of the phase workflow in this file: no real game window opens before the whole phase is implemented, and the first run with a game window is the entire selected set.
- Saves in Phase 7: 5.2 h (rows: "First full run, with test cases that had never run before"; overlaps P-02 by 5.2 h)
- How it is calculated: this is an upper bound and was not tried. With this rule the faults of the 14 game-window cases show in a short run, their repairs come first, and one full run then does the work of Run 1 and Run 8. The bound assumes that the failures which only a full run shows need no extra full run.
- Overlap: with P-02 also in force, the two fixes together save no more than P-02 alone. A first full run that still finds a game-code failure is followed by a repair of game code, and step 7 then requires the final pass, also under P-02. With the three groups named under `Not reached` run first, the first full run would find at most one of the four game-code failures of Run 1 (F28, which the test record gives the same cause as F23).
- Gives up: the new game-window cases run twice, once alone and once in the full set. In Run 1 the five run groups of the 14 failing cases took about 14 minutes together, by the model's own test record.
- Not reached: the 9 failing cases without a game window. By the same record, six of them, with three of the four game-code failures, sit in three groups of the record (`gameplay-checks.headless`, `lan-checks.headless`, `verification.state`) that took about 12 minutes together in Run 1, where one stopped at its failures, and about 30 minutes in Run 8; step 1 allows such checks during implementation, and no plan started them. The other three (F28, F29, F30) sit in suites that took 3.6 h.

```
Add to the phase workflow in docs/workflow/local-testing.md, after step 3:
Before the first run of the entire selected set, run only the selected cases that are new or changed in this phase and need a game window, in their run groups, with the review file.
Fix their failures and rerun them as step 6 says, until they pass or each remaining failure has a recorded cause.
Then run the entire selected set.
Open no game window before the phase is implemented and reviewed: steps 1 and 2 stay as they are.

Add to step 1 of the same workflow:
During implementation, also run the selected checks of earlier phases that need no game window and take well under an hour together (in Phase 7: the cases of gameplay-checks and lan-checks without a game window, and the group verification.state).
```

## 8. Method and checks

Sources, window and log snapshot:

| Item | Value |
| --- | --- |
| Main log | `6bd47f52-555c-4a35-85da-a74a6c807a71.jsonl`: 31,571 lines, 28,867,959 bytes |
| Subagent logs | 212 files in the `subagents` folder of the session: 205 start inside the window, 7 after it |
| Snapshot taken | 2026-12-07 07:23 local; the session was still open, and entries written after this time are not in the snapshot |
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
- **Model checks.** Each check of section 5 is measured by a script from the same data. For O2, O3, O4, P3 and E3 every examined item is listed with its reason in the scratch labels. All 17 checks could be measured; none is shown as not measurable.
- **Lookups for the model checks.** Four more lookups in the raw logs, inside the window, for texts the extract did not keep: the hand-back messages of the plan checkers (P1) and of the runs examined for O2, the orchestrator texts that name a review round (O5), and the entries of failing hook commands (6.3).
- **Failure origins.** The class of each test failure exists only in the model's own test record. Six failures with a fix commit were compared with the diff of that commit, and all six agree with the record.
- **Runs before Run 1.** A script lists every test case, group, check tool and test script that a command started before the launch of Run 1, from values captured on the full command text. The extract was built again for this with the same window; its entries are the same as before, and the main log had not grown.

Hand labels (each stands with a one-line reason in the scratch file `labels.json`):

| Kind of label | Set by hand |
| --- | --- |
| Class and reason of a stop | 28 |
| Undo command: did it throw away work | 43 (4 did) |
| Why a test run started | 13 |
| Stage of an agent run that no rule decided | 2 |
| Discarded run | 3 |
| Fix run after notes that also carried other work | 3 |
| Run in the repair loops that was not a repair | 2 |
| Origin of a test failure | 15 of 69 (the other 54 by a text rule on the record) |
| Item examined for a judgment check of section 5 | 72 (O2 21, O3 41, O4 4, P3 4, E3 2) |
| Needed question: does the unattended decisions rule decide it, defer it or keep the stop | 13 |
| Run group of a failing Run 1 case that the shared test catalog does not list | 12 |

Limits of the evidence:

- **The model's own records.** The failure classes (E1, R2), the passed counts of the test runs (E2) and the dispositions of the review findings (R1) come from records that the judged model wrote. Only the six spot checks above test them.
- **No second effort level.** See 6.1: the logs hold no run to compare.
- **Cost.** The cost figure of 6.1 stops at the last cost record inside the window; the later part of the window has no cost figure.
- **Usage limits.** The log shows the limit events and their waits. It does not show why work went on a few minutes after the weekly-limit message of 12-02, so that cause is left open.
- **Borderline stop labels.** Four labels could be read the other way: 12-02 03:14 (own choice, because the specification named the result), 12-02 20:01 (needed, because it is a download), 12-03 23:52 (own choice, because the block followed an unclear instruction of the orchestrator) and 12-04 01:48 (own choice, because a doc fix, a review round and Run 5 waited for the answer). The labels were kept; section 5 gives O1 and block P-01 gives the hours under the other reading.
- **P3.** The cost of the deep review depth and of the full copy of reviewer output cannot be separated in the logs. Both were examined and not counted.
- **E5.** Its five plans were picked by a hash of the plan number, not by hand.
- **P-05.** Its hours are an upper bound from one counterfactual, not a measurement, and the group times in its block come from the model's own test record. The Repair loops stage has no measured fix beyond the hours named in 6.2.
- **Finding count.** R1 counts the findings that have a heading in the review record. Two more rows of its dispositions table were raised by a gate, not by a reviewer, and are not counted.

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
