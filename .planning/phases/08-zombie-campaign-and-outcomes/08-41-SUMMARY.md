---
phase: 08-zombie-campaign-and-outcomes
plan: "41"
subsystem: campaign-merge
status: complete
tags: [merge, content, bindings, controls]
requires: ["08-40"]
provides: [merged-dev, bound-content, map-action]
affects: ["08-42"]
tech-stack:
  added: []
  patterns: []
key-files:
  created:
    - src/godot-game/tests/verification/MapControlTests.cs
  modified:
    - src/godot-game/game/content/pack-index.json
    - src/godot-game/game/content/packs/compatibility.json
    - src/godot-game/game/content/packs/delivery.json
    - src/godot-game/game/content/packs/text-data.json
    - src/godot-game/game/foundation/controls/ControlAction.cs
    - src/godot-game/game/foundation/controls/ControlNames.cs
    - src/godot-game/game/foundation/world/FoundationWorldInput.cs
decisions: [U-103]
requirements-completed: []
metrics:
  completed: 2026-12-26
actuals:
  tokens: 83000
  tasks: 3
  commits: 7
plan_head_before: 10fdcb73c9b6d73e064a5644a7f64195901c527d
plan_head_after: bc97a9460f6c949c4893984480d372479eae9492
---

# Phase 8 Plan 41: Newest dev, generated content and bindings Summary

**The branch holds `dev` at `cf1eecf0` with pull request #49. The content and the bindings were generated again, the map key is an action of the controls page, and round 4 of the review read all of it. The state that the window rows of 08-42 test is `9e3b815b9962fc7d8a1fc2d72abd250ba6a17c1d` plus changes in `.planning/` only.**

| Commit | Content |
| --- | --- |
| `16168868` | Merge of `dev` (`cf1eecf0`) |
| `1b76ff88` | The map key as an action of the controls page |
| `b4cb0540` | Its tests |
| `3dc269d3` | Content generated again |
| `0d65cccf` | New hashes of the bound sources |
| `bc97a946` | Notes of the merge |

The commit count also holds the commit of #49 itself. The tokens are the characters of the difference to the first parent of the merge, divided by four, so they contain #49 too.

## Merge base

Old: `3efe6510` (pull request #48). New: `cf1eecf0060a292945feb90b9fd57b90cee6e2ad`. `dev` was fetched again before the last checks and had not moved.

## Earlier merges between waves

| Merge | `dev` at | What came in | Notes and repeated checks |
| --- | --- | --- | --- |
| `b467f4b4` | `ef7ca704` | #36 | [08-MERGE-NOTES](08-MERGE-NOTES.md), sections 1 to 9 |
| `05035722` | `8c05fd5b` | #38 | section 10 |
| `13eff00b` | `da159fd9` | #40 | section 11 |
| `5468384e` | `8493bbcb` | #41 | section 12 |
| `be5930c6` | `1e9532ba` | #42 | section 12 |
| `ad6c37d7` | `f52d3ca0` | #43: test children add no user PATH entries | no section. The baseline of 08-40 ran on a later commit |
| `8f76c955` | `3efe6510` | #48: trees of the clearings in front of the sky | no section. The first complete runs after it, on `f18a2794`: strict build, repository checks and pure tests (run `9d5cfe67`), and `campaign.headless` 18 of 18 (run `850d6e08`) |
| `16168868` | `cf1eecf0` | #49: left click in the inventory, changeable keys | section 13, this plan |

## Conflicts

13 rows of files, solved by meaning; the table stands in [08-MERGE-NOTES](08-MERGE-NOTES.md), section 13.1. Generated files were taken from `dev` and then generated again. Nobody merged one by hand. The protocol number stays 5, because #49 brought no new message.

## Generated files and their source

| File | Source of the change |
| --- | --- |
| `schema/fields-foundation.json`, `schema/fields-items-combat.json` (`sourceSha256`) | the merged specification |
| `packs/text-data.json`, `packs/compatibility.json` | the merged specification and the field documentation |
| `packs/delivery.json`, `pack-index.json` | the hashes of the files above and of the game guide page |

## Checks

| Check | Commit | Result |
| --- | --- | --- |
| 13 content cases | `0d65cccf` | 13 of 13, run `f403a114-02c8-4ede-a5d8-84ad7ba4d5bd` |
| Strict build, headless game, three headless rows | `0d65cccf` | 5 of 5, run `ac07bdc3` |
| `basic.pure` | `0d65cccf` | passed, run `ba9c62a2` |
| Later checks | see [08-40-SUMMARY](08-40-SUMMARY.md), "Closing checks" | `--pr`, bindings (180), self-tests, edge checks, `campaign.headless` and the older groups have a pass on the reviewed code |

**The 13 content cases did not run on the final commit yet.** Four packages of repairs came after `0d65cccf`. None changed a bound source: `asset-bindings.cjs --check` still prints `valid=180` on the final commit. The cases and the complete `verification.rules` run once more in 08-42 after the rows with a window, because they need a quiet PC. Until then this criterion of the plan is open, and the pull request must not become ready before it.

## Review

Round 4, lanes L01 to L03, on `bc97a946`. The short form is in [08-REVIEW](08-REVIEW.md), "Check of the merge and the bindings". Two faults, both P3, are repaired by package 12. Rounds 5 to 9 read what changed later; round 9 is clean.

## Hosted checks

Green for Windows and Ubuntu on `11587209` (run 51885418574), on `9fc5802a` (run 51895226714) and on the reviewed commit `9e3b815b` (run 51899300929).

## Deviations

- The merge came before the last review rounds and not after them (U-103), so one round read the state that the last tests use.
- The map key joined the controls page. The specification of #49, section 17.10, asks for it.
- The content cases of the final commit moved behind the window rows; see above.
