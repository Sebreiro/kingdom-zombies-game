# Quick Task 261205-vad: Unattended-decisions rule for /gsd-autonomous - Research

**Researched:** 2026-12-05
**Domain:** Project documentation rule; GSD autonomous workflow behaviour; docs-tree validation
**Confidence:** HIGH (everything is in the repository and was read this session; three items are assumptions, listed at the end)

<user_constraints>
## User Constraints (from CONTEXT.md)

### Locked Decisions

#### What counts as critical (creator chose: "Almost never stop")
- A `/gsd-autonomous` run stops and waits only when work physically cannot continue: missing access or credentials, or an action only the creator can do by hand.
- Every other question is decided by the run and recorded, including scope questions, design choices, `human_needed` verification, `gaps_found`, audit gaps and tech debt, and the retry / skip / stop choice after a failure.
- Scope decisions made this way are recorded for the creator's review; they are not hidden.

#### Where bugs are filed (creator chose: "GitHub issue with 'bug' label")
- A game-code bug that is not fixed inside the current phase becomes a GitHub issue on the repository with the existing `bug` label.
- The ROADMAP.md Backlog section is not the home for these bugs.

#### Coverage (creator chose: "Autonomous runs only")
- The rule applies to `/gsd-autonomous` and every step it runs inside the run: discuss, plan, execute, code review, verification, audit.
- GSD commands the creator starts by hand keep asking as they do now.

#### Stated directly in the request (locked)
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

### Deferred Ideas (OUT OF SCOPE)
None listed in CONTEXT.md. Editing anything under `.claude/gsd-core/` is out of scope (a GSD update overwrites it).
</user_constraints>

## Summary

The rule is one new page, `docs/workflow/unattended-decisions.md`, plus three index edits (`AGENTS.md`, `docs/workflow/ai-collaboration.md`, `docs/workflow/gsd.md`). No GSD core file needs to change: every pause in `/gsd-autonomous` is a question with listed options, so the rule only has to say which option the run picks and where it writes it down.

Two things outside the docs must be handled or the task leaves the repository inconsistent. First, a new tracked file changes the ac-08 source inventory in `src/godot-game/tools/verification/required-cases.json`; it must be re-derived with `ac08-bindings.cjs --write` after the doc commit. Second, a test pins three sentences of the "Interactive Questions" section and `workflow.text_mode=false`; the rule must add to that section, not reword it.

One limit the rule cannot remove: each phase branch is forked from `origin/dev`, every phase depends on the previous one, and only the creator merges pull requests. A run that finishes phase N cannot build phase N+1 until that merge. This is the natural "phase finished, show decisions" stop, and the rule should name it as a creator-only action.

**Primary recommendation:** Write the rule for the orchestrating session (the one that runs `/gsd-autonomous`), as a table of "where the workflow asks" to "what the run does", with a per-phase `NN-DECISIONS.md` record and a "Decisions made without the creator" section in the phase pull request.

## Project Constraints (from AGENTS.md; no CLAUDE.md exists)

- `AGENTS.md` is the documentation entry point and index; new rule pages are linked from its table and, for standing duties, from the sentence on line 7. [VERIFIED: AGENTS.md:7-29]
- Phase work uses `feature/<task-id>-<short-description>` branches from `origin/dev` and a draft PR to `dev`; "Marking a PR ready for review does not authorize merging it. Leave the merge to the creator unless separately instructed." [VERIFIED: docs/workflow/ai-collaboration.md:7-12]
- Task-end and during-task cleanup rules apply to every task, including this one. [VERIFIED: docs/workflow/cleanup.md:3-11]
- Planning or prose-only changes use the focused docs and consistency checks, not the full suite. [VERIFIED: docs/workflow/verification.md:34]

## 1. Docs tree conventions and validation

