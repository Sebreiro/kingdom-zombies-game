---
phase: quick-261217-sjc
plan: 01
subsystem: testing
status: complete
tags: [verification-runner, test-discovery, xunit-traits, catalog, phase-end-selection, node-test]

requires:
  - phase: quick-261208-1vt
    provides: Manifest-free verification runner that finds its cases through the Case and Group traits of the built test assembly
provides:
  - Discovery guards in the verification runner (DISCOVERY_CASE, DISCOVERY_CATALOG, DISCOVERY_FLOOR) on every run and on --list
  - FLOORS, the measured case count of each of the seven groups, as the one place a shrinking set is noticed
  - Group-trait test sources as inputs of each verification catalog row, found by a scan
  - CATALOG_VERIFICATION_GROUPS at catalog load when catalog rows, runner floors and source traits disagree
  - Docs rebind gate that fails below the docs floor
  - basic.repository minimum of two Check=repository tests
affects: [phase-end selection, verification runner, rebind gates, Phase 8 and later phase ends, Phase 11 TEST-12]

tech-stack:
  added: []
  patterns:
    - "Floors as counts, not a second list of case names: one frozen constant whose keys are also the accepted group names"
    - "Pure guard functions proven with fabricated listings in node:test, run in every --pr through basic.repository"
    - "Catalog inputs derived by scanning trait literals in test sources instead of a typed file list"

key-files:
  created:
    - src/godot-game/tools/verification/check.test.cjs
  modified:
    - src/godot-game/tools/verification/check.cjs
    - src/godot-game/tools/verification/rebind-gates.cjs
    - src/godot-game/tools/verification/bindings.test.cjs
    - src/godot-game/tools/game-tests/basic.cjs
    - src/godot-game/tools/game-tests/basic.test.cjs
    - src/godot-game/tools/game-tests/catalog.cjs
    - src/godot-game/tools/game-tests/catalog.test.cjs
    - docs/workflow/verification.md
    - docs/workflow/local-testing.md
    - .planning/ROADMAP.md

key-decisions:
  - "R1: a Group test without a Case trait is accepted only when it carries a Check or a Tier trait (a basic check runs it); pins stays at 25 and no C# file changed"
  - "R2: discovery reads one unfiltered listing instead of a second process, because the runner contract fixtures bound a whole run to five seconds"
  - "R3: the keys of FLOORS in check.cjs are the group names the runner accepts; catalog.cjs requires check.cjs and compares rows, floor keys and source traits at load"
  - "R4: an unmapped or deleted file under tests/verification selects all six groups, except a test file with Tier traits and neither a Group nor a Case trait"
  - "R5: the guard proofs live in verification/check.test.cjs and basic.repository runs it in every --pr"
  - "Floors are the measured counts: rules 365, engine 13, runner 32, pins 25, docs 40, state 44, control 4"

requirements-completed: [QUICK-261217-SJC]

metrics:
  duration: 18min
  completed: 2026-12-17
  tasks: 3
  files: 11

actuals:
  tokens: 14900
  tasks: 3
  commits: 3
plan_head_before: 7639e7d7bb91bbe5b62227cedaf974b66e725640
plan_head_after: f2d55b3659d15ea7b331b10b5a2b5da716b3e352
---

# Quick Task 261217-sjc Plan 01: Guard the Verification Case Set Summary

**The verification runner now fails when its case set shrinks or a group name drifts, and a phase end reruns a group whose test sources changed (backlog 999.8, 999.9 and 999.10).**

## Performance

- **Duration:** 18 min
- **Started:** 2026-12-17T19:48:53Z
- **Completed:** 2026-12-17T20:06:46Z
- **Tasks:** 3 of 3
- **Files changed:** 11 (1 created, 10 modified)

## What changed

