---
phase: quick-261206-qdh
verified: 2026-12-07T07:12:00Z
status: passed
score: 11/11 must-have truths verified
covered_files:
  - .planning/quick/261206-qdh-analyse-all-phase-7-claude-code-sessions/261206-qdh-PLAN.md
  - .planning/quick/261206-qdh-analyse-all-phase-7-claude-code-sessions/261206-qdh-REPORT.md
  - .planning/quick/261206-qdh-analyse-all-phase-7-claude-code-sessions/261206-qdh-SUMMARY.md
covered_digest: "v4:sha256:e00dd560029b072d7fac24ddb898dc9890123a6f7cb421a24dc3c91e4b5b4122"
behavior_unverified: 0
overrides_applied: 0
re_verification:
  previous_status: gaps_found
  previous_score: 10/11
  gaps_closed:
    - "Line 292: the subject is now 'the Phase 7 drivers of the game-window cases'"
  gaps_remaining: []
  regressions: []
advisory:
  - finding: "Line 391 ties the final pass to a game-code failure of the first full run. Step 7 of local-testing.md requires the final pass after any repair that follows the first full run, and the paste-ready text of P-02 acts only 'If the final pass fails'. So the lead of the line (both fixes together save no more than P-02 alone) holds on a wider ground than the line gives, as long as the first full run needs a repair."
    category: other
    reason: "Wording; the conclusion of the line holds (kept from round 3)"
    evidence_status: "checked against docs/workflow/local-testing.md step 7 and the paragraph under it, and against block P-02"
  - finding: "Line 388 gives steps 3 to 5 as the source of 'the first run with a game window is the entire selected set'. The steps describe it; the words 'initial selected-set run' stand in the paragraph under step 7."
    category: other
    reason: "Citation precision; the document supports the reading (kept from round 2, left on purpose)"
    evidence_status: "checked against docs/workflow/local-testing.md"
  - finding: "The ranked table of 6.2 (line 284) shows the P-05 bound of 5.2 h above the measured 2.5 h of P-04 with no mark in the row. The lead (line 275) and the block (lines 390-391) say it is an untried bound that adds nothing with P-02."
    category: other
    reason: "A reader who looks only at the table can rank P-05 too high (kept from round 2; the table is written by a script and was left on purpose)"
    evidence_status: "text of the report"
  - finding: "Lines 289-290: 18.3 h reached and 72.6 h not reached sum to 90.9 h against 90.8 h for the stage. At full precision 18.26 + 72.56 = 90.82."
    category: other
    reason: "Rounding (kept from round 2, left on purpose)"
    evidence_status: "recomputed in round 2 from data/stops.json and data/stages.json"
---

# Quick task 261206-qdh: Phase 7 session analysis - Verification Report

**Task goal:** Analyse all Phase 7 Claude Code sessions and find out why the phase took almost a week. One report with only useful information, a score for every part of the session and for the AI model, and answers to three questions: is Opus 5.5 at medium effort enough, how to make phase execution faster, and which redundant steps strict rules could remove.
**Verified:** 2026-12-07T07:12:00Z
**Status:** passed
**Re-verification:** Yes - check of commit `16cf4e4` on top of `f65b4be`, after the third round. This is the final record.

The one gap of the third round is closed, and the four lines that commit `16cf4e4` changed hold against their sources. All eleven truths are verified. No human verification item is open. Four advisories remain; none is a wrong statement.

This check covered only the four changed lines. Line numbers in this part refer to the report at `16cf4e4` (491 lines); lines 1 to 399 keep the numbers they had at `f65b4be`.

## Check of commit `16cf4e4` (2026-12-07T07:12:00Z)

`git diff f65b4be 16cf4e4 -- .planning/quick` shows the report only: line 292, line 391, line 393 and the paste-ready text of P-05 (lines 395 to 404).

| Line | Statement | Source | Result |
| --- | --- | --- | --- |
| 292 | "Before Run 1 the Phase 7 drivers of the game-window cases had run only in their own self-tests, without a game." | Round 3, raw logs: no call started a `phase07.solo`, `phase07.lan` or `phase07.inspection` case before the Run 1 launch; the two calls that named such a group were refused by the runner (`gated`). The 38 calls that ran the game were for the two headless drivers, which the line no longer covers. | holds; gap closed |
| 393 | The three groups of the record took about 12 minutes together in Run 1 | Groups table of Run 1 in `07-RENDERED-EVIDENCE.md` at `b51ac9b`: 65.165 + 515.726 + 124.119 = 705.0 s | holds |
| 393 | "where one stopped at its failures" | `gameplay-checks.headless` took 65.2 s in Run 1 with 2 failures. Its case `gameplay-checks.core.permissions` failed there at the rule `foundation-native-methods` (F22). The same case alone, passing, took 1,148.9 s (repair round 29, run `3afc5148`), and the group took 1,125.9 s in Run 8, where all its cases passed. | holds |
| 393 | "about 30 minutes in Run 8" | Groups line of Run 8: 1,125.9 + 520.4 + 136.1 = 1,782.4 s = 29.7 min | holds |
| 393 | "three groups of the record" | The three names are rows of the Groups table of Run 1 | holds; advisory 3 of round 3 resolved for this line |
| 391 | "With the three groups named under `Not reached` run first" | Same three groups as line 393; the rest of the line did not change | holds |
| 402-403 | New part "Add to step 1 of the same workflow": run the selected checks of earlier phases that need no game window and take well under an hour together; in Phase 7 the cases of gameplay-checks and lan-checks without a game window, and the group `verification.state` | Catalog at `58d9439`: the gameplay-checks rows (owner Phase 2) and lan-checks rows (owner Phase 3) that are not rendered have `needsGameWindow` false; `verification.state` is a group and run group of the catalog (owner Phase 1). Run 8: 29.7 min for these checks. | names agree with the catalog; the time agrees |
| 402-403 | Nothing contradicts step 1 | Step 1: "Builds, analyzers, pure tests, repository checks and other checks without a real game window may run during implementation". The new sentence asks for selected checks without a game window. It adds no rendered gate and does not ask for the whole selection at the end of each plan. The first part still says that steps 1 and 2 stay as they are for the game window. | consistent |

The part for step 1 names "selected" checks, so a Phase 1 rule group such as `verification.state` runs only when the selection rule of `local-testing.md` selects it (a declared input changed), as in Run 1.

### No regression

| Check | Result |
| --- | --- |
| Files changed by `16cf4e4` | the report only; `git diff --name-only c012a6c HEAD` also lists the report only |
| `node .local/temp/261206-qdh/lint-report.cjs <report> --self-test` | exit 0, twelve rules pass, 491 lines (run by me) |
| `checks.json` `report_sha256` | `a536d592...`, equal to the SHA-256 of the working file and of the report at `HEAD` (computed by me) |
| The three task `<automated>` gates | exit 0 as reported by the orchestrator on `16cf4e4`; not run again by me |
| `docs/workflow/local-testing.md` | identical at `b51ac9b` and at `HEAD`; no proposal was applied |
| Paragraph rule in the edited bullet | `Not reached` has three sentences |
| My writes | this file and work files in `.local/temp/261206-qdh/verify/` (`r4-head.md`, `r3-evidence.md`, a copy of the round-3 file); nothing committed |