**How rule pages are written.** `docs/workflow/cleanup.md` is the model: an H1, one opening paragraph that says who must do what and why, a sentence "The [agent guide](../../AGENTS.md) indexes them", then H2 sections with tables for decisions and links to other pages instead of repeated text. [VERIFIED: docs/workflow/cleanup.md:1-11] There is no `docs/workflow/README.md`; `AGENTS.md` is the only index for workflow pages. [VERIFIED: directory listing of docs/workflow]

**Pages that must link the new file.**

| Page | Edit | Evidence |
| --- | --- | --- |
| `AGENTS.md` | Add a clause to the standing-duty sentence on line 7 and a table row after the "Workspace cleanup" row (line 15) | PR #7 added the cleanup rule the same way (`AGENTS.md | 3 +-`) [VERIFIED: `git show --stat a305b8b`] |
| `docs/workflow/ai-collaboration.md` | Add one bullet at the end of "Interactive Questions" (lines 38-43) that points to the rule for autonomous runs | Section read this session |
| `docs/workflow/gsd.md` | Add one paragraph after the command table (after line 22) naming the autonomous command and linking the rule | Lines 5 and 41 already repeat the question preference |

`gsd.md` writes commands as `$gsd-…` (lines 15-18); the creator's request and the GSD command file use `/gsd-autonomous`. Name both once in the rule page.

**Executable validation.** The documentation checker reads every tracked `docs/**/*.md` page plus `AGENTS.md` and `README.md` and checks UTF-8, link targets, anchors and path case. [VERIFIED: src/godot-game/tests/verification/DocumentationValidator.cs:87-96, 141-154]

- The new page needs no entry in `DocumentationValidator.Authored` (`cleanup.md` has none). Do not add one: editing any `.cs` file changes a hashed ac-08 row. [VERIFIED: DocumentationValidator.cs:12-26]
- The checker reads tracked paths, so `git add` the new page before running it; otherwise the `AGENTS.md` link reports `DOC_TARGET`. [VERIFIED: DocumentationValidator.cs:117-139; docs/workflow/verification.md:57]
- Anchors: headings become lowercase slugs with spaces as `-` and punctuation removed; duplicate headings in one page are an error when linked. [VERIFIED: docs/code/README.md:21]
- Format: UTF-8 without BOM, LF, no tabs, no trailing whitespace, final newline. [VERIFIED: .editorconfig:3-10; SourceFileFormat.cs:27-43]
- Pinned wording that must stay byte-identical: `[agent guide](../../AGENTS.md)`, `Use the available interactive question controls` and ``Keep GSD's `workflow.text_mode` set to `false` `` in `ai-collaboration.md`, and `workflow.text_mode` equal to `false` in `.planning/config.json`. [VERIFIED: src/godot-game/tests/verification/DocumentationTests.cs:296-309] `AGENTS.md` must keep `[Code index](docs/code/README.md)`. [VERIFIED: DocumentationTests.cs:363-372]

**The ac-08 source inventory (easy to miss).** `required-cases.json` lists every tracked path outside `.claude/`, `.codex/`, `.agents/` and `.planning/`; the Phase 1 case `ac-08.complete` fails with `REPOSITORY_EXACT_TRACKED_UNION` when the list differs from the tracked set. [VERIFIED: src/godot-game/tools/verification/ac08-bindings.cjs:20, 138-146; src/godot-game/tests/verification/ExemptionTests.cs:1057-1063] PR #7 added the row for `cleanup.md` by hand. [VERIFIED: `git show a305b8b -- tools/phase1/required-cases.json`] At HEAD the check prints `PASS ac08-bindings c012a6c61a92 rows=612 checked=301 sourceStages=19 callers=6`. [VERIFIED: command run this session] `--write` derives from HEAD and refuses a dirty tree, apart from the two catalogs and the excluded roots. [VERIFIED: ac08-bindings.cjs:274-301]

**Commands, in order, from the checkout root:**

