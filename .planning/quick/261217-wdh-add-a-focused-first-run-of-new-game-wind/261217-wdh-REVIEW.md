---
phase: 261217-wdh-add-a-focused-first-run-of-new-game-wind
reviewed: 2026-12-17T00:00:00Z
depth: quick
files_reviewed: 3
files_reviewed_list:
  - docs/workflow/local-testing.md
  - docs/workflow/shared-game-tests.md
  - .planning/ROADMAP.md
findings:
  critical: 1
  warning: 5
  info: 4
  total: 10
status: issues_found
fixes_applied: 2026-12-18
fix_commit: 958b1abc
fix_status: all_fixed
---

# Quick Task 261217-wdh: Code Review Report

**Reviewed:** 2026-12-17
**Depth:** quick (docs-only change; every changed passage read in full and checked against `src/godot-game/tools/game-tests/check.cjs` and `catalog.cjs` `select()`)
**Files Reviewed:** 3
**Status:** issues_found

## Summary

The diff `094408dd..HEAD` makes three changes. It adds a focused step 4 (4a and 4b) to the local-testing phase workflow and renumbers the old steps 4–7 as 5–8. It rewrites shared-game-tests phase-end steps 2 and 4 to match. It deletes ROADMAP backlog item 999.6.

These parts are correct:
- The two amendment step references now point at the right steps: D-49 points at step 5, which holds the participant rule, and 2026-11-30 points at step 7, which holds the cleanup sentence.
- Both anchors resolve: `local-testing.md#phase-workflow` and `shared-game-tests.md#phase-end-procedure`.
- Nothing outside the frozen history in `.planning/` cites the old step numbers.
- The 999.6 section is gone cleanly. 999.5 and 999.7 are intact, and no live file refers to 999.6.
- Every runner option the new text names exists in `check.cjs` `parse()`: `--case`, `--failed`, `--phase-end` and `--review`. The claim "the runner has no option that leaves cases out" is true.

One real contradiction remains, though. The no-repairs paragraph justifies combining step 4 and step 5 passes "because both ran on the same build". That claim is false whenever step 4 itself had a fix. It also conflicts with the rule that earlier passing evidence is not reused before Phase 11. Several other rules are ambiguous enough that a future agent would carry them out differently from the creator's intent.

## Narrative Findings (AI reviewer)

## Critical Issues

### CR-01: The "same build" justification is false when step 4 has a fix, and "without repairs" has two readings that lead to opposite actions

**File:** `docs/workflow/local-testing.md:16`, `docs/workflow/local-testing.md:24`, `docs/workflow/local-testing.md:83`, `docs/workflow/shared-game-tests.md:24`

**Issue:** Step 4 asks for a rerun of an already-passed step 4 case only "If a fix changes code that an already-passed step 4 case covers". So a step 4 case whose covered code a fix did not touch keeps its pass from the earlier commit. Every fix makes a new commit, because `check.cjs` `codeReview()` (lines 65–72) needs a clean tree and a review whose `revision` equals `HEAD` for any tier 3 case.

Line 24 then says the step 4 passes and the step 5 run together supply the final selected-set pass "because both ran on the same build". When step 4 had any fix, that is false: the run reports carry different `revision` values. The last sentence of step 4, "every step 4 case passes on the current code", can be read in two ways. It could mean on the current `HEAD`, which forces a full rerun of step 4 after every fix. Or it could mean the case's covered code is unchanged, which makes the line 24 claim false. Both readings fit the text.

Line 24's condition "passes without repairs" is also ambiguous:
- **No repairs anywhere, step 4 included:** any step 4 fix forces step 8, which reruns the whole selection. That defeats the creator's skip decision in CONTEXT ("The first run of the selected set skips the cases that already passed in step 4").
- **No repairs after step 5:** a final pass is assembled from runs on different revisions. Line 83 forbids that before Phase 11 ("earlier passing evidence is history and every selected case is executed afresh"). It also contradicts the "same build" wording.

The plan's own threat entry T-261217-wdh-01 relies on the "same build" sentence as its mitigation, so the mitigation does not hold.

**Fix:** Pick one rule and state it in both places. To match the creator's decisions (rerun only the affected step 4 cases, skip passes in step 5), drop the false "same build" justification. Say instead that the combination counts because every step 4 case whose covered code changed after its pass was rerun. For example, at line 24:
```markdown
When the step 5 run passes and no repair follows it, the step 4 passes and the step 5 run together supply the final selected-set pass; a repair made inside step 4 does not count as a repair here, because step 4 reran every step 4 case whose covered code that repair changed. Do not launch the selected set again merely to duplicate the result.
```
Also change "passes on the current code" in step 4 to "has a pass that no later fix to its covered code has superseded". Then add an exception to line 83 for step 4 passes within the same phase-end. Mirror the wording in shared-game-tests step 4.

## Warnings

### WR-01: Running step 5 with `--case` drops the selection reasons and omissions that the docs say the report records

