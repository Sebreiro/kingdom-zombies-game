---
phase: quick-261217-wdh
plan: 01
type: execute
wave: 1
depends_on: []
files_modified:
  # Task 1 (tracer): the phase workflow itself
  - docs/workflow/local-testing.md
  # Task 2: the command-level procedure, the backlog removal and the final gate
  - docs/workflow/shared-game-tests.md
  - .planning/ROADMAP.md
autonomous: true
requirements: [QUICK-261217-WDH]

estimate:
  tokens: 45000
  raw_tokens: 45000
  tasks: 2
  confidence: low

must_haves:
  truths:
    - "The Phase workflow in docs/workflow/local-testing.md has eight numbered steps; steps 1, 2 and 3 are byte-identical to the base, so no game window opens before the phase is implemented and reviewed"
    - "Step 4 runs, before the first run of the selected set, 4a (tests without a game window that cover the new or changed code, and the new or changed tests themselves) and then 4b (the selected new or changed game-window cases, in their game-run groups, with the code review file)"
    - "Step 4 fixes and reruns until every step 4 case passes or each remaining failure has a recorded cause, reruns an already-passed step 4 case when a fix changes code it covers, and ends only when every step 4 case passes on the current code (recorded-cause failures excepted)"
    - "Step 5 skips only the cases that passed in step 4 and keeps every rule of the old step 4 (one process, resets, participants, window slots)"
    - "Step 8 reruns the entire selected set after repairs: first the cases the repairs affect, then, when they pass, all other selected cases with the step 4 cases included; the single-game-run preference is gone"
    - "The paragraph after the list says that when step 5 passes without repairs, the step 4 passes and the step 5 run together supply the final selected-set pass because both ran on the same build"
    - "No new amendment paragraph exists; the D-49 amendment points at step 5 and the 2026-11-30 amendment points at step 7"
    - "The Phase-end procedure in docs/workflow/shared-game-tests.md runs the step 4 cases first, then the rest with --case, and its repair step ends with the step 8 order; both anchors #phase-workflow and #phase-end-procedure still resolve"
    - ".planning/ROADMAP.md no longer holds the backlog section of item 999.6; the other 13 backlog sections are unchanged and not renumbered"
    - "node src/godot-game/tools/verification/check.cjs --group docs prints PASS n/n selected obligations on the final tree"
  artifacts:
    - path: "docs/workflow/local-testing.md"
      provides: "The current eight-step phase workflow with the focused step 4 (4a, 4b)"
      contains: "**4b.**"
    - path: "docs/workflow/shared-game-tests.md"
      provides: "Command-level phase-end procedure in the new order"
      contains: "local-testing.md#phase-workflow"
    - path: ".planning/ROADMAP.md"
      provides: "Backlog without item 999.6"
  key_links:
    - from: "docs/workflow/local-testing.md step 4b"
      to: "docs/workflow/shared-game-tests.md#phase-end-procedure"
      via: "Markdown link naming the code review file"
      pattern: "shared-game-tests\\.md#phase-end-procedure"
    - from: "docs/workflow/shared-game-tests.md Phase-end procedure step 2"
      to: "docs/workflow/local-testing.md#phase-workflow"
      via: "Markdown link to steps 4 and 5"
      pattern: "local-testing\\.md#phase-workflow"
    - from: "docs/workflow/unattended-decisions.md line 91 and docs/workflow/cleanup.md line 30"
      to: "the unchanged headings ## Phase workflow and ## Phase-end procedure"
      via: "heading-slug anchors checked by the docs group (DOC_ANCHOR)"
      pattern: "^## Phase workflow$"
---

<objective>
Add a focused first run to the phase workflow and retire backlog item 999.6.

In `docs/workflow/local-testing.md`, a new step 4 runs the tests of the new or changed code before the first run of the selected set: 4a covers the tests without a game window, and 4b covers the new or changed game-window cases in their run groups with the review file. Old steps 4 to 7 become 5 to 8. Step 5 skips the cases that passed in step 4. Step 8 runs the cases the repairs affect first, then all other selected cases. The no-repairs rule is restated. The text is edited in place, so later agents read one correct, current workflow, with no dated amendment note. `docs/workflow/shared-game-tests.md` "Phase-end procedure" is aligned to the same order (orchestrator decision 1). The whole `### Phase 999.6` section is deleted from `.planning/ROADMAP.md`. Every other part of 999.6 is discarded by the creator, including its part (2), which ran earlier phases' no-window checks during step 1.

