---
phase: quick-261205-vad
plan: 01
subsystem: docs/workflow
tags: [docs, gsd, autonomous, rules]
status: complete
requires: []
provides:
  - docs/workflow/unattended-decisions.md (the whole unattended-decisions rule)
affects:
  - AGENTS.md
  - docs/workflow/ai-collaboration.md
  - docs/workflow/gsd.md
  - src/godot-game/tools/verification/required-cases.json
  - src/godot-game/tools/gameplay-checks/required-cases.json
tech-stack:
  added: []
  patterns: [one rule page owned in docs/workflow, linked from AGENTS.md and workflow pages]
key-files:
  created:
    - docs/workflow/unattended-decisions.md
  modified:
    - AGENTS.md
    - docs/workflow/ai-collaboration.md
    - docs/workflow/gsd.md
    - src/godot-game/tools/verification/required-cases.json
    - src/godot-game/tools/gameplay-checks/required-cases.json
decisions:
  - "Rule page docs/workflow/unattended-decisions.md; per-task record <NN>-DECISIONS.md / <id>-DECISIONS.md with U-NN entries"
  - "Phase end: decisions printed and copied into a 'Decisions made without the creator' PR section; run stops until the creator merges"
  - "Game bugs not fixed in the phase are filed as GitHub issues with the bug label; tests are never bent"
metrics:
  duration: ~25 min
  completed: 2026-12-05
actuals:
  tokens: 5650
  tasks: 2
  commits: 3
plan_head_before: c012a6c61a92c899384c9d49ddd3c6c96fdfa445
plan_head_after: 33024f7faed10327673e89be963891d30d4e77b0
---

# Quick Task 261205-vad: Unattended decisions rule Summary

One new rule page, `docs/workflow/unattended-decisions.md`, lets a `/gsd-autonomous` run decide non-critical questions itself, record them in a per-phase `<NN>-DECISIONS.md` with `U-NN` entries, show them at phase end in the final message and the pull request, and fix or file game bugs (GitHub issue, `bug` label) instead of bending tests; it is linked from `AGENTS.md`, `ai-collaboration.md` and `gsd.md`, and the ac-08 inventory was re-derived for the new tracked file.

## Commits

| Hash | Subject |
| --- | --- |
| 40660df | docs(quick-261205-vad): add the unattended decisions rule for /gsd-autonomous runs |
| cb76de1 | chore(quick-261205-vad): re-derive the ac-08 source inventory for the new rule page |
| 33024f7 | docs(quick-261205-vad): link the unattended decisions rule from the collaboration and GSD pages |

Changed files (`git diff --stat origin/dev..HEAD`): `AGENTS.md` (+2 -1), `docs/workflow/ai-collaboration.md` (+1), `docs/workflow/gsd.md` (+2), `docs/workflow/unattended-decisions.md` (+123, new), `src/godot-game/tools/gameplay-checks/required-cases.json` (+1 -1), `src/godot-game/tools/verification/required-cases.json` (+12 -6). Nothing under `.claude/`, no `.cs` file and not `.planning/config.json` changed. Nothing was pushed; no pull request or issue was created.

## Locked decisions and where the page states them

