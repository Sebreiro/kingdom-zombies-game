---
quick_id: 261223-m4l
row: 38b
title: Final pass of all selected cases, and the repairs that its pictures asked for
status: complete
completed: 2026-12-26
tested_commit: 71bd723f0fd416105be62f5463de9feea58a357e
---

# Row 38b: the final pass. Summary

**All 163 selected cases passed on `71bd723f0fd416105be62f5463de9feea58a357e`:** 67 with a game window and 96 without one. It is the last commit that changes the game, a test or a tool. Every report says that the tree was clean and that no source changed during the run. Three runs failed at first, for reasons outside the game, and passed in a repeat ([below](#runs-that-did-not-pass-at-first)).

The rule of the project is that the whole selection runs again after a repair. The pictures of the first passes showed flaws that no case checks, and they were repaired (U-54), so the pass ran several times:

| Pass | Commit | Result | Why it was repeated |
| --- | --- | --- | --- |
| 1 | `94e35823` with a window, `046d84d4` without | 67/67; 84 of 90, and six not run because another session had the desktop lock | Pictures of the real camp showed five flaws; fix rows L, M and N; merge of `dev` with #49 |
| 2 | `62bd257a` | 67/67 with a window, and the six cases with the desktop lock | Its pictures showed walls, a tower and portals above the ground line |
| 3 | `aab3b45e` | 67/67 with a window, and the six cases with the desktop lock | A review found that no test guarded the repair, and that the inspection hub had the same portals above the ground |
| 4 | `71bd723f` | **163/163** | |

## With a game window

2026-12-26, 08:42 to 10:05 local time, one run at a time, 1280x720. The whole run includes the build and the preparation.

| Run group | Passed | Report | Whole run |
| --- | --- | --- | --- |
| `camp.solo` | 10/10 | `ad29c6d4` | 323 s |
| `camp.lan` | 4/4 | `d0cd891f` | 141 s |
| `survivors.lan` | 2/3, then `conflicts` alone 1/1 | `f6a95a88`, `e7d499d8` | 115 s, 79 s |
| `lan-checks` G2 | 4/4 | `82ccd4d9` | 120 s |
| `lan-checks` G3 | 5/5 | `8e42133e` | 97 s |
| `lan-checks` G4 | 1/1 | `a0f252c5` | 94 s |
| `asset-pipeline.G1-hub` | 1/1 | `685c8a51` | 251 s |
| `camp.inspection` | 6/6 | `f9718e3d` | 552 s |
| `survivors.inspection` | 18/18 | `1fe06f9e` | 2183 s |
| `survivors.solo` | 6/6 | `1368aa99` | 84 s |
| `gameplay-checks.rendered` | 9/9 | `ae9a1f92` | 470 s |
| **Sum** | **67/67** | | |

The report of the hub case has the status `needs_review`. That is its normal end: the case passed, and the four judgments of its pictures are made by the reader. All four were accepted.

## Without a window

One run at a time, on 2026-12-26. The first part ran from 06:30 to 07:32 local time, the six cases that need the desktop lock from 10:15 to 10:26, the rest from 10:33 to 12:00.

| Run group | Passed | Report | Whole run |
| --- | --- | --- | --- |
| `basic` (`--pr`) | 4/4 | `f5cea06c` | 232 s |
| `camp.headless` (20) and `camp.headless.lan` (3), one run | 23/23 | `f9bcf098` | 694 s |
| `survivors.headless` | 7/7 | `6ba6a8bc` | 101 s |
| `verification.runner` | 1/1 | `16acd5c2` | 189 s |
| `verification.pins` | 1/1 | `342bcc84` | 156 s |
| `verification.docs` | 1/1 | `2b1bade0` | 168 s |
| `verification.state` | 1/1 | `a7c7a3ca` | 209 s |
| `gameplay-checks.core` | 3/3 | `c10bb568` | 60 s |
| `gameplay-checks.runner` | 3/3 | `51b617a5` | 97 s |
| `lan-checks` G0 | 13/13 | `b6d71e69` | 99 s |
| `lan-checks.network.tracer` | 1/1 | `2bbf1f0c` | 69 s |
| `lan-checks.network.four-peer` | 1/1 | `f56bad37` | 72 s |
| `lan-checks.network.lifecycle` | 1/1 | `b17c5089` | 100 s |
| `lan-checks.network.idle-poll` | 1/1 | `374f6a19` | 72 s |
| `lan-checks.network.discovery-profile` | 1/1 | `34142667` | 86 s |
| `lan-checks.runner.tracer` | 1/1 | `2f7780a1` | 71 s |
| `asset-pipeline` G0 | 15/15 | `a9de942b` | 444 s |
| `asset-pipeline` G0, application icon | 1/1 | `4b8fb616` | 57 s |
| `asset-pipeline` G0, data | 6/6 | `f8d208d8` | 141 s |
| `asset-pipeline` G0, text | 4/4 | `1dcacfd4` | 246 s |
| `asset-pipeline` G0, world | 4/4 | `75ca5114` | 193 s |
| `survivors.packaged` | 0/1, then 1/1 alone | `4fccdb3a`, `d50e5e76` | 173 s, 157 s |
| `verification.engine` | 1/1 | `b9d72770` | 88 s |
| `verification.rules` (365 inner checks) | 1/1 | `6c857444` | 2950 s |
| **Sum** | **96/96** | | |

## Closing commands

| Command | Result |
| --- | --- |
| `basic.pure` inside `--pr` | 2288 of 2288 tests |
| `basic.repository` inside `--pr` | 2 of 2 |
| `camp-drivers.test.cjs` | 464 of 464 |
| `survivors-drivers.test.cjs` | 197 of 197 |
| `tools/verification/check.test.cjs` | 8 of 8 |
| `basic`, `catalog` and `runner.test.cjs` in `tools/game-tests` | 73 of 73 |
| `asset-bindings.cjs --check` | `PASS asset-bindings valid=180` |
| Four generator checks (`--check`) | character rig 37 files, character audio 7, interface art 2, building art 3: all current |

## Runs that did not pass at first

- **`camp.headless`, first run (`363c0f1d`): 10 of 23.** `camp.headless.repairs` and `camp.headless.lan.races` ran out of time, and 11 cases that share the first game were blocked. Two separate games stood still at the same time, for up to 7.4 seconds in one frame, while another session built its solution on the same PC. The times fit; the load of the processor was not measured. The 13 cases passed in the repeat (`169be363`), and later the whole group passed in one run.
- **`survivors.lan.conflicts` (`f6a95a88`):** `SUBJECT_TIMEOUT contested withdrawal denial`. The script waited for a refusal that could not come, because the money had left the window of the guest one picture before the click. The recording shows it, and the game was right. The case passed when it was repeated alone. The same script is on `dev` (U-58).
- **`survivors.packaged` (`4fccdb3a`):** `SUBJECT_TIMEOUT solo actual packaged menu`. The script allows 8 seconds from the start of the packaged game to its menu. A quiet run needs up to 5.1 seconds; here the first picture came only after 6.3, while another session built on the same PC. The case passed when it was repeated alone. The limit is the same on `dev`.

## What the pictures show

- The first wooden wall, the legs of the first tower and the portal end in the ground line on both sides of the camp, on the host and on a guest. Before the repair they ended above it. The archer and the platform did not move.
- Three workers stand side by side at the barracks and look at it. In the case `camp.solo.repairs` workers overlap, because it advances the game in large steps.
- The clearings on both sides stand on the ground. HUD text without a box is readable over bright leaves.
- `lan-checks` G4, `survivors.inspection` (88 pictures) and `gameplay-checks.rendered` (236 pictures): nothing broken.
- **In no picture of a case:** people who chop, falling trees, the second wall and higher walls, higher towers and those further out, and a destroyed tower or portal. The work at the clearings was looked at in pictures of the running game (rows L, M and N), and .NET tests measure the pictures of all walls, towers and portals.
- The page of the hub for the portal, looked at on `71bd723f` from a copy of it: the portal stands on the tips of the grass. The ruin of a portal reaches below the grass there; that is older than this task and belongs to the branch of the zombie campaign.
- An older fault of the HUD font was filed: #51 (U-56).

## Speed after the last repairs

The frame times of U-50 are older than rows L, M and N. These rows change the step of the rules, so it was measured again on `5fe5ce2f` and `71bd723f` in turns: a camp of 40 people, three of them building, steps of 17 ms, Debug build, no window, 392 steps in each round. Other sessions used the PC, so the quiet rounds count. Their median is 0.95 to 0.98 ms before and 0.98 to 1.01 ms after. A day frame with 40 people takes about 12 ms.