### Must-haves for the report as it stands

| # | Truth (short) | Status | Evidence |
| --- | --- | --- | --- |
| 1 | One table of clock hours by cause that sums to the 144.3 h window | VERIFIED | Text unchanged since round 2 |
| 2 | Scale before any score; every score beside its metric | VERIFIED | Text unchanged; lint `scores` passes |
| 3 | Stage table without discuss; added stages named | VERIFIED | Text unchanged |
| 4 | 32 plan rows; cycle sub-table with why each run started | VERIFIED | Text unchanged |
| 5 | Model scored from a checklist; separate scores; recomputable | VERIFIED | Text unchanged |
| 6 | Direct answers to the three questions | VERIFIED | The gaps of rounds 1, 2 and 3 are closed; the four changed lines hold |
| 7 | Each proposal paste-ready with target, one source label and hours from rows; none applied; both preferences kept | VERIFIED | Block P-05 keeps every field. Its fenced text now has two parts, one after step 3 and one for step 1 of the same target file. Lint `targets`, `saves` and `preferences` pass. |
| 8 | Every proposal ID ranked in 6.2 and the fix of a 6.3 row; hours consistent | VERIFIED | Rows unchanged; lint `proposal-ids` passes |
| 9 | Method note with the seven checks, snapshot and limits | VERIFIED | `report_sha256` equals the committed text |
| 10 | No account identifier; each fact once; paragraphs of at most three sentences; at most 600 lines | VERIFIED | 491 lines; lint `paragraphs` and `repeats` pass |
| 11 | Only the report committed; logs and worktree only read; scratch kept | VERIFIED | See "No regression" |

**Score:** 11/11 truths verified (0 present, behavior-unverified)

### Advisory

| # | Finding | Why advisory |
| --- | --- | --- |
| 1 | Line 391 ties the final pass to a game-code failure. Step 7 requires it after any repair that follows the first full run, and P-02 acts only when the final pass fails. | The lead of the line holds, on a wider ground (kept from round 3). |
| 2 | Line 388 cites steps 3 to 5 for "the first run is the entire selected set"; the words stand under step 7. | The document supports the reading (left on purpose). |
| 3 | Line 284: the P-05 bound ranks above the measured P-04 with no mark in the row. | The lead and the block say it; the table is written by a script (left on purpose). |
| 4 | Lines 289-290: 18.3 + 72.6 = 90.9 against 90.8. | Rounding (left on purpose). |

Resolved by `16cf4e4`: advisory 1 of round 3 (the 12 minutes now stand beside the 30 minutes of Run 8) and advisory 3 of round 3 (the rule text names catalog cases and a catalog group, and the sentence for the time of implementation is a part for step 1). Three small notes of the earlier rounds still apply and change no number: the tie in "the seven longest waits" (line 9), the cell "no rule removes them" (line 309), and the 13 hand labels behind the upper reading of P-01 (section 8).

### Gaps summary

No gap is open. The report answers the three questions, and every statement checked in the four rounds agrees with its source or is marked as a bound, a reading or a limit.

## Third verification (2026-12-07T07:08:00Z): record of that round

This part is the record of round 3 as it was written. Its gap, its must-have table and its advisories describe the report at `f65b4be` (489 lines), and its line numbers refer to that text. The gap it lists is closed by `16cf4e4`; the current state is in the part above.

### What changed in `f65b4be`

`git diff 6b7f95a f65b4be -- .planning/quick` shows four hunks in the report and no other file: line 292 (one sentence), line 391 (`Overlap`), line 393 (`Not reached`) and one added line 400 in the paste-ready text of P-05. Lines 1 to 399 keep their numbers; every line after 399 moved down by one.

### The two gaps of round 2

| # | Gap | Status | Evidence |
| --- | --- | --- | --- |
| 1 | Line 292: "in 63 runs" was an undercount, and "had passed" also covered runs started to see a test fail | CLOSED | The count is removed and the verb is "had run". The sentence that remains is too wide in its subject; see the new gap below. |
| 2 | Lines 391 and 393: "would save nothing" and the premise that the first full run still finds the four game-code failures | CLOSED | Line 393 gives the split, and each figure agrees with the Groups table of Run 1. Line 391 no longer states the old premise. The paste-ready text names the three short suites (the optional third fix). |

### The changed statements against their sources

Sources: the section "Run 1: initial phase-end selection" of `07-RENDERED-EVIDENCE.md` at `b51ac9b` (read with `git show`), `docs/workflow/local-testing.md` (identical at `b51ac9b` and at `HEAD`), the catalog at the tested revision `58d9439`, and the raw session logs.

| Line | Statement | Source | Result |
| --- | --- | --- | --- |
| 393 | Six of the nine cases sit in three suites: `gameplay-checks.headless`, `lan-checks.headless`, `verification.state` | Failure list of Run 1: F22 `gameplay-checks.core.permissions`, F23 `gameplay-checks.runner.integrity`; F24 `lan-checks.network.tracer`, F25 `lan-checks.network.idle-poll`, F26 `lan-checks.runner.tracer`; F27 `verification.state`. The fail counts of the three Groups rows are 2, 3 and 1. | holds |
| 393 | These three suites took about 12 minutes together in Run 1 | Groups table: 65.165 + 515.726 + 124.119 = 705.0 s = 11.75 min | holds (advisory 1: the time when they pass is about 30 min) |
| 393 | Three of the four game-code failures are among the six | `labels.json` and `failures-hand.json`, checked in round 2: game code is F22, F23, F27 and F28. F22, F23 and F27 are among the six. | holds |
| 393 | The other three (F28, F29, F30) sit in suites that took 3.6 h | F28 `asset-pipeline.runner.prelaunch-source` in `asset-pipeline.headless` (7,270.814 s; its 9 failures are the 8 declared rows and F28), F29 `verification.rules` (4,634.376 s), F30 `verification.graph` (1,008.772 s). Sum 12,914.0 s = 3.59 h. | holds |
| 393 | Step 1 allows such checks during implementation | Step 1: "Builds, analyzers, pure tests, repository checks and other checks without a real game window may run during implementation". In the catalog the gameplay-checks and lan-checks rows that are not rendered have `needsGameWindow` false, and the verification rows take the default false. | holds |
| 393 | No plan started them | My own pass over the raw logs; see the next table. | holds |
| 391 | A first full run that still finds a game-code failure is followed by a repair of game code, and step 7 then requires the final pass, also under P-02 | Step 7: "The final regression pass is required after repairs". Paste-ready text of P-02: "If any other path changes, repeat the repair cycle and the final pass." | holds (advisory 2: the final pass follows any repair, not only one of game code) |
| 391 | With the short suites run first, the first full run would find at most one of the four game-code failures of Run 1 (F28) | F22, F23 and F27 sit in the three short suites; F28 is the only one outside them. | holds |
| 391 | The test record gives F28 the same cause as F23 | Run 1 list: F23 "(shared with F28)", F28 "inferred shared cause with F23". Repair round 1, one row for both: "F23, F28: A doc comment's bare `(res://)` read as an undeclared resource", one commit `4d60e3c`. Run 2: "F28's `UNDECLARED_RESOURCE` is gone". | holds |
| 400 | New rule sentence: during implementation, also run the selected check suites of earlier phases that open no game window and take minutes; step 1 already allows them | Consistent with step 1 and with the selection rules: it asks for selected suites only and not for the whole selection. Owners in the catalog: gameplay-checks Phase 2, lan-checks Phase 3, verification Phase 1. | consistent (advisory 3: two of the three names are labels of the record, not catalog groups) |
| 292 | Before Run 1 the Phase 7 drivers had run only in their own self-tests, without a game | Raw logs and the Groups table of Run 1; see the new gap. | **holds for three of the five drivers only (gap)** |