- **999.8, a shrinking set fails.** `check.cjs` holds `FLOORS`, the fewest cases each group may hold. `discover` reads one unfiltered listing and returns `requireGroups(fromListing(listing))`, so every run and `--list` pass the guards before selection.
  - `DISCOVERY_CASE`: a test of a Group class has no Case trait and carries neither a Check nor a Tier trait.
  - `DISCOVERY_FLOOR`: a group holds fewer cases than its floor. The message names every short group with its count and its floor.
  - The docs rebind gate (`rebind-gates.cjs`) fails with "docs PASS n/n is below the floor F". The unreachable launch precondition is removed.
  - `basic.repository` requires at least two `Check=repository` tests (`REPOSITORY_TEST_FLOOR`).
- **999.9, every group has one catalog row.** `requireGroups` fails with `DISCOVERY_CATALOG` when a discovered group is not a floor key, or a floor key has no case. `catalog.cjs` fails at load with `CATALOG_VERIFICATION_GROUPS` when its six rows, the floor keys without `control`, and the Group traits in the test sources name different groups. The message names each group, the side that lacks it and the file that carries a source-only name.
- **999.10, a group is reselected when its sources change.** `catalog.cjs` scans `src/godot-game/tests/verification/` (without `bin`, `obj` and `.godot`) for `Trait("Group", "<name>")` literals. Each row's inputs now include the files that carry its Group trait. No list of test files is typed anywhere. At `--phase-end`, a changed or deleted file there that is an input of no row selects all six rows with the reason "verification source outside every group changed".

## Measured floors

Measured with the unchanged runner on the tree built from `7639e7d7`, before any edit. Every count equals the count expected from the sources.

| Group | Measured | Expected | Floor |
| --- | --- | --- | --- |
| rules | 365 | 365 | 365 |
| engine | 13 | 13 | 13 |
| runner | 32 | 32 | 32 |
| pins | 25 | 25 | 25 |
| docs | 40 | 40 | 40 |
| state | 44 | 44 | 44 |
| control | 4 | 4 | 4 |
| Total | 523 | 523 | |

The unfiltered listing holds 1664 tests. Exactly one test has a Group and no Case: `ConfigurationTests.Check_GameCompileItems_NameExistingFiles` (traits `Group=pins`, `Tier=1`). The unfiltered listing took about 1.15 s against 0.88 s for the filtered one.

## The five refinements (for the creator)

The approved design changed in five details because the code forced it. Each is implemented as written here.

- **R1 (999.8a exemption).** The decided exemption was "tests carrying a `Check` trait". The one affected test, `ConfigurationTests.Check_GameCompileItems_NameExistingFiles`, carries `Tier`, not `Check`: "Check" is only its method name prefix. So a Group test without a Case trait is accepted only when it carries a `Check` trait or a `Tier` trait, that is, when a `basic.*` check runs it. No C# file changed and pins stays at 25. The floor of the group still protects an exempt test that used to be a case.
- **R2 (999.8a listing).** The decided design added a second, unfiltered listing. `RunnerProcessFixture.Finish` kills a fixture run after five seconds, so a second process was not allowed. `discover` asks for one unfiltered listing instead of the filtered one, and `fromListing` skips the tests that are not runner cases.
- **R3 (999.9 names).** `RunnerProcessFixture.CopyFixtureInputs` copies only five tool files into a fixture, so `check.cjs` cannot require `game-tests/catalog.cjs`. The keys of `FLOORS` in `check.cjs` are the group names the runner compares the listing with. `catalog.cjs` requires `check.cjs` and fails at load when the three name sets differ.
- **R4 (999.10 unmapped rule).** A file under `src/godot-game/tests/verification/` selects all six groups when no verification row covers it, except a test file that carries `Tier` traits and neither a `Group` nor a `Case` trait. Such a file is a `basic.pure` test file, and `basic.pure` runs at every phase end. Without this exception every game phase would select all six groups, because each phase adds Tier-1 tests there. Helpers without a trait, untagged test classes, non-C# files and deleted files still select all six.
- **R5 (proof in pull requests).** Hosted CI runs only `game-tests/check.cjs --pr`. The guard proofs live in the new `verification/check.test.cjs`, and `basic.cjs` adds it to `repositoryControls`, so every `--pr` run executes them.

## Task Commits

