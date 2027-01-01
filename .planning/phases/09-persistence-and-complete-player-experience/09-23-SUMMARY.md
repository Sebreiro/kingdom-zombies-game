---
phase: 09-persistence-and-complete-player-experience
plan: "23"
subsystem: phase-end-runs-and-evidence
status: complete
tags: [phase-end, full-pass, window-rows, repairs, list-of-targets, evidence, rendered-checks]
requires: ["09-22: the clean review, the kept saves, the pictures and the window drivers that had never run"]
provides: [09-RENDERED-EVIDENCE.md, the filled 09-VALIDATION.md, a pass for each of the 278 rows, a proof for each of the 29 requirements, TargetSight, TargetPicture, drafts for pull request 61 and the issues 39, 51 and 53]
affects: ["the phase verification and pull request 61", "phase 10: the ear, two computers", "phase 11: four players in windows, the reuse of evidence"]
tech-stack:
  added: []
  patterns: [a click or a key on a list that moves counts only where nothing has just moved, a test script reads the place and the number of a row from one draw, a pass that holds only by content is named as such]
key-files:
  created:
    - .planning/phases/09-persistence-and-complete-player-experience/09-RENDERED-EVIDENCE.md
    - src/godot-game/game/foundation/campaign/TargetSight.cs
    - src/godot-game/game/foundation/campaign/TargetPicture.cs
    - src/godot-game/tests/verification/TargetSightTests.cs
    - src/godot-game/tests/verification/TargetFocusTests.cs
  modified:
    - src/godot-game/game/foundation/campaign/ (TargetChoice.cs, TargetKey.cs, TargetKeys.cs, TargetReport.cs, surfaces/TargetPanel.cs)
    - src/godot-game/game/foundation/controls/ControlButton.cs
    - src/godot-game/tests/scenarios/ (the drivers of camp, campaign, persistence and survivors, with their own tests)
    - src/godot-game/tests/verification/ (CampaignHudTests, RunnerProcessFixture, TargetChoiceTests, TargetKeysTests)
    - .planning/phases/09-persistence-and-complete-player-experience/ (09-VALIDATION.md, 09-REVIEW.md, 09-DECISIONS.md, 09-SCENARIOS.md)
decisions:
  - "U-175, U-188, U-189, U-190: when a row runs again, and when an old pass is kept and named as such"
  - "U-176 to U-182: repairs of test scripts"
  - "U-184 to U-187: a click or a key on the list of targets counts only where nothing has just moved, and the wheel scrolls one row"
requirements-completed: [WORLD-04, WORLD-06, WORLD-07, SESSION-02, SESSION-03, SESSION-04, SESSION-05, SESSION-06, SAVE-01, SAVE-02, SAVE-03, SAVE-04, SAVE-05, SAVE-06, SAVE-07, SAVE-08, DATA-01, DATA-02, DATA-03, DATA-04, UX-02, UX-03, UX-04, UX-07, ASSET-04]
metrics:
  duration: about 12.5 h from the first commit to the last, with the waits for runs and readers
  completed: 2027-01-01
actuals:
  tokens: 26680
  tasks: 5
  commits: 30
plan_head_before: 1e95a72f1899211fabbe3cff79cab8a157083d3b
plan_head_after: a4c1966f10f1af40370fc17c95848b5421cab46f
---

# Phase 9 Plan 23: The Phase-End Runs and the Evidence Summary

**Each of the 278 rows of the phase has a pass as its newest result, and each of the 29 requirements has a proof with a report. The one full pass itself failed with 276 of 278. Both checks of the creator are open.**

`requirements-completed` leaves out SESSION-01 (Linux was not tried), UX-01 and UX-05 (the second check of the creator) and UX-06 (nobody heard the sounds). Their automated part has passed.

The tokens are a quarter of the characters of the diff outside `.planning/`. The commits are counted up to the closing of the validation page. This summary is one more.

## What a player gets