Purpose: In Phase 7, none of the 23 model-caused failing cases of Run 1 had run before Run 1. Running the new and changed cases first surfaces those failures before the long full run, and the full run then does not repeat them.
Output: two edited workflow pages, one roadmap section removed, two task commits, and the SUMMARY.
</objective>

<execution_context>
@.claude/gsd-core/workflows/execute-plan.md
@.claude/gsd-core/templates/summary.md
</execution_context>

<context>
@.planning/STATE.md
@AGENTS.md
@.planning/quick/261217-wdh-add-a-focused-first-run-of-new-game-wind/261217-wdh-CONTEXT.md
@.planning/quick/261217-wdh-add-a-focused-first-run-of-new-game-wind/261217-wdh-RESEARCH.md
@docs/workflow/local-testing.md
@docs/workflow/shared-game-tests.md

Locked decisions from CONTEXT.md. CONTEXT has no D-numbers, so this plan labels them L-01 to L-11 for traceability:
- L-01 New step 4 with sub-steps 4a and 4b; old steps 4 to 7 become 5 to 8.
- L-02 4a: tests without a game window (headless checks and pure/unit tests) related to the code the phase changed or added, and the new or changed tests themselves.
- L-03 4b: the selected game-window cases that are new or changed in the phase, in their run groups, with the review file.
- L-04 Fix and rerun in step 4 until every step 4 case passes or each remaining failure has a recorded cause.
- L-05 When a fix made during step 4 changes code that an already-passed step 4 case covers, rerun that case in step 4. Step 4 ends only when every step 4 case passes on the current code.
- L-06 Steps 1 and 2 stay unchanged.
- L-07 New step 5 (the first run of the selected set) skips the cases that already passed in step 4. Orchestrator decision 2: it skips only those, so a step 4 case that ended with a recorded-cause failure runs in step 5.
- L-08 New step 8: first the cases the repairs affect; when they pass, all other selected cases, the step 4 cases included. Orchestrator: drop the single-game-run preference.
- L-09 Restate the no-repairs rule: the step 4 passes plus a clean step 5 run, on the same build, supply the final pass.
- L-10 No dated amendment paragraph. Update the live step references: the D-49 amendment's step 4 becomes step 5, and the 2026-11-30 amendment's step 6 becomes step 7. Do not touch dated records under `.planning/phases/` or `.planning/quick/`.
- L-11 Delete the whole `### Phase 999.6` section from `.planning/ROADMAP.md`. Change nothing else there, and do not renumber.

Baselines measured at the base commit 094408dd (merge-base of HEAD and origin/dev):
- local-testing.md: Phase workflow steps `1 2 3 4 5 6 7`. Three `**Amendment` paragraphs. No 4a or 4b. The old single-game-run sentence and the old no-repairs sentence each occur once. No CR or trailing whitespace. The file ends with a newline.
- shared-game-tests.md: Phase-end procedure steps `1 2 3 4 5`. No link to `local-testing.md#phase-workflow`. The old clean-run sentence occurs once. The `--phase-end --review FILE` table row occurs once.
- ROADMAP.md: 14 `### Phase 999.` headings. The 999.6 section is lines 783 to 792 (heading through the blank line after its `- [ ] TBD` line), 10 lines. Line 781 is the 999.5 `- [ ] TBD …` line, and line 782 is blank.
- Gate form: every `git diff "$base" -- PATH` in the verify commands deliberately compares the base commit with the working tree. It sees the change both before and after the task commit, so each gate gives the same answer either side of the commit.
- Tools: `node` v24.22.1 is on PATH. The runner has no option that leaves cases out; its modes are list, pr, full, phase-end, case, group, tier and failed (src/godot-game/tools/game-tests/check.cjs line 18).
</context>

<tasks>

