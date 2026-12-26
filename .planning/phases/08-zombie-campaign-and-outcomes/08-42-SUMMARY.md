---
phase: 08-zombie-campaign-and-outcomes
plan: "42"
subsystem: campaign-phase-end
status: complete
tags: [evidence, window-tests, repairs, measurements, judgements]
requires: ["08-41"]
provides: [window-pass, crowd-measurement, judgements, repairs]
affects: []
tech-stack:
  added: []
  patterns:
    - pictures of the first window pass are looked at before the last pass, because no judge finds every fault
    - a script waits for the rule of the game, such as the pause between two equal sounds, and not for a lucky time
key-files:
  created:
    - .planning/phases/08-zombie-campaign-and-outcomes/08-RENDERED-EVIDENCE.md
    - .planning/phases/08-zombie-campaign-and-outcomes/08-UI-REVIEW.md
    - .planning/phases/08-zombie-campaign-and-outcomes/08-VERIFICATION.md
  modified:
    - .planning/phases/08-zombie-campaign-and-outcomes/08-REVIEW.md
    - .planning/phases/08-zombie-campaign-and-outcomes/08-DECISIONS.md
    - .planning/phases/08-zombie-campaign-and-outcomes/08-SCENARIOS.md
    - docs/workflow/local-testing.md
decisions: [U-107, U-108, U-109, U-110, U-111, U-112, U-113, U-114]
requirements-completed: [WORLD-01, WORLD-02, WORLD-03, ZOMB-01, ZOMB-02, ZOMB-03, ZOMB-04, ZOMB-05, ZOMB-06, ZOMB-07, ZOMB-08, COMBAT-04, COMBAT-07, ARMY-01, ARMY-02, ARMY-03, RUN-05, RUN-06, RUN-07]
metrics:
  completed: 2026-12-26
actuals:
  tokens: 561000
  tasks: 3
  commits: 78
plan_head_before: 8fbfcad9038cb72f8db36c27559e39c1016d3c58
plan_head_after: 2ffd542db43e6a7baf0fdde1448a4fb88a72013b
---

# Phase 8 Plan 42: Phase end Summary

**183 of 184 rows have a pass, but not all on one commit. All 85 rows with a window ran twice, and the pictures led to repairs of the game. After the last repair, on `fd93aa4e`, only the failed rows and the rows of the repaired places ran again; the creator decided that. `verification.rules` has no pass and stays open, and with it AC-57. The verification says `human_needed`, so the phase waits for the creator.**

Every run stands in [08-RENDERED-EVIDENCE](08-RENDERED-EVIDENCE.md), also the failed ones. Run IDs here are the first eight characters. The commit count holds a few commits of 08-40 and 08-41, because these plans were closed in the same hours.

## Selection

| | Rows | Without a window | With a window | Base |
| --- | --- | --- | --- | --- |
| Declared before the first run | 177 | 92 | 85 | `origin/dev` at `cf1eecf0` |
| Second declaration, valid until the end | 183 | 98 | 85 | `origin/dev` at `31d43a0a` |
| Short run after the last repair | 16 | 13 | 3 | The same |

Six rows of the inspection hub came in with the second declaration, because their inputs changed. `asset-pipeline.content.census` runs in addition, so the sum is 184. No row was taken out. The list "Known older failures" is empty.

## Runs

### Before the windows, 2026-12-26

| Run | Commit | Rows | Result | Time |
| --- | --- | --- | --- | --- |
| `23097b7d` | `55d53b29` | `--pr` | 4 of 4 | 272 s |
| `69ca23ec` | `55d53b29` | `campaign.headless` | 16 of 18 | 1,406 s |
| `7d1d4824` | `55d53b29` | `camp.headless` | 12 of 15 | 648 s |
| `35956adb` | `55d53b29` | `survivors.headless` | 7 of 7 | 137 s |
| `82486bf9` | `55d53b29` | `verification`, 5 groups | 5 of 5 | 712 s |
| `96629e74` | `55d53b29` | `gameplay-checks` | 6 of 6 | 76 s |
| `814b74a1` | `55d53b29` | `lan-checks` | 13 of 13 | 120 s |
| `d4cb03c4` | `9fc5802a` | `--pr` after the first repair | 4 of 4 | 265 s |
| `8ad30b04`, `1569122d` | `9fc5802a` | `campaign.headless.retaliation`, twice | Passed twice | 108 and 114 s |
| `50077b86`, `5c42ee84` | `9e3b815b` | The same row after its second repair | Passed twice | 103 and 105 s |
| `ff2f1ba8` | `9e3b815b` | Strict build, `basic.repository` | 2 of 2 | 88 s |
| `49365c21`, `71c9842e`, `bc2eaed9`, `9a933c40` | `2ee4a7f9` | The four rows that failed on a busy PC, each alone | 4 of 4 | 98 to 159 s |
| `268eb7e5` | `2ee4a7f9` | `survivors.packaged` | Passed | 204 s |
| `2bd732cb` | `2ee4a7f9` | `lan-checks.network`, `.runner.tracer` | 6 of 6 | 248 s |