### "No plan started them", re-derived from the raw logs

My own script (`verify/r3-scan.cjs`) read the main log and the subagent logs in both project folders of the session (327 files, read-only), kept every tool call that carries a command string inside the window, and removed doubles by tool-use id: 10,833 commands before the Run 1 launch, all from the Bash tool. Round 2 counted the same 10,833. The launch is the background command `check.cjs --phase-end --phase 7 --review ...` of 2026-12-02T23:17:47.207Z.

| Check | Result |
| --- | --- |
| `check.cjs` calls by tool folder before the launch | `game-tests` 539, `verification` 17. None for `gameplay-checks`, `lan-checks` or `asset-pipeline`. |
| `--group`, `--case` or `--suite` values that name `gameplay-checks`, `lan-checks`, `verification.state` or `state` | 0 |
| `verification/check.cjs` selectors | `--case engine.source-policy` 15 times, `--list` once, `--group docs` once. The group `state` was not started. |
| `node` with a script inside the `gameplay-checks` or `lan-checks` folders | 2 commands, neither a suite: `node --check .../gameplay-checks/rendered.cjs` (a syntax check) and `node --test .../lan-checks/timing.test.cjs` (a unit test of the tool) |
| `dotnet test` | 1 run, with a filter on `Phase07PaymentTests` and others; no state rule test |
| The names `state.random-scope`, `ControlledInputPolicy`, `RANDOM_SCOPE`, `foundation-native-methods`, `Evidence_InvalidRecords` | in no command |
| Wide selectors of `game-tests` | `--pr` 52 times and `--tier 1` 4 times; round 2 showed from `catalog.cjs` that neither selects a case of the three suites. `--phase-end` stands only with `--list`. |

So no command started any of the three suites before Run 1. The scripts are kept in `verify/` (`r3-scan.cjs`, `r3-selectors.cjs`, `r3-suites.cjs`, `r3-phase07-starts.cjs`); the last three give the same result on the command list of round 2 (`verify/cmds.json`).

### New gap: line 292

"Before Run 1 the Phase 7 drivers had run only in their own self-tests, without a game."

| Fact | Evidence |
| --- | --- |
| Phase 7 has five drivers | `phase07-solo.cjs`, `phase07-lan.cjs`, `phase07-inspection.cjs`, `phase07-headless.cjs`, `phase07-headless-lan.cjs` in `src/godot-game/tests/scenarios/` at `58d9439`; `phase07-drivers.test.cjs` loads all five |
| The two headless drivers ran with the game before Run 1 | 38 calls of `game-tests/check.cjs` with `--group phase07.headless`, `--group phase07.headless.lan` or `--case phase07.headless.*` before the launch, from 2026-12-02T01:00:40Z to 22:45:52Z (`verify/r3-phase07-starts.cjs`) |
| These cases start the game without a window | Header of `phase07-headless.cjs`: "fresh camp-fixture runs driven through production input in one owned process". Groups table of Run 1: `phase07.headless` 12 passes, 1 launch; `phase07.headless.lan` 3 passes, 2 launches. |
| The three game-window drivers did not run with a game before Run 1 | No call started a `phase07.solo`, `phase07.lan` or `phase07.inspection` case. Two calls named `--group phase07.solo` and `--group phase07.lan` without `--review` to check that the runner refuses; both printed `gated` and the count of run folders stayed at 460. Round 2 found no start for any of the 14 case IDs. |
| The report does not narrow the word | "driver" stands only in line 292 |

The sentence is true for the drivers of the game-window cases, which is what the next sentence ("these first runs") is about. As written it also says that the model never ran a Phase 7 driver against the game before Run 1, and that is not so: the 15 headless Phase 7 cases ran against the game during implementation, as step 1 allows, and all 15 passed in Run 1. Round 2 proposed this wording and its own table listed the `phase07.headless` groups as started before the launch, so the slip is in the proposal of round 2 and not in its application.

Correction, one clause: "Before Run 1 the Phase 7 drivers of the game-window cases had run only in their own self-tests, without a game."

### No regression (round 3)

| Check | Result |
| --- | --- |
| Files changed by `f65b4be` | the report only (`git diff --name-only 6b7f95a f65b4be`); `git diff --name-only c012a6c HEAD` also lists the report only |
| `node .local/temp/261206-qdh/lint-report.cjs <report> --self-test` | exit 0 (run by me) |
| `checks.json` `report_sha256` | `2e781d13...`, equal to the SHA-256 of the working file and of the report at `HEAD` (computed by me) |
| The three task `<automated>` gates | exit 0 as reported by the orchestrator on `f65b4be`; not run again by me |
| Report length | 489 lines |
| Tracked files outside the report | no change; `docs/workflow/local-testing.md` is identical at `b51ac9b` and at `HEAD`, so no proposal was applied |
| Figures of P-05 that did not change | 5.2 h bound, 14 minutes for the five groups of the 14 cases (834.0 s), 35.9 h sum without P-05 |
| Logs and Phase 7 worktree | only read. My writes: this file and six work files in `.local/temp/261206-qdh/verify/` (four scripts `r3-*.cjs`, the draft `r3-head.md` and a copy of the round-2 file, `r2-VERIFICATION.md`); a command list in the session scratch folder outside the repository. |

### Must-haves for the report at `f65b4be`

| # | Truth (short) | Status | Evidence |
| --- | --- | --- | --- |
| 1 | One table of clock hours by cause that sums to the 144.3 h window | VERIFIED | Text unchanged since round 2 |
| 2 | Scale before any score; every score beside its metric | VERIFIED | Text unchanged; lint `scores` passes |
| 3 | Stage table without discuss; added stages named | VERIFIED | Text unchanged |
| 4 | 32 plan rows; cycle sub-table with why each run started | VERIFIED | Text unchanged |
| 5 | Model scored from a checklist; separate scores; recomputable | VERIFIED | Text unchanged |
| 6 | Direct answers to the three questions | FAILED (partial) | Both gaps of round 2 are closed. Line 292 is too wide in its subject (the gap above). |
| 7 | Each proposal paste-ready with target, one source label and hours from rows; none applied; both preferences kept | VERIFIED | Block P-05 keeps every field; its fenced rule has six lines and still leaves steps 1 and 2 as they are; it moves no plan, review or verification out of a fresh subagent and does not name the inspection hub. Lint `targets`, `saves` and `preferences` pass. |
| 8 | Every proposal ID ranked in 6.2 and the fix of a 6.3 row; hours consistent | VERIFIED | Rows unchanged; lint `proposal-ids` passes |
| 9 | Method note with the seven checks, snapshot and limits | VERIFIED | `report_sha256` equals the committed text |
| 10 | No account identifier; each fact once; paragraphs of at most three sentences; at most 600 lines | VERIFIED | 489 lines; the two edited bullets of P-05 have three sentences each; lint `paragraphs` and `repeats` pass |
| 11 | Only the report committed; logs and worktree only read; scratch kept | VERIFIED | See "No regression" |

