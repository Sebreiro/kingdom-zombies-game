# Quick Task 261206-qdh: Analyse all Phase 7 Claude Code sessions - Research

**Researched:** 2026-12-07
**Domain:** Read-only analysis of Claude Code session logs (JSONL), git history and GSD artifacts
**Confidence:** HIGH for log schema, joins, dedupe and token method (each checked by a command this session). MEDIUM for the first numbers in "Anchors", because the session is still being written and no cutoff was applied.

<user_constraints>
## User Constraints (from CONTEXT.md)

### Locked Decisions

#### Which sessions count
- Only the Phase 7 session and its subagents. Main session ID: `6bd47f52-555c-4a35-85da-a74a6c807a71`.
- Side sessions that ran in the same week (NuGet auto-restore, disk cleanup, unattended-decisions quick tasks, and others) are out of scope. Do not analyse or score them. Time the Phase 7 session sat idle is still measured from its own log; the report may state that a gap exists without explaining it from other sessions.
- No Phase 6 baseline pass.

#### Scoring breakdown
- Two tables:
  - One row per GSD stage, **without the discuss stage**: UI spec, research, planning, plan check, execution, code review, verification, repair loops. Add or merge stages only where the log shows the session really ran differently, and say so.
  - One compact row per plan (32 plans) with time, tokens, rework and score.
- The discuss stage is not scored and gets no row.

#### Scoring criteria
- Four criteria, each 1-10, plus one overall score per row:
  - **Speed**: wall time against the work delivered.
  - **Rework**: repair loops, reverted or redone work.
  - **Waste**: redundant steps and tokens.
  - **Autonomy**: how often it stopped for the creator without need.
- The AI model gets its own 1-10 score, with the evidence behind it.
- Every score must trace to numbers or log events named in the report. No score from impression alone.

#### Rules: propose only
- The report proposes each rule or config change as ready-to-paste text, names the file or setting it belongs in, and estimates the hours it would have saved in Phase 7.
- This task applies none of them. The creator picks which ones to apply in a follow-up task.

### Claude's Discretion
- **Report location**: `.planning/quick/261206-qdh-analyse-all-phase-7-claude-code-sessions/261206-qdh-REPORT.md`, committed with the task artifacts.
- **Model question (Opus 5.5 medium)**: answered from evidence in the logs (which model and effort each agent ran with, where errors and rework came from). No live A/B run of a plan on another model or effort level.
- **Analysis scripts**: throwaway, kept under `.local/temp/` and deleted at task end; not committed. The report states in a short method note how each number was derived.
- **Report style**: English, plain wording, tables over prose, each fact stated once.

### Deferred Ideas (OUT OF SCOPE)
CONTEXT.md has no Deferred Ideas section. Out of scope by the locked decisions: side sessions, a Phase 6 baseline, a live A/B run, applying any proposed rule, any change to game code, workflow docs or GSD config.
</user_constraints>

## Summary

The logs answer every question in the task. Each assistant entry records the model and the effort it ran at, token usage is exact once counted per API message, and every subagent file joins to its parent `Agent` call by one key. The whole phase was driven by one typed command, `/gsd-autonomous --only 7`, so stage and plan boundaries come from the 207 `Agent` calls and the branch's commit scopes, not from slash commands.

Three findings change how the report must be planned. First, "Opus 5.5 medium" describes only the orchestrator. The subagents ran at the effort baked into their agent files: executors, reviewers and the verifier at `high`, planners and debuggers at `xhigh`. The orchestrator produced about 2% of the output tokens. Second, three scouting facts in CONTEXT.md are wrong: the creator typed 20 messages, not 104; there were 4 compactions, not 8; and the session is still open and growing. Third, plan 07-31 (phase-end runs and the repair loop) spans 2026-12-02 18:29Z to 2026-12-06 17:59Z, about 95 of the phase's 144 hours, with 13 runs and 42 review rounds. The per-plan table will be dominated by that one row, so the report needs a sub-table for 07-31.

**Primary recommendation:** Run one streaming pass over the main log and the subagent logs with a fixed cutoff timestamp, write a small events extract under `.local/temp/261206-qdh/`, and derive every number in the report from that extract plus `git log` and three branch records (07-REVIEW.md, 07-RENDERED-EVIDENCE.md, the SUMMARY front matter).

## Corrections to the CONTEXT scouting facts

| CONTEXT says | Observed | How |
| --- | --- | --- |
| 104 creator messages | 20 entries with `origin.kind == "human"` (19 typed, 1 slash command), plus 1 message typed mid-turn, plus 16 `AskUserQuestion` answers. 104 is the count of all non-meta user strings, which includes 77 task notifications, 4 compaction summaries and 2 synthetic "usage limit reset" prompts. | `human.cjs` on the main log [VERIFIED] |
| 8 compactions | 4 `system/compact_boundary` entries on the main log (each followed by one `isCompactSummary` user entry, hence 8 lines). 2 more inside executor subagents. | `sample.cjs`, `lat.cjs` [VERIFIED] |
| 30,595 lines, ends 2026-12-06T17:59Z, 205 subagent files | 30,922 lines and 209 subagent logs at the end of this research. The session answered a pending question at 2026-12-07T03:14Z and is working again. | `wc -l`, `ls` [VERIFIED] |
| 449 commits | 453 after the merge-base `c012a6c`, the last one at 2026-12-07 04:18 +0100. Local `dev` is stale, so `dev..branch` counts one extra commit; use `c012a6c..feature/07-camp-economy-and-development`. | `git log` [VERIFIED] |
| a53ca512 "looks like a fork" | Confirmed: a side question ("btw: what is this error...") forked at 2026-12-03T12:51Z, 4 minutes long. | `dedupe.cjs`, its `custom-title.json` [VERIFIED] |