1. **Task 1: Runner discovery guards end to end** - `884bd2fe` (feat)
2. **Task 2: Group test sources as catalog inputs, name agreement, docs gate floor** - `4e895eae` (feat)
3. **Task 3: Documents, backlog removal and the final gate** - `f2d55b36` (docs)

The summary, the plan and STATE.md are not committed here; the orchestrator commits them.

## Final gate

All four commands ran once, in order, on the committed tree `f2d55b36`. No game window was opened.

| # | Command | Summary line | Run id |
| --- | --- | --- | --- |
| 1 | `node --test src/godot-game/tools/verification/check.test.cjs src/godot-game/tools/game-tests/basic.test.cjs src/godot-game/tools/game-tests/catalog.test.cjs src/godot-game/tools/game-tests/runner.test.cjs src/godot-game/tools/verification/bindings.test.cjs` | `tests 89`, `pass 89`, `fail 0`, `skipped 0` | none (node:test writes no report) |
| 2 | `node src/godot-game/tools/verification/check.cjs --group runner` | `PASS 32/32 selected obligations` | `813c4076-085c-4956-888e-1c5660eea7ac` |
| 3 | `node src/godot-game/tools/verification/rebind-gates.cjs --base origin/dev docs` | `PASS docs PASS 40/40 summary=.local/runs/verification/3ac8dbbf-0f23-4568-a309-302a9ab90a98/summary.json` | `3ac8dbbf-0f23-4568-a309-302a9ab90a98` |
| 4 | `node src/godot-game/tools/game-tests/check.cjs --pr` | `PASS 4/4 objective checks` | `9548384a-ba79-41ac-aaf7-be32fa272c28` |

Notes on the reports:

- Runs 2 and 3 record revision `f2d55b36`, status `pass` and no failure.
- Run 4 records revision `f2d55b36` and `clean: false`. The only uncommitted path was the untracked quick-task folder with the plan, which the orchestrator commits.
- In run 4, `basic.repository` ran the four node files, including `verification/check.test.cjs` (74 tests, 74 passed), and found two `Check=repository` tests: `DocumentationProjectTests.Check_ActualProjectPages_MatchesEvaluatedReferences` and `DocumentationTests.Check_RepositoryIndex_ResolvesAuthority`.

Earlier runs in this task:

| Purpose | Command | Result | Run id |
| --- | --- | --- | --- |
| Build the new worktree (Task 1 step 1) | `node src/godot-game/tools/game-tests/check.cjs --case basic.strict-build` | `PASS 1/1 objective checks` | `e9608c80-80bb-4ab1-b26f-5af96e530c44` |
| Task 1 tracer through the real assembly | `node src/godot-game/tools/verification/check.cjs --cases runner.selection,runner.process.timeout,runner.process.repeat,edge.rule-01.empty` | `PASS 4/4 selected obligations` | `8a8f1fad-e9e3-4876-820e-7e601208a0af` |
| Task 1 floors equal the listing | `check.cjs --list` piped into the count comparison | `{"control":4,"docs":40,"engine":13,"pins":25,"rules":365,"runner":32,"state":44}`, exit 0 | none |
| Task 2 selection | the `select` command of the plan | `rules\|state\|rules,engine,runner,pins,docs,state\|rules,engine,runner,pins,docs,state\|`, exit 0 | none |

Run `8a8f1fad` records revision `7639e7d7` because Task 1 was not yet committed when it ran.

## Red and baseline evidence

- **Task 1.** The seven tests of `check.test.cjs`, run against the `origin/dev` copy of `check.cjs`, failed 7 of 7. The new `verifyMembership` test failed against the unchanged `basic.cjs`.
- **Task 2.** Before the implementation, six tests failed: the classify test, the group-sources test, the two selection tests that expect a selection, the name-agreement test and the docs judge test. The plan's selection command printed `||||` and exited 1, which is finding MD-03.
- **Task 3.** At the baseline the backlog held 17 headings, three of them promoted. After the task it holds 14, and `git diff origin/dev -- .planning/ROADMAP.md` shows 30 removed lines and no added line.

## Decisions Made