`f403a114` ran 13 rows of the content on `0d65cccf` before this plan; all passed.

### First pass with windows, on `420ea248`: 83 of 85 at once

| Run | Rows | Result | Time |
| --- | --- | --- | --- |
| `f08be75d` | `campaign.solo.map` | 1 of 1 | 91 s |
| `ee529da2` | `campaign.inspection` | 11 of 11 | 15 min |
| `5e347262` | `campaign.solo` | 6 of 6 | 445 s |
| `10790e6e` | `campaign.lan` | 3 of 3 | 410 s |
| `8a3e9e14` | `camp.solo` | 7 of 8 | 314 s |
| `1a1f52a4` | `camp.lan`, `survivors.solo`, `survivors.lan` | 12 of 12 | 260 s |
| `db1b4a14` | `camp.inspection` | 6 of 6 | 584 s |
| `cbbe57c1`, then `ea708824` | Menu, LAN, hub; then the hub alone | 19 of 20; 1 of 1 | 786 and 227 s |
| `697ccf1a`, `c2e93e49`, `449cffaa` | `survivors.inspection` | 4 of 4, 6 of 6, 8 of 8 | 1,186, 461 and 687 s |
| `7238167b` | Measurement with fast frames, no credit | 1 of 1 | 190 s |

The tool refused a first start of `campaign.inspection`, `5d344f33`, before any row ran.

### Second pass with windows, on `37e2a3a5`: 84 of 85

| Run | Commit | Rows | Result | Time |
| --- | --- | --- | --- | --- |
| `711fd551` | `a441e86e` | Strict build | Passed | — |
| `187c8e4a`, then `1c57b55a` | `a441e86e` | 5 changed rows without a window; then the red one alone | 4 of 5; 1 of 1 | — |
| `b845b9b4`, `26a43db3` | `9c027374`, `6bfaa347` | `campaign.headless.returns` with its repair | Passed twice | — |
| `3d1631f8`, `d97d572a`, `49b7ae34` | `02b4f955` | Focused rows after the merge of `dev` | 2 of 2, 6 of 6, 4 of 4 | — |
| `14cbfdcd`, `0205b48a`, `fae2e528` | `2c02a516` | First start: map, `campaign.solo`, `campaign.lan` | 1 of 1, 5 of 6, 2 of 3 | 82, 419 and 382 s |
| `35c7fc35` | `37e2a3a5` | `campaign.solo.map` | 1 of 1 | 87 s |
| `e1982c2e` | `37e2a3a5` | `campaign.solo` | 6 of 6 | 8 min |
| `b9875db0` | `37e2a3a5` | `campaign.lan` | 3 of 3 | 8 min |
| `f1c19dbf` | `37e2a3a5` | `camp.solo` | 7 of 8 | 5 min |
| `08d25cd2` | `37e2a3a5` | `camp.lan`, `survivors.solo`, `survivors.lan` | 12 of 12 | 201 s |
| `428f3b7d` | `37e2a3a5` | Menu, LAN, hub | 20 of 20 | 782 s |
| `5607b58d` | `37e2a3a5` | `campaign.inspection` | 11 of 11 | 832 s |
| `cd6f2168` | `37e2a3a5` | `camp.inspection` | 6 of 6 | 584 s |
| `a3dc85e3`, `e10ad5d3`, `8f301678` | `37e2a3a5` | `survivors.inspection` | 4 of 4, 6 of 6, 8 of 8 | 1,173, 476 and 703 s |
| `c06a5a39` | `37e2a3a5` | Measurement with fast frames, no credit | 1 of 1 | 194 s |
| `abb136b2`, `e51ca692` | `2bd6bd17` | `camp.solo` and `camp.lan` after the repair | 8 of 8, 3 of 3 | 8 min together |
| `640a802f` | `2bd6bd17` | `--pr` | 4 of 4 | 280 s |
| `c203f515` | `52df7108` | Strict build, `basic.repository`, `campaign.headless.exploration`, `camp.headless.clock`, after package 22 | 4 of 4 | 168 s |

After `640a802f` the queue of the rows without a window was stopped on purpose, because the UI review asked for repairs. The run of `campaign.headless` that had begun has no result and counts for nothing.

### Short run after the last repair, on `fd93aa4e`

