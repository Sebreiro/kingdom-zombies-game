---
quick_id: 261223-m4l
row: 38a
title: Verification 4a, the cases with a game window, find and repair
status: complete
completed: 2026-12-25
tested_commit: 20a0b330
plan_head_before: 20a0b330
plan_head_after: 7e7a2e2a
commits: 4
---

# Quick task 261223-m4l, row 38a: The cases with a game window, find and repair. Summary

**65 of the 67 window cases passed in the first real run on `20a0b330`; two failed.** One failure was a fault of the game, one a fault of the test. A third fault was only visible in a saved picture. All three are repaired. The time limits of the two new solo cases now come from a measurement. The repairs have only been checked without a window: 27 window cases must run again on `7e7a2e2a`.

## Commits

| Commit | Subject |
| --- | --- |
| `33b3b2bb` | fix: forget the wait of a slow network a second after it is fast again |
| `94775df0` | fix: keep the names of the players readable below a work sign |
| `cefc0347` | test: wait for the job sound before the next judged job change |
| `7e7a2e2a` | test: set the measured time limits of the two new solo cases |

Each commit followed a passing strict build of its own (`7b04c846`, `bccc006d`, `58b46b6d`, `d91d37bd`).

## Repair log

| Failure | Cause | Row at fault | Old, new, why | Fix | Rerun |
| --- | --- | --- | --- | --- | --- |
| `camp.lan.purchase`: `RENDERED_DEADLINE guest-1 purchase-full-guest-1` | The two recruits were in the guest's game but not drawn there for more than 12 s. The driver had just moved the host's clock 29 s forward in 1.2 s. The guest then kept a needless wait until about 1000 later frames had come | Older than the task (261222-q4v), also on `dev` | The needless wait went away only after about 17 s; now it goes away after one second in which no state needed 500 ms of it. The case is unchanged | `33b3b2bb` | needs a window |
| `camp.solo.people`: "one cue entry for JobAssigned 15", 0 instead of 1 | The case took two jobs away 98 ms apart. The job sound has a cooldown of 100 ms, so the game rightly plays one sound | 32 | The driver pressed as fast as it could; now it waits until the job and payment sounds may play again, as the sale already did. The expected result, one sound for each change, is unchanged | `cefc0347` | needs a window |
| No failure: picture `draw-buildings-frame-32.png` | The sign "Waiting" lay on the name "P1 · You". The frame of a new barracks, sawmill or workshop is low, so its sign is as high as a player's name | The low frames are new in this task | Signs moved up only over each other; now also over the names, 4 px above them, as the labels "People inside" already do | `94775df0` | needs a window |

**How sure the causes are.**

- Guest: new tests of the timeline repeat it without the game. Without the repair the guest is behind for 16.8 s after the leap of the clock and for 16.7 s after a network that was 700 ms late for 5 s. With the repair it is under 1.2 s. What it draws never goes back.
- Sound: the saved events are at 39 978 and 40 076 ms. The new self-test `CueSpaced_SecondEvent_WaitsTheCueCooldown` holds these numbers. I also looked at all events of one kind that came within 150 ms of each other in both camp runs: no other judged sound is at risk.
- Name: the new test `WorldCueBox_NameOfAPlayer_StaysReadable` fails without the repair, for the sign and for the work bar.
- In the failed `purchase` run both computers played both recruit sounds, so the check that comes after the picture should pass. I read this from the saved frames.

## Game bugs found and fixed

1. **A guest saw the past for many seconds.** After a short time with a slow network, a guest saw everything 0.7 s late, its own steps too, for about 17 s more. New survivors could be missing on its screen for as long. Now it takes about one second.
2. **A sign of a building site hid a player's name.** This happened at the frame of a new barracks, sawmill or workshop.

## Run record

All runs on Windows, one at a time. No run reported a changed source. Reports are under `.local/runs/game-tests/`. The window runs used `check.cjs --case <ids of the group> --review .local/temp/261223-m4l-review.json`.