<task type="tracer">
  <name>Task 1: Rewrite the phase workflow in local-testing.md with the focused step 4, renumbered steps 5 to 8 and corrected step references (L-01 to L-10)</name>
  <precondition>The checkout is the worktree on branch `feature/261217-wdh-focused-first-run`, and `git status --porcelain -- docs .planning/ROADMAP.md` prints nothing. If either is false, stop and report.</precondition>
  <files>docs/workflow/local-testing.md</files>
  <read_first>
    docs/workflow/local-testing.md (whole file, 91 lines; edit lines 7, 9, 16 to 21 and 76 only);
    .planning/quick/261217-wdh-add-a-focused-first-run-of-new-game-wind/261217-wdh-RESEARCH.md sections "1. Step-number references", "Recommended shape" and "Common Pitfalls".
  </read_first>
  <action>
    Edit docs/workflow/local-testing.md in place with the Edit tool. The words below are the required text. Keep the page's style: each numbered step is one physical line. Use ASCII apostrophes. Leave no trailing spaces.

    a. Keep the heading `## Phase workflow` and steps 1, 2 and 3 byte for byte (L-06). The heading anchor `#phase-workflow` is linked from docs/workflow/unattended-decisions.md line 91.

    b. Insert a new step 4 directly after step 3 (L-01 to L-05). It is one line followed directly by two nested bullet lines, each indented by three spaces. Put no blank line between them, so the list stays tight.
       Step line: "4. Before the first run of the selected set, run the tests of the phase's new or changed code in two parts, first 4a and then 4b. Fix and rerun failures as steps 6 and 7 describe, until every step 4 case passes or each remaining failure has a recorded cause. If a fix changes code that an already-passed step 4 case covers, rerun that case in step 4. Step 4 ends only when every step 4 case passes on the current code, except a case whose remaining failure has a recorded cause."
       Bullet 4a (L-02), starting with three spaces, a hyphen and a space: "**4a.** Run the tests without a game window that cover the code the phase added or changed, and the new or changed tests themselves: pure tests, headless cases and the verification groups whose declared inputs changed."
       Bullet 4b (L-03), indented the same way: "**4b.** Run the selected game-window cases that are new or changed in the phase, in their game-run groups as step 5 describes, with the code review file of the [phase-end procedure](shared-game-tests.md#phase-end-procedure)."

    c. The old step 4 becomes step 5 (L-07). Change its number to 5. Insert this opening before its first sentence: "Run the rest of the selected set: skip the cases that passed in step 4 and run every other selected case, including a step 4 case that ended with a recorded-cause failure." Keep the rest of the old line unchanged, from "Run as many compatible scenarios as practical in one game process." to `DRIVER_MOUSE_POINT_NOT_OWNED`.

    d. Old steps 5 and 6 become steps 6 and 7. Change only the leading number. Their text stays unchanged; step 7 still holds the cleanup link and the `--failed` sentence.

    e. The old step 7 becomes step 8 (L-08). The whole line reads: "8. After the focused repair checks pass, rerun the **entire selected scenario set** on the repaired build. First run the cases the repairs affect; when they pass, run all the other selected cases, the step 4 cases included. Use the declared compatible groups and as few game runs as practical. If this final pass finds another problem, repeat the repair cycle and final selected-set pass. The final regression pass is required after repairs; combining earlier passes with focused repair results alone does not replace it." This removes the old sentence that preferred a single game run, because the two-part order needs at least two runs.

    f. Replace the whole paragraph directly after the numbered list (the no-repairs rule) with this text (L-09): "When the step 5 run passes without repairs, the step 4 passes and the step 5 run together supply the final selected-set pass, because both ran on the same build; do not launch the selected set again merely to duplicate the result. Keep builds and prerequisite checks separate from game-window runs."

    g. Amendment paragraphs (L-10). Do not add a paragraph, a date or a note. In the 2026-11-28 (D-49) paragraph, change only the step number in its last sentence from 4 to 5, because the participant rule now sits in step 5. In the 2026-11-30 paragraph, change "step 6" to "step 7" in the sentence "The amended passages are step 6 and the first evidence paragraph.", because the cleanup sentence now sits in step 7. The 2026-11-23 paragraph cites step 1, which is unchanged; leave it alone.

    h. In the first paragraph of "Evidence and broader verification", change the start of the sentence that links runs. "Link initial, focused repair and final selected-set runs" becomes "Link the step 4 focused runs, the initial selected-set run of step 5, the focused repair runs and the final selected-set runs". Keep the rest of the sentence. This keeps the evidence rule complete for the new step (RESEARCH line 76 recommendation).

    i. Change nothing else in the file. Change no other file in this task. Do not edit anything under `.planning/phases/` or `.planning/quick/` (dated records).

    j. Run the two verify commands below in order. Never run two verification runs at the same time, because each holds `.local/locks/check.lock`. Do not edit files while the docs group runs: the runner fails a case whose `docs/` bytes change during it. If a docs case fails, fix the wording or link, not the test. Then commit only docs/workflow/local-testing.md with the message `docs(261217-wdh): add the focused step 4 run to the phase workflow`, ending with the Co-Authored-By attribution line from the session instructions. Do not push.
  </action>
  <verify>
    <automated>f=docs/workflow/local-testing.md && base="$(git merge-base HEAD origin/dev)" && d="$(git diff "$base" -- "$f")" && sec="$(awk '/^## Phase workflow$/{f=1;next} /^## /{f=0} f' "$f")" && test "$(printf '%s\n' "$sec" | grep -oE '^[0-9]+\. ' | tr -d '. ' | tr '\n' ' ')" = '1 2 3 4 5 6 7 8 ' && printf '%s\n' "$sec" | awk '/^   - \*\*4a\.\*\* /{a++} /^   - \*\*4b\.\*\* /{b++} END{exit !(a==1 && b==1)}' && printf '%s\n' "$sec" | grep -E '^   - \*\*4b\.\*\* ' | grep -qF '(shared-game-tests.md#phase-end-procedure)' && printf '%s\n' "$sec" | grep -E '^4\. ' | grep -qF 'passes on the current code' && printf '%s\n' "$sec" | grep -E '^5\. ' | grep -qF 'skip the cases that passed in step 4' && printf '%s\n' "$sec" | grep -E '^5\. ' | grep -qF 'WINDOW_SLOT_EXHAUSTED' && printf '%s\n' "$sec" | grep -E '^7\. ' | grep -qF 'cleanup.md#during-a-task' && printf '%s\n' "$sec" | grep -E '^8\. ' | grep -qF 'the step 4 cases included' && ! grep -qF 'Prefer one game run' "$f" && ! grep -qF 'When the initial selected-set run passes' "$f" && grep -qF 'the step 4 passes and the step 5 run together supply the final selected-set pass' "$f" && grep -qF 'Where step 5 or the Critical definition below names more participants' "$f" && grep -qF 'The amended passages are step 7 and the first evidence paragraph.' "$f" && grep -qF 'Link the step 4 focused runs' "$f" && awk '/^\*\*Amendment/{n++} END{exit n!=3}' "$f" && grep -qx '## Phase workflow' "$f" && ! printf '%s\n' "$d" | grep -qE '^[-+](1|2|3)\. ' && ! grep -nP '[ \t]+$|\r' "$f" && test "$(tail -c1 "$f" | od -An -c | tr -d ' ')" = '\n' && echo LOCAL_TESTING_OK</automated>
    <automated>out="$(node src/godot-game/tools/verification/check.cjs --group docs 2>&1)"; code=$?; printf '%s\n' "$out" | tail -n 25; test "$code" -eq 0 && printf '%s\n' "$out" | grep -Eq '^PASS ([0-9]+)/\1 selected obligations'</automated>
  </verify>
  <acceptance_criteria>
    - At the base 094408dd the first command fails: the steps read `1 2 3 4 5 6 7`, there is no 4a or 4b, and `Prefer one game run` and `When the initial selected-set run passes` each occur once. After the task it prints `LOCAL_TESTING_OK`.
    - The Phase workflow steps read `1 2 3 4 5 6 7 8`. Exactly one `**4a.**` and one `**4b.**` bullet sit under step 4, and 4b links `shared-game-tests.md#phase-end-procedure`.
    - `git diff` of the file against the base touches no line starting with `1. `, `2. ` or `3. `. It adds no `**Amendment` paragraph; the count stays 3.
    - The D-49 paragraph says "Where step 5 or the Critical definition below names more participants", and the 2026-11-30 paragraph says "The amended passages are step 7 and the first evidence paragraph."
    - The docs group prints `PASS n/n selected obligations` with n at least 40 (the docs floor in check.cjs) and exits 0.
    - One commit changes only docs/workflow/local-testing.md.
  </acceptance_criteria>
  <done>local-testing.md reads as one current eight-step workflow with the focused step 4 (4a, 4b), the skip rule in step 5, the affected-first final pass in step 8 and the same-build no-repairs rule. The two amendment step references point at steps 5 and 7, the docs group passes, and the change is committed.</done>