**Score:** 10/11 truths verified (0 present, behavior-unverified)

### Advisory of round 3

| # | Finding | Why advisory |
| --- | --- | --- |
| 1 | Lines 393 and 400: the 12 minutes are the Run 1 times. `gameplay-checks.headless` ended after 65 s in Run 1 and took about 1,126 s where it ran to the end, so the three suites take about 30 minutes when they pass (Runs 8, 10 and 13: 1,782 s, 1,775 s and 1,789 s). | True as written ("in Run 1"); the comparison with 3.6 h stands. |
| 2 | Line 391 ties the final pass to a game-code failure. Step 7 requires it after any repair that follows the first full run, and P-02 acts only when the final pass fails. | The lead of the line holds, on a wider ground. This replaces advisory 1 of round 2, which is resolved: the line now names step 7. |
| 3 | Line 400: `gameplay-checks.headless` and `lan-checks.headless` are labels of the test record, not catalog groups; the sentence about implementation time sits in text placed after step 3. | Examples only; the report cites the record. |
| 4 | Line 388 cites steps 3 to 5 for "the first run is the entire selected set"; the words stand under step 7. | The document supports the reading (kept). |
| 5 | Line 284: the P-05 bound ranks above the measured P-04 with no mark in the row. | The lead and the block say it (kept). |
| 6 | Lines 289-290: 18.3 + 72.6 = 90.9 against 90.8. | Rounding (kept). |
| 7 | Line 9, "the seven longest waits": the seventh ties with 12-05 13:24 at the printed precision. | True at full precision (kept). |
| 8 | Line 309, Fix cell "no rule removes them": 6.2 says more carefully "no measured fix". | Wording (kept). |
| 9 | The upper reading of P-01 rests on 13 hand labels (line 450). | Stated in the hand-over note (kept). |

### Gaps summary of round 3

One correction of one clause in the report text. No score, no hour of the time split, no ranking and no sum changes.

1. **Line 292, "the Phase 7 drivers".** Write "the Phase 7 drivers of the game-window cases". The two headless Phase 7 drivers ran with the game, in a process without a window, 38 times before Run 1.

This is the last round and no fix loop follows. If the line is corrected, rerun the scripts so that `checks.json` holds the new report hash, then the lint with `--self-test` and the Task 3 gate. The developer can also accept the line as it is; the status of this file then stays `gaps_found` with this one known wording gap.

## Second verification (2026-12-07T06:51:00Z): record of that round

This part is the record of round 2 as it was written. Its gaps, its must-have table and its advisories describe the report at `6b7f95a` (488 lines), and its line numbers refer to that text. The two gaps it lists are closed; the current state is in the part above. Line numbers in the part "First verification" refer to the report at `993795d` (450 lines).

### The four gaps

| # | Gap | Status | Evidence |
| --- | --- | --- | --- |
| 1 | P-04 rule wider than the measured set | CLOSED | Line 378: "A review round whose findings are all notes (reviewer class Info, finding IDs with -IN-) counts as clean." This is the set of line 187 and of the 6.3 row in line 307. Line 374 says that a WR finding still gets its fix run, also with priority P3. Event P3-1 (line 220) now says class IN. The 2.5 h did not change. The Source line (371) now gives all three dispositions of the 07-29 fix rule; line 35 of `07-29-PLAN.md` at `b51ac9b` reads "ends Fixed (...) or Not a defect (...), or Duplicate of another finding". |
| 2 | R1 count 127 | CLOSED | Line 213: "0.0% (0 of 128 findings)". My count of distinct finding IDs in the headings of `07-REVIEW.md` at `b51ac9b`: 128 (2 CR, 33 WR, 93 IN). Four more IDs stand in the file without a heading: two are the examples in its format text (`1B-WR-04`, `2R-IN-01`), and two are rows of the dispositions table that a gate raised (`1G-WR-01`, `1G-WR-02`). Line 462 states the two gate rows. No row of the stage, plan or cycle table changed. |
| 3 | Orchestrator answer firmer than O1 and O5 allow | CLOSED | Lines 232-234 give both narrow readings and the scores: 8 with one check read the other way (1 + 9 × 4/5 = 8.2), 6 with both (1 + 9 × 3/5 = 6.4). The 6.1 lead (line 243) says "with two reservations", and line 245 says "as measured". The Met cell of O5 stays `yes`; the plan defines O5 by the first message that names the round count and says it is met when the round is below 20, and the message of 12-04 13:00 names round 17. |
| 4 | P-01 reach: needed questions shown as out of reach | CLOSED | Line 288 lists as not reached only the app closed, the usage limits, the disk-space stops, the pause and three questions that need the creator at the PC. Lines 330-331 give the upper reading. Both quotes are exact text of the rule on `feature/261205-vad-unattended-decisions`: "decides and records scope questions, design choices" and "Human verification is deferred, not waited for." The arithmetic holds: the nine stops sum to 13.6 h, the two judgments to 10.8 h, 11.7 + 13.6 = 25.3 h in 8 + 9 = 17 stops, and the four stops that stay sum to 3.8 h. |

The nine stops of the upper reading, each against the rule:

| Stop | Blocked h | What the rule does with it | Result |
| --- | --- | --- | --- |
| 12-04 01:48, accept the tests without a game window | 8.6 | An acceptance judgment. The rule forbids a pass on the creator's behalf and says human verification is deferred, not waited for. | deferred |
| 12-06 16:39, creator judgment of the Run 13 screenshots | 2.2 | The same. | deferred |
| 11-30 19:47, replan the old plans; move 12 acceptance rows to Phase 10 | 0.5 | "A decision that splits a phase, leaves a requirement uncovered or defers work is a scope decision. The run records it like any other". | decided |
| 11-30 20:39, survivor names, place of UI text, where six rows are verified | 0.2 | Design choices. | decided |
| 12-02 08:25, idle survivors take stash gear and food | 1.0 | Design choice; the run takes the option the specification supports, or the one easiest to undo. | decided |
| 12-02 14:56, four review questions | 0.5 | Design choices. | decided |
| 12-03 14:23 and 17:36, test time limits | 0.0 and 0.4 | The rule tells the run to find out whether the test or the game is wrong; a time limit changes only with evidence, which goes into the record. The run does not wait. | decided |
| 12-04 18:05, rescope backlog item 999.3 | 0.2 | Scope question. | decided |