## Findings

All field names below were read from the files with the scripts named in "Prototype scripts". Paths: `MAIN` = `C:/Users/User/.claude/projects/D--Work-Games-KingdomZombies/6bd47f52-555c-4a35-85da-a74a6c807a71.jsonl`; `SUB` = the sibling folder `6bd47f52-555c-4a35-85da-a74a6c807a71/subagents/`.

### 1. Log schema

Only `user`, `assistant` and `system` entries (and `attachment`) carry `uuid`, `parentUuid` and `timestamp`. Of MAIN's ~30,900 lines only 4,922 have a `uuid`; the rest are bookkeeping (`data-flow-records` 18,519, `queue-operation`, `api-request`, `custom-title`, `pr-link` and others) and can be skipped, except the ones named here. [VERIFIED: `schema.cjs`, `dedupe.cjs`]

| Need | Field |
| --- | --- |
| Time | `timestamp`, ISO UTC with `Z`. Local time is Europe/Paris, UTC+1; git commit times are `+0100`. |
| Thread | `uuid`, `parentUuid`; `promptId` groups everything under one prompt. |
| Model | `message.model` (`claude-opus-5-5` on every real turn; `<synthetic>` on 4 API-error entries), `requestedModel`. |
| Effort | `effort` and `perTurnEffort` on each `assistant` entry. Also `api-request.params.output_config.effort`, with `thinking: {"type":"adaptive"}`. |
| Tokens | `message.usage.input_tokens`, `output_tokens`, `cache_read_input_tokens`, `cache_creation_input_tokens`, `output_tokens_details.thinking_tokens`, `cache_creation.ephemeral_1h_input_tokens` / `ephemeral_5m_input_tokens`. |
| Tool call | `assistant.message.content[]` blocks of `type: "tool_use"` (`id`, `name`, `input`). |
| Tool result | `user.message.content[]` blocks of `type: "tool_result"` (`tool_use_id`, `is_error`), plus `toolUseResult` and `permissionDecision` (`decision`, `source`, `reasonType`) on the entry. |
| Subagent | In SUB files every entry has `isSidechain: true` and `agentId`. MAIN has no sidechain entries. |
| Compaction | `type: "system", subtype: "compact_boundary"` with `compactMetadata.trigger`, `preTokens`, `postTokens`; then a `user` entry with `isCompactSummary: true`. |
| API limit | `assistant` entry with `isApiErrorMessage: true`, `apiErrorStatus` 429, `quotaLimits.rateLimitType` (`five_hour` or `seven_day`), `quotaLimits.resetsAt`. Also a `user` entry with `usageLimitNote: "wrap_up"` (limit reached, the turn is told to stop) and later `usageLimitNote: "release"`. |
| Running totals | `type: "cost-state"`: `totalCostUSD`, `totalAPIDuration`, `totalToolDuration`, `totalDuration`, `modelUsage`. Written when the app closes; cumulative for the session, subagents included. Two exist: about 2026-12-03T04:32Z and 2026-12-05T01:07Z. |

**Telling a real creator message from injected text.** A typed message is a `user` entry with `origin.kind == "human"` (it also has `turnOrigin: "human"` and `clientPlatform: "desktop_app"`). A message typed while the model was busy appears instead as `attachment.type == "queued_command"` with `attachment.origin.kind == "human"` (one case, 2026-12-03T18:45Z). Answers to questions are in `toolUseResult.answers` of the `AskUserQuestion` result. Everything else is injected: `origin.kind == "peer"` (a subagent's hand-back; `origin.from` is the agent ID, `origin.name` the agent type), `origin.kind == "task-notification"`, `turnOrigin == "host_synthetic"` (the app's own "usage limit reset, continue" prompt, 2 cases), `isMeta: true`, `isCompactSummary: true`, and hook output (`attachment.type` starting `hook_`, and `system/stop_hook_summary`). [VERIFIED: `human.cjs`, `sample.cjs`]

### 2. Effort level: recorded, and it was not "medium" for the work

| Who | Effort observed | Evidence |
| --- | --- | --- |
| Orchestrator (main session) | `max` for the first 111 assistant lines (2026-11-30T17:53:45Z to 18:26:55Z, while the `gsd-autonomous` skill loaded), then `medium` for the rest | `effort` per line in MAIN [VERIFIED] |
| gsd-executor (95 runs), gsd-code-reviewer (55), gsd-verifier, gsd-phase-researcher, gsd-ui-researcher | `high` | `effort` per line in SUB [VERIFIED] |
| gsd-planner (38), gsd-debugger (3) | `xhigh` | same |
| gsd-plan-checker (4), gsd-pattern-mapper, gsd-ui-checker, gsd-ui-auditor | `low` | same |
| general-purpose (4) | `max` for the three spawned during the `max` window, `medium` for the one spawned later | same; shows that only general-purpose agents inherit the session effort |