</task>

<task type="auto">
  <name>Task 2: Align the shared-game-tests phase-end procedure, delete backlog 999.6 from the roadmap, and run the final gate (orchestrator decision 1, L-07 to L-09, L-11)</name>
  <files>docs/workflow/shared-game-tests.md, .planning/ROADMAP.md</files>
  <read_first>
    docs/workflow/shared-game-tests.md lines 1 to 27 (command table and "Phase-end procedure");
    docs/workflow/local-testing.md lines 11 to 25 as committed by Task 1 (the new steps 4 to 8);
    .planning/ROADMAP.md lines 770 to 800 (sections 999.5, 999.6 and 999.7);
    docs/workflow/cleanup.md section "Cleanup command".
  </read_first>
  <action>
    a. docs/workflow/shared-game-tests.md, section "Phase-end procedure". Keep the heading `## Phase-end procedure` (its anchor is linked from docs/workflow/cleanup.md line 30). Keep steps 1, 3 and 5, the command table and every other section byte for byte. Replace only steps 2 and 4. Each stays one physical line with the same number.
       New step 2: "2. Run the selection in the order of [local testing](local-testing.md#phase-workflow) steps 4 and 5, with the case IDs declared in its step 3. First run the step 4 cases: the checks without a game window (4a), then the new or changed game-window cases with `--case ID[,ID] --review FILE` (4b). Fix and rerun step 4 failures with `--failed REPORT` or `--case` until step 4 ends. Then run every other selected case with `--case ID[,ID] --review FILE`, leaving out only the cases that passed in step 4, because the runner has no option that leaves cases out. When no case passed in step 4, `--phase-end --review FILE` runs the whole selection. The runner records its selection, reasons and omissions before work starts. Read the resulting `summary.json` and linked logs, observations, images and suite reports under `.local/runs/`. Per-case failures include exact replay arguments."
       New step 4 (L-08, L-09): "4. If a failure requires a repair, keep its original report. Run `--failed REPORT`, plus any newly affected cases, against the repaired build. When those checks pass, run the final selected-set pass of local testing step 8 on the repaired, reviewed commit: first `--case ID[,ID] --review FILE` with the cases the repairs affect, then, when they pass, `--case ID[,ID] --review FILE` with every other selected case, the step 4 cases included. When the step 5 run passes without repairs, the step 4 passes and that run supply the final pass, and nothing is launched again."
       Use only the command options that exist in src/godot-game/tools/game-tests/check.cjs (list, pr, full, phase-end, case, group, tier, failed, base, review, phase). Do not invent an exclude or dry-run option.

    b. .planning/ROADMAP.md (L-11; explicit creator instruction). Use one scoped Edit, never Write. Delete the backlog section whose heading is `### Phase 999.6: Run the new game-window test cases alone before the first full run (BACKLOG)`. Delete everything from that heading line through the blank line that follows its `- [ ] TBD (promote with /gsd-review-backlog when ready)` line: 10 lines at the base, lines 783 to 792. Afterwards the 999.5 `- [ ] TBD …` line is followed by exactly one blank line and then the `### Phase 999.7:` heading. Change no other line: no renumbering, no edits to 999.17 or to any other entry, and no change to the progress table.

    c. Do not edit .planning/STATE.md, any file under `.planning/phases/` or `.planning/quick/` other than this task's SUMMARY, or any other docs page. RESEARCH found no other live step-number citation. These summaries cite no step number and stay true, so leave them alone: PROJECT.md, REQUIREMENTS.md, verification.md, ai-collaboration.md, pre-phase5-testing.md and the Phase 3 page lan-foundation-checks.md.

    d. Run the verify commands below in order, one at a time. The docs group rebuilds incrementally. Docs-only change: do not run `--pr`, `--phase-end`, `--full` or any game window (project rule: build per step, no full test run for a docs-only change beyond the docs group).

    e. Commit docs/workflow/shared-game-tests.md and .planning/ROADMAP.md together with the message `docs(261217-wdh): align the phase-end procedure and retire backlog 999.6`, ending with the Co-Authored-By attribution line. Do not push and do not open a pull request; the orchestrator does that.

    f. Run the cleanup dry run `node src/godot-game/tools/workspace-cleanup.cjs` from the worktree root and record its free-space line and its delete or keep summary in the SUMMARY. Do not run `--apply`: the orchestrator does task-end cleanup and worktree removal after verification, as docs/workflow/cleanup.md "When to clean up" describes.
  </action>
  <verify>
    <automated>s=docs/workflow/shared-game-tests.md && base="$(git merge-base HEAD origin/dev)" && d="$(git diff "$base" -- "$s")" && proc="$(awk '/^## Phase-end procedure$/{f=1;next} /^## /{f=0} f' "$s")" && test "$(printf '%s\n' "$proc" | grep -oE '^[0-9]+\. ' | tr -d '. ' | tr '\n' ' ')" = '1 2 3 4 5 ' && printf '%s\n' "$proc" | grep -E '^2\. ' | grep -qF '(local-testing.md#phase-workflow)' && printf '%s\n' "$proc" | grep -E '^2\. ' | grep -qF -- '--case ID[,ID] --review FILE' && printf '%s\n' "$proc" | grep -E '^2\. ' | grep -qF 'leaving out only the cases that passed in step 4' && printf '%s\n' "$proc" | grep -E '^4\. ' | grep -qF 'local testing step 8' && printf '%s\n' "$proc" | grep -E '^4\. ' | grep -qF 'the step 4 cases included' && ! grep -qF 'An initial clean run needs no duplicate launch' "$s" && grep -qx '## Phase-end procedure' "$s" && grep -qF '| `--phase-end --review FILE` |' "$s" && ! printf '%s\n' "$d" | grep -qE '^[-+](1|3|5)\. ' && ! grep -nP '[ \t]+$|\r' "$s" && echo SHARED_OK</automated>
    <automated>r=.planning/ROADMAP.md && base="$(git merge-base HEAD origin/dev)" && d="$(git diff "$base" -- "$r")" && ns="$(git diff --numstat "$base" -- "$r")" && awk '/^### Phase 999\./{n++} END{exit n!=13}' "$r" && test "$(printf '%s' "$ns" | cut -f1,2 | tr '\t' ' ')" = '0 10' && printf '%s\n' "$d" | grep -q '^-### Phase 999\.6:' && printf '%s\n' "$d" | awk '/^-### /{n++} END{exit n!=1}' && test "$(awk '/^### Phase 999\.7:/{print p2 "|" p1; exit} {p2=p1; p1=$0}' "$r")" = '- [ ] TBD (promote with /gsd-review-backlog when ready)|' && echo ROADMAP_OK</automated>
    <automated>base="$(git merge-base HEAD origin/dev)" && names="$(git diff --name-only "$base" -- . ':(exclude).planning/quick/261217-wdh-add-a-focused-first-run-of-new-game-wind' ':(exclude).planning/STATE.md')" && test "$(printf '%s\n' "$names" | LC_ALL=C sort | tr '\n' ' ')" = '.planning/ROADMAP.md docs/workflow/local-testing.md docs/workflow/shared-game-tests.md ' && ph="$(git diff --name-only "$base" -- .planning/phases)" && test -z "$ph" && echo SCOPE_OK</automated>
    <automated>out="$(node src/godot-game/tools/verification/check.cjs --group docs 2>&1)"; code=$?; printf '%s\n' "$out" | tail -n 25; test "$code" -eq 0 && printf '%s\n' "$out" | grep -Eq '^PASS ([0-9]+)/\1 selected obligations'</automated>
  </verify>
  <acceptance_criteria>
    - At the base the first command fails: there is no `local-testing.md#phase-workflow` link, and `An initial clean run needs no duplicate launch` occurs once. After the task it prints `SHARED_OK`.
    - Procedure steps still read `1 2 3 4 5`, and steps 1, 3 and 5 are unchanged in `git diff`. Step 2 links `local-testing.md#phase-workflow`, uses `--case ID[,ID] --review FILE` and skips only the step 4 passes. Step 4 names local testing step 8 and includes the step 4 cases. The `--phase-end --review FILE` table row is still present.
    - At the base the roadmap command fails (14 backlog headings, empty numstat). After the task it prints `ROADMAP_OK`: 13 backlog headings, numstat `0 10`, exactly one removed `###` heading (999.6), and one blank line between the 999.5 TBD line and the 999.7 heading.
    - `SCOPE_OK`: outside this task's quick folder and STATE.md, only the three files differ from the base, and nothing under `.planning/phases/` changed.
    - The docs group prints `PASS n/n selected obligations` with n at least 40 on the final tree and exits 0.
  </acceptance_criteria>
  <done>The command-level procedure follows local-testing steps 4, 5 and 8 using only existing runner options. The roadmap backlog has 13 entries with 999.6 gone and every other entry unchanged. The docs group passes on the final tree, the second task commit exists, and the cleanup dry run is recorded.</done>