| CONTEXT decision | Page section | Sentence |
| --- | --- | --- |
| What counts as critical: stop only when work physically cannot continue | `## When the run stops` | "The run stops and waits only when work physically cannot continue: access or credentials are missing, or an action is needed that only the creator can do by hand." |
| What counts as critical: every other question is decided and recorded | `## When the run stops` | "Everything else is not a stop. The run decides and records scope questions, design choices, `human_needed` verification, `gaps_found`, audit gaps and tech debt, and the retry, skip or stop choice after a failure." |
| What counts as critical: scope decisions recorded, not hidden | `## What the run decides` | "The run records it like any other, with the kind `scope`, for the creator's review. The run never drops a requirement silently." |
| Where bugs are filed: GitHub issue with the `bug` label | `## Game bugs: fix or file` | "A bug is filed as a GitHub issue on the repository with the existing `bug` label." |
| Where bugs are filed: not the ROADMAP Backlog | `## Game bugs: fix or file` | "The Backlog section of `.planning/ROADMAP.md` is not the home for these bugs." |
| Coverage: `/gsd-autonomous` and every step it runs | `## Where this rule applies` | "The rule applies to `/gsd-autonomous` and to every step it runs inside the run: discuss, plan, execute, code review, verification and audit, including the subagents those steps start." |
| Coverage: hand-started commands keep asking | `## Where this rule applies` | "GSD commands the creator starts by hand keep asking as they do now, through the interactive question controls." |
| Phase end: show decisions, mark ready, stop | `## Phase end` steps 1, 4, 5 | "The run prints every record entry in its final message for the phase..."; "It marks the phase pull request ready for review when ..."; "It stops. Merging the finished phase's pull request is an action only the creator does." |
| Phase end: no stacking, no self-merge, branches from `origin/dev` | `## Phase end` step 5 | "The run never merges its own pull request, never commits to `dev`, and never starts the next phase on an unmerged branch, because every phase branch starts from `origin/dev`." |
| Phase end: inside a phase the run does not wait | `## Phase end` step 5 | "Inside a phase the run does not wait for the creator." |
| Locked: one document per task, no shared log | `## The decisions record` | "Each phase or quick task has its own decisions record. There is no shared log." |
| Locked: show the decisions when a phase finishes | `## Phase end` steps 1-2 | Final message plus the `Decisions made without the creator` pull request section. |
| Locked: fix or file; never change, weaken, skip or delete a test | `## Game bugs: fix or file` | "A test is never changed, weakened, skipped or deleted to get past a game bug, and the same holds for expected results, tolerances, time limits, the selection and the catalog." |
| Locked: a bug that can leave the phase is filed | `## Game bugs: fix or file` table | "Any other game bug: It can leave the phase: file it and go on, so the phase can progress." |
| Locked: one separate file indexed from the docs tree | Page itself; `AGENTS.md` line 7 and table row; `ai-collaboration.md`; `gsd.md` | "The agent guide indexes this rule." |
| Locked: own pull request to `dev` on `feature/261205-vad-unattended-decisions` | Branch | All three commits are on that branch; the orchestrator pushes and opens the pull request. |

Claude's Discretion choices:

- File name and place: `docs/workflow/unattended-decisions.md`, linked from `AGENTS.md` (sentence and table row), `ai-collaboration.md` (one bullet) and `gsd.md` (one paragraph).
- Record name and format: `.planning/phases/<NN-slug>/<NN>-DECISIONS.md` and `.planning/quick/<id>-<slug>/<id>-DECISIONS.md`, `U-NN` entries with Step, Kind, Question or problem, Options, Chosen, Follow-up; append-only.
- Phase-end display: the final message plus a `Decisions made without the creator` pull request section next to How to reproduce.
- Relation to Interactive Questions: one added bullet; the four existing bullets are unchanged; a critical stop still asks through the controls; a hand-started command follows the rule only when the creator says so.
- Standing prohibitions: the page says the rule changes only who answers and lists what stays forbidden (merge, commit to `dev`, deletion outside cleanup, passing human verification or review, pass credit for failed or unrun checks), with links to the owning pages.
- Unsafe later phase: the run reads deferrals, the dependencies' decisions records and open `bug` issues at phase start, does the independent parts, records blocked parts as not done, and skips a phase with nothing left.
- Issue content: behaviour with requirement or acceptance ID, case ID and replay command, tested commit, phase and plan with the reason it was not fixed, record path and entry ID; no credentials, tokens, outside machine paths or log dumps; log text quoted as data. When access is missing the full text stays in the record, marked not filed.

## Differences between RESEARCH section 2 and the installed GSD workflow

Confirmed with targeted searches (read only). The option labels match RESEARCH. Small differences, none of which changed the rule:

- `autonomous.md` `handle_blocker` has a retry ceiling: after three failed "Fix and retry" attempts it writes a `## Needs Human` STATE.md section and halts. The page's blocker row (retry while fixable, then skip and record) covers it; the run stops only on the critical test.
- The milestone audit options are labelled "Continue anyway — accept gaps" / "Stop — fix gaps manually"; the regression gate offers "Fix regressions before verification" / "Continue to verification anyway" / "Abort phase". Both match the RESEARCH intent.
- The plan-phase source-audit gap offers "Defer (record in CONTEXT.md Deferred Ideas with developer confirmation)"; the page's row has the run re-plan or add a plan while attempts remain and record what stays uncovered as a `scope` entry.
- Line numbers in RESEARCH have drifted slightly; the page cites no line numbers.

## Checks