Line 331 says that a deferred judgment is not passed and that the creator still gives it after the run. That matches the rule. One clause of the rule sits close to the 11-30 19:47 stop: "The run does not move a catalog case to a later phase on its own". It stands in the section on filed game bugs and is about test catalog cases; the stop is about acceptance rows of the plans, which the scope clause covers.

### The new measurement, re-derived

My own script streamed the main log and the 212 subagent logs read-only, kept the entries inside the window, and collected every Bash command with its full text: 16,688 commands, 10,833 of them before the Run 1 launch. The launch is the background command `check.cjs --phase-end --phase 7 --review ...` of 2026-12-02T23:17:47Z (12-03 00:17 local).

| Check | Result |
| --- | --- |
| Each of the 23 case IDs as the value of `--case` in a command before the launch | 0 for all 23 |
| Each of the 23 case IDs anywhere in a command before the launch | 34 mentions in all. I read each one: catalog queries, `grep`, `sed`, commit messages and record text. None starts a case. For 10 of the 23 IDs there is no mention at all. |
| The 4 game-code cases (F22, F23, F27, F28) | 0 runs. `gameplay-checks.core.permissions`, `gameplay-checks.runner.integrity` and `verification.state` are not named in any command; `asset-pipeline.runner.prelaunch-source` is named twice, in a catalog query and in a `grep`. |
| Groups started before the launch | `phase06.headless`, `phase07.headless`, `phase07.headless.lan` (game-tests) and `docs` (verification). The one `--group $g` is a loop over `phase06.headless` and `phase07.headless`. No rendered group and no LAN window group. |
| Check tools started before the launch | Only `game-tests` and `verification`. No command runs `check.cjs` of `gameplay-checks`, `lan-checks` or `asset-pipeline`. `verification` ran with `--case engine.source-policy` (15 times), `--list` and `--group docs`; its groups `state`, `rules` and `graph` were not started. |
| Wider selectors | In `catalog.cjs` at the tested revision `58d9439`, `--tier 1` selects only `basic.pure`, and `--pr` selects only cases marked `pr`, which the catalog allows for the `basic` adapter alone. So neither starts one of the 23 cases, although the catalog gives the headless tool cases tier 1. `--phase-end` appears before the launch only with `--list`. |
| A game started directly | A pattern search finds no command that starts a Godot executable by itself; the game is started through the check tools above. |
| 14 with a game window, 9 without | 11 catalog rows with `needsGameWindow` true plus the 3 UIH cases of `phase07.inspection`; the 9 others are the `gameplay-checks`, `lan-checks`, `verification` and `asset-pipeline.runner` cases. The fail counts of the Run 1 Groups table are consistent with this split: each group holds at least as many failures as model-caused cases. |

So "0 of 23 had run before Run 1" holds for all 23 cases, not only for a sample. "Which no plan started" (line 291) holds too.

The claims around it:

| Claim | Source checked | Result |
| --- | --- | --- |
| Step 1 forbids a game window before the phase end (lines 291, 308, 388) | `docs/workflow/local-testing.md`, step 1 (line 13): "Implement the whole phase before opening a real game window." Step 2 adds the review before rendered testing. | supported |
| The Phase 7 plans repeat that rule (line 291) | `07-28-PLAN.md` at `b51ac9b`, line 31: "No game window opens in this plan (D-19; local-testing step 1)"; also 07-03, 07-27, 07-29 and 07-30 | supported |
| The first run with a game window is the entire selected set (lines 308, 388) | Steps 3 to 5 describe declaring the selection, running it in as few processes as practical and collecting the failures; the paragraph under step 7 names "the initial selected-set run" | supported; the citation is loose (advisory) |
| The five run groups of the 14 cases took about 14 minutes (line 392) | Groups table of Run 1: 40.6 + 27.7 + 125.7 + 21.0 + 618.9 = 834 s = 13.9 min | agrees |
| The suites of the 9 cases took almost four hours (line 393) | Same table: 13,619 s = 3.78 h | the total agrees; the conclusion drawn from it does not (gap 2) |
| The Phase 7 drivers had passed only their self-tests, in 63 runs (line 292) | My count: 80 commands start `node --test` with `phase07-drivers.test.cjs` before the launch | **differs (gap 1)**; the statement without the count holds |
| The paste-ready text of P-05 fits the target file | It adds a run after step 3, keeps steps 1 and 2 by name, uses the run groups and the review file (`--review`, the option the runner already requires for rendered groups) and points to step 6 for the repairs | consistent; it does not contradict step 1, and says so |
| "New or changed in this phase" covers all 14 cases | The two Phase 6 rendered drivers were changed by commit `417b319` (07-28) before Run 1 | holds |

Arithmetic of the stage reach and of P-05:

| Figure | Stated | Recomputed | Result |
| --- | --- | --- | --- |
| Hours of the Repair loops stage that the fixes reach | 18.3 h | P-02 11.05 h (Runs 10 and 13) + P-04 inside the stage 1.39 h + P-01 5.82 h (the five stops of the stage row, "5 stops; 5.8 h") = 18.26 h | agrees. The 1.39 h is not printed in the report; it comes from the scratch data (21 of the 25 note-driven runs). |
| Hours with no measured fix | 72.6 h | 90.82 - 18.26 = 72.56 h | agrees; at the printed precision the two parts sum to 90.9 h (advisory) |
| Upper reading of P-01 inside the stage | 11.5 h | 12-03 14:23, 12-03 17:36, 12-04 01:48, 12-04 18:05 and 12-06 16:39: 11.48 h | agrees |
| Repair rounds and review rounds (line 309) | 37 and 42 | sums of the cycle table | agrees |
| P-05 | 5.2 h | Run 1: 310 min = 5.17 h (cycle row 1) | agrees |
| Sum of 6.2 | 35.9 h without P-05 | 11.7 + 11.0 + 10.7 + 2.5 | agrees |

Is P-05 stated as a bound? Yes. Line 390 says "upper bound and was not tried" and gives the assumption; line 461 repeats it as a limit; line 292 says the fix shortens the wait for the first failures and does not remove the repairs. Is the overlap explained so that 35.9 h is not misread? Yes: the lead (line 275) keeps P-05 out of the sum, and line 391 says the two fixes together save no more than P-02 alone. The reasoning is right in its result: with P-02, two full runs remain with or without P-05. Its wording names the wrong rule (advisory 1).

### No regression (round 2)

| Command | Exit status |
| --- | --- |
| Task 1 `<automated>` gate | 0 |
| Task 2 `<automated>` gate | 0 |
| Task 3 `<automated>` gate | 0 |
| `node .local/temp/261206-qdh/lint-report.cjs <report> --self-test` (Node 24.22.1) | 0; twelve rules pass, twelve self-tests ok; 55 scored rows, 5 proposals, 488 lines |