**File:** `docs/workflow/shared-game-tests.md:22`, `docs/workflow/local-testing.md:79`

**Issue:** Shared-game-tests step 2 now runs the step 4 cases and "every other selected case" with `--case ID[,ID]`. In `catalog.cjs` `select()` (lines 649–659), a mode other than `phase-end` sets every reason to the literal `'case'`. Each omitted row gets `'outside the case selection'`, and the impact reasons (`Critical smoke`, `due in this phase`, `declared input changed`, `affected by …`) are lost. `check.cjs` line 128 also writes `phase`, `baseCommit` and `changes` only in `phase-end` mode.

Two passages still promise those fields. Step 2 of the same page says, right after the new sentences, "The runner records its selection, reasons and omissions before work starts". Local-testing line 79 says "The report shows selection reasons, importance, run-group membership, … and omissions". Neither holds for the new procedure, which in practice always takes the `--case` path (see IN-03).

**Fix:** Say that the selection declared in step 3 carries the reasons and omissions. Agents should get it from a `phase-end` selection (`selection.json`, or a dry `select()` like 07-31-PLAN step 2) and keep it with the `--case` run reports. Reword "The runner records its selection, reasons and omissions" so that it applies only to `--phase-end`. The alternative is a runner option that runs a `phase-end` selection minus listed cases, but that is out of scope for a docs task.

### WR-02: The new `--phase-end --review FILE` sentence leaves out `--phase N`, so the runner falls back to Phase 5

**File:** `docs/workflow/shared-game-tests.md:22`

**Issue:** The new sentence reads "When no case passed in step 4, `--phase-end --review FILE` runs the whole selection." `check.cjs` line 114 passes `options.phase ?? options.value`, and `select()` line 613 defaults `phase` to 5. For any phase after 5, an agent who copies this command loses the `owner === phase` / `acceptancePhase === phase` ("due in this phase") cases. Changed declarations or inputs may still catch some of them. The table note at line 17 mentions `--phase N`, but the procedure step, which agents copy, states the command without it, and the sentence's claim that it "runs the whole selection" is false.

**Fix:**
```markdown
When no case passed in step 4, `--phase-end --phase N --review FILE` (N is the current phase) runs the whole selection.
```

### WR-03: Unclear whether step 8's first part repeats the step 7 focused rerun on the same build

**File:** `docs/workflow/local-testing.md:21-22`, `docs/workflow/shared-game-tests.md:24`

**Issue:** Step 7 already reruns the failed, blocked and newly affected cases on the repaired build, and step 8 begins "After the focused repair checks pass". Step 8 then says "First run the cases the repairs affect; when they pass, run all the other selected cases". Shared-game-tests step 4 spells this out as a separate `--case` launch after `--failed REPORT` "plus any newly affected cases" has passed. Read literally, an agent launches the same affected cases twice on the same commit. That conflicts with the document's own rule against launching "merely to duplicate the result" (line 24). The other reading, in which the step 7 pass is step 8's first part, is not stated anywhere.

**Fix:** Say explicitly which reading applies. If the creator's "Final rerun should run first affected cases" means the step 7 focused pass is the first part, write: "The step 7 focused run on the final repaired build is the first part of this pass; when it passes, run all the other selected cases, the step 4 cases included." If a fresh launch is intended, say that the repeat is deliberate.

### WR-04: "Recorded cause" is undefined, and a recorded-cause failure has no way out of the step 7 loop

**File:** `docs/workflow/local-testing.md:16`, `docs/workflow/local-testing.md:19`, `docs/workflow/local-testing.md:21`

**Issue:** Step 4 may end with "each remaining failure has a recorded cause". Step 5 then runs that case again, and on the same build it will fail again. Its failure goes into the step 7 repair cycle, which says "Repeat the repair cycle until these pass" and has no recorded-cause exit. So a known failure, such as an engine defect in `engine-defects.md` or an out-of-phase bug filed under `unattended-decisions.md`, can leave the phase in an endless loop. It may also make the agent conclude the case may be dropped, which `unattended-decisions.md:87` forbids. The page never says what counts as a recorded cause or where it is recorded.

**Fix:** Define the term once, for example: "a cause recorded in the phase record with its evidence, such as a filed game bug or a listed engine defect". State how steps 5, 7 and 8 treat such a case: it runs and its failure is reported, but it does not hold the repair cycle open. Otherwise, remove the recorded-cause exit from step 4.

### WR-05: Rerunning a 4b case after a fix needs a renewed code review, and neither page says so

**File:** `docs/workflow/local-testing.md:16-18`, `docs/workflow/shared-game-tests.md:22`

**Issue:** A step 4 fix makes a new commit. `check.cjs` `codeReview()` rejects any tier 3 selection unless `review.revision === HEAD`, the tree is clean and `status === 'clean'`. Shared-game-tests step 2 says only "Fix and rerun step 4 failures with `--failed REPORT` or `--case` until step 4 ends". The renewed review appears only in step 4 of that page ("on the repaired, reviewed commit"). An agent who hits the gate in step 4 has two choices: invent a re-review procedure, or simply edit `revision` in the JSON. The second quietly defeats local-testing step 2.