The cause is the agent files, not the session setting. `.claude/agents/gsd-executor.md:12` reads `effort: high`, `.claude/agents/gsd-planner.md:12` reads `effort: xhigh`, `.claude/agents/gsd-code-reviewer.md:8` reads `effort: high` [VERIFIED: Read this session]. `.claude/gsd-core/references/model-profiles.md:236-238` states: "Claude Code's Agent tool has no per-spawn effort parameter, so per-agent frontmatter is the only channel. An effort config change has no effect until `gsd_run effort sync --apply` re-syncs the agent files." [VERIFIED: Read this session]. The other agents' `effort:` lines were seen by `grep -n` only [ASSUMED until Read]; the per-line log values above do not depend on them.

No settings file sets effort: no match in `.claude/settings.json`, `.claude/settings.local.json`, `C:/Users/User/.claude/settings.json` or `.planning/config.json` [VERIFIED: grep]. `.planning/config.json` has `"model_profile": "inherit"`, which governs the model only. The medium setting was therefore chosen in the desktop app.

Consequence for the report: it must answer the creator's question in two parts. "Is medium enough for the orchestrator?" is judged on orchestrator decisions (stops, dispatch order, loop control). "Is Opus 5.5 good enough for the work?" is judged on `high` and `xhigh` output, because that is what wrote the plans and code. The orchestrator produced 0.42M of 17.93M output tokens (2.3%) up to 2026-12-05T01:07Z [VERIFIED: `tokcheck.cjs`].

### 3. Subagent attribution

The join is exact: 207 of 207 `Agent` calls in MAIN matched a SUB file, with agent type and agent ID agreeing on every one [VERIFIED: join check]. The session used the `Agent` tool only (no `Task`). Every launch returned at once (`toolUseResult.isAsync: true`), so the call and its result say nothing about how long the agent ran. No subagent spawned another (`spawnDepth` 1 on all).