| Run | Rows | Result | Time |
| --- | --- | --- | --- |
| `e4c049dc` | `campaign.solo.map`, `campaign.solo.portal` | 2 of 2 | 119 s |
| `3999b719` | `campaign.lan.night` | 1 of 1 | 246 s |
| `68991a3d` | `basic.strict-build`, `basic.repository`, `basic.pure` (2,891 tests), `basic.headless` | 4 of 4 | 246 s |
| `b52878e4` | `asset-pipeline.world.map`, `.world.inspector`, `.world.replacement`, `.animation.melee`, `.animation.replacement`, `.animation.bow`, `.animation.work-special`, `.appearance.corpses`, `.appearance.crowds` | 9 of 9 | 289 s |

### What has no pass on the last commit

- `verification.rules`, about 80 minutes, has no pass in this phase. It is left out, because the creator wants a short rerun; the creator decided on 2026-12-26 that the pull request becomes ready without it. That gives it no pass. `ArchitectureRuleTests` and `NamespaceRuleTests` ran alone on `55d53b29`, 18 of 18.
- 71 rows without a window passed last before packages 16 to 20. After `55d53b29` one file of the game rules changed, `RallyOffer.cs`.
- 82 of the 85 rows with a window, all except map, portal and the night on the LAN, passed before the repair of the markers, the "!" and "Ready arrows".

"Final run" in the evidence page names the commit of each pass.

## Causes of the failures

| Kind | Row | Cause | Result |
| --- | --- | --- | --- |
| Script | `campaign.headless.retaliation` | It followed one zombie that an archer killed before its first step ended | `d9beeb79`, `180e1891`, `676c4def` |
| Script | `camp.solo.repairs` | It asked for the next arrow after 1,084 ms; the bow needs 1,200 ms. Older than this phase | `a363f2de` |
| Script | `campaign.headless.returns` | It read the place of the squad after the squad had begun to walk. A busy PC made it visible | `9c027374`, `6bfaa347` |
| Script | `campaign.solo.rally`, `campaign.lan.rally` | They wanted two lines of the prompt that U-108 hides while a squad returns | `b4dc72b2` |
| Script | `camp.solo.people` | It gave two jobs within 79 ms; the game plays an equal sound only once in 100 ms | `0e64e2d3`, `9bdd3667` |
| Script | `asset-pipeline.rendered.hub-navigation` | The limit of 180 s also held the import and the build | `13e8bb4d`: the time starts after them |
| Environment | `campaign.headless.lan.start`, `camp.headless.walls`, `.guards`, `.lan.races` | The PC stood still for seconds while another session worked. Each passed alone | No change |
| Environment | First start of `campaign.inspection` | One file had other line ends on the disk than in Git. The tool refused to start | The file was written again |
| Game | No red row | The pictures showed the faults of the next table | Repaired |

The short run had no red row.

## Repairs of the game

| What was wrong | Decision |
| --- | --- |
| A destroyed portal jumped, and its stones lay in the earth | U-107, U-113 |
| The prompt of a rally showed old or useless lines, and "1 archers" | U-108, U-111 |
| The burst of a bloater did not fly up from its body, and acid lost its colour at night | U-109 |
| Sun and moon stood in front of the clouds | U-110 |
| The hint and the player list lay behind trees and portals, and a banner behind a tree | — |
| Labels of the world shone through the open map | — |
| A player who joined had a label but no body for a moment | — |
| Weak map markers of camp, portal and ruin; a cream "!" in the warning; dark words "Ready arrows" (UI-01, UI-03, UI-04) | U-114 for the markers |

Commits: `13e8bb4d` to `bc631855`, `03b7ba9f`, `80273ff7`, `52df7108`. The table "Repairs" of the evidence page names the tests.

**Review.** Round 9 closed the review of the phase. Rounds 10 to 19 read the changes after it; no reviewer had written the change. There are 145 findings, and none is open. See [08-REVIEW](08-REVIEW.md).

## New limits

| Row | Before | Now | Measured |
| --- | --- | --- | --- |
| `campaign.inspection`, item preview | 85 s | 90 s | 1.4 times the measured time |
| `campaign.inspection`, map | 85 s | 110 s | 1.4 times the measured time |
| `asset-pipeline.rendered.hub-navigation` | 180 s with import and build | 180 s after them | 179 s from start to end, so about half is free |

The limits of the campaign rows did not change: 240 s, night and rally 420 s, LAN 360 s.

## Pictures with a crowd

Solo: runs `e1982c2e` and `c06a5a39` on `37e2a3a5`. Host and guest: run `3999b719` on `fd93aa4e`:

