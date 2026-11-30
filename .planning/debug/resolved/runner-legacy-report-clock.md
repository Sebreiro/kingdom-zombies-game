---
status: resolved
trigger: "Hosted CI Basic game checks fails in basic.repository: RunGroups_LegacyAdapters_ReportNumericTiming gets ['blocked','blocked','pass','pass'] where four pass are expected (ubuntu-24.04 on 863bec7, aa5682b, 27d46e9; windows on 336c854)."
created: 2026-11-29
updated: 2026-11-29
mode: find-and-fix
---

## Current Focus

hypothesis: CONFIRMED. `readLegacy` compares a report's filesystem mtime with `started = Date.now()`. The filesystem clock can lag the wall clock, so a report written just after `started` is rejected as "Legacy report predates shared run".
next_action: Fix ae099a9 is committed and verified locally. Push and confirm hosted Basic game checks passes on ubuntu-24.04 and windows-2025, then archive this session to resolved/.
bug_class: Heisenbug (timing; per-row independent, platform-dependent frequency)
reasoning_checkpoint:
  hypothesis: "Legacy rows are blocked because readLegacy rejects mtime < Date.now() taken before launch, and the filesystem stamps mtime from a coarser clock that can be behind Date.now() when the report is written within one tick of the start."
  confirming_evidence:
    - "Hosted failures block only the legacy rows, independently per row, before and after round 3d."
    - "Moving Date 1000 ms ahead of the file clock on Windows reproduces ['blocked','blocked','pass','pass'] with 'Legacy report predates shared run' for both reports."
  falsification_test: "If taking the start from the filesystem clock still blocks a report written after the start, or the forced-lag test still blocks, the hypothesis is wrong."
  fix_rationale: "Both sides of the freshness comparison then come from the same filesystem clock, which is monotonic for successive writes, so a report written after the start is never older than it. A report written before the start still is."
  blind_spots: "Cannot run Linux locally; the Linux lag is inferred from kernel documentation and the hosted vectors. Assumes the invocation directory and the adapter run root share one filesystem clock (both under .local/runs of one checkout)."
  candidate_causes:
    - "code: freshness guard mixes the wall clock with the filesystem clock (confirmed)"
    - "environment: coarse jiffy-based inode timestamps on the ubuntu-24.04 kernel and the hosted Windows image (enabling condition)"
    - "code: round 3d loadDriver/groupLimit path handling on Linux (eliminated)"
  and_gate: "yes - the failure needs the mixed-clock comparison AND a filesystem clock that lags Date.now() AND a child that writes within one tick of the start. Only the mock satisfies the last; the comparison is the one under our control."

## Symptoms

expected: All four rows of RunGroups_LegacyAdapters_ReportNumericTiming pass.
actual: Hosted CI reports ['blocked','blocked','pass','pass'], sometimes ['blocked','pass',...] or ['pass','blocked',...].
errors: AssertionError deepStrictEqual at runner.test.cjs:336, inside basic.repository runner-controls (CHILD_EXIT 1).
reproduction: Hosted CI "Basic game checks" job, mostly ubuntu-24.04. Passes locally on Windows.
started: Intermittent since the test was added in a094216 (2026-11-25); predates repair round 3d (bc44e03, d0355b9).

## Eliminated

- hypothesis: Repair round 3d (bc44e03, d0355b9) broke the scenario group on Linux through `loadDriver` path or case checks on the temp mock driver.
  evidence: The blocked rows are rows 1 and 2, the gameplay-checks and asset-pipeline legacy rows (`tasks` keeps insertion order). The two scenario rows that go through `loadDriver` and `groupLimit` pass in every failing run. The same failure occurred before round 3d, in run 46116197335 on 7eba9ad and run 46137356827 on f535d98.
  timestamp: 2026-11-29
- hypothesis: A deterministic Linux path defect (separator, case, realpath) in `readLegacy` or the asset receipt parsing.
  evidence: The pattern varies per run and per row: ['blocked','pass',...] in 46204497281 (Linux), ['pass','blocked',...] in 46172079667 (Linux) and 46223710579 (Windows), and four pass on Linux in 46222993044, 46221813919 and 46203447481. A deterministic path defect cannot produce independent per-row outcomes.
  timestamp: 2026-11-29

## Evidence

