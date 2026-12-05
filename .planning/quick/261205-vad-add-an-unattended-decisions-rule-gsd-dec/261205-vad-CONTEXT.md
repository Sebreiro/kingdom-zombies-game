# Quick Task 261205-vad: Add an unattended-decisions rule for /gsd-autonomous - Context

**Gathered:** 2026-12-05
**Status:** Ready for planning

<domain>
## Task Boundary

Add a project rule that lets a `/gsd-autonomous` run keep working instead of waiting for the creator. The run decides non-critical questions itself, records each issue and the chosen solution in a per-task document, and shows the decisions when the phase finishes. Game-code bugs are fixed or filed, never hidden by bending tests.

The creator's request, verbatim (the creator later corrected `/gsd-discuss-phase N` to `/gsd-autonomous`):

> I want you to add the rule to destruct me less during "/gsd-discuss-phase N"
> GSD should evaluate the question if it is not critical - should not stop working.
>
> Instead add issues and chosen solution to the phase or quick task document (individual doc for each task).
> When Phase finished, show me decisions made.
>
> If issue in the game code - either should be fixed or created a Bug (or backlog task with bug mark).
> So don't fix tests just to bypass games bugs.
> If bug could be moved out of phase - do it.
>
> This whole rule should be in the separate file with indexed from docs tree.
>
> This will help to progress features instead of waiting for me!

This task delivers documentation only: one new rule file plus the index links that make agents find it. It does not edit files under `.claude/gsd-core/` (a GSD update overwrites them).

</domain>

<decisions>
## Implementation Decisions

### What counts as critical (creator chose: "Almost never stop")
- A `/gsd-autonomous` run stops and waits only when work physically cannot continue: missing access or credentials, or an action only the creator can do by hand.
- Every other question is decided by the run and recorded, including scope questions, design choices, `human_needed` verification, `gaps_found`, audit gaps and tech debt, and the retry / skip / stop choice after a failure.
- Scope decisions made this way are recorded for the creator's review; they are not hidden.

### Where bugs are filed (creator chose: "GitHub issue with 'bug' label")
- A game-code bug that is not fixed inside the current phase becomes a GitHub issue on the repository with the existing `bug` label.
- The ROADMAP.md Backlog section is not the home for these bugs.

### Coverage (creator chose: "Autonomous runs only")
- The rule applies to `/gsd-autonomous` and every step it runs inside the run: discuss, plan, execute, code review, verification, audit.
- GSD commands the creator starts by hand keep asking as they do now.

### Phase end (creator chose: "Stop until I merge", asked after research)
- When a run finishes a phase it shows its decisions, marks the phase pull request ready for review and stops. The creator merges and starts the next run.
- The standing branch rules do not change: every phase branch starts from `origin/dev`, and only the creator merges. The run does not stack the next phase on an unmerged branch and does not merge its own pull request.
- Merging the finished phase's pull request is named in the rule as a creator-only action. Inside a phase the run still does not wait for the creator.

### Stated directly in the request (locked)
- Each issue and its chosen solution is written to a document that belongs to that one phase or quick task. One document per task; no shared log.
- When a phase finishes, the run shows the creator the decisions it made.
- A bug in the game code is either fixed or filed. Tests are never changed, weakened, skipped or deleted just to get past a game bug.
- If a bug can be moved out of the phase, it is moved out (filed) so the phase can progress.
- The whole rule lives in one separate file that is indexed from the docs tree.
- This task ships as its own pull request to `dev`, on branch `feature/261205-vad-unattended-decisions`.

### Claude's Discretion
- The rule file's name and place in the docs tree, and which index pages link to it (the root `AGENTS.md` table and the workflow pages that describe GSD and AI collaboration are the expected ones).
- The name and format of the per-task decisions document, and where it sits in a phase directory.
- How the decisions are shown at phase end (for example in the final message and in the phase pull request description).
- How the rule relates to the existing "Interactive Questions" section of `docs/workflow/ai-collaboration.md`, which stays valid outside autonomous runs.
- Wording that keeps existing standing prohibitions intact. The rule changes who answers a question; it does not permit actions other project rules forbid (merging a pull request, committing to the default branch, deleting outside the cleanup rules).
- What to do when a deferred item makes a later phase unsafe to build on.
- What the bug issue must contain so the creator can act on it.

</decisions>

<specifics>
## Specific Ideas

- Where `/gsd-autonomous` asks today, from `.claude/gsd-core/workflows/autonomous.md`: smart-discuss grey-area acceptance, `human_needed` verification, `gaps_found`, `handle_blocker` (retry / skip / stop), audit `gaps_found` and `tech_debt`, the cleanup deletion approval, and any entry in the Blockers/Concerns section of STATE.md.
- The workflow's own "Continue without validation" and "Continue without fixing" options record a deferral and then stop the run. Under this rule the run records the deferral and continues to the next phase.
- Deferred phases are skipped when `/gsd-autonomous` is started again; the creator resumes them with the commands in the Deferred Verification table of STATE.md. The decisions shown at phase end should name those commands.
- The repository has a `bug` label and no issues yet. `gh` is available.

</specifics>

<canonical_refs>
## Canonical References

- `AGENTS.md` — documentation entry point and index table
- `docs/workflow/ai-collaboration.md` — creator preferences, including "Interactive Questions"
- `docs/workflow/gsd.md` — GSD commands and planning artifacts
- `docs/workflow/local-testing.md` — the phase repair cycle, relevant to "do not bend tests"
- `docs/workflow/cleanup.md` — task-end cleanup rules
- `.claude/gsd-core/workflows/autonomous.md` — where the autonomous run pauses (read only; do not edit)
- `.planning/config.json` — current workflow settings

</canonical_refs>