**Fix:** In step 4 of local-testing, or step 2 of shared-game-tests, add: "After a step 4 fix, review the fix and renew the review file for the new commit before rerunning a 4b case, as for the repair cycle."

## Info

### IN-01: Newly affected cases picked up during step 4 have no clear status

**File:** `docs/workflow/local-testing.md:16`, `docs/workflow/local-testing.md:19`

**Issue:** Step 4 applies step 7, which includes "newly affected scenarios if a repair changes their behavior". Those cases may be outside the step 4 set, for example an unchanged regression. It is unclear whether one that passes during step 4 counts as "passed in step 4" and is skipped in step 5. Step 4 also has its own narrower rerun rule ("code that an already-passed step 4 case covers"), which partly duplicates step 7.

**Fix:** State that only the 4a and 4b cases are step 4 cases, and that other cases run during step 4 are still run in step 5.

### IN-02: Step 4a has no runner command, and "pure tests that cover the code" does not map to a catalog case

**File:** `docs/workflow/local-testing.md:17`, `docs/workflow/shared-game-tests.md:22`

**Issue:** Shared-game-tests step 2 gives `--case` commands for 4b but none for 4a. The runner runs pure tests only as the whole `basic.pure` case (`--tier 1`, or `--case basic.pure`). A subset run through `dotnet test --filter` does not produce a catalog pass. Without a stated command, an agent may treat a subset run as "basic.pure passed in step 4" and skip `basic.pure` in step 5.

**Fix:** Name the commands: `--case basic.pure,<headless/verification IDs>` (or `--tier 1` plus `--case …`). Add that only catalog cases that pass through the shared runner count as step 4 passes.

### IN-03: The `--phase-end` fallback in shared-game-tests step 2 is almost never reachable

**File:** `docs/workflow/shared-game-tests.md:22`

**Issue:** "When no case passed in step 4" needs every 4a and 4b case, `basic.pure` included, to end with a recorded-cause failure. In practice, step 5 always goes through `--case`, so the WR-01 loss of reasons happens on every run.

**Fix:** Keep the fallback, but make the `--case` path the documented default and handle the evidence as WR-01 describes.

### IN-04: The local-testing summary in verification.md does not mention the new focused step

**File:** `docs/workflow/verification.md:5`

**Issue:** The summary says "review/fix its code, then use grouped … game runs … Collect failures, batch repairs, check failed/blocked/newly affected cases, then rerun the entire selected set". It does not mention the step 4 focused run, the skip in step 5, or the affected-first final pass. It does not contradict them, but an agent reading only this entry point would miss them. The file is outside this review's scope list but cites the changed workflow.

**Fix:** Insert "run the new or changed code's tests first (local testing step 4), then the rest of the selection" into the summary sentence.

## Fixes applied

Commit `958b1abc` (`docs(261217-wdh): fix review findings in the focused step 4 workflow`). Docs check: `node src/godot-game/tools/verification/check.cjs --group docs` printed PASS 40/40.

- **CR-01: fixed.** Removed the "same build" claim. Both pages now say that a step 4 pass counts toward the final pass as long as no later fix changes code its case covers, and that step 4 reruns any such case. Fixes made inside step 4 are not repairs. The record names each run's tested commit. The evidence paragraphs now say "each run's tested commit", and the reuse sentence points to the step 4 rules.
- **WR-01: fixed.** Shared-game-tests step 2 now says that with `--case`, the reasons and omissions are the ones recorded in local testing step 3. Only `--phase-end` records its own selection, reasons and omissions.
- **WR-02: fixed.** The fallback now reads `--phase-end --phase N --review FILE` (N is the current phase).
- **WR-03: fixed.** Step 8 and shared step 4 now say that if the last focused rerun already passed the affected cases on the final commit, it counts as the first part and is not launched again.
- **WR-04: fixed.** Step 4 defines a recorded cause: a cause outside the phase's code, written in the phase record with its evidence. Such a case still runs in step 5 and later. Step 7 now ends on "pass or recorded cause".
- **WR-05: fixed.** Step 4 and shared step 2 say that every fix is a new commit. A game-window case reruns only with a clean review of that exact commit. The fix must be reviewed; the revision in the old file must never just be edited.
- **IN-01: fixed.** A case that reruns in step 4 because a fix affected it counts as a step 4 case.
- **IN-02: fixed.** Shared step 2 now names the 4a commands: `--case basic.pure`, `--group verification.NAME` and `--case ID[,ID]`. It also says that only cases passing through the runner count as step 4 passes.
- **IN-03: fixed** by the WR-01 change.
- **IN-04: fixed.** The summary in `docs/workflow/verification.md` now names the focused first run and the order of the final rerun, which starts with the cases the repairs affect.

---

_Reviewed: 2026-12-17_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: quick_