- The discovery messages name both directions of a name mismatch in one message, because a mistyped Group value both adds an unknown group and can empty the real one.
- The scan accepts the named-argument form `Trait(name: "Group", value: "...")` as well as the positional form, so a later style change cannot hide a group from the catalog.
- A catalog object without the scanned "outside" set (for example a `structuredClone`) treats every uncovered verification source as unmapped. This errs towards selecting more groups.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] Two mistakes in the new test file, fixed before the task commit**
- **Found during:** Task 1
- **Issue:** `check.test.cjs` had a misplaced bracket (a syntax error), and one expected row used the wrong fabricated test name. The first "red" run therefore failed on the syntax error, not on the missing behaviour.
- **Fix:** Corrected both. Then the fixed test file was run against the `origin/dev` copy of `check.cjs` to record a real red result (7 of 7 failed), and against the new code (7 of 7 passed).
- **Files modified:** `src/godot-game/tools/verification/check.test.cjs`
- **Commit:** `884bd2fe`

**2. [Rule 1 - Bug] One over-specified selection test corrected**
- **Found during:** Task 2
- **Issue:** My first build-output test used `Analyzers/obj/Generated.cs`. The existing folder input `tests/verification/Analyzers/` of the rules row covers that path, so the rules row was selected at the baseline too. That is existing behaviour of declared folder inputs, not of the new rule, and Git never reports an ignored `obj` path.
- **Fix:** The test uses `Models/obj/Generated.cs`, which no row covers, so it proves the `bin`/`obj` exclusion of the new rule.
- **Files modified:** `src/godot-game/tools/game-tests/catalog.test.cjs`
- **Commit:** `4e895eae`

### Other differences

- **Task 2 commit pattern.** Task 2 is marked `tdd="true"`. The tests were written and run red before the implementation, but the task has one commit, not a `test` commit followed by a `feat` commit, because the plan and the orchestrator both ask for one commit per task.
- **Run order.** The Task 3 commit was made before the final gate, so that the reports record the final revision. The five node test files passed (89 of 89) before that commit and again in the gate.
- **Task 3 step c.** No page under `docs/` enumerates the runner's discovery diagnostics (`DISCOVERY_DUPLICATE` appears nowhere in `docs/`), so nothing was added there.
- **Task 3 step g (cleanup).** Skipped by orchestrator instruction: the run reports under `.local/runs/` are kept and the orchestrator cleans up at task end. Free space on the drive is 295 GB, so no payload was deleted.
- **State updates.** `STATE.md` and the roadmap progress were not updated by this executor. The orchestrator owns the quick-task records.

## Issues Encountered

None. No check failed on the final tree, no guard was weakened, no floor is below its measured value and no exemption is wider than R1.

## Known limits

- **T-261217-04 (accepted in the plan).** One edit to `FLOORS` lowers what every guard accepts, and a Group test that lost its Case but keeps a Tier or Check trait is noticed only by its group's floor. Both are one visible diff line in a reviewed file.
- A test that lost both traits is not a runner case. Only the floor of its group notices it. `docs/workflow/verification.md` says so.
- The scan result is cached per checkout root for the life of the process.

## Note on backlog entry 999.17

Item (3) of backlog entry 999.17 (the `local-testing.md` line 33 wording, LO-06) is now done: the sentence states the per-group rule. The entry was left unchanged as instructed, so its text still lists item (3).

## Next Phase Readiness

- The branch `feature/261217-sjc-guard-verification-case-set` holds three commits on top of `origin/dev` `7639e7d7`. It is not pushed and has no pull request; the orchestrator does both.
- A later change that adds or removes verification cases must change `FLOORS` in the same change. A new group needs a floor key, a catalog row in `ruleInputs` and a test class with its Group trait, or both the runner and the catalog fail.

## Self-Check: PASSED

- Created file exists: `src/godot-game/tools/verification/check.test.cjs`.
- Commits `884bd2fe`, `4e895eae` and `f2d55b36` are ancestors of HEAD; `git rev-list --count 7639e7d7..HEAD` is 3.
- `git diff --name-only origin/dev` lists exactly the eleven files of the plan. No file under `src/godot-game/game/`, `src/godot-game/core/` or `src/godot-game/tests/` changed.
