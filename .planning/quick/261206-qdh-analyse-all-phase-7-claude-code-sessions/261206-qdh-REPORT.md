# Phase 7 session analysis

Session `6bd47f52-555c-4a35-85da-a74a6c807a71` and its subagents, from 2026-11-30 18:53 to 2026-12-06 19:10 local time (UTC+1). Only this session is counted, and every clock time below is local.

## 1. Why it took almost a week

**Where the clock time went**

| Cause | Hours | Share of window |
| --- | --- | --- |
| Agents working: model | 32.6 | 22.6% |
| Agents working: tools | 22.4 | 15.5% |
| Waiting for test runs | 30.5 | 21.1% |
| Orchestrator | 1.8 | 1.3% |
| Waiting for the creator, app open | 36.5 | 25.3% |
| App closed | 12.8 | 8.9% |
| Usage limits | 7.7 | 5.3% |
| **Total** | **144.3** | **100.0%** |

Each clock hour of the window is counted once, in the row of what the session was doing or waiting for. Section 8 says what each row holds.

Not counted: after the window the session waited 9.1 h on one question and then did the closing work of the phase on 2026-12-07.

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

What each row of section 1 holds:

| Row | What it holds |
| --- | --- |
| Agents working: model | A subagent was active and waited for a model reply. |
| Agents working: tools | A subagent was active and waited for a tool call in the foreground. |
| Waiting for test runs | A subagent, or the orchestrator with no subagent active, waited for a command that ran in the background. The test runs are started this way; any other background command is in this row too. |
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

The token check tests three of the four token classes. The logs hold 36,156 uncached input tokens up to the cost-state line, and the line counts 127,995. The cause is not confirmed; this class is under 0.01% of all tokens, so it is shown and not tested.