| Run | Commit | Result | Report |
| --- | --- | --- | --- |
| `camp.solo` | `20a0b330` | 9/10, failed: `camp.solo.people` | `1ced38d1-b646-45a5-8342-36d9c556dbd8` |
| `camp.lan` | `20a0b330` | 3/4, failed: `camp.lan.purchase` | `298446d6-4079-4b2d-be55-f6222d866c7a` |
| `camp.inspection` | `20a0b330` | 6/6 | `caa608ca-b95e-4037-91ec-0ea7b19c4646` |
| `survivors.inspection` | `20a0b330` | 18/18 | `6619b874-9f11-4536-a279-d564002b7759` |
| `asset-pipeline.G1-hub` | `20a0b330` | 1/1, plus four picture judgments, all accepted (below) | `df68b251-b353-44b3-bf85-c6232bf08155` |
| `survivors.solo` | `20a0b330` | 6/6 | `2bf60ce6-c9d8-4e25-841a-4fb587c4817a` |
| `survivors.lan` | `20a0b330` | 3/3 | `3f577876-b5e1-469e-91ed-31f26bee59f4` |
| `gameplay-checks.rendered` | `20a0b330` | 9/9 | `c0017452-11e3-4a5d-97df-af2f753e0730` |
| `lan-checks.G2` | `20a0b330` | 4/4 | `89b19817-6353-41d1-baf0-065d62bbd9fd` |
| `lan-checks.G3` | `20a0b330` | 5/5 | `515ed5c1-fe51-46c4-98c7-de7b34a58620` |
| `lan-checks.G4` | `20a0b330` | 1/1 | `7774da28-eabf-4ea1-baf1-b158664ae218` |
| `--pr`, no window | `7e7a2e2a` | 4/4, with 2091 pure tests | `c3f10b3f-c131-4ee0-a3af-6eab91602b72` |
| `survivors.headless` 7, `camp.headless` 20, `camp.headless.lan` 3, `lan-checks` without a window 6 | `7e7a2e2a` | 36/36, read from the result file of each group (see below) | `82e6548e-de85-4563-817e-2a818461d763` |

**The last run has no final report, because I stopped it.** I had added `verification.rules` to it. That group has at least 365 checks of about 20 s each, so about two hours, and it tests the code rules themselves, not the files I changed. The 36 cases had all ended before that. Their results are in `results.json` of the three folders `96c776e9` (7 pass), `b6d9e7f4` (20 pass) and `ef7e792d` (3 pass) of that run, and in `.local/runs/lan-checks/win32-x64/1afc89cb-7649-4895-b878-c9cd3abbe4d4/summary.json` (6 pass). Row 38b runs `verification.rules` anyway. The stopped run left its lock file; I checked that it was mine and removed it.

No window group ran twice: neither failure was one of time only. The self-tests pass on `7e7a2e2a`: `camp-drivers` 464, `survivors-drivers` 197, `catalog` 45, `runner` 20. `asset-bindings.cjs --check` prints `PASS asset-bindings valid=180`.

## Measured times

| Group | Longest cases | Whole group | Limit of the group |
| --- | --- | --- | --- |
| `camp.solo` | sites 74.3 s, night 51.2 s, buildings 30.1 s, night-inside 25.6 s, repairs 16.3 s, people 15.1 s (failed), window 10.0 s, danger 9.8 s, main 8.0 s, sales 3.2 s | 271 s | 52 min 20 s (was 55 min) and 5 min margin |
| `camp.lan` | buildings 35.7 s, purchase 22.3 s (failed), sites 21.3 s, sales 6.8 s | 114 s | 29 min and 5 min |
| `camp.inspection` | long-text 98.0 s, overflow 76.6 s, empty 68.5 s, error 61.9 s, partial 60.2 s, loading 57.6 s | 499 s | 12 min 20 s and 5 min |
| `survivors.inspection` | H18 519.2 s, H14 280.1 s, H17 230.3 s, H16 154.2 s, the other 14 from 47 to 110 s | 2181 s | 44 min 20 s and 5 min |
| `asset-pipeline.G1-hub` | - | 180 s | 150 min |
| `survivors.solo` | life 3.8 s | 40 s | 20 min |
| `survivors.lan` | succession 6.0 s | 37 s | 20 min |
| `gameplay-checks.rendered` | world 162.7 s, distance 90.1 s, directions 51.0 s | 521 s with the build | 70 min |
| `lan-checks.G2`, `G3`, `G4` | - | 88 s, 39 s, 28 s | 35 min each |