```sh
# 1. Commit the new page and the three index edits, then:
node src/godot-game/tools/verification/ac08-bindings.cjs --write
# 2. Commit the two rewritten catalogs (verification/ and gameplay-checks/ required-cases.json), then:
node src/godot-game/tools/verification/ac08-bindings.cjs --check        # expect PASS, rows=613
node src/godot-game/tools/verification/check.cjs --group docs           # expect PASS 36/36 selected obligations
```

Expected catalog diff: one new `sources` row (`"kind": "outside-validator"`, `"sha256": null`), a new `sourceSetSha256` and a new `repositorySha256` in each caller; no stage or theory-row change, because `.md` rows are not hashed. [VERIFIED: ac08-bindings.cjs:85-90, 110-116] `--group docs` printed `PASS 36/36 selected obligations` in quick task 261130-nzg. [VERIFIED: .planning/quick/261130-nzg-…/261130-nzg-SUMMARY.md:177] It builds the proof project first and needs the setup isolation; its duration was not recorded. The hosted PR check (`node src/godot-game/tools/game-tests/check.cjs --pr`, about ten minutes per OS) runs `DocumentationTests.Check_RepositoryIndex_ResolvesAuthority`, so a broken link fails the PR; it does not run the ac-08 check. [VERIFIED: src/godot-game/tools/game-tests/basic.cjs:13-19, 145-147; .github/workflows/basic-checks.yml]

## 2. Where /gsd-autonomous asks or stops

All paths are under `.claude/gsd-core/`. "Today" is the workflow text; "Under the rule" is the recommendation for the rule page.

| # | Point | File:line | Today | Under the rule |
| --- | --- | --- | --- | --- |
| 1 | Smart-discuss grey areas | references/autonomous-smart-discuss.md:158-179 | Asks "Accept these answers for {Area Name}?" per area | Take "Accept all"; CONTEXT.md holds the answers; one record entry links it |
| 2 | Discuss or plan produced nothing | workflows/autonomous.md:323, 377 | `handle_blocker` | Retry (see 12) |
| 3 | Plan-phase: research question | workflows/plan-phase.md:356-384 | Asks unless `--auto` | "Research first" |
| 4 | Plan-phase: split, source-audit gaps, stalled or max revision loop, coverage gates | workflows/plan-phase.md:993-999, 1140-1154, 1283, 1340, 1392-1402 | Asks with 2-3 options | Re-plan or add a plan while attempts remain; then "Proceed anyway" and record what is uncovered. Never drop a requirement silently |
| 5 | Executor checkpoints | workflows/execute-phase.md:1089-1123 | `decision` and `human-action` go to the user; `blocking-human` always | `decision` and executor Rule 4 (agents/gsd-executor.md:239-245): the orchestrator picks, records, spawns the continuation with that answer. `human-action` and `blocking-human`: critical stop |
| 6 | Cross-phase regression gate, post-merge test failure | workflows/execute-phase/steps/regression-gate.md:50-66; workflows/execute-phase.md:1008-1026 | Fix / continue / abort | "Fix"; if the cause is a game bug outside the phase, file it (section 5) |
| 7 | Executor died mid-plan, commits without SUMMARY | workflows/execute-phase.md:229-233, 1403 | Offers recovery options | "close out manually" when the commits are complete, else re-execute; never `mark-and-skip` |
| 8 | Verification `human_needed` | workflows/autonomous.md:456-474 | Validate now or "Continue without validation", which records `verification_deferred_human` and then stops | Record the deferral, list the items, continue with the next runnable phase. Never set `status: passed` for the creator |
| 9 | Verification `gaps_found` | workflows/autonomous.md:476-530 | Gap closure / continue / stop; one retry | Run gap closure once; if gaps persist record `verification_deferred_gaps` and continue |
| 10 | Unknown verification status | workflows/autonomous.md:448, 454 | `handle_blocker` | Retry (see 12) |
| 11 | Blockers/Concerns in STATE.md | workflows/autonomous.md:611 | Any entry goes to `handle_blocker` | Stop only for an entry that meets the critical test; STATE.md holds nine standing disclosed concerns today (STATE.md:250-258) and they are not stops |
| 12 | `handle_blocker` | workflows/autonomous.md:760-787 | Retry / skip / stop; third failed retry writes `## Needs Human` and halts (line 773) | Retry while the cause is fixable; then "Skip this phase", record it, go on. Stop only on the critical test |
| 13 | Milestone audit `gaps_found` / `tech_debt` | workflows/autonomous.md:683-711 | Continue or stop | Continue; record the audit summary |
| 14 | Complete-milestone branch handling | workflows/complete-milestone.md:528 | Squash merge / merge / delete / keep | "Keep branches" only (standing rule: the creator merges) |
| 15 | Cleanup approval | workflows/autonomous.md:736-742; workflows/cleanup.md:161-167 | Asks before archiving and pruning | Archive may proceed; prune no branch whose PR is not merged or closed (docs/workflow/cleanup.md:100) |