</task>

</tasks>

<threat_model>
## Trust Boundaries

| Boundary | Description |
|----------|-------------|
| workflow docs -> later agents | Agents run phase-end testing exactly as docs/workflow/local-testing.md and shared-game-tests.md say. A wrong or contradictory step changes what evidence a phase claims |
| earlier run results -> pass credit | Step 5 now skips step 4 passes, so a result from one run is counted with another run's result |
| planning edits -> dated records | Quick and phase records under .planning/ are immutable history |

## STRIDE Threat Register

No dependency is installed, and no code, network, credential or user input is involved. ASVS level 1.

| Threat ID | Category | Component | Severity | Disposition | Mitigation Plan |
|-----------|----------|-----------|----------|-------------|-----------------|
| T-261217-wdh-01 | Repudiation | local-testing.md steps 4, 5 and the no-repairs paragraph: a step 4 pass on older code is counted toward the final pass | medium | mitigate | Step 4 ends only when every step 4 case passes on the current code (L-05). The no-repairs paragraph requires the same build. Step 8 reruns every selected case, step 4 cases included, after repairs. Task 1 gates check the three sentences |
| T-261217-wdh-02 | Tampering | local-testing.md and shared-game-tests.md disagree, so an agent runs the whole selection first | low | mitigate | Task 2 rewrites procedure steps 2 and 4 to the same order and links local-testing.md#phase-workflow; the SHARED_OK gate checks it |
| T-261217-wdh-03 | Denial of service | A renamed heading breaks the #phase-workflow or #phase-end-procedure links (DOC_ANCHOR), and agents lose the route | low | mitigate | Both headings stay byte-identical (gates); the docs group runs after each task |
| T-261217-wdh-04 | Tampering | Dated records under .planning/phases or .planning/quick are rewritten while step numbers are updated | medium | mitigate | The SCOPE_OK gate allows only the three files outside this task's quick folder and STATE.md, and nothing under .planning/phases |
| T-261217-wdh-05 | Information disclosure | Removing 999.6 loses the evidence of proposal P-05 | low | accept | The proposal stays in the dated quick record 261206-qdh, section 7, and in this task's CONTEXT; the creator chose to discard the rest |
| T-261217-wdh-SC | Tampering | npm/pip/cargo installs | high | mitigate | No package install task exists in this plan; the package-legitimacy gate applies to any install added during execution |
</threat_model>