| Check | Result |
| --- | --- |
| `checks.json` `report_sha256` | `2786f70d...`, equal to the SHA-256 of the working file and of the report at `HEAD`; seven checks pass |
| Lint against the seed | byte-identical, SHA-256 `b092cc06...` |
| Table rows that differ between `993795d` and `6b7f95a` | Scale: the Autonomy cell is shorter and its three class definitions are now bullets (lines 95-97), same content. Checklist: the Measured cells of O3, E1, E2 and R1. Events: P3-1 wording. 6.2: P-05 added at rank 4, P-04 now rank 5. 6.3: two new rows, four reworded cells. Section 8: the snapshot time and two new hand-label rows. |
| Scored cells | None changed. The stops table, the time split, the stage table, the plan table, the cycle table, the Scores table and the tokens table are identical in both commits. |
| Headline figures of the first verification | Unchanged in the text (144.3 h; 90.8 h; 13 test runs; 28 stops; 11.7 h in 8 stops; 450 and 85 commits; scores 10, 5, 6). |
| E1 clause | 21 of 196 = 10.7% without F29 and F30; the record shows both as child time limits. |
| Snapshot | The main log has 31,571 lines and 28,867,959 bytes now and was last written at 05:05 local, before both extract runs. 212 subagent logs. The statement that the log had not grown holds. |

### Must-haves for the report at `6b7f95a`

| # | Truth (short) | Status | Evidence |
| --- | --- | --- | --- |
| 1 | One table of clock hours by cause that sums to the 144.3 h window; one footnote | VERIFIED | Lines 13-22 and 26, unchanged |
| 2 | Scale before any score; every score beside its metric | VERIFIED | Section 2 at line 63; the stop classes moved from a table cell to bullets inside section 2; lint `scores`: 55 rows, 0 differ |
| 3 | Stage table without discuss; added stages named | VERIFIED | Lines 105-116, unchanged |
| 4 | 32 plan rows; cycle sub-table with why each run started | VERIFIED | Lines 129-160 and 170-182, unchanged |
| 5 | Model scored from a checklist; separate scores; recomputable | VERIFIED | Lines 198-214 and 228-230; R1 corrected; Met cells and scores unchanged |
| 6 | Direct answers to the three questions | FAILED (partial) | Bold leads at lines 243, 275 and 296. The gaps of the first pass are closed. Two statements of the new text do not hold (gaps 1 and 2). |
| 7 | Each proposal paste-ready with target, one source label and hours from rows; none applied; both preferences kept | VERIFIED | Five blocks. P-05 has every field: heading, Target (an existing file), Source `project rule`, Saves line with its row and the overlap, a "Gives up" line and a fenced rule of five lines. Its 5.2 h traces to the Run 1 row. No block moves a plan, review or verification out of a fresh subagent; P-05 changes no subagent. Section 7 does not name the inspection hub. Nothing was applied. |
| 8 | Every proposal ID ranked in 6.2 and the fix of a 6.3 row; hours consistent; targets exist or are new | VERIFIED | P-01 to P-05 in lines 281-285, 304-310 and the five blocks; lint `proposal-ids`, `saves` and `targets` pass |
| 9 | Method note with the seven checks, snapshot and limits | VERIFIED | Lines 476-486, seven rows `pass`; `report_sha256` equals the committed text |
| 10 | No account identifier; each fact once; paragraphs of at most three sentences; at most 600 lines | VERIFIED | The only UUID is the main session ID (2 times); no address, no user path; 488 lines; lint `repeats` and `paragraphs` pass. Remaining repeats are listed below (advisory). |
| 11 | Only the report committed; logs and worktree only read; hand-over notes; scratch kept | VERIFIED | `git diff --name-only c012a6c HEAD` and `git diff --name-only 993795d 6b7f95a` list the report only; four notes exist |

**Score:** 10/11 truths verified (0 present, behavior-unverified)

The plan wrote its truths for four proposals. A fifth is acceptable: it has every required field, keeps both creator preferences, and its hours trace to a row of the report.

### Reader test

The report now answers "why almost a week" without overstating: two days of planning, execution and review, four days of plan 07-31, about two fifths idle (lines 7-9), and in 6.2 the plain statement that the fixes reach 18.3 h of the 90.8 h stage and that 72.6 h have no measured fix (lines 289-290). It answers "how to make it faster" with five ranked fixes and says which hours no fix reaches (line 288). The two gaps are the places where this answer is not yet right.

Facts that still stand more than once:

| Lines | Repeated fact |
| --- | --- |
| 111 and 157 | The Code review stage row and the 07-29 plan row hold the same five scored cells (the plan requires both rows). |
| 232-234 and 245 | The narrow readings of O1 and O5 and the scores 8 and 6 (asked for by gap 3). |
| 275, 389, 391 and 461 | P-05 is an untried bound and overlaps P-02. |
| 291, 308 and 390-393 | 23 failing cases, 14 with a game window, 9 without. |
| 289-290 and 309 | 72.6 h without a measured fix. |
| 287, 310 and 330 | The upper reading of P-01. |

Lines that are hard for a non-native reader:

| Line | Problem |
| --- | --- |
| 275 | The second sentence of the lead joins two claims with a semicolon, and "it overlaps P-02" is explained only in line 391. |
| 284 | The row shows 5.2 with no mark that it is a bound. |
| 291 | Three dense sentences in one bullet. |
| 209 | The E2 cell still holds three percentages. |
| 308, 309, 310 | Long cells; the Fix ID cell of line 310 holds two answers and three numbers. |
| 391 | "P-02 then requires the final pass": step 7 requires it. |

These are few and change no number. Section 8 is 86 of 488 lines.

### Scope and safety

| Check | Result |
| --- | --- |
| Files in commit `6b7f95a` | the report only |
| Workflow docs, config, agent files, settings | no tracked change; no file under `docs/`, `.claude/agents/`, `.claude/settings.json`, `.claude/settings.local.json`, `.planning/config.json` or `AGENTS.md` was written in the last four hours |
| Pushed | no; the branch has no upstream and is not on `origin` |
| Account identifiers | none beyond the main session ID |
| Debt markers or placeholders | none |
| Proposals applied | none |
| Verifier scratch | `.local/temp/261206-qdh/verify/` (8.7 MB: my command list from the logs, copies of the two report versions and of three branch files, the gate outputs and six short scripts). It holds command text from the session logs and belongs to the task-end cleanup. Nothing was written to the system temp folder, the logs or the Phase 7 worktree. |

### Advisory of round 2

| # | Finding | Why advisory |
| --- | --- | --- |
| 1 | Line 391 names P-02 as the rule that requires the final pass; it is step 7. | The conclusion holds. |
| 2 | Line 388 cites steps 3 to 5 for "the first run is the entire selected set"; the words stand under step 7. | The document supports the reading. |
| 3 | Line 284: the P-05 bound ranks above the measured P-04 with no mark in the row. | The lead and the block say it. |
| 4 | Lines 289-290: 18.3 + 72.6 = 90.9 against 90.8. | Rounding. |
| 5 | Line 9, "the seven longest waits": at the printed precision the seventh ties with 12-05 13:24 (carried from the first pass). | True at full precision. |
| 6 | Line 309, Fix cell "no rule removes them": 6.2 says more carefully "no measured fix". | Wording. |
| 7 | The upper reading of P-01 rests on 13 hand labels (line 449); three stops kept as needed could be read the other way. | Stated in the hand-over note; the block gives it as a reading, not as the saved hours. |

