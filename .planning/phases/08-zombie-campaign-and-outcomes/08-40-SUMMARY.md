---
phase: 08-zombie-campaign-and-outcomes
plan: "40"
subsystem: campaign-review
status: complete
tags: [review, baseline, measurements, repairs, documentation]
requires: ["08-39"]
provides: [clean-review, baseline, review-rounds]
affects: ["08-41", "08-42"]
tech-stack:
  added: []
  patterns:
    - each repair is read by a reviewer who did not write it, with every caller of the touched members
    - a rule is broken once in a copy, so that its test is seen red
key-files:
  created:
    - .planning/phases/08-zombie-campaign-and-outcomes/08-REVIEW.md
    - .planning/phases/08-zombie-campaign-and-outcomes/08-REVIEW-ROUND-1.md
    - .planning/phases/08-zombie-campaign-and-outcomes/08-REVIEW-ROUND-2.md
    - .planning/phases/08-zombie-campaign-and-outcomes/08-REVIEW-ROUND-3.md
    - .planning/phases/08-zombie-campaign-and-outcomes/08-REVIEW-ROUND-4.md
    - .planning/phases/08-zombie-campaign-and-outcomes/08-REVIEW-ROUND-5.md
    - .planning/phases/08-zombie-campaign-and-outcomes/08-REVIEW-ROUND-6.md
    - .planning/phases/08-zombie-campaign-and-outcomes/08-REVIEW-ROUND-7.md
    - .planning/phases/08-zombie-campaign-and-outcomes/08-REVIEW-ROUND-8.md
    - .planning/phases/08-zombie-campaign-and-outcomes/08-REVIEW-ROUND-9.md
  modified:
    - src/godot-game/core/docs/README.md
    - src/godot-game/game/docs/README.md
    - src/godot-game/tests/verification/docs/README.md
    - docs/workflow/local-testing.md
decisions: [U-74 to U-102, U-104, U-105, U-106]
requirements-completed: []
metrics:
  completed: 2026-12-26
actuals:
  tokens: 610000
  tasks: 4
  commits: 196
plan_head_before: 4d231d2e6b0f39ac3086082b6113aba47a2daa79
plan_head_after: c36919b5ab251e0563c6420aca6d7ddedbf5f347
---

# Phase 8 Plan 40: Baseline, review and repairs Summary

**The whole phase was measured once, read in nine rounds by fresh reviewers and repaired. Round 9 is clean on `9e3b815b9962fc7d8a1fc2d72abd250ba6a17c1d`. All 131 findings have a result, and none is open. Every check without a window that closes the review has a pass; the section "Closing checks" says on which commit. No game window was opened.**

The commit count and the tokens cover the time from the first repair of this plan to its close. The merges with #48 and #49 and the commits of 08-41 lie in the same range. The tokens are the characters of the difference divided by four, without generated content.

## Baseline

All commands ran once on `b6de22a4` before round 1; the table with run IDs and minutes stands in [08-REVIEW](08-REVIEW.md), "Baseline". 17 of 18 commands passed. Red was `gameplay-checks.runner.integrity`.

**Older red rows with base proof:** none. The one red row was green on the base commit `f52d3ca0` (run `cd774c67`), so this phase had broken it. It became finding B-01 and is repaired in `8bea977d`.

## Measurements against the targets

| What | Target | Result |
| --- | --- | --- |
| Step, median of all seven scenes with 300 zombies | 16 ms (U-09) | 2.10 to 8.97 ms on `855cd613` |
| Step of `retreat-morning` after the new zombies (U-96) | 16 ms | 13.13 ms on a busy PC. Round 3 measured old and new code side by side: they cost the same. 08-42 measures it once more on a quiet PC |
| Build of the public world, median | 8 ms (U-14) | 6.3 to 7.0 ms (08-24) |
| `basic.pure` | limit 240 s | 140.4 s on `9fc5802a` |
| Frame time with a crowd | none | needs a window: 08-42 |

## Rounds and findings

| Round | Commit | Reviewers | P0 | P1 | P2 | P3 |
| --- | --- | --- | --- | --- | --- | --- |
| Baseline | `b6de22a4` | — | 0 | 1 | 0 | 0 |
| 1 | `8bea977d` | 23 | 0 | 4 | 28 | 62 |
| 2 | `c59bb8a3` | 10 | 0 | 0 | 5 | 18 |
| 3 | `1755ca14` | 4 | 0 | 0 | 0 | 8 |
| 4 | `bc97a946` | 3 | 0 | 0 | 0 | 2 |
| 5 | `8f8e7ab4` | 1 | 0 | 0 | 0 | 1 |
| 6 | `e3532ad3` | 1 | 0 | 0 | 0 | 1 |
| 7 | `11587209` | 1 | 0 | 0 | 0 | 0 |
| 8 | `9fc5802a` | 1 | 0 | 0 | 1 | 0 |
| 9 | `9e3b815b` | 1 | 0 | 0 | 0 | 0 |