<verification>
Multi-source coverage audit (every item is covered; nothing is deferred):

| Source | Item | Task |
|--------|------|------|
| GOAL | Focused first run before the full selected-set run; retire backlog 999.6 | 1, 2 |
| REQ | QUICK-261217-WDH | 1, 2 |
| CONTEXT L-01 | New step 4 with 4a and 4b, old 4 to 7 renumbered 5 to 8 | 1 |
| CONTEXT L-02 | 4a: tests without a game window for the changed or added code, and the new or changed tests | 1 |
| CONTEXT L-03 | 4b: new or changed game-window cases, in run groups, with the review file | 1 |
| CONTEXT L-04 | Fix and rerun until pass or recorded cause | 1 |
| CONTEXT L-05 | Rerun an already-passed step 4 case when a fix changes code it covers; end only when passes are current | 1 |
| CONTEXT L-06 | Steps 1 and 2 unchanged (step 3 too) | 1 (diff gate) |
| CONTEXT L-07 | Step 5 skips step 4 passes; recorded-cause failures run (orchestrator decision 2) | 1, 2 |
| CONTEXT L-08 | Step 8 affected first, then all others including step 4 cases; single-run preference dropped | 1, 2 |
| CONTEXT L-09 | No-repairs rule restated with the same-build condition | 1, 2 |
| CONTEXT L-10 | No amendment paragraph; D-49 reference now step 5 and 2026-11-30 reference now step 7; dated records untouched | 1, 2 (scope gate) |
| CONTEXT L-11 | Delete the whole 999.6 section; no renumbering | 2 |
| CONTEXT discretion | Wording of steps 4, 4a, 4b, 5, 8 and the no-repairs paragraph; 4a phrasing reuses "pure tests", "headless cases", "declared inputs" | 1 |
| RESEARCH | Evidence paragraph links the step 4 focused runs (line 76) | 1 |
| RESEARCH | shared-game-tests.md Phase-end procedure aligned with --case (Open Question 1, orchestrator decision 1) | 2 |
| RESEARCH | Pitfalls: anchor kept, single-run preference removed, recorded-cause rule, same-build condition, history untouched, no amendment, one blank line in the roadmap | 1, 2 (gates) |

