---
phase: quick-261217-wdh
verified: 2026-12-17T23:10:00Z
status: passed
score: 10/10 must-haves verified
covered_files:
  - ".planning/ROADMAP.md"
  - ".planning/quick/261217-wdh-add-a-focused-first-run-of-new-game-wind/261217-wdh-PLAN.md"
  - ".planning/quick/261217-wdh-add-a-focused-first-run-of-new-game-wind/261217-wdh-SUMMARY.md"
  - "docs/workflow/local-testing.md"
  - "docs/workflow/shared-game-tests.md"
covered_digest: "v4:sha256:387e7004cfc564d320701b17b9bee1ac2fdb136f69d37959f1ad63487e5942b6"
behavior_unverified: 0
overrides_applied: 0
---

# Quick Task 261217-wdh: Focused first run and retiring backlog 999.6 Verification Report

**Goal:** Add a focused first run (new step 4: 4a no-window tests for the changed code, 4b new or changed game-window cases) before the full selected-set run in docs/workflow/local-testing.md, renumber steps 4 to 7 as 5 to 8 with consistent cross-references (including the shared-game-tests.md Phase-end procedure), and delete backlog item 999.6 from .planning/ROADMAP.md.
**Verified:** 2026-12-17
**Status:** passed
**Re-verification:** No, initial verification
**Branch / HEAD:** `feature/261217-wdh-focused-first-run` at `5c1f07fc` (base `094408dd`, the merge-base with origin/dev). Commits `449bdbd5` and `5c1f07fc` exist. The only uncommitted content is this task's untracked quick folder.

## Goal Achievement

### Observable Truths

| # | Truth | Status | Evidence |
| --- | --- | --- | --- |
| 1 | The Phase workflow has eight numbered steps; steps 1 to 3 are byte-identical to the base | VERIFIED | The section's numbered lines read `1 2 3 4 5 6 7 8`. `git diff 094408dd` touches no `1. `, `2. ` or `3. ` line (LOCAL_TESTING_OK rerun). |
| 2 | Step 4 runs 4a (no-window tests for the new or changed code, plus the new or changed tests) and then 4b (new or changed game-window cases, in run groups, with the review file) before the first selected-set run | VERIFIED | local-testing.md lines 16 to 18: step 4 says "Before the first run of the selected set ... first 4a and then 4b". There is exactly one `**4a.**` bullet and one `**4b.**` bullet, and 4b links `shared-game-tests.md#phase-end-procedure`. |
| 3 | Step 4 fixes and reruns until pass or recorded cause, reruns an already-passed case when a fix changes code it covers, and ends only when passes are current | VERIFIED | Line 16 holds all three clauses, including "If a fix changes code that an already-passed step 4 case covers, rerun that case in step 4" and "ends only when every step 4 case passes on the current code". |
| 4 | Step 5 skips only the cases that passed in step 4 and keeps every rule of the old step 4 | VERIFIED | Line 19 starts "skip the cases that passed in step 4 ... including a step 4 case that ended with a recorded-cause failure". The diff shows the rest of the old step 4 text unchanged (process reuse, resets, participants, window slots, `WINDOW_SLOT_EXHAUSTED`, `DRIVER_MOUSE_POINT_NOT_OWNED`). |
| 5 | Step 8 runs the cases the repairs affect first, then every other selected case including the step 4 cases; the single-game-run preference is gone | VERIFIED | Line 22 reads "First run the cases the repairs affect; when they pass, run all the other selected cases, the step 4 cases included." `Prefer one game run` is absent. |
| 6 | The no-repairs paragraph says the step 4 passes and the step 5 run together supply the final pass because both ran on the same build | VERIFIED | Line 24 has that text. The old sentence `When the initial selected-set run passes` is absent. |
| 7 | No new amendment paragraph; the D-49 amendment points at step 5 and the 2026-11-30 amendment points at step 7 | VERIFIED | The `**Amendment` count is still 3. Line 7 reads "Where step 5 or the Critical definition", and line 9 reads "The amended passages are step 7 and the first evidence paragraph." Both targets are correct: the participant rule is in step 5, and the cleanup link and `--failed` sentence are in step 7. |
| 8 | The shared-game-tests.md Phase-end procedure runs the step 4 cases first and then the rest with `--case`, and its repair step ends with the step 8 order; both anchors still resolve | VERIFIED | SHARED_OK rerun. Step 2 links `local-testing.md#phase-workflow`, uses `--case ID[,ID] --review FILE` and leaves out only the step 4 passes. Step 4 names "local testing step 8" and "the step 4 cases included". Steps 1, 3 and 5 are unchanged. The headings `## Phase workflow` and `## Phase-end procedure` are byte-identical, so the inbound links from unattended-decisions.md:91 and cleanup.md still resolve. The cited runner options (`case`, `failed`, `review`, `phase-end`) exist in game-tests/check.cjs lines 14 to 19. |
| 9 | ROADMAP.md no longer holds the 999.6 section; the other 13 backlog sections are unchanged and not renumbered | VERIFIED | ROADMAP_OK rerun: 13 `### Phase 999.` headings, numstat `0 10`, exactly one removed heading (999.6), and one blank line between the 999.5 TBD line and the 999.7 heading. No `999.6` reference remains outside the dated records. |
| 10 | The docs group prints PASS n/n on the final tree | VERIFIED | Not rerun, as the caller instructed. Corroborated from the run's own artifact: `.local/runs/verification/710fb672-.../summary.json` has `status: pass` and `revision: 5c1f07fc...` (= HEAD), with 40 selected, 40 results `pass` and 0 failures. The only change since then is the untracked quick folder, which the documentation validator does not own (`DocumentationValidator.IsOwned`). |