- **Nobody sends a squad by accident any more.** In the new list of targets a row could slide under the pointer or the focus just as the player chose. Now a click counts only where nothing has moved for half a second, and the keys wait in the same way (U-184 to U-186).
- One notch of the wheel scrolls the list by one row and not by two (U-187).

## The tasks

| Task | Result |
| --- | --- |
| 1. Free space, desktop, pictures of 09-22 | Done by the orchestrator. Its numbers stand in [09-RENDERED-EVIDENCE](09-RENDERED-EVIDENCE.md), "Before the full pass" |
| 2. The new window rows | 7 rows and 29 hub rows passed, after repairs of scripts |
| 3. The one full pass | Ran once. **276 of 278 passed, 2 failed** |
| 4. A decision for each red row | Both faults lay in tests and are repaired. A fault of the game found on the way is repaired too. 278 rows, 0 open |
| 5. Evidence, validation page, drafts | Done. The comments and the text of the pull request are drafts, the orchestrator sends them |
| 6. Verification and pull request | **Open, the orchestrator does it.** See the marked place below |

<!-- TASK 6: the orchestrator adds here the result of the goal verification, the hosted checks, the state of pull request 61 and of the cleanup. -->
**Result of task 6:** not done yet.

## The full pass

Run `65a68009-7cc2-4022-918f-e16eb0d66c1b` on `5e590908183907820e6018435a64f298c2f2b9fa`, clean tree, 04:32:40 to 09:09:53 UTC.

| Value | Number |
| --- | --- |
| Selected | 278: 27 of tier 1, 126 of tier 2, 125 of tier 3 |
| Passed, failed, blocked | 276, 2, 0 |
| Omitted | 118, all planned for other phases or as procedures |
| Waiting for a person | 4 judgements of `asset-pipeline.rendered.hub-navigation` |
| Time | 277.2 min |

| Red row | Cause | Since then |
| --- | --- | --- |
| `campaign.solo.rally` | Script. A row of the list moved between the look and the click | pass in `e4c2ac60` |
| `verification.runner` | Script. A test started a process from a folder whose path was too long | pass in `57b2db3a` |

## The runs after it

| Run | Commit | Rows | Result |
| --- | --- | --- | --- |
| `57b2db3a-2298-4fe7-b439-0d44255c9eb7` | `db84866d` | 75 without a window | 74 passed, `basic.pure` failed at a too long test name |
| `b23317bc-7e24-42b4-a02b-20ee2d159b82` | `e11b9d9f` | 3 | 2 passed, `basic.pure` stopped at its limit |
| `4a383ee5-2266-4ed0-9319-898d44ac6f31` | `a0aaea21` | `basic.repository` | pass |
| `0c1d255b-9871-474a-986c-edbe6aa20aae` | `a0aaea21` | `basic.strict-build`, `camp.headless.walls` | pass, 2 of 2 |
| `6b23c478-c675-47b6-a7f2-d617b2548d2d` | `a0aaea21` | `basic.pure` | pass, 6,128 of 6,128 tests, 281.5 of 360 s |
| `e4c2ac60-4add-44fe-93b7-f9896f4c576a` | `a0aaea21` | `campaign.solo.rally` | pass |
| `69f212b5-54b4-48a7-9652-66e758795c3a` | `a0aaea21` | the other 40 affected rows with a window | pass, 40 of 40 |

**The check row by row.** A script compared the reports with the catalog.

| Newest pass | Rows |
| --- | --- |
| On `a0aaea21` | 45 |
| Older, no later change reaches the row by its paths | 106 |
| Older, **holds only by content** (U-189, U-190) | 127 |
| None | 0 |

**No row is open with an issue.** No limit, expected value or selection was changed to get a row green.

## Repairs

| What | Commits | Kind |
| --- | --- | --- |
| The list of targets: clicks, keys, arrows, wheel | `521d83d3`, `50493443`, `c38d61c2`, `25711ec4` | **game** |
| The walk with long texts, the refused recall, the small points of round 9 | `f08c5f36`, `8143d6f8`, `c9f8dd67` | script |
| The typing helper waits for its text | `677a23ba` | script |
| Clicks on the list of targets | `4567a5c4`, `72abf3e9`, `cd32f151`, `f02afa29`, `9c1d4315` | script |
| The runner test and four long test names | `73d61a53`, `e11b9d9f` | script |