- **Key:** `Agent` `tool_use.id` in MAIN equals `toolUseId` in `SUB/agent-<agentId>.meta.json`. The same call's result has `toolUseResult.agentId`, which is the file name and the `agentId` on every entry in that file.
- **Type:** `meta.json` `agentType`, equal to the call's `input.subagent_type`. Counts: gsd-executor 95, gsd-code-reviewer 55, gsd-planner 38, gsd-plan-checker 4, general-purpose 4, gsd-debugger 3, gsd-ui-researcher 2, gsd-ui-checker 2, and one each of gsd-phase-researcher, gsd-pattern-mapper, gsd-verifier, gsd-ui-auditor.
- **Plan number:** 167 of 207 calls carry `07-NN` in `input.description` or the prompt. The first executor of each plan also carries the tag `[gsd:dispatch phase="07" plan="07-NN"]` in its prompt (32 files). The 40 calls without a plan number are stage-level and map by description and time: UI spec agents, research, pattern map, outline, plan check and revision, the seven "Review lane X (round 1)" reviewers (plan 07-29), the "Repair-N review" reviewers and other agents between 2026-12-02T18:29Z and 2026-12-06T17:59Z (plan 07-31), verification and UI review.
- **Stage:** from agent type plus description. Descriptions are regular: "Plan 07-NN (chunked k/31)", "Execute plan 07-NN of phase 7", "07-29 review round N lane R", "Review 07-31 repair round N", "Repair-N review of ...", "Repair round N fixes", "Run 07-31 reruns after round N".
- **Completion:** a `user` entry in MAIN with `origin.kind == "peer"` and `origin.from == agentId`. An agent that was sent a follow-up (`SendMessage`, 25 calls) continues in the same file, so one file can hold several work periods.
- **Unfinished:** `meta.json` lacks `finished: true` for 4 agents (two planners stopped by the creator's "pause", one planner cut by the usage-limit stop of 2026-12-01T05:53Z, one executor still running).

### 4. Duplicates

| File set | Relation to MAIN | Rule |
| --- | --- | --- |
| Copy in `D--GitWorktrees-KingdomZombies-kz-07-camp-economy-and-development/` (18,934 lines) | Every one of its 3,120 `uuid` entries is in MAIN, byte-identical in length. Zero unique entries. It stops at 2026-12-03T04:32Z, when the app closed. | Ignore it entirely. |
| Its `subagents/` (113 logs) | All 113 exist in MAIN's folder with the same size. | Ignore it. |
| `a53ca512-...jsonl` (19,542 lines) | 3,145 entries shared with MAIN. 48 entries are its own (`sessionId` `a53ca512-...`), 2026-12-03T12:51Z to 12:55Z: a side question. | Ignore it. State in the method note that a 4-minute side fork exists and is excluded. |
| Its `subagents/` (114 logs) | All 114 exist in MAIN's folder; 113 same size, 1 shorter. | Ignore it. |

Dedupe rule: read MAIN and MAIN's `subagents/` only. Nothing else is needed. [VERIFIED: `dedupe.cjs` and the folder comparison]

### 5. Time accounting

**Method (checked: the classes sum to the span exactly, with no double counting).** Sort the `user` and `assistant` entries of one log by `timestamp`. Give each gap between consecutive entries to a class decided by the *later* entry:

| Later entry | Class |
| --- | --- |
| `assistant` | Model working (API latency, thinking, streaming) |
| `user` with `tool_result` | Tool running in the foreground. In MAIN: `AskUserQuestion` result = waiting on creator; `permissionDecision.source` starting `user_` = permission prompt |
| `user` string, `origin.kind == "task-notification"` (in SUB it also has `isMeta: true`) | Waiting on a background command, almost always a test run |
| `user` string, `origin.kind == "peer"` (MAIN only) | Waiting on a subagent |
| `user` string, `origin.kind == "human"` | Waiting on the creator, but only if no subagent or background command was active in the gap (check against the subagent intervals) |
| `user` string, `turnOrigin == "host_synthetic"`, or the gap after an `isApiErrorMessage` entry | Usage limit |

Apply it to MAIN for the wall-clock split, then to each SUB file for what happened inside "waiting on a subagent". Report wall time from MAIN and from the *union* of subagent intervals; report agent-hours from the *sum*. Subagents overlapped little: one at a time for 81.1 h of an 86.6 h union, 2 to 7 at once for about 5 h (planning waves and review lanes) [VERIFIED: `subpart.cjs`].

**Pitfalls, each seen in these files:**

- **Batched tool calls.** One assistant message can queue dozens of `tool_use` blocks that then run one after another (seen: about 20 polling calls of 166 s each in one message). `result.timestamp - tool_use.timestamp` then counts the same minutes many times: summed that way, Bash shows 65.9 h against 23.3 h by the gap method. Use the gap method. [VERIFIED: `lat.cjs` against `subpart.cjs`]
- **Background test runs.** Long runs are `Bash` calls with `input.run_in_background: true`; the agent stops and is woken by a notification. Join the two by the notification's `<tool-use-id>`, which equals the launching `tool_use.id`. Do not pair them by order. The full runs appear as commands containing `launch.sh run-N <minutes> --phase-end`, focused reruns as `--failed <report>` or `--case`.
- **App closed.** The app was closed from 2026-12-03T04:32Z to 12:03Z and from 2026-12-05T01:07Z to 06:23Z (a `cost-state` line marks each exit). Nothing can run then; count those gaps as waiting on the creator, not as model slowness.
- **Overnight gaps.** Six gaps of 4 to 9 hours end at a creator message or answer between 07:00 and 13:00 local. Print the last assistant text before every creator wait over 20 minutes (there are about 21) and label the stop reason by hand: question, usage limit, disk full, checkpoint, done.
- **Entries out of file order.** A compaction summary is stamped before the boundary that precedes it in the file ("summary written while you were away"). Always sort by `timestamp`.
- **Creator typing while agents run.** Some creator messages and question answers arrive while a subagent is still working ("pause", "Why full re run started..."). Those gaps are not blocked time.
- **Time zone.** Logs are UTC; commits, SUMMARY "local" times and the creator's day are UTC+1.
- **Resumed agents.** A file's first-to-last span can include idle time before a `SendMessage` follow-up. Use the gap classes, not the span.

### 6. Stage and plan boundaries

There is one slash command in the whole log, so use these instead:

| Boundary | Source |
| --- | --- |
| Stage start and end | First and last `Agent` call of the stage's agent types (see the window table in "Anchors") |
| Plan planning | The `gsd-planner` run named "Plan 07-NN ..." and commit `docs(07): plan 07-NN (chunked)` |
| Plan execution | Executor runs attributed in Finding 3; commits whose subject matches `^\w+\(07-NN\)`; `plan_head_before` and `plan_head_after` in the SUMMARY front matter |
| Review rounds | `gsd-code-reviewer` runs; `rounds: 47`, `repair_rounds: 42` in the 07-REVIEW.md front matter |
| Runs | `## Run N:` headings in 07-RENDERED-EVIDENCE.md (13 runs; 1, 8, 10 and 13 are full runs) and the `launch.sh run-N` commands |

Commits per scope [VERIFIED: `git log c012a6c..branch`]: 4 to 8 for each of 07-01 to 07-26, 07-28, 07-30 and 07-32; 07-27 has 25, 07-29 has 50, 07-31 has 165; 47 use the bare scope `07`. By type: docs 194, feat 101, fix 85, test 39, chore 28. Fix commits: 45 in 07-31, 33 in 07-29, 4 in 07-27. No commit message contains "revert".

**What the SUMMARY files already hold.** All 32 exist. Front matter has `duration`, `completed`, `actuals` (`tokens`, `tasks`, `commits`), `plan_head_before`, `plan_head_after`; the body has "Deviations from Plan" with "Auto-fixed Issues". STATE.md on the branch has a per-plan duration table. Reuse the durations as a cross-check and the deviation lists as the rework inventory. Do not reuse `actuals.tokens`: 07-05 reports 29,700 while its executor log shows 136k output tokens. 07-31-SUMMARY.md (1,028 lines) is a round-by-round ledger of the repair loop, and its `duration` reads "about 3 days 21 hours (wall clock, including 13 runs and 30 repair rounds)". These records were written by the model being judged: use them to locate events, and take every count from the logs or git.

Reading branch files from the main checkout under Git Bash needs `MSYS_NO_PATHCONV=1 git show "feature/07-camp-economy-and-development:<path>"`; without it the `rev:path` argument is mangled and git fails.

### 7. Rework and waste signals

| Signal | How to count | First count |
| --- | --- | --- |
| Review rounds | `gsd-code-reviewer` agents by description; 07-REVIEW.md front matter | 55 reviewer runs; 5 rounds in 07-29, 42 repair rounds in 07-31 |
| Review rounds that found nothing above "info" | Headings `^### (repair)?<round><lane>-(CR\|WR\|IN)-NN` in 07-REVIEW.md, grouped by round. Confirm the ID format at 07-REVIEW.md line 307 first | Of 42 repair rounds: 9 clean, 15 info-only; 83 findings in total (3 CR, 23 WR, 57 IN) |
| Repair iterations | Executor descriptions "repair round N", "Repair round N fixes" | 30 repair rounds |
| Test runs | `launch.sh run-N` and `check.cjs --phase-end` / `--failed` commands | 13 runs; full runs take about 5.5 h each (Runs 8, 10 and 13 measured at 329, 330 and about 332 minutes) |
| Extra executors per plan | Executor runs per plan beyond the first | 95 runs for 32 plans; about 50 belong to 07-31 |
| Plan-check revision rounds | `gsd-plan-checker` and "Revise Phase 7 plans" agents | 3 checkers, 1 revision, 1 re-check |
| UI-spec revision rounds | `gsd-ui-checker` runs | 2 (one revision) |
| Failed tool calls | `tool_result.is_error == true` | 858 of 21,725 in subagents (830 are Bash), 9 in MAIN |
| Denials | `permissionDecision.decision == "reject"` | 9 in subagents (7 classifier, 2 hook) |
| Permission prompts | `permissionDecision.source` starting `user_temporary` | 17 in MAIN, 0.3 h in total; none in subagents |
| Same command again | Identical `Bash` `input.command` within one agent | 541 extra runs of 259 commands |
| Same file read again | Same `Read` `input.file_path` within one agent | 432 extra reads over 1,085 files |
| Polling | Commands matching `wait.cjs`, `sleep`, `Start-Sleep` | 254 |
| Compactions | `compact_boundary` | 4 in MAIN (`preTokens` 803,594, then 221,696, 244,125, 203,385), 2 in subagents |
| Usage limits | `isApiErrorMessage` with `quotaLimits`; `usageLimitNote` | 4 events in MAIN: `five_hour` at 2026-12-01T00:49Z and 2026-12-02T17:03Z, `seven_day` at 2026-12-02T12:23Z, and a `wrap_up` stop at 2026-12-01T05:53Z released at 10:00Z. One API-error line inside an executor (started 2026-12-02T11:37Z) |
| Failing hooks | `attachment.type == "hook_non_blocking_error"`; sum `attachment.durationMs` | 1,702 in MAIN and about 71,900 in subagents; exit 127 in every sampled case, with stderr `/usr/bin/bash: line 1: : command not found`, which means the hook command's node lookup returned an empty string. Those hook commands did not run during Phase 7. Almost none are rendered to the model (5 of 4,210 sampled), so the cost is time (about 90 ms each), not tokens |
| Undo commands | `git revert`, `git reset --hard`, `git checkout --`, `git restore` in Bash | 36 commands; read them before calling any of them rework |
| Record-keeping load | docs commits; size of the phase records | 194 docs commits; 07-REVIEW.md 8,563 lines, 07-RENDERED-EVIDENCE.md 2,180 lines |

[VERIFIED for every count: `lat.cjs`, `runs.cjs`, `tools.cjs`, `subagg.cjs`, `git log`, grep on 07-REVIEW.md. All counts were taken without a cutoff and must be recomputed.]

### 8. Rules that add mandatory steps

Read from the Phase 7 branch, which is what the session saw.

| Source | Step it forces |
| --- | --- |
| `docs/workflow/local-testing.md` step 1 | Implement the whole phase before any game window; no rendered gates between plans |
| `docs/workflow/local-testing.md` step 2 and `code-review.md` | Review the complete phase code and fix findings before rendered testing |
| `docs/workflow/local-testing.md` steps 5-6 | Collect failures, fix them in batches, rerun failed and newly affected cases |
| `docs/workflow/local-testing.md` step 7 | After focused repairs pass, rerun the **entire selected set**; if it finds a problem, repeat the cycle and the full run. This is the rule behind the repeated 5.5-hour runs, and it answers the creator's own question of 2026-12-06 ("Why full re run started...") |
| `docs/workflow/shared-game-tests.md` phase-end step 4 | The final full run must be on a "repaired, reviewed commit", so a repair batch needs a review before the full run |
| `docs/workflow/cleanup.md` "During a task" | Check free space before every heavy step; minimum 20 GiB on the checkout drive and 10 GiB on C:; delete superseded run payloads after each repair iteration. Two overnight stops were disk-space stops |
| `docs/workflow/ai-collaboration.md` | Phase branch and draft PR; a "How to reproduce" section; interactive questions through the question control |
| `docs/workflow/verification.md` | Keep every attempt's report and outcome in the phase record |
| `.planning/config.json` `workflow.*` | `research`, `plan_check`, `verifier`, `code_review`, `ui_phase`, `pattern_mapper`, `nyquist_validation`, `security_enforcement`: all `true`, each adds a stage or a section. `code_review_depth` is `"standard"` |
| `.planning/config.json` `workflow.use_worktrees: false` | Forces one executor at a time. `.claude/gsd-core/workflows/execute-phase.md:151`: "When `USE_WORKTREES` is `false`, `ISOLATION` is forced to `none`: executors run sequentially on the main working tree." `parallelization: true` has no effect on execution while this is false [VERIFIED: Read this session] |
| Creator's standing preference (memory) | Every plan and heavy step runs in a fresh subagent |

**Steps the model added on top of the rules.** These came from plans the planner wrote, so they are the model's choice, not the project's:

- 07-29-PLAN.md line 35: "every finding of any severity ends Fixed ... or Not a defect ... No disposition is waived by this plan." This turns a wording note into a fix plus another review round.
- 07-29-PLAN.md line 37 caps its own review at five rounds. 07-31-PLAN.md step 6 says "Fix the findings, rebind (Step 5) and return the checkpoint again until the round is clean" and sets no cap; it also asks for reviews "at deep depth" although the config says `standard`.
- 07-29-PLAN.md line 32 and 07-31-PLAN.md step 6 require each reviewer's output to be copied verbatim into 07-REVIEW.md.

**A rule that was missing.** `docs/workflow/unattended-decisions.md` did not exist on the Phase 7 branch. It was written on 2026-12-05 23:32 +0100 on `feature/261205-vad-unattended-decisions` and is not merged into `origin/dev`. The 16 questions and the overnight waits in Phase 7 therefore broke no rule. The report should read that file before proposing an autonomy rule, and estimate what it would have saved rather than write a second one.

## Method for the plan

1. **Fix the window.** Start: 2026-11-30T17:53:36Z. Recommended end: 2026-12-06T18:10:50Z, when verification had passed and the UI review was dispatched. Later entries (a 9-hour wait on a question, then closing work on 2026-12-07) go in one footnote. Record the line count and size of MAIN and the number of SUB files at analysis time.
2. **Extract once.** One Node script streams MAIN and the SUB logs with `readline` (about 510 MB, under two minutes per pass) and writes one compact JSON per log: for each `user` or `assistant` entry its timestamp, class (Finding 5), `message.id`, usage, effort, tool names, `is_error`, and for `Agent` and background `Bash` calls the join keys. Every later step reads the extract, never the raw logs. This also satisfies "work from a snapshot" without copying 510 MB onto a disk with 27 GB free.
3. **Tokens.** Sum `message.usage` once per `message.id`. Cross-check the total against the `cost-state` line at 2026-12-05T01:07Z.
4. **Attribute.** Tag each agent with stage and plan (Finding 3). Build the stage table and the plan table from the same tagged list so the two tables add up to the same totals.
5. **Rework.** Count the signals of Finding 7 per stage and per plan.
6. **Stops.** List every creator wait over 20 minutes with its length, local time, the overlap check and a hand-written reason.
7. **Score.** Write the scoring scale in the report before the tables, with the metric behind each criterion, then fill the scores.
8. **Propose rules**, each with file or setting, paste-ready text and the hours it would have saved, computed from the tables.
9. **Clean up.** Delete `.local/temp/261206-qdh/` at task end.

### Suggested metric behind each criterion

These are proposals; the thresholds for each score are the planner's to set. [ASSUMED]

| Criterion | Metric |
| --- | --- |
| Speed | Active hours (model + tool + background) and wall hours for the row, against the median of the 29 ordinary feature plans |
| Rework | Extra executor runs, review rounds, fix commits, failed runs |
| Waste | Info-only and clean review rounds, repeated commands and reads, polling calls, output tokens per commit |
| Autonomy | Stops for the creator and blocked hours with nothing running, split into stops only the creator could resolve and stops a rule could have avoided |
| Model score | Run 1 result (155 of 196 passed), origin of each numbered failure (game bug, test-script bug, environment, engine defect), critical findings introduced by repairs (3), plan-check and review findings per file, orchestrator decisions at each stop |

## Anchors (first numbers, no cutoff applied; recompute before use)

| Quantity | Value | Source |
| --- | --- | --- |
| Main timeline to 2026-12-07T03:14Z | 153.4 h. Waiting on subagents 60.3, on a typed creator message 39.0, on question answers 27.4, on background commands 18.1, usage-limit resume 3.3, orchestrator model time 1.2, permission prompts 0.3. The two creator figures still include gaps where an agent was running and the 9-hour wait after the phase closed | `mainpart.cjs` |
| Subagents | Sum of spans 99.0 h; union 86.6 h. Inside them: model 44.7 h, foreground tools 23.3 h, background-command waits 30.8 h | `subpart.cjs` |
| By agent type (span hours, output tokens) | executor 73.6 h, 9.23M; planner 15.0 h, 5.89M; code-reviewer 6.6 h, 2.11M; general-purpose 1.4 h, 0.54M; debugger 1.3 h, 0.28M | `subagg.cjs` |
| Tokens to 2026-12-05T01:07Z | output 17.93M (8.51M thinking), cache read 4.09B, cache creation 71.2M, uncached input 36k | `tokcheck.cjs` |
| `cost-state` at the same moment | output 17.99M, cache read 4.14B, cache creation 71.28M, thinking 8.51M, `totalCostUSD` 1,566.20 | MAIN line 27,634 |
| Stage windows (UTC) | Drift audit of the old plans and UI spec 11-30 17:53 to 19:20; research and pattern map 19:20 to 19:55; planning 19:55 to 12-01 05:45; plan check and revision 05:45 to 10:19; execution of 07-01 to 07-28 and 07-32 10:19 to 12-02 13:04; code review (07-29) 13:04 to 18:12; 07-30 18:12 to 18:29; 07-31 18:29 to 12-06 17:59; verification and UI review 17:59 to 18:10 | agent list |

The deduplicated token sums match `cost-state` within 1% (output -0.3%, cache creation -0.1%, cache read -1.0%), which validates the token method [VERIFIED].

Two stages are not in the CONTEXT list and the log shows them: a drift audit of the 18 November plans by three general-purpose agents before replanning, and an environment repin (Python and PowerShell tools, 2026-12-02 18:58Z to 23:10Z) inside 07-31. Name both in the stage table.

## Reuse instead of re-deriving

| Need | Use | Why |
| --- | --- | --- |
| Total cost and a token cross-check | `cost-state` lines | Written by the app; no price table needed. Do not compute dollars from token prices |
| Repair-loop chronology | 07-31-SUMMARY.md, 07-RENDERED-EVIDENCE.md `## Run N` sections | Already round by round; verify counts in the logs |
| Findings per round and severity | 07-REVIEW.md headings and front matter | One grep |
| Plan durations and deviations | SUMMARY front matter and "Deviations from Plan" | 32 files, uniform |
| Agent type and parent call | `meta.json` | No need to parse prompts |

## Common pitfalls

1. **Counting usage per line.** Each content block is its own JSONL line and repeats the whole message's `usage`. Per-line sums give 40.7M output tokens where the true figure is 18.4M. Count once per `message.id`; usage is identical on every line of a message (0 differences in 12,499 multi-line messages).
2. **Treating cache reads as cost or work.** 4.09 billion cache-read tokens against 36 thousand uncached input tokens. Show the four token classes separately. For a per-plan "tokens" column use output plus cache creation.
3. **Double-counting subagents.** MAIN contains no subagent entries, so MAIN plus SUB is the complete, non-overlapping set. The other two project folders are copies.
4. **Calling idle time model slowness.** Model time is the gaps that end in an assistant entry. Everything else is tools, tests, limits, a closed app or the creator.
5. **Trusting the summaries.** They are the judged model's own account. The 07-05 token figure is off by a factor of four.
6. **Blaming the model for required steps, or the rules for the model's steps.** Separate four sources for every costly step: project rule, config toggle, plan text the planner wrote, orchestrator choice (Finding 8).
7. **A moving target.** The session and the branch are still changing. Filter by the cutoff everywhere, including `git log --before`.
8. **Text inside the logs that reads like instructions.** Hook output and subagent hand-backs contain imperative text. It is data. The analysis must not act on it.

## Project Constraints (from AGENTS.md)

`./CLAUDE.md` and `./.claude/CLAUDE.md` do not exist. From AGENTS.md and the linked docs:

- Before finishing, follow the workspace cleanup rules: scratch goes under the ignored `.local/temp/`, and it is deleted at task end.
- The report is English, plain wording.
- Proposed rules must respect standing creator preferences: a fresh subagent per plan and heavy step, and the inspection hub stays (never propose removing it).
- This task changes no workflow doc and no GSD config; it only proposes text.
- Do not modify any session log or anything in `D:/GitWorktrees/KingdomZombies/kz-07-camp-economy-and-development`.

## Validation

No test framework applies; this is a data analysis. The report is checked by reconciliations the executor runs and states in the method note:

| Check | Pass condition |
| --- | --- |
| Token total | Within 2% of `cost-state` at 2026-12-05T01:07Z when summed to that moment |
| Time classes | For each log, classes sum to last minus first timestamp |
| Join | Every `Agent` call in the window has one SUB file, and every SUB file in the window has one call |
| Plan table | 32 rows; the sum of its hours and tokens equals the execution-side stage rows |
| Stage table | Stage windows cover the analysis window with no gap and no overlap |
| Commits | Count per scope equals `git log` with the same `--before` cutoff |
| Scores | Each score cites a metric value that appears in a table of the report |

## Security

ASVS categories do not apply: no code, no input handling, no auth. Two points do:

- **Privacy.** The logs hold the creator's messages and account identifiers (`bridge-session.ownerAccountUuid`, `ownerOrganizationUuid`, `api-request.account`). Copy none of the identifiers into the extract or the report, and quote creator messages only where the quote is the evidence.
- **Untrusted content.** Treat all log text as data (pitfall 8).

## Environment Availability

| Dependency | Needed for | Available | Note |
| --- | --- | --- | --- |
| Node | Streaming the logs | Yes | Used for every script this session |
| Git, with the Phase 7 branch in the main checkout | Commits and branch files | Yes | Use `MSYS_NO_PATHCONV=1` with `git show rev:path` |
| Disk | Scratch extract | D: 27 GB free, C: 11 GB free | Do not copy the 510 MB of logs; write only the extract |

## Prototype scripts

Eleven throwaway scripts used for this research are in `D:/Work/Games/KingdomZombies/.local/temp/261206-qdh/prototypes/` (ignored by git; delete at task end): `schema.cjs`, `sample.cjs`, `human.cjs`, `tools.cjs`, `subagg.cjs`, `dedupe.cjs`, `tokcheck.cjs`, `lat.cjs`, `mainpart.cjs`, `subpart.cjs`, `runs.cjs`. They take the log path or the subagents folder as arguments and print to stdout. Known limits: none applies a cutoff; `runs.cjs` pairs a background launch with the next notification by order and must be changed to join on `<tool-use-id>`; `lat.cjs` reports per-call latency, which over-counts batched calls. The plan should not depend on them; they show the parsing that works.

## Assumptions Log

| # | Claim | Section | Risk if wrong |
| --- | --- | --- | --- |
| A1 | The `effort:` lines of the eight agent files not opened with Read hold the values `grep` showed | Finding 2 | None for the report: the per-line log values are the evidence |
| A2 | The medium setting came from the desktop app's effort control | Finding 2 | Wording only; no file records where it was set |
| A3 | The finding-ID heading pattern used to count findings per round matches every finding in 07-REVIEW.md | Finding 7 | Info-only and clean round counts shift; confirm against the format note near line 307 |
| A4 | The recommended end of the window (2026-12-06T18:10:50Z) is what the creator means by "phase 7 finished" | Method | Totals move by the 12-07 closing work if the creator counts it |
| A5 | The suggested metric per scoring criterion fits the creator's intent | Method | Scores need rework if the creator wants other measures |
| A6 | `cost-state.totalCostUSD` is an API-price equivalent, not money billed, since the session ran on a subscription with usage limits | Anchors | The report must label the figure accordingly |

## Open Questions (RESOLVED)

1. **Where does the phase end?** Verification passed at 2026-12-06T18:06Z, but a question stayed open for 9 hours and closing work ran on 2026-12-07. Recommendation: use A4 and footnote the rest. RESOLVED: CONTEXT "Claude's Discretion" fixes the window end at 2026-12-06T18:10:50Z; the plan applies it everywhere and puts the later wait and closing work in one footnote of section 1.
2. **Why did work continue 15 minutes after a weekly limit message on 2026-12-02T12:23Z** that named a reset on 6 December? The log shows the error and the creator's "Try again", not the cause. Recommendation: report the four limit events and their measured waits (2.8 h, 4.1 h overnight after the `wrap_up` stop, 0.25 h, 0.5 h) and leave the cause unexplained. RESOLVED: the plan reports the limit events and their measured waits and lists the cause as left open in the limits of section 8 (Task 3 Step F).
3. **How many of the numbered failures (F1 to F61) were game bugs and how many test-script bugs?** This is the strongest evidence for the model score, and it is only in the model's own records. Recommendation: take the classification from 07-RENDERED-EVIDENCE.md, spot-check five against the fix commits' diffs, and say so. RESOLVED: the plan takes the classification from the record, spot-checks five failures against their fix commits (Task 1 Step F) and states the agreement count in the method note (Task 3 Step A).

## Sources

### Primary (HIGH confidence)
- The main session log and its `subagents/` folder, read with the prototype scripts (schema, joins, effort, tokens, time classes, counts).
- `git log` and `git show` on `feature/07-camp-economy-and-development` (commits, plans, summaries, review and evidence records, workflow docs).
- Files opened with Read: `.planning/config.json:23-55`, `.claude/agents/gsd-executor.md:1-13`, `.claude/agents/gsd-planner.md:1-13`, `.claude/agents/gsd-code-reviewer.md:1-10`, `.claude/gsd-core/references/model-profiles.md:222-243`, `.claude/gsd-core/workflows/execute-phase.md:149-152`.

### Not used
- No web or library documentation: the task has no external technology question. The research-plan seam, the package legitimacy gate and the knowledge graph were skipped for that reason.

## Metadata

**Confidence breakdown:**
- Schema, joins, dedupe: HIGH, each confirmed on all 207 agents or all `uuid` entries.
- Token method: HIGH, reconciled to `cost-state` within 1%.
- Time method: HIGH for the mechanics; MEDIUM for the first totals, which lack the cutoff and the overlap check.
- Rule attribution: HIGH for the quoted lines; the judgement of which steps were avoidable belongs to the report.

**Research date:** 2026-12-07
**Valid until:** The schema findings hold while the app version stays near 2.1.330-2.1.335. The counts are stale already, because the session is still running; recompute with the cutoff.