Excluded, not gaps: 999.6 part (2), discarded by the creator; the 999.17 line reference (another backlog item); the step-free summaries in PROJECT.md, REQUIREMENTS.md, verification.md, ai-collaboration.md, pre-phase5-testing.md and the Phase 3 page lan-foundation-checks.md; dated records under .planning/phases and .planning/quick.

Run order: Task 1 runs its grep gate and the docs group once. Task 2 runs its three grep gates, then the docs group once on the final tree. No `--pr`, phase-end, full or game-window run (docs-only change).
</verification>

<success_criteria>
- The local-testing.md Phase workflow reads 1 to 8. Step 4 holds 4a and 4b and the step 4 repair rules. Step 5 skips step 4 passes, and step 8 runs the affected cases first, then the rest. The no-repairs paragraph names the step 4 plus step 5 pass on the same build. There is no new amendment paragraph, and the amendment step references read step 5 and step 7.
- The shared-game-tests.md Phase-end procedure steps 2 and 4 follow the same order with existing runner options only. Both anchors resolve.
- .planning/ROADMAP.md loses exactly the 10 lines of the 999.6 section and keeps 13 backlog sections.
- `node src/godot-game/tools/verification/check.cjs --group docs` passes on the final tree.
- Two task commits exist. Nothing is pushed.
</success_criteria>

<output>
Create `.planning/quick/261217-wdh-add-a-focused-first-run-of-new-game-wind/261217-wdh-SUMMARY.md` when done. It must hold:
- The new text of steps 4 (with 4a and 4b), 5 (first sentence), 8, the no-repairs paragraph, and procedure steps 2 and 4.
- Each gate command's result line (LOCAL_TESTING_OK, SHARED_OK, ROADMAP_OK, SCOPE_OK) and both docs group summary lines (`PASS n/n selected obligations` with the summary path) and the tested revision.
- The two commit hashes.
- The cleanup dry-run free-space line and summary.
- Notes. Every other part of 999.6, notably part (2), was discarded by the creator, not deferred. Editing local-testing.md changes the input hash of the legacy `lan-checks` route, which the stale Phase 3 review (backlog 999.16) already blocks; the `game-tests` route is unaffected. The runner has no option that leaves cases out, so the procedure names the remaining cases with `--case`; this is an observation, and no backlog item is filed.
- For the orchestrator's STATE row: link the SUMMARY file, not the folder.
</output>
