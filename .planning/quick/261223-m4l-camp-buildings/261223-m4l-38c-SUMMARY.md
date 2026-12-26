---
quick_id: 261223-m4l
row: 38c
title: Final pass of the game merged with the zombie campaign
status: complete
completed: 2026-12-26
tested_commit: 76e5e742ce2fe8c01a8b2642164aabc85c23f7ff
---

# Row 38c: the final pass of the merged game. Summary

The zombie campaign (#37) went into `dev` first, as the creator decided, and was then merged into this branch. The tests had to run again on the result.

**All 202 selected cases passed.** One complete run was done on `50fbda36`. After it, the failed cases and the cases of the repaired places ran again, as the creator decided (U-68). `verification.rules` takes almost an hour, so only its two failed inner checks ran again; the other 363 passed in the complete run. `76e5e742` is the last commit that changes the game, a test or a tool. Between the two commits only the repairs below changed.

`50fbda36` is a commit of the local merge copy. Its tree outside `.planning` is the same as the one of `16910571` on this branch.

## The complete run

On 2026-12-26, 17:18 to 19:43 local time, 1280x720. Two copies of the same commit ran side by side: one with a game window, one without at low priority.

| Run group | Passed | Report |
| --- | --- | --- |
| `campaign.solo` | 7/7 | `41a94b6c` |
| `campaign.lan` | 3/3 | `ff22fb87` |
| `camp.solo` | 10/10 | `1d4568ee` |
| `camp.lan` | 4/4 | `e9a4bcd7` |
| `survivors.solo` | 6/6 | `fcfab7a3` |
| `survivors.lan` | 3/3 | `33a8af27` |
| `campaign.inspection` | 11/11 | `4511bf0a` |
| `camp.inspection` | 6/6 | `afe2f726` |
| `survivors.inspection`, two halves | 18/18 | `91e4f654`, `acd3a51c` |
| `lan-checks.rendered` | 10/10 | `5b75d8d4` |
| `gameplay-checks.rendered` | 9/9 | `e3246668` |
| `asset-pipeline.rendered.hub-navigation` | 1/1 | `e9eef52d` |
| **With a window** | **88/88** | |
| `basic` (`--pr`) | 4/4 | `9fbe0556` |
| `campaign.headless` | 15/18, then 3/3 | `2a8b4611`, `6f7394a1` |
| `camp.headless` | 22/23, then 23/23 | `cd247a94`, `a76c2a99` |
| `survivors.headless` | 7/7 | `78d28a3f` |
| `survivors.packaged` | 1/1 | `6ada2484` |
| `asset-pipeline.data` | 6/6 | `c6f7c67e` |
| `asset-pipeline.text` | 4/4 | `01938336` |
| `asset-pipeline.world` | 0/4, then 4/4 | `75e985ae`, `aee40b06` |
| `asset-pipeline.characters` | 7/7 | `521fd247` |
| `asset-pipeline.layouts` | 9/9 | `8e4deb92` |
| `gameplay-checks.core`; `.runner` | 3/3; 3/3 | `c854bea8`; `6d19f0f6` |
| `lan-checks` without network | 13/13 | `77f90f3c` |
| `lan-checks.network`, `runner.tracer` | 6/6 | `2e8983bc`, `7a69bcb4` |
| `verification.rules` | 363 of 365 inner checks, then the two alone | `46157045`, `113bee55` |
| `verification.pins` | 24 of 25 inner checks, then 1/1 | `c0785c6f`, `9a2deba3` |
| `verification.docs`, `.engine` | 2/2 | `52114569`, `2363a69d` |
| `verification.state` | 43 of 44 inner checks, then 1/1 | `470c9aa4`, `f9f17874` |
| `verification.runner` | 31 of 32 inner checks, then 1/1 | `249f3322`, `29171e84` |
| **Without a window** | **114/114** | |

The report of the hub case has the status `needs_review`. That is its normal end: the case passed, and a reader judges its pictures. All four judgments were accepted: the page shows the true source and the pending status, the title and the look are unchanged, the controls say what they do, and the death effect is small and shows no dismemberment.

## What failed at first, and why

No failure came from the rules of the game.

| Case | Cause | What was done |
| --- | --- | --- |
| `campaign.headless.archetypes`, `.assault`, `campaign.headless.lan.exploration` | Three scripts did not fit the merged camp (U-70) | Their steps are corrected; what they prove is the same |
| `camp.headless.clearing` | A build that I started at the same time stopped the game for half a second, and the player of the script stepped over its goal (U-71) | The script turns back now, and the case ran again |
| `verification.rules`, `rules.source-format` | Spaces at the end of ten lines of a recording that came with the zombie campaign (U-73) | The spaces are removed; the data is the same |
| `verification.rules`, `R-47.positive` | It takes 88 of the 92 seconds that it may take, and here it ran beside the window tests | It ran again alone; the limit is unchanged |
| `asset-pipeline.world` | `git` did not answer in its time limit while I ran four parts of the fast tests at once | It ran again |
| `verification.pins`, `edge.rule-01.ordering` | A child process did not answer in 5 seconds while I built two copies | It ran again |
| `verification.state`, `state.restore-mutation` | The compiler of the check took more than its 60 seconds beside the window tests | It ran again alone; the limit is unchanged |
| `verification.runner`, `edge.rule-03.concurrency` | A child process of the check did not start in time beside the window tests | It ran again alone |

## The repairs after the complete run, and what ran again

- **U-72.** A fresh agent read the last repairs of the merge and found one real flaw and two small ones. By day, when a zombie keeps people inside, the people list, the barracks and a waiting order did not name the danger, and two "Danger" signs could cover each other at the edge of the screen.
- **U-75.** A second fresh agent compared the merged game with the request again. All 19 truths hold. It found that the lumberjacks stepped out of the sawmill beside a zombie at the start of the evening. They stay inside now until the zombie is gone. A review of this repair found that the panel of a full sawmill then did not name the danger; `76e5e742` repairs that too, with .NET tests.
- **U-74.** The same agent found that the text of section 17.9 did not say that arrows and spit hit a building in their way. The text says it now.

The repairs of U-72 and U-75 have .NET tests. The cases of these places ran again, on `b8bb53d1` where the table names no other commit:

| What | Passed | Report |
| --- | --- | --- |
| `camp.solo` | 10/10 | `c74a680a` |
| `camp.lan` | 4/4 | `fa3ff975` |
| `campaign.solo`, on `99049087` | 7/7 | `13f6e442` |
| `camp.headless` | 23/23 | `a76c2a99` |
| `asset-pipeline.world`; `.data`; `.text` | 4/4; 6/6; 4/4 | `aee40b06`; `1945a8dc`; `bff712f8` |
| `lan-checks.runner.tracer` | 1/1 | `7a69bcb4` |
| `verification.pins`; `.state`; `.runner` | 3/3 | `9a2deba3`; `f9f17874`; `29171e84` |
| `rules.source-format` and `R-47.positive` of `verification.rules` | 2/2 | `113bee55` |
| `basic` (`--pr`) | 4/4 | `339b0658` |
| The eight cases that touch the panel of the sawmill or the people list, on `76e5e742`: `camp.headless.sawmill`, `.night-inside`, `.bell`, `.workshop`; `camp.solo.people`, `.buildings`, `.night-inside`; `camp.lan.buildings` | 8/8 | `00d909e4` |

## Closing commands

| Command | Result |
| --- | --- |
| `basic.pure` inside `--pr` | 3866 of 3866 on `b8bb53d1`; 3869 of 3869 on the last commit |
| `node --test` over `tests/scenarios/*.test.cjs` and `catalog.test.cjs` | 1091 of 1091 |
| `asset-bindings.cjs --check` | `PASS asset-bindings valid=180` |

## Time limits

The camp has fewer people at the start and the machine ran two copies, so some rows came close to their limits. Seven rows have more time now (`08-SCENARIOS.md`, table "Measured seconds"). No expected result changed.

## What the pictures show

- A wave at night: the guards and the archer stand at the wall, the bodies lie before it, and the new buildings and the wall stand on the ground line.
- The alarm: the people of the barracks and the main building come out with weapons, and the sign "Alarm is on" stands in the HUD.
- The sawmill by day: "People inside 2" stands over the building, and the name of the player below it, so neither hides the other.
- An older fault, already filed in #53: the notice after a change of the played person shows the internal name (`survivor-05`) and lies over the header of the People tab.