In round 4 two lanes found the same fault; it counts once here. Each finding stands with its result and commit in [08-REVIEW](08-REVIEW.md), and the complete answers in the nine files of the rounds.

After round 5 the way of working changed (U-105): each later round read one repair with every caller and every order of its states. Rounds 8 and 9 read only the script of one row and one comment, which changed after round 7.

## Changed files

310 files outside `.planning/` changed in 122 commits with the types `fix`, `test` and `perf` of this plan. The largest groups:

| Area | Files |
| --- | --- |
| Test classes, `tests/verification` | 102 |
| Drivers and their self-tests, `tests/scenarios` | 35 |
| Core: campaign 24, camp 15, combat 7, inventory 5, snapshot 5, others 11 | 67 |
| Client, `game/foundation` | 69 |
| Tools and gates | 21 |

This command prints the whole list:

```bash
git log --format= --name-only --grep='^\(fix\|test\|perf\)(08-40)' cf1eecf0..HEAD -- . ':(exclude).planning' | sort -u
```

## Closing checks

The closing checks ran as the first part of 08-42. [08-RENDERED-EVIDENCE](08-RENDERED-EVIDENCE.md) has every run ID, and the failed runs too.

| Check | Commit | Result |
| --- | --- | --- |
| `--pr` | `55d53b29` and `9fc5802a` | 4 of 4, both times |
| `ArchitectureRuleTests`, `NamespaceRuleTests` | `55d53b29` | 18 of 18 |
| `campaign.headless` | `55d53b29` | 16 of 18. `retaliation` failed by a fault in its script, `lan.start` by a time limit on a busy PC |
| `campaign.headless.retaliation` | `9e3b815b` | passed twice after its repair |
| `camp.headless` | `55d53b29` | 12 of 15. Three rows failed by a time limit on a busy PC |
| `campaign.headless.lan.start`, `camp.headless.walls`, `.guards`, `.lan.races`, each alone | `2ee4a7f9` | 4 of 4 |
| `survivors.headless` | `55d53b29` | 7 of 7 |
| `survivors.packaged` | `2ee4a7f9` | passed |
| `gameplay-checks.core`, `.runner` | `55d53b29` | 6 of 6 |
| `lan-checks.core`, `.adapters`, `.network`, `.runner` | 13 rows `55d53b29`, 6 rows `2ee4a7f9` | 19 of 19 |
| `verification.docs`, `.pins`, `.runner`, `.state`, `.engine` | `55d53b29` | 5 of 5 |
| Strict build and `basic.repository` | `9e3b815b` | 2 of 2 |
| Self-tests of the drivers, bindings, edge checks 06, 07, 08 | `2ee4a7f9` | 897 of 897; 180; 132, 168 and 164 |

After `55d53b29` only three files outside `.planning/` changed: the script of `retaliation`, its self-tests and one comment in a test class. After `9e3b815b` nothing outside `.planning/` changed. So the passes on the older commits count for the reviewed code. These commands show it:

```bash
git diff --name-only 55d53b29..HEAD -- . ':(exclude).planning'
git diff --name-only 9e3b815b..HEAD -- . ':(exclude).planning'
```

**Still open:** the content cases and the complete `verification.rules` run once more after the rows with a window, because they need a quiet PC. That is the last part of 08-42.

## Decisions

The orchestrator recorded U-74 to U-102 and U-104 to U-106 for this plan in [08-DECISIONS](08-DECISIONS.md). U-102 filed one older fault as issue #50: an archer without arrows keeps his worse gear while he waits.

## Deviations

- Nine rounds instead of at most five. U-105 says why and what changed.
- The closing checks did not run on one commit. The script of one row was repaired between them; see "Closing checks".
- `dev` came in twice while the review ran (#48 and #49). Round 4 read the merge with #49, so it is also the check that 08-41 asks for (U-103).
- The self-test of U-51 was already repaired (U-54), so this part of task 1 had no work.

## What later plans must know

- **08-41** had to generate the content and the bindings again after the merge with #49. This is done.
- **08-42** measures `retreat-morning` on a quiet PC and the frame time with a crowd, and looks at the pictures.
- Round 9 left two suggestions for `silentWalker` in `campaign-headless.cjs`: begin at 40 u, and say in the comment that the rule needs a player who stands still.

## What the review does not prove

No window, no picture, no sound, no two computers, no Windows and Linux together, and no judgement of a person.