- timestamp: 2026-11-29
  checked: `gh run view --log-failed` for 13 failing hosted runs between 7eba9ad and 863bec7.
  found: Every failure is this test. The status vectors are ['blocked','blocked','pass','pass'] (10 Linux runs), ['blocked','pass','pass','pass'] (Linux 46204497281) and ['pass','blocked','pass','pass'] (Linux 46172079667, Windows 46223710579). The test was added in a094216 (2026-11-25) and fails intermittently since then.
  implication: The defect is in the legacy adapter path, row-independent and timing-dependent. It is not introduced by round 3d.
- timestamp: 2026-11-29
  checked: suites.cjs `legacy` and `readLegacy`.
  found: `legacy` takes `started = Date.now()` before launching the child. `readLegacy` throws "Legacy report predates shared run" when `fs.statSync(report).mtimeMs < started`. The mocked child writes each report within about a millisecond of `started`.
  implication: The guard compares a filesystem timestamp with the process wall clock. These are different clocks.
- timestamp: 2026-11-29
  checked: Kernel documentation for file timestamps (https://kernel.org/doc/html/latest/filesystems/multigrain-ts.html).
  found: Linux stamps inode times from a coarse clock that advances once per jiffy. Date.now() reads the fine-grained realtime clock, so a file written just after Date.now() can carry an mtime up to a tick earlier.
  implication: On ubuntu-24.04 a report the mock writes within the same tick as `started` usually gets mtime < started.
- timestamp: 2026-11-29
  checked: Local Windows probe, 5000 writes, each compared with a Date.now() taken just before the write.
  found: 0 of 5000 mtimes were earlier than the preceding Date.now() on this workstation.
  implication: Explains why the test passes locally on Windows. The hosted Windows image lagged at least once (336c854).
- timestamp: 2026-11-29
  checked: Scratch copy of the test body that moves the process wall clock ahead of the filesystem clock with `t.mock.timers.enable({apis: ['Date']})` and prints each row's message.
  found: Ahead by 0 ms and 5 ms, four pass. Ahead by 50 ms, ['blocked','pass','pass','pass']. Ahead by 1000 ms, ['blocked','blocked','pass','pass'] with "Legacy report predates shared run: <root>/.local/runs/gameplay-checks/summary.json" and "... asset-pipeline/result.json".
  implication: Forcing the clock lag on Windows reproduces the exact hosted vectors and names the blocked reason. Confirmed.

## Resolution

root_cause: "`legacy()` in suites.cjs took a run's start from `Date.now()`, and `readLegacy` rejected any report whose filesystem mtime was earlier. File times come from the filesystem clock, which on the hosted Linux kernel advances once per tick and can trail Date.now(). A report written within one tick of the start was dated before it and blocked as 'Legacy report predates shared run'. Real children take seconds, so only the mocked children of RunGroups_LegacyAdapters_ReportNumericTiming hit it."
fix: "Commit ae099a9. `legacy()` reads its start from the mtime of an empty probe file it creates and removes at once in the invocation directory (`fileClock`). Both sides of the comparison now use the filesystem clock. The stale-report guard is unchanged."
oracle_type: specified
verification:
  red: "RunGroups_WallClockAheadOfFileClock_AcceptsReportWrittenAfterStart failed on the old code on Windows with 'blocked: Legacy report predates shared run: ...gameplay-checks/summary.json'."
  green: "The same test passes after the fix. The forced-lag scratch reproduction passes four rows at 0, 50, 1000 and 60000 ms ahead."
  mutation: "Mutant `fileClock` returning 0 is killed by RunGroups_LegacyReportWrittenBeforeStart_BlocksAsStale. Mutant `Date.now()` (the old code) is killed by the wall-clock test."
  stability: "RunGroups_* tests: 30 repeats, 0 failures."
  regression: "node --test game-tests, lan-checks and phase06-drivers: 185/185. game-tests basic.strict-build, basic.pure, basic.repository: PASS 3/3, run e2da2690-8ea6-40b5-b9c6-7ad91b43c457 at ae099a9."
  environment: "Linux not run locally. Needs a hosted Basic game checks run on both platforms."
  guardrail_verdict: accepted
files_changed: [src/godot-game/tools/game-tests/suites.cjs, src/godot-game/tools/game-tests/runner.test.cjs]

- Resolved 2026-11-29: hosted Basic game checks run 46262547809 on 065bf93 passed on ubuntu-24.04 and windows-2025; review clean (06-REVIEW "Hosted CI clock fix review", f1b9ca8).