**Score:** 10/10 truths verified (0 present but behavior-unverified)

### Required Artifacts

| Artifact | Expected | Status | Details |
| --- | --- | --- | --- |
| `docs/workflow/local-testing.md` | Eight-step workflow with the focused step 4 (4a, 4b) | VERIFIED | Contains `**4b.**`. The diff is limited to lines 7, 9, 16 to 24 and 79 (the evidence paragraph now links the step 4 focused runs). |
| `docs/workflow/shared-game-tests.md` | Phase-end procedure in the new order | VERIFIED | Contains `local-testing.md#phase-workflow`. Only steps 2 and 4 changed. |
| `.planning/ROADMAP.md` | Backlog without 999.6 | VERIFIED | Exactly the 10 lines of the 999.6 section were removed. |

### Key Link Verification

| From | To | Via | Status |
| --- | --- | --- | --- |
| local-testing.md step 4b | shared-game-tests.md#phase-end-procedure | Markdown link | WIRED (heading present once, link present) |
| shared-game-tests.md procedure step 2 | local-testing.md#phase-workflow | Markdown link | WIRED |
| unattended-decisions.md:91, cleanup.md:30 | the unchanged `## Phase workflow` and `## Phase-end procedure` headings | Heading-slug anchors (DOC_ANCHOR) | WIRED (headings unchanged; the docs group passed) |

### Cross-reference sweep (renumbering consistency)

A repository-wide grep outside `.planning/phases`, `.planning/quick` and `.planning/milestones` found `step 4` to `step 8` citations only inside local-testing.md and shared-game-tests.md, and every one points at the right step after renumbering. The other pages that link local-testing.md (verification.md, ai-collaboration.md, pre-phase5-testing.md, code-review.md, PROJECT.md, REQUIREMENTS.md, ROADMAP.md lines 14, 16 and 56) cite no step number. The dated records are left untouched, as L-10 requires (SCOPE_OK rerun).

### Behavioral Spot-Checks

| Behavior | Command | Result | Status |
| --- | --- | --- | --- |
| Task 1 grep gate | the plan's Task 1 `<automated>` command | `LOCAL_TESTING_OK` | PASS |
| Procedure gate | the plan's Task 2 command 1 | `SHARED_OK` | PASS |
| Roadmap gate | the plan's Task 2 command 2 | `ROADMAP_OK` | PASS |
| Scope gate | the plan's Task 2 command 3 | `SCOPE_OK` | PASS |
| Docs group on HEAD | read the existing summary.json (not rerun) | status pass, 40/40, revision = HEAD | PASS |

### Probe Execution

Not applicable. The plan declares no probes, and this is a docs-only change.

### Requirements Coverage

| Requirement | Source Plan | Status | Evidence |
| --- | --- | --- | --- |
| QUICK-261217-WDH | 261217-wdh-PLAN.md | SATISFIED | Truths 1 to 10. Locked decisions L-01 to L-11 from CONTEXT.md are each reflected in the text (see the evidence column above). The creator's later answers in the spawning session match: step 4 splits into 4a then 4b; the full run does not repeat the step 4 passes; step 4 reruns covered cases after a fix; the final rerun runs the affected cases first and then all others; the text is edited in place with no amendment. |

### Anti-Patterns Found

| File | Line | Pattern | Severity | Impact |
| --- | --- | --- | --- | --- |
| (added lines of the diff) | n/a | TBD/FIXME/XXX/TODO/HACK | none found | None |
| `.planning/ROADMAP.md` (backlog 999.17) | 857 | Cites `local-testing.md:33` for the phrase "the runner's declared inputs" | Info | This citation was already off at the base: line 33 did not contain that phrase there. The insertion moves the nearby paragraph to line 36. The plan explicitly excludes it as another backlog item's text. Not a gap. |
| `261217-wdh-SUMMARY.md` | 81, 85 | Relative links into `.local/runs/...` that will not resolve from the quick folder | Info | The documentation validator does not own `.planning/quick` files, so no check fails. The links go dead after cleanup in any case. |

### Human Verification Required

None. Every truth is a text property of committed files and was checked mechanically.

### Gaps Summary

No gaps. The workflow now has a focused step 4 (4a, then 4b) before the selected-set run, with step 5 skipping the step 4 passes and step 8 running the affected cases first. The step references in both pages and in the two amendments are consistent. The Phase-end procedure follows the same order using only runner options that exist. Backlog 999.6 is removed and nothing else in the roadmap changed.

---

_Verified: 2026-12-17_
_Verifier: Claude (gsd-verifier)_