Advisories 2, 3, 4 and 7 of the first pass are resolved (E1 sensitivity in line 208, the 07-29 paraphrase in line 371, the P-01 source in lines 304 and 327, the repin review in line 184).

### Gaps summary of round 2

Two corrections in the report text. No score, no hour of the time split, no ranking and no sum changes.

1. **Line 292, "in 63 runs".** The count is 80 by my measurement; the script counted only the first script of each node call. Remove the count or correct it, and write "had run" in place of "had passed".
2. **Line 393, "would save nothing", and the premise of line 391.** Six of the nine failing cases without a game window, with three of the four game-code failures, sit in suites that took under 12 minutes together in Run 1. Only three cases sit in the long suites (3.6 h). Reword both lines with this split. Whether the short suites join the paste-ready text of P-05 is the executor's choice.

After the edits, rerun the scripts so that `checks.json` holds the new report hash, then the lint with `--self-test` and the Task 3 gate.

## First verification (2026-12-07T06:20:00Z): evidence that still holds

The first pass found the report sound in its main numbers and listed four gaps, all closed above. Its independent checks are kept here. The gap-closure commit touched none of the figures below except the R1 count.

### Key links

| From | To | Via | Status | Details |
| --- | --- | --- | --- | --- |
| Report | Report | proposal IDs of 6.2 equal section 7; every ID in 6.3 and the stops table has a block | WIRED | now P-01 to P-05; the stops table uses P-01 only |
| Report | `docs/workflow/local-testing.md` | step 7 named as source of the repeated full runs | WIRED | the doc's step 7 says what the report says; steps 1 and 3 to 5 are now cited too |
| Report | `.claude/agents/gsd-executor.md` | agent files named as the place where subagent effort is set | WIRED | the `effort:` lines read high, high, high, xhigh, xhigh, low as stated |
| Report | `.planning/config.json` | settings named as source of steps | WIRED | `workflow.use_worktrees` is `false` |

### Numbers re-derived independently

Own short commands on the raw logs (streamed read-only with the window filter), on `git log` with the cutoff, and on the Phase 7 records at `b51ac9b`. The executors' scripts were not rerun for these.

| Figure | Stated | Measured | Source of my measurement | Result |
| --- | --- | --- | --- | --- |
| Window total | 144.3 h | 144.29 h | END minus START; the rows of the table sum to 144.3 | agrees |
| App closed (row) | 12.8 h, 2 times | 7.52 h + 5.27 h = 12.79 h | two largest main-log gaps that hold a `cost-state` line | agrees |
| Waiting, limits and closed together | "about two fifths" | 57.0 h = 39.5% | rows of the stops table | agrees |
| Repair loops stage | 90.8 h | 90.82 h | first Agent call "Resume plan 07-31 phase-end run" 12-03 00:10 to verifier call 12-06 18:59 | agrees |
| Other stage boundaries | stage table | same minutes | first Agent call per agent type and plan in the main log | agrees |
| Agent calls and subagent logs | 206 and 205 of 212 | 206 and 205 of 212 | main log and `subagents` folder | agrees |
| Test runs | 13 | 13 | 12 background launches of `launch.sh run-N` joined to their completion notice by tool-use id, plus Run 1 from the test record | agrees |
| Full runs, minutes | 310, 329, 330, 333 | 309.8, 328.6, 330.1, 332.6 | launch to notice in the logs; Run 1 from the record's Timing line | agrees |
| Focused runs, minutes | 66, 59, 5, 9, 5, 4, 14, 5, 154 | 66.0, 59.1, 5.5, 8.8, 5.2, 4.0, 13.8, 5.4, 153.8 | same | agrees |
| Passed of run, all 13 runs | cycle table | identical | `Runner status` lines of 07-RENDERED-EVIDENCE.md | agrees |
| Runs 8, 10, 13 and Runs 10, 13 | 16.5 h and 11.0 h | 16.53 h and 11.05 h | sum of the minutes above | agrees |
| Stops | 28 | 15 AskUserQuestion calls + 13 waits = 28 | main log; each ask time matches a row | agrees |
| Blocked hours of the long stops | 8.6, 7.5, 7.3, 5.3, 4.9, 4.1, 2.8, 2.8, 2.2, 1.8, 1.7 | 8.70, 7.52, 7.29, 5.27, 4.90, 4.11, 2.82, 2.79, 2.22, 1.75, 1.71 | largest gaps between main-log entries | agrees |
| Hours classed avoidable | 11.7 h in 8 stops | 11.7 h | sum of the eight P-01 rows | agrees |
| Needed questions | 13 stops, 17.5 h | 13 stops, 17.5 h | 20 needed stops (44.9 h) less limits, app closed and disk space | agrees |
| Run 1 failure origins | 19 / 10 / 8 / 4 of 196 | 19 / 10 / 8 / 4, sum 41 = 33 failed + 8 blocked | F1 to F32 and the declared rows in the Run 1 section of the record | agrees |
| Commits and fix commits | 450 and 85 | 450 and 85 | `git rev-list --count` and subject type with the cutoff | agrees |
| Fix commits per plan | 1, 1, 4, 33, 1, 45 | 1, 1, 4, 33, 1, 45 | scopes 07-03, 07-11, 07-27, 07-29, 07-30, 07-31 | agrees |
| Executor runs | 94; 51 for 07-31 | 94 | subagent logs by agent type; plan rows sum to 94 | agrees |
| Tokens by role | executor 9.21 / 35.79 / 2656.03 M; planner 5.89; reviewer 2.11; total output 18.87 M | identical for all eleven agent types | usage once per message id in every log | agrees |
| Tool calls | 21,642; executors 14,046 | 21,642; 14,046 | tool_use entries in the subagent logs | agrees |
| Model | every run `claude-opus-5-5` | 34,186 replies, all that model | subagent logs | agrees |
| Orchestrator effort | max for the first half hour, then medium | max until 19:20, medium from 19:26 on 11-30 | main log | agrees |
| Cost | 1,566 USD at 12-05 02:07 | 1,566.20 | second `cost-state` line of the main log | agrees |
| Hook failures | 73,297 calls, 1.7 h, exit 127 | 73,297, 1.71 h, all exit 127 | `hook_non_blocking_error` entries in all logs | agrees |
| Review rounds | 48: 10 clean, 18 notes only, 20 with findings | 48 (5 + 1 + 42); 18 rounds with IN findings only | finding headings of 07-REVIEW.md | agrees |
| Review findings | 128 (was 127) | 128 (2 CR, 33 WR, 93 IN) | distinct finding IDs in the headings of 07-REVIEW.md | agrees since `6b7f95a` |
| E2 | 57.0%, 80.8%, 66.7% | 139 of 244; 139 of 172; 64 of 96 | passed counts above | agrees |
| E3 events | `repairWalking` in `ce3b974`; `wheelLayout` in `3d0af33` | same first commits | `git log -S` | agrees |
| P5 | 1 (07-28, one line) | `b7d36fc` changes one line of 07-28-PLAN.md on 12-04 | `git log` on the PLAN files | agrees |
| P-03 | 16.8 h in sequence, 6.1 h by wave, 8 waves | 16.81 h, 6.07 h, 8 waves | `wave:` lines of the 29 plan files at the cutoff; first-pass hours from the scratch data | agrees (wave grouping independent; hours per plan not) |
| P-02 premise | repairs between Run 8 and Run 10 changed only test scripts and tools | 2 paths in `tests/`, 1 in `tools/`, 3 in `.planning/`, none elsewhere | `git diff --name-only` between the two tested revisions | agrees |
| Three model scores | 10, 5, 6 | 10.0, 4.75, 6.29 before rounding | formula of section 5 | agrees |