| Where | Pictures | Median ms | p95 ms | Slowest ms | Zombies in view | `Built` | `Animated` | `Settled` | `Pooled` |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Solo, quiet | 288 | 17.2 | 20.2 | 29.3 | 0 | 9 | 9 | 0 | 13 |
| Solo, crowd | 392 | 25.1 | 30.7 | 35.2 | 14 | 39 | 25 | 14 | 12 |
| Solo, fast frames, quiet | 367 | 13.5 | 16.8 | 23.7 | 0 | 9 | 9 | 0 | 13 |
| Solo, fast frames, crowd | 452 | 21.8 | 27.3 | 82.3 | 15 | 38 | 25 | 13 | 13 |
| Host, quiet | 242 | 20.2 | 25.3 | 46.9 | 0 | 13 | 13 | 0 | 12 |
| Host, crowd | 379 | 26.3 | 32.5 | 37.7 | 13 | 38 | 34 | 4 | 12 |
| Guest, quiet | 297 | 16.7 | 20.3 | 29.4 | 0 | 13 | 13 | 0 | 1 |
| Guest, crowd | 477 | 20.7 | 25.4 | 30.6 | 12 (11 drawn) | 38 | 34 | 4 | 12 |

There is no pass limit, and nothing was tuned. The numbers hold a debug build, the wait for the display and the record of the test; on the LAN two games share one graphics card. 20 zombies in view were wanted and never reached; the most in any pass was 17. The legs of the zombies fit their way (ratio 1.0009; above 1.1 would be a fault). No run came near 100 pictures per second, so the legs of slow zombies above that rate are not measured.

## Judgements

An agent looked at the 13 rendered checks, the 3 backstops, the 4 points of the hub and the manual points of the validation plan. No open fault stops a player. The new pictures show the light line of camp and portals, the "!" in the colour of its text and readable "Ready arrows"; a whole ruin on the strip is in no picture, because the player stands on it. **The review of the creator is open.** These points need an eye or an ear:

- the look of the new screens, and effects in movement;
- volume and character of all new sounds; no agent heard one;
- the pace of the campaign, for example the first squad at about 15 warriors.

No picture shows four players, the longer test texts on the LAN, or another window size. No row with a window plays the blow of a zombie on a wall or a building; tests without a window prove that sound.

## Issues filed

| Issue | Content |
| --- | --- |
| #50 | A survivor who waits for missing gear keeps his worse gear (U-102) |
| #52 | Fleeing deer and rabbits come together at one point (U-112) |
| #53 | Six small faults of text and picture, for example "Control transferred · survivor-07" (U-112). A comment names the common cause of the tooltips that repeat their button |
| #55 | A dropped item has no picture in the world |

They describe faults that are older than this phase. The empty wall sites above the ground line have no issue, because pull request #44 repairs them. Issue #51, boxes in the names of the player list, is from another session.

## Disk and cleanup

The records of a pass with windows need about 7 GB. They were compressed after each group, and the second pass then took about 3 GB. The free space was checked before each run. Nothing was deleted in the last step: the run folders, the build copies and the drafts stay until the pull request is pushed and read. Then the [cleanup rule](../../../docs/workflow/cleanup.md) applies.

## Pull request

Tasks 1 to 3 are done. Of task 4 the verification is done; the push, the text of the pull request and the cleanup are the steps of the orchestrator.

#37 has no conflict, and its new text is published. Both hosted checks, Windows and Ubuntu, are green on `da72a5b1`; the commits after `fd93aa4e` change only `.planning/`. By the [rule for unattended runs](../../../docs/workflow/unattended-decisions.md#phase-end) it would stay a draft while the verification waits. The creator decided on 2026-12-26 that it becomes ready for review without `verification.rules`, once the hosted checks are green: "Decision of the creator, 2026-12-26: ready without `verification.rules`" in [08-DECISIONS](08-DECISIONS.md). The merge is the creator's.

## Deviations

- **No complete pass after the last repair.** The plan, AC-57 and step 8 of the local testing strategy ask for one. The creator chose the short rerun on 2026-12-26, because a complete pass takes too long.
- **`verification.rules` did not run completely.** The plan wanted it at the end. The creator lets the pull request become ready without it.
- The cost of a game step, which 08-40 left to this plan, was measured after the summary was first written: `6aa65dcc`, two runs, while another session may have used the PC too, medians from 1.95 to 9.88 ms, `retreat-morning` 8.42 and 8.74 ms. The target of 16 ms is met on the final code.
- **The phase is not marked as complete.** The verification ends with `human_needed`. By the rule for unattended runs such a phase is deferred to the creator.
- The plan checks each line of the final runs for red rows. 24 rows have their newest pass in three runs that also had a red row. These runs have no such line; the page names them beside the lines.
- The content rows moved behind the rows with a window, because they need a quiet PC.
- The rows with a window ran in the order campaign, camp, menu, inspection, so that a fault in the new code shows first.
- `dev` came in once more with #54. Review round 16 read the merge.

## Self-Check: PASSED

The named pages exist, every named commit is in the branch, and each line of the final runs agrees with its `summary.json`.