Each one was read by an agent that had not written it, in the rounds 9 and 10 of [09-REVIEW](09-REVIEW.md). The last look is clean on `f805504b`.

New names: `TargetSight`, `TargetPicture`, and the values `Still`, `Refused`, `Steady` and `RefusedKeys` in the record of a draw. New rows, switches and text keys: none.

## Minutes against the estimate

| Part | Planned | Needed |
| --- | --- | --- |
| New and changed window rows, first runs | about 60 | 68 |
| Their second runs | not planned | 10 |
| The full pass, with the long rule group | 255, and up to 90 more for the rule group | 277, 49 of them for the rule group |
| Rows that ran again after the repairs | about 80 | 106, with the builds and one lost run of `basic.pure` |

## Commands of the plan

Run on 2027-01-01 before the commit of the page, and the tasks 2 to 5 once more after this summary was written.

| Task | Command | Printed |
| --- | --- | --- |
| 2 | window rows and hub rows | `window rows 7 hub rows 29` |
| 3 | the full pass | `fail 278 rows campaign.solo.rally verification.runner`, exit code 0. It prints red rows and leaves them to task 4 |
| 4 | each red row is decided | `278 rows 0 open` |
| 5 | requirements and checks of the creator | `29 requirements with a report` |
| 5 | `edge-check.cjs 09` | exit code 0, `"expected": 53` |
| 5 | `check.cjs --case basic.repository` | passed in `4a383ee5` on `a0aaea21`. On the commit of this summary the closing report has the result |

## Pictures

An agent looked, no person. All 13 of `campaign.solo.rally`, all 131 of the persistence rows, one of each of the 33 other window rows of the last run, and the earlier ones that the page names. No new fault. Only three rows keep a picture of the open list of targets.

## Still open for a person

**The two checks of the creator.** Resume with `/gsd-verify-work 9`.

1. Mute the sound, open the inventory, destroy a portal and wait for the answer. Is it right that the game says nothing?
2. Start a run with changed values, save, leave, load it, and join it from a second computer. Do the screens feel clear and calm?

**Also for a person:** how the sounds are (only `heldout.H25` plays some that can be heard), and the judgements P1 to P4 of the hub navigation.

**Questions, no faults:** the eight of [09-22-SUMMARY](09-22-SUMMARY.md), and three new ones.

1. With a long run name and two addresses "Quit game" in the menu of a host lies below the edge until you scroll.
2. At the rally the own survivor can hardly be told from the group of warriors. Only the label shows it.
3. "Machete" and "Hammer" fill their stash tile from edge to edge. A longer name needs another tile text (U-180).

## Not proven

- No person played in any run. Nobody turned a real wheel. Late clicks and keys on the list were tried by a script without a window. 500 ms is a reasoned value.
- In the window runs the game refused no click and no key, so the new rule itself has no proof there. It has one in `camp.headless.walls` and in the C# tests.
- Four players in windows, two computers, real Wi-Fi, Linux, a power cut.
- A change of a value that the kept fight save does not pin. Its own test must check that.

## Deviations from the plan

- Task 4 repaired the list of targets, although no row failed because of it. The list is new in this phase, and the wrong choice cost money.
- The full pass did not run on the last commit. After the repairs only failed and affected rows ran again, as U-07 says.
- 127 passes hold only by content. The plan asks for each row that a changed file can reach by its paths. U-189 and U-190 say why these did not run again.
- No comment was sent and nothing was pushed by this executor. The orchestrator does both.
- No file with the start commit was written. `plan_head_before` is the parent of the first commit, `2bda0ad1`.
- The summary was written before the closing run of `basic.repository`, because that row must see it.

## Known Stubs

None.

## Self-Check: PASSED

The commits named above are in the branch. Each run named here has its report, and its rows and numbers were read from it. The files under `key-files` exist. The checks of the tasks 2 to 5 pass.