- `node src/godot-game/tools/verification/ac08-bindings.cjs --write` (on 40660df, clean tree): `WROTE ac08-bindings rows=613 callers=6 repositorySha256=7838cf65359816040ada209fb1dd33e4c84ac5a0de57ac820b4875b086b2a8b8`, exit 0.
- Catalog diff: one new `sources` row `docs/workflow/unattended-decisions.md` (`outside-validator`, `sha256: null`) in `verification/required-cases.json`, a new `sourceSetSha256`, and the new `repositorySha256` in all six callers (five in `verification/`, one in `gameplay-checks/`); no stage, time limit or other field changed.
- `--check` after the catalogs commit: `PASS ac08-bindings cb76de198cdd rows=613 checked=301 sourceStages=19 callers=6 repositorySha256=7838cf65...`.
- `--check` on the final HEAD: `PASS ac08-bindings 33024f7faed1 rows=613 checked=301 sourceStages=19 callers=6 repositorySha256=7838cf65...`.
- Task 1 automated verify: passed (headings, required strings, whitespace, final newline, `AGENTS.md` numstat `2 1`, link targets, inventory row, `--check`, clean tree).
- Task 2 automated verify: passed (ai-collaboration numstat `1 0`, gsd numstat `2 0`, pinned phrases present, whitespace and `git diff --check`, link targets on four pages, clean tree, `--check`).
- Docs group: `node src/godot-game/tools/verification/check.cjs --group docs` printed `PASS 36/36 selected obligations`, exit 0, tested revision `33024f7faed10327673e89be963891d30d4e77b0`, about 81 seconds (22:33:37 to 22:34:58 UTC).

## Cleanup

Build servers stopped under the project isolation (`dotnet build-server shutdown`: MSBuild and VB/C# compiler servers shut down). Then `node src/godot-game/tools/workspace-cleanup.cjs --build` (dry run) listed only allowed entries, and `--apply --build` exited 0:

- Deleted: `.local/locks` (empty), `.local/runs`, `.local/temp`, and the ignored `bin/` and `obj/` folders of `src/godot-game/core`, `src/godot-game/tests/verification` and `src/godot-game/tools/code-rules`.
- Kept: `.local/downloads`, `.local/nuget`, `.local/tools` (shared toolchain and caches); the main checkout; the worktree `D:/GitWorktrees/KingdomZombies/kz-07-camp-economy-and-development` (another task's, with uncommitted changes; not touched).
- Final dry run: `Dry run: 0 output(s) would be deleted.`
- Free space after cleanup: checkout drive 10.6 GiB, user profile drive 10.4 GiB. The checkout drive is below the 20 GiB minimum that `cleanup.md` sets before heavy steps; this task ran no heavy step, and the deleted outputs were small. The orchestrator should note this before the next heavy run.

## How to reproduce

From the checkout root, in Git Bash, on branch `feature/261205-vad-unattended-decisions`:

```sh
export PATH="$PWD/.local/tools/node/node-v24.22.1-win-x64:$PATH"
node src/godot-game/tools/verification/ac08-bindings.cjs --check   # expect PASS ... rows=613 checked=301 sourceStages=19 callers=6
node src/godot-game/tools/verification/check.cjs --group docs      # expect PASS 36/36 selected obligations, exit 0
git diff --stat origin/dev..HEAD                                    # expect the six files listed above
```

The docs group restores and builds the proof project first; it needs the pinned Node and the setup isolation described in `docs/workflow/setup.md`.

## Notes for the pull request description

- The creator requested the rule on 2026-12-05 but has not reviewed its final wording; the page says "requested", not "creator-approved".
- A phase whose verification is deferred keeps its pull request in draft under the unchanged phase branch rules.
- After a deferral or a skip the run goes to the phase-end steps and stops, because each phase depends on the one before it and every phase branch starts from `origin/dev`. Stacked phases would need a separate creator decision that changes `ai-collaboration.md`.
- A hand-started command follows the rule only when the creator says so.
- No GSD core file changed, so the rule reaches agents through `AGENTS.md` (line 7 sentence and table row).

## Deviations from Plan

None - plan executed exactly as written. The tracer feedback gate after Task 1 re-ran its automated verify, which passed, before Task 2.

## Known Stubs

None.

## Self-Check: PASSED

All five files exist; commits 40660df, cb76de1 and 33024f7 are ancestors of HEAD.

## Post-review fixes (orchestrator)

Commit 21d67fa closes review findings CR-01 and WR-01 to WR-04 plus IN-02 (see 261205-vad-REVIEW.md, "Fix status"). Rechecked at 21d67fa: `ac08-bindings.cjs --check` PASS rows=613, `check.cjs --group docs` PASS 36/36 selected obligations.