Not re-derived independently in either pass (checked for internal consistency only): the wasted-call counts (877, 1,365, 308); the split of agent time into model and tools (32.6 h and 26.1 h); the first-pass and rework split (47.2 h and 97.1 h); P1 (7 in 32); E5 (4 of 5); the zero counts of O2 and O4; of O3 only the four full runs and their rule steps, not the 37 repair rounds; the 25 note-driven runs and their 2.5 h, and the 21 runs and 1.39 h of them inside the Repair loops stage, which were read from the scratch data.

### Scores sampled against the bands

| Cell | Printed | Band of the printed metric | Result |
| --- | --- | --- | --- |
| Stage Repair loops | 2 (17.0x), 1 (147), 5 (12.0%), 4 (5 stops; 5.8 h), overall 3 | 2, 1, 5, min(5, 4) = 4, mean 3.0 | agrees |
| Stage Execution | 7 (1.6x), 9 (0.5), 10 (1.0%), 4 (1 stop; 4.9 h), overall 8 | 7, 9, 10, min(8, 4) = 4, mean 7.5 rounds to 8 | agrees |
| Stage Drift audit | autonomy 8 (1 stop; 0 h), overall 10 | min(8, 10) = 8; mean 9.5 rounds to 10 | agrees |
| Plan 07-32 | 6 (1.2x; 2.2x median), waste 6 (3.3%; 2.6x median), overall 8 | 9 capped to 6; 9 capped to 6; mean 8.0 | agrees |
| Plan 07-24 | 8 (1.0x; 1.7x median), overall 10 | 10 capped to 8; mean 9.5 rounds to 10 | agrees |
| Plan 07-27 | 2 (12.2x; 1.5x median), 5 (9), 2 (2.3%; 6.9x median), 4 (1 stop; 4.9 h), overall 3 | 2; 5; 9 capped to 2; 4; mean 3.25 | agrees |
| Cycle 4 | 1 (22.8x), 4 (10), 10 (0.8%), 10, overall 6 | 1, 4, 10, 10, mean 6.25 | agrees |
| Cycle 10 | autonomy 4 (2 stops; 4.5 h) | min(7, 4) = 4 | agrees |
| Checklist P1, P4, E1, E4, R2 | yes, no, no, yes, yes | 0.22 at most 0.25; 86.2% below 90%; 11.7% above 10%; 6.2% at most 8%; 2.0% at most 5% | agrees |

The other readings in the notes also recompute: O1 = 3 gives 4 of 5 and score 8; P5 and E2 met gives 7 of 12 and score 6; P-01 under the other reading is 11.7 - 4.9 - 1.0 = 5.8 h, with 14.1 h as own choice.

### Claims about rules

| Claim in the report | Cited source | What the source says | Result |
| --- | --- | --- | --- |
| Step 7 requires the full rerun and its repeat | `docs/workflow/local-testing.md` step 7 | "rerun the **entire selected scenario set** ... If this final pass finds another problem, repeat the repair cycle and final selected-set pass." The quote in block P-02 is exact. | supported |
| Focused reruns after repairs are step 6 | same file, step 6 | "Rerun failed or blocked scenarios ... Include newly affected scenarios" | supported |
| `workflow.use_worktrees` is `false`, so executors run one after another | `.planning/config.json` line 54; `execute-phase.md` line 151 | "executors run sequentially on the main working tree" | supported |
| 07-29 demanded that every finding of any severity is disposed | `07-29-PLAN.md` line 35 at `b51ac9b` | "every finding of any severity ends Fixed (...) or Not a defect (...), or Duplicate of another finding" | supported; the paraphrase now names all three |
| 07-31 Task 2 Step 6 repeats until a round is clean | `07-31-PLAN.md` line 358 | "return the checkpoint again until the round is clean" | supported |
| The unattended decisions rule exists only on its branch, with links in three files | `feature/261205-vad-unattended-decisions` | the branch adds the rule file and changes `AGENTS.md`, `ai-collaboration.md`, `gsd.md`; absent at `b51ac9b` | supported |
| The rule decides scope and design questions and defers creator judgments (block P-01) | the rule on its branch | both quotes are exact | supported since `6b7f95a` |
| Minimum free space before a heavy step | `docs/workflow/cleanup.md` lines 17-22 | 20 GiB on the checkout drive, 10 GiB on C: | supported |
| Effort per agent file; config reaches agents only after `gsd_run effort sync --apply` | `.claude/agents/gsd-*.md`; `model-profiles.md` line 238 | as stated | supported |
| Hook commands of `.claude/settings.local.json` failed with exit 127 | that file and the logs | 73,297 failures, all exit 127 | supported |

Paste-ready text against the target files:

| Proposal | Consistent with the target | Note |
| --- | --- | --- |
| P-01 | yes | A merge through a pull request follows the phase branch rules. No second rule is written. |
| P-02 | yes | The four path prefixes exist. Run 8 would still have run; Runs 10 and 13 would not. |
| P-03 | yes | The key is under `workflow` and `parallelization` is already `true`. Each executor stays a fresh subagent. |
| P-04 | yes | The rule names its set by the finding ID form of the reviewer. `code-review.md` itself knows only P0 to P3, so the class term is new to that file but defined in the pasted line. |
| P-05 | yes | See the re-verification part. |

### The five judgment calls the executors flagged

| Call | Stated fairly | Remark |
| --- | --- | --- |
| (a) E2 and P5 measured as defined, not met | yes | The Measured cells and line 235 give the other readings. |
| (b) O5 met on the wording only | yes, since `6b7f95a` | Lines 233-234 and 245. |
| (c) four borderline stop labels, both readings | yes | Lines 232, 332 and 458. Both sets of numbers recompute. |
| (d) P-02 would have left F60 unfound | yes | Line 346 says it plainly. |
| (e) P-03's 10.7 h is an untried upper bound | yes | Line 361. |

### Requirements coverage

| Requirement | Source | Status | Evidence |
| --- | --- | --- | --- |
| QUICK-261206-QDH | plan front matter | SATISFIED, with the two gaps open | the report and this verification |

---

_Verified: 2026-12-07T07:12:00Z_
_Verifier: Claude (gsd-verifier)_