The deferral states and resume commands, verbatim from workflows/autonomous.md:170-171: "`verification_deferred_human` -> `/gsd-verify-work <phase>`" and "`verification_deferred_gaps` -> `/gsd-plan-phase <phase> --gaps`". They go in a `## Deferred Verification` table in STATE.md with the columns `| Phase | State | Resume |` (lines 467-471), and a re-entered run drops those phases from its queue (lines 173, 224). [VERIFIED: file read this session]

**Behaviours the rule overrides.** "Continue without validation" (line 464), "Continue anyway" (line 513) and "Continue without fixing" (line 518) each end in `handle_blocker`, which today means stop. Under the rule the run then takes "Skip this phase" (line 775), which the workflow already supports: the iterate step re-filters and drops deferred phases (line 609). A deferred phase is not marked complete; `phase.complete` refuses anything but `passed`. [VERIFIED: workflows/transition.md:125-128]

**Not a pause in this project.** Planner-emitted `checkpoint:human-verify` tasks do not occur because `workflow.human_verify_mode` is `end-of-phase`; phase transitions auto-approve because `mode` is `yolo`. [VERIFIED: .planning/config.json; references/checkpoints.md:33; workflows/transition.md:132-143]

## 3. How the rule reaches the agents

- `.claude/` is tracked (852 files) and not ignored. [VERIFIED: `git ls-files .claude | wc -l`; `git check-ignore .claude` printed nothing] There is no `.claude/skills/`, no `CLAUDE.md` and no `.claude/CLAUDE.md`; `claude_md_path` (`./.claude/CLAUDE.md`) is only where GSD's profile generator writes, and `agent_skills` is `{}`. [VERIFIED: .planning/config.json; bin/lib/profile-output.cjs:961-966; workflows/profile-user.md:429-433; grep of `claude_md_path` across .claude finds no other reader]
- GSD agents read `./CLAUDE.md` if it exists and nothing else by name. [VERIFIED: .claude/agents/gsd-executor.md:64; gsd-planner.md:45; gsd-verifier.md:54; gsd-code-reviewer.md:41]
- The harness loaded `AGENTS.md` into this spawned researcher's context as "project instructions, checked into the codebase". [VERIFIED: observed in this session's injected context] The same is expected for every other subagent type. [ASSUMED]
- Subagents cannot ask the creator; they return a checkpoint to the orchestrator, which decides what to do with it. [VERIFIED: workflows/execute-phase.md:1105-1123; workflows/plan-phase.md:280-281]

**Recommendation (smallest tracked mechanism):** the `AGENTS.md` line 7 sentence plus the table row. Address the rule page to the orchestrating session, which answers every question in section 2. Give subagents one short section ("If you are a subagent in an autonomous run"): fix or report game bugs, never bend a test, return the question instead of guessing. Do not create `CLAUDE.md`, a project skill or a hook: each adds tracked files and ac-08 rows, and a root `CLAUDE.md` would also switch on the plan checker's CLAUDE.md compliance dimension for every later plan (agents/gsd-plan-checker.md:553-571).

## 4. The per-task decisions document