**Finding H-03 is settled.** The driver's rule is the measured time × 1.4 plus 60 s, rounded up to 10 s, at least 120 s.

| Case | Measured | By the rule | Limit before | Limit now |
| --- | --- | --- | --- | --- |
| `camp.solo.buildings` | 30 069 ms | 110 s | 230 s | 120 s |
| `camp.solo.night-inside` | 25 639 ms | 100 s | 170 s | 120 s |
| `camp.lan.buildings` | 35 729 ms | 110 s | 360 s | 360 s, because a self-test asks for at least 360 s for each LAN case |

`camp.solo` keeps one run group. It has 160 s of its 55 minutes in reserve and really needs 4 min 31 s.

**One time to watch.** H18 needed 519 s. The driver gives it 470 s. H16 needed 154 s of 150 s, and H17 just over its 230 s. None of this is a failure, because only the sum for the group counts, and the group had more than 8 minutes left. The inspection cases were 10 to 50 % slower than in phase 6. The other session worked on the same PC at the time, so I changed nothing.

**Frames with 40 people.** In `camp.solo`, a normal frame took 17 ms with 6 people and 29 ms with 40 people (medians of 11 211 and 640 frames, at most 56 ms each). A frame with a step of 1 s and 40 people took 37 ms, at most 73 ms. The test writes the whole state to disk at every frame and the PC was not quiet, so this is no measure of the game alone. It is worth a real measurement in the performance phase.

## What I saw in the images

- **`camp.solo.buildings`:** the site marks, the frames, the finished buildings, the label "People inside 1" and the bench with its queue and shelf are complete, in the right place and readable. The sign on the name at the frames was wrong and is repaired.
- **`camp.solo.night-inside`:** the buildings at night, the labels of the people inside and the alarm sign in the HUD and below the camp window are right.
- **`camp.lan.buildings`:** the window of the host and of the guest show the same people, queue and alarm.
- **Alarm message:** "Alarm. Everyone who is not a guard defends the camp." covers the lower edge of the stamina bar and the line with the move speed for two seconds. Every message of this place does that; the place comes from the older UI plan. See the decisions.
- **Hub, ten images:** P1 accepted, the details show the packed ids and the status says "Partial" and "0/180 accepted". P2 accepted, title and look are unchanged. P3 accepted, previews are named "Inspection sample" or "acceptance pending". P4 accepted, the death effect is one small particle, then nothing.

**Seen by a person only:** the new line at the bell of a destroyed main building is in no window case.

## Decisions for the orchestrator

1. **The guest forgets a needless wait after one second** (`33b3b2bb`). On a network that is late by more than 500 ms again and again, with quiet seconds between, the guest now shows a short stop each time. Before, it was always more than half a second behind. I chose the present over the smooth picture. The one second is the time the class already used for a clock that was held.
2. **The message over the stamina bar.** Proposal: leave it in this task, because it is the place of all messages and the zombie campaign branch works on the same HUD. If it shall change, move the message place below the move-speed line.
3. `AppearanceTimeline.cs` and `camp-solo.cjs` are also changed on the zombie campaign branch. My lines are in other methods, so I expect a merge without conflicts or with small ones.

## Causes outside this task

The late guest (repair 1) is older than this task and also on `dev`. It is repaired here because `camp.lan.purchase` fails on it.

## What is left

A new review file for `7e7a2e2a`, then these 27 cases again:

- `camp.solo`, all 10: new signs, new driver, new limits.
- `camp.lan`, all 4: the guest's picture and the signs.
- `survivors.lan`, all 3, and `lan-checks.G2` (4), `G3` (5), `G4` (1): a guest draws the run.

The other 40 window cases are not touched by the repairs: the host draws its own newest state without the changed code, and the inspection page has no camp signs. `07-SCENARIOS.md` holds the measured times (edited, not committed).

## Disk

| | Start | End |
| --- | --- | --- |
| C: | 11 GiB | 11 GiB |
| D: | 87 GiB | 93 GiB |

The copies of the game (`imported-game`) of all finished runs and the temporary build folders of this row are deleted. Reports, logs, frames and images are kept.