Phase directories hold many project-specific files already (`NN-CLOSURE-EXCEPTION.md`, `NN-MM-CHECKPOINT.md`, `NN-MM-REPAIR.md`, `COVERAGE.md`), so an extra name is safe. [VERIFIED: listing of .planning/phases/*/] GSD's parsers key on these suffixes only: `-PLAN.md`, `-SUMMARY.md`, `-CONTEXT.md`, `-RESEARCH.md`, `-VERIFICATION.md`, `-VALIDATION.md`, `-REVIEWS.md`, `-PATTERNS.md`, `-UI-SPEC.md`, `-UAT.md`, `-SPEC.md`, `-AI-SPEC.md`. [VERIFIED: grep of `endsWith('-…')` in .claude/gsd-core/bin/lib/*.cjs] No GSD file mentions `DECISIONS.md`. [VERIFIED: grep of .claude/gsd-core, agents, commands]

Do not reuse two existing names:

- `deferred-items.md` belongs to the executor (out-of-scope discoveries) and GSD's forensic audit parses its bullets for `status: resolved`. [VERIFIED: agents/gsd-executor.md:264-268; workflows/progress/steps/forensic-audit.md:89-95]
- Decision IDs of the form `D-01` or `D7-01` belong to CONTEXT.md and are parsed by the decision-coverage gate. [VERIFIED: bin/lib/decisions.cjs:8, 40-44; workflows/plan-phase.md:1342-1346] Use a different prefix.

**Recommended name and place:**

- Phase: `.planning/phases/<NN-slug>/<NN>-DECISIONS.md`, for example `07-DECISIONS.md`.
- Quick task: `.planning/quick/<id>-<slug>/<id>-DECISIONS.md` (the quick workflow uses the same `<id>-` prefix for its own files, workflows/quick.md:707).
- Created at the first decision; committed with the step that made the decision; absent when the run decided nothing.

**Recommended minimal format** (one entry per decision, appended in order):

```markdown
# Phase 7 decisions made without the creator

Run: `/gsd-autonomous --only 7`, started 2026-12-06. Rule: docs/workflow/unattended-decisions.md

## U-01: Short title
- **Step:** discuss | plan | execute 07-03 | code review | verification | audit
- **Question or problem:** what the workflow asked, or what went wrong
- **Options:** the choices that were offered
- **Chosen:** the choice and the reason
- **Follow-up:** none | issue #N | deferred; resume with `/gsd-verify-work 7`
```

**Shown at phase end:** the run prints the entries (title, choice, follow-up) in its final message for the phase and copies them into a "Decisions made without the creator" section of the phase pull request, next to the existing required "How to reproduce" section. [VERIFIED: docs/workflow/cleanup.md:68] Deferred phases name their resume command from the table in section 2.

## 5. Existing test-integrity and bug rules to link, not repeat

| Existing statement | Where |
| --- | --- |
| "Failures, skips, empty execution selection, stale evidence and missing results remain failures." | docs/workflow/verification.md:34 |
| "Do not mix records within an invocation, manually edit reports, stage files from a checker or silently replace failed controls." | docs/workflow/verification.md:51 |
| "Priority never removes a case from the catalog, changes its required/planned lifecycle or supplies a pass for an unexecuted case." | docs/workflow/local-testing.md:31 |
| Collect failures, fix them together, rerun failed and affected cases, then the whole selected set (the phase repair cycle) | docs/workflow/local-testing.md:17-19 |
| Do not "relax them simply because a checker reports a violation"; review test, runner, manifest and exemption changes "for bypasses or false-positive passes" | docs/workflow/code-review.md:17, 23 |
| An AI review never marks human components as passed, fills in a human reviewer identity or authorizes merging | docs/workflow/code-review.md:35 |
| Engine defects are recorded only when confirmed, with the workaround and its removal condition | docs/workflow/engine-defects.md:3-5 |
| Executor: fix bugs caused by the current task; log pre-existing failures to `deferred-items.md`; stop after 3 fix attempts | .claude/agents/gsd-executor.md:188-190, 264-274 |

[VERIFIED: each file read this session]

What is new in the rule: no page describes filing a bug, and the repository has no issue template. [VERIFIED: grep of docs, AGENTS.md, README.md, specs; `ls .github`] The new rule adds three things only.

1. **Decide test or game first.** A test changes only when evidence shows the test is wrong; Phase 6 has both outcomes on record (driver defects in 06-21 and 06-22, a game defect in 06-23). [VERIFIED: .planning/STATE.md:217, 220, 222] The evidence goes in the decisions record.
2. **Fix or file.** A game bug inside the phase's scope is fixed through the repair cycle. One that can leave the phase is filed and its test stays unchanged and reported as failed with the issue number, with no pass credit. Moving a catalog case to a later phase (`deferredTo`) changes its lifecycle; earlier moves were creator decisions (D-49, D-50), so the run does not do it on its own. [VERIFIED: .planning/STATE.md:226-227, 230]
3. **How to file.** `gh issue create --label bug --title "…" --body-file <file>`, with the body drafted under `.local/temp/` (the cleanup rule already lists drafts there, docs/workflow/cleanup.md:77). `gh` 2.103.3 is installed; the `bug` label exists ("Something isn't working"); the repository has issues enabled and none filed. [VERIFIED: `gh --version`, `gh label list`, `gh issue list --state all`, `gh repo view --json hasIssuesEnabled` run this session]

**Recommended issue content:** observed and expected behaviour with the requirement or acceptance ID; the failing case ID and the exact replay command; tested commit; phase and plan where it was found; why it was not fixed in the phase; the `NN-DECISIONS.md` entry. No machine paths outside the checkout and no log dumps (results only; local reports are deleted at task end).

## 6. Pitfalls

1. **Unmerged phase PR blocks the next phase.** GSD forks each phase branch from the default branch ("Fork the new phase branch off `origin/HEAD` … not the current HEAD", workflows/execute-phase.md:303-327), the project rule says the same (ai-collaboration.md:7), every phase depends on the previous one (ROADMAP.md:409-683) and only the creator merges. The rule must list "merge the finished phase's pull request" as a creator-only action, so the run stops after a phase instead of building phase N+1 without phase N. Stacking branches would contradict ai-collaboration.md:7 and is not recommended.
2. **Deciding is not passing.** The workflow's "All good — continue" sets VERIFICATION `status: passed` (autonomous.md:460). The run must never take that branch itself; human judgments stay pending (code-review.md:35), and the PR stays draft while required checks are outstanding (ai-collaboration.md:10).
3. **Blockers/Concerns would stop every run.** Without row 11 of section 2, the nine standing entries send each phase boundary to `handle_blocker`.
4. **Pinned wording.** Rewording the "Interactive Questions" bullets or enabling `text_mode` fails `docs.workflow`. Add a bullet; change nothing else there.
5. **Protected GSD gates.** `blocking-human` gates (package legitimacy, unmet preconditions, auth) are marked `gsd:protected` and "never auto-approve" (execute-phase.md:1102-1103). Treat them as critical stops; they match "an action only the creator can do by hand".
6. **Standing stops that remain.** Free space below the minimum after cleanup ("stop heavy work and report both numbers", cleanup.md:24); missing remote or PR access (ai-collaboration.md:12); removing another session's worktree or forcing a removal (cleanup.md:98, 101). The rule page should list these as examples of the critical test, not as new rules.
7. **Stale ac-08 inventory.** Skipping the `--write` step passes the hosted PR check and fails the next Phase 1 rule-suite run.
8. **Rule scope leak.** `gsd.md:5` and `:41` say "Use interactive question controls". The new paragraph must say the unattended rule applies only inside `/gsd-autonomous`; a critical stop still asks through interactive controls.
9. **The gsd-autonomous command says "Preserve all workflow gates".** Word the rule as "the run evaluates each gate and answers its question itself", not "skip the gate". [VERIFIED: .claude/commands/gsd-autonomous.md, process block]

## Validation Architecture

| Property | Value |
| --- | --- |
| Framework | xUnit proof project run through `verification/check.cjs`; Node 24.22.1 for the binding tool |
| Quick run | `node src/godot-game/tools/verification/ac08-bindings.cjs --check` |
| Docs run | `node src/godot-game/tools/verification/check.cjs --group docs` |
| Hosted | `Basic game checks` on the PR (Windows and Ubuntu) |

| Behaviour | Check | Automated |
| --- | --- | --- |
| New page and index links resolve, anchors exact, format clean | `--group docs` (36 obligations, includes `docs.navigation`, `docs.workflow`) | Yes |
| Source inventory matches tracked files | `ac08-bindings.cjs --check` prints `rows=613` | Yes |
| Rule content matches the locked decisions | Read-through against CONTEXT.md by the verifier | Manual; prose has no executable check |

No new test file is needed. Wave 0 gaps: none.

## Security Domain

Documentation-only; no code, input handling, authentication or cryptography changes, so no ASVS category applies. One relevant control for the rule text: a bug issue is public to repository readers, so its body must hold no credentials, tokens or personal machine paths, and text copied from logs is quoted as data.

## Assumptions Log

| # | Claim | Section | Risk if wrong |
| --- | --- | --- | --- |
| A1 | Every subagent type in an autonomous run receives `AGENTS.md` from the harness, as this researcher did | 3 | Low. The rule binds the orchestrator, which holds every decision point; a subagent that misses it still returns checkpoints upward |
| A2 | `--group docs` still selects 36 obligations and takes minutes, not tens of minutes | 1 | Low. The count may differ; the pass/fail meaning does not |
| A3 | The creator wants the run to stop after a phase whose PR is unmerged, not to stack the next phase on the unmerged branch | 6 | Medium. If stacking is wanted, ai-collaboration.md:7 must change too; that is a separate creator decision |

## Open Questions

1. **Stacked phases (A3).** Known: the standing rule forks from `origin/dev`. Unclear: whether the creator wants multi-phase unattended runs. Recommendation: keep the standing rule, name the merge as a creator-only stop, and mention the alternative in the pull request description for the creator to decide.
2. **Rendered phase-end runs need the foreground desktop** (shared-game-tests.md:21). Known: an unattended run can start them. Unclear: whether the creator is using the PC at that time. Recommendation: the rule says nothing new; a run that cannot hold the foreground records blocked cases under the existing testing rules.

## Sources

Primary (HIGH), all read this session: `AGENTS.md`; `docs/workflow/` pages `cleanup.md`, `ai-collaboration.md`, `gsd.md`, `verification.md`, `local-testing.md`, `shared-game-tests.md`, `code-review.md`, `engine-defects.md`; `docs/code/README.md`; `README.md`; `.planning/config.json`, `STATE.md`, `PROJECT.md`; `.claude/gsd-core/workflows/autonomous.md`, `plan-phase.md`, `execute-phase.md`, `transition.md`, `complete-milestone.md`, `cleanup.md`, `execute-phase/steps/regression-gate.md`; `.claude/gsd-core/references/autonomous-smart-discuss.md`, `agent-skills-bootstrap.md`, `project-skills-discovery.md`; `.claude/agents/gsd-executor.md`; `src/godot-game/tests/verification/DocumentationValidator.cs`, `DocumentationTests.cs`, `ExemptionTests.cs`; `src/godot-game/tools/verification/ac08-bindings.cjs`; `src/godot-game/tools/game-tests/basic.cjs`; `.github/workflows/basic-checks.yml`. Commands run: `ac08-bindings.cjs --check`, `gh label list`, `gh issue list`, `gh repo view`, `git ls-files`, `git show --stat`.

No web sources were used.

**Research date:** 2026-12-05
**Valid until:** the next GSD update (line numbers under `.claude/gsd-core/` move) or 30 days
