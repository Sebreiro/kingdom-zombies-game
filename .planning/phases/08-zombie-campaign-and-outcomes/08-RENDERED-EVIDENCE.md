# Phase 8 rendered and phase-end evidence

This page holds the runs at the end of phase 8 on the Windows development PC. Every game window has 1280×720, and there is no virtual machine. The page only grows: each run stands here as it happened, and a failed run stays in the record.

## Current status

**The checks before the windows are complete (2026-12-26): each of the 75 rows has a pass on the reviewed code.** Five of them failed first. One had a fault in its script; it is repaired and reviewed. Four failed by a time limit while another session loaded the PC, and passed alone later. The review is closed: round 9 is clean on `9e3b815b9962fc7d8a1fc2d72abd250ba6a17c1d`. Then all 85 rows with a window ran once: 83 passed at once, one passed when it was repeated alone, and one had a fault in its script. The pictures showed faults that no judge caught. Packages 16 to 20 repaired all of this, and rounds 10 to 19 reviewed it; round 19 is clean on `e50653d3`. Because game code changed, the complete selection runs again on the commit with that record.

## Declaration

Written and committed before the first run. The commit after it changed only the order of step 4a.

| Point | Value |
| --- | --- |
| Reviewed commit | `115872090f98d36a011a00ff1d1e56d2da4ebf83`, clean in round 7 of [08-REVIEW](08-REVIEW.md) |
| Tested commit of the checks before the windows | The commit that sets the order below. The record of each run names its full ID. Since the reviewed commit only `.planning/` changed |
| Base | `origin/dev` at `cf1eecf0060a292945feb90b9fd57b90cee6e2ad`, fetched on 2026-12-26. It is also the merge base |
| Changed files outside `.planning/` | 561 |
| Selection | `select` of the [catalog](../../../src/godot-game/tools/game-tests/catalog.cjs) with `phase-end`, phase 8 and all files that differ from the base. Printed without running it |

### Selected rows

177 rows: 27 of tier 1, 65 of tier 2 and 85 of tier 3. The 92 rows of tiers 1 and 2 need no window, the 85 rows of tier 3 need one.

| Reason | Rows |
| --- | --- |
| phase baseline | 72 |
| due in this phase | 21 |
| declared input changed | 39 |
| affected by foundation, solo-proof | 6 |
| Critical smoke | 2 |
| affected by foundation, solo-rendered | 8 |
| affected by foundation, lan, lan-proof | 14 |
| affected by foundation, lan, lan-proof, lan-runner | 5 |
| affected by foundation, lan, lan-rendered | 9 |
| affected by inspection, asset-rendered | 1 |

All 39 active rows of owner 8 are selected: 18 without a window (as phase baseline) and 21 with one. The two rows of the Critical smoke set are `gameplay-checks.rendered.tracer` and `lan-checks.rendered.walkers`.

### Step 4a: checks without a window

One `check.cjs` at a time in this worktree. The minutes come from earlier runs of this phase; those with "about" are estimates.

**The order was changed on 2026-12-26 before the first run.** Step 4a has two parts now, one before and one after the rows with a window. The desktop is free of people only at night. The content cases and `verification.rules` need a quiet PC, and at this time another session runs its own checks beside this one. The rows with a window start only when every row of the first part passed and the review is closed. No row was added or taken out.

**Before the windows:**

| Order | Rows | Count | Minutes |
| --- | --- | --- | --- |
| A1 | `--pr`: `basic.strict-build`, `basic.repository`, `basic.pure`, `basic.headless` | 4 | 5 |
| A2 | `campaign.headless` with its LAN rows | 18 | 24 |
| A3 | `camp.headless` with its LAN rows | 15 | 9 |
| A4 | `survivors.headless` and `survivors.packaged` | 8 | 5 |
| A5 | `verification.docs`, `.pins`, `.runner`, `.state`, `.engine` | 5 | about 15 |
| A6 | `gameplay-checks.core` and `gameplay-checks.runner` | 6 | 3 |
| A7 | `lan-checks.core`, `.adapters`, `.network` and `.runner` | 19 | 8 |
| | **Sum** | **75** | **about 70** |

**After the windows, on a quiet PC:**

| Order | Rows | Count | Minutes |
| --- | --- | --- | --- |
| A8 | `verification.rules`, alone | 1 | about 80 |
| A9 | 16 selected content rows: 6 `asset-pipeline.data`, 4 `.text`, 4 `.animation`, 2 `.appearance` | 16 | about 15 |
| | **Sum** | **17** | **about 95** |

Not part of the selection, but asked for by plans 08-40 and 08-41:

- Before the windows: `ArchitectureRuleTests` and `NamespaceRuleTests` once from the built test DLL (about 8 minutes), because `verification.rules`, which holds them, comes late. Also `asset-bindings.cjs --check`, `edge-check.cjs` for 06, 07 and 08 after the strict build, and the self-tests of the drivers and tools.
- After the windows: `asset-pipeline.layouts.camp`, `.layouts.map-warnings` and `.content.census` together with A9. Plan 08-41 wants all 13 content cases, and the selection holds only 10 of them.
- After the windows: the step cost of `retreat-morning` (limit 16 ms), and the time of `defenders`, `archetypes`, `retreat`, `defeat` and `lan.waves` against their allowances where the PC was too busy before. An allowance is at least 1.4 times the slowest pass.

A failure that is only a time limit is repeated once alone, because another session loads the PC. Both results stay on this page. A row that finds the desktop locked by another session runs later.

### Step 4b and step 5: rows with a window

Each run needs a review file for exactly the tested commit and an answer of the other sessions that use this desktop. The commands stand in [08-SCENARIOS](08-SCENARIOS.md), "Window rows for the first run".

| Order | Rows | Count | Step | Minutes |
| --- | --- | --- | --- | --- |
| W1 | `campaign.solo.map` | 1 | 4b, new | 2 |
| W2 | `campaign.inspection` | 11 | 4b, new | 12 |
| W3 | `campaign.solo` without the map, and `campaign.solo.expanded` | 6 | 4b, new | 7 |
| W4 | `campaign.lan` | 3 | 4b, new | 8 |
| W5 | `camp.solo`, first `camp.solo.night` | 8 | 4b, changed | 4 |
| W6 | `camp.lan` (3), `survivors.solo` (6), `survivors.lan` (3) | 12 | 4b, changed screens and changed driver | 3 |
| W7 | `camp.inspection` | 6 | 5 | 7 |
| W8 | `gameplay-checks.rendered` (9), `lan-checks.rendered` (10), `asset-pipeline.rendered.hub-navigation` (1) | 20 | 5 | 10 |
| W9 | `survivors.inspection`, in three calls | 18 | 5 | 47 |
| | **Sum** | **85** | | **about 100** |

`campaign.solo.night` runs once more with `KZ_CAMPAIGN_FAST_FRAMES=1`, only for the measurement. That start gives no credit.

### Omitted rows

180 rows. They get no credit.

| Reason | Rows | Which |
| --- | --- | --- |
| Phase 11 owns the pending procedure | 39 | with the rows for four players and `lan-checks.rendered.timing` |
| Phase 10 owns the pending procedure | 5 | `release.physical-lan`, `release.reference-pc`, `release.endurance`, A-38, A-47 |
| Phase 9 owns the pending procedure | 44 | |
| Phase 8 owns the pending procedure | 14 | A-01, A-02, A-07, A-08, A-09, A-14, A-16, A-17, A-26, A-31, A-32, A-33, A-36, A-37. They are acceptance scenarios of the release and stay planned on purpose; see [08-SCENARIOS](08-SCENARIOS.md), "Ownership" |
| Phase 7 owns the pending procedure | 12 | A-06, A-10, A-11, A-12, A-13, A-15, A-18, A-19, A-20, A-21, A-25, A-29 |
| Phase 6 owns the pending procedure | 4 | A-05, A-22, A-23, A-27 |
| Phase 5 owns the pending procedure | 25 | |
| unaffected and outside the selected smoke or phase scope | 37 | |

### Rule for a pass

The selection passes when every selected row passes on a reviewed commit. A row that fails needs a cause with evidence. No limit is raised to get a pass, and no test is skipped or made weaker. A repeat on the same commit does not erase the first result; both stay on this page.

### Free space

Before each group: at least 20 GiB on the checkout drive and 10 GiB on the user profile drive. For the long groups this phase asks for more: 35 GB before `campaign.headless` and before the night rows, and never less than 25 GB. At the declaration 56.7 GiB and 108.1 GiB are free. Expected writing of step 4a: about 9 GB for `campaign.headless`, about 20 GB of build copies for `verification.rules`, and about 4 GB for the rest. Records of finished runs are compressed, and build copies are deleted by [the cleanup rule](../../../docs/workflow/cleanup.md#during-a-task) between the groups.

## Known older failures

**None.** The baseline of [08-REVIEW](08-REVIEW.md) had one red older row, `gameplay-checks.runner.integrity`. It was green on the base commit, so this phase had broken it; it is repaired (B-01, `8bea977d`). No row has a proof that it was already red on `dev`. So every red row counts as a failure. Nothing is added to this list after the first run starts.

`camp.solo.sales` is no known failure either. A race in the test made it red earlier, and pull request #40 repaired that.

These rows were unsteady once. They have no excuse; the list only helps to find a cause:

| Row | What happened | State |
| --- | --- | --- |
| `camp.headless.lan.orders` | `SUBJECT_TIMEOUT input ack host key` once: the host stood still for 6 s at the start, beside another session. Two repeats passed | If it is red again, find the cause first |
| `basic.headless` | `EBUSY` on `preferences.json` once | Repaired by #40 |
| `survivors.packaged` | Its waits did not follow the order of the game | Repaired in round 3 of the review; no limit changed |
| `asset-pipeline.text.compatibility` | Came near the 60 s limit of one engine part on a busy PC | Runs only on a quiet PC |
| `verification.rules` | No complete valid run in this phase yet. The architecture and namespace rules passed alone on `0d65cccf` | A8 is the first complete run |

## Runs

### Checks before the windows, first pass

All on Windows, 2026-12-26, times of the PC. Commit `55d53b29a24d596110e43294fcecb0c4e39d3983`. Since the reviewed commit `115872090f98d36a011a00ff1d1e56d2da4ebf83` only `.planning/` had changed. Every run had a clean tree and no change during the run.

Another session worked on the same PC the whole time: its own checks at first, and from about 04:21 its tests with game windows. From then on all runs here had a priority below normal, so that they do not disturb those windows.

| Order | Run | Rows | Result | Seconds | End |
| --- | --- | --- | --- | --- | --- |
| A1 `--pr` | `23097b7d-cc36-4dee-a656-513bb6f87aac` | 4 | pass, 4 of 4 | 272 | 04:14 |
| Edge checks 06, 07, 08 after the build | no run folder | — | 132, 168 and 164 | 8 | 04:14 |
| `ArchitectureRuleTests`, `NamespaceRuleTests` | no run folder | — | pass, 18 of 18 tests | 371 | 04:21 |
| A2 `campaign.headless` | `69ca23ec-8536-4219-8bd6-498a6996cb92` | 18 | **fail, 16 of 18** | 1,406 | 04:44 |
| A3 `camp.headless` | `7d1d4824-3733-4e81-9cc6-ae25d61bb1e7` | 15 | **fail, 12 of 15** | 648 | 04:55 |
| A4 `survivors.headless`, without `survivors.packaged` | `35956adb-4fa5-40f2-8388-534a34413a22` | 7 | pass, 7 of 7 | 137 | 04:57 |
| A5 `verification.docs`, `.pins`, `.runner`, `.state`, `.engine` | `82486bf9-9f7f-4e5b-968f-727cb06091f2` | 5 | pass, 5 of 5 | 712 | 05:09 |
| A6 `gameplay-checks` | `96629e74-4926-4c4a-9552-9612e3d444b6` | 6 | pass, 6 of 6 | 76 | 05:10 |
| A7 `lan-checks` without the six rows that need the lock of the desktop | `814b74a1-1f45-421b-9f3e-556b9da73ec7` | 13 | pass, 13 of 13 | 120 | 05:12 |

Before these runs, on `ed67abea`: `asset-bindings.cjs --check` with 180 bindings, 890 self-tests of the drivers and 280 self-tests of the tools, all passed.

**Not run in this pass:** `survivors.packaged`, the five `lan-checks.network` rows and `lan-checks.runner.tracer`. They run when the other session has given the desktop free.

### Failures of the first pass

| Row | Message | Cause | Kind |
| --- | --- | --- | --- |
| `campaign.headless.retaliation` | `CAMPAIGN_RULE farSteps: no zombie without a figure was heard` | An arrow killed the runner `zombie-000004` at 43,842 ms, about 35 u from the player. It had come within 36 u at 43,427 ms, and its first step had not ended yet. The row then watched only 3 s, and the next zombie was still at 44 to 49 u | Script. Repaired, see below |
| `campaign.headless.lan.start` | `SUBJECT_TIMEOUT input ack host fixture-step` | The host stood still for 7.5 s. The three guests, idle in the menu, stood still at the same moments: 2.5 s, then 5.3 s, then about 2 s | Load of the PC |
| `camp.headless.walls` | `SUBJECT_TIMEOUT stand east of left.wall.1` | The game stood still again and again while the player walked, up to 2.6 s each time. One frame moves the game at most about 150 ms, so the walk needed far more real time than its limit allows | Load of the PC |
| `camp.headless.guards` | `SUBJECT_TIMEOUT stand east of left.tower.1` | The same, with pauses of up to 5.3 s | Load of the PC |
| `camp.headless.lan.races` | `SUBJECT_TIMEOUT guest-1 ordinary profile and menu` | The guest stood still for 8.7 s right after its start, the host for up to 3.3 s in the same span | Load of the PC |

The pauses come from the times in the records of each process (`nowMilliseconds` in `frames.ndjson`). All processes of a group paused together, also those that had nothing to do. So the cause is the PC and not the game. The low priority of these runs made it worse. No limit changes. The four rows still have to run once more alone.

### Checks after the repair

Commit `9fc5802a`, below normal priority, beside the same session.

| Rows | Run | Result | Seconds |
| --- | --- | --- | --- |
| `--pr` | `d4cb03c4-9a74-4bb5-961d-920cab7d01f3` | pass, 4 of 4 | 265 |
| `campaign.headless.retaliation` | `8ad30b04-298e-498d-857c-15332b63acdc` | pass, 35.8 s for the row | 108 |
| `campaign.headless.retaliation`, a second time, because its fault came by chance | `1569122d-a9ef-41fb-90f8-a76375b255ec` | pass, 35.6 s for the row | 114 |
| Self-tests of the drivers | no run folder | pass, 893 of 893 | 17 |
| `asset-bindings.cjs --check`; edge checks 06, 07, 08 | no run folder | 180; 132, 168 and 164 | 10 |

### Checks of the second repair

Commit `9e3b815b9962fc7d8a1fc2d72abd250ba6a17c1d`, the commit that round 9 of the review read.

| Rows | Run | Result | Seconds |
| --- | --- | --- | --- |
| `campaign.headless.retaliation` | `50077b86-5bad-4798-b95e-abf74fbfa310` | pass, 35.1 s for the row | 103 |
| `campaign.headless.retaliation`, a second time | `5c42ee84-c469-4b71-a7fd-57c69906d021` | pass, 35.3 s for the row | 105 |
| `basic.strict-build`, `basic.repository` | `ff2f1ba8-b0d2-4859-9925-34641f625a88` | pass, 2 of 2 | 88 |

### Repeats and waiting rows

Commit `2ee4a7f9b3bc0c61fdba3e0457779447ca44a17e`. It differs from the reviewed commit `9e3b815b` only in `.planning/`. Normal priority, one run at a time. The other session ran only light checks below normal priority, and no other session held the lock of the desktop.

| Rows | Run | Result | Seconds |
| --- | --- | --- | --- |
| `campaign.headless.lan.start` | `49365c21-d884-4072-8269-816380a8db51` | pass, 87.1 s for the row | 159 |
| `camp.headless.walls` | `71c9842e-c289-43ad-a2cb-f6e8ea0e43b8` | pass, 33.8 s for the row | 109 |
| `camp.headless.guards` | `bc2eaed9-46f3-4895-be22-9b30a25756bb` | pass, 21.7 s for the row | 98 |
| `camp.headless.lan.races` | `9a933c40-9064-4b18-a390-afbc02749742` | pass, 30.5 s for the row | 105 |
| `survivors.packaged` | `268eb7e5-3f87-43c7-bd81-8e6b8dfb9bc1` | pass, 153.2 s for the row | 204 |
| `lan-checks.network` (5), `lan-checks.runner.tracer` | `2bd732cb-6dd3-4ad1-8a69-a6ecd9981e76` | pass, 6 of 6 | 248 |
| Self-tests of the drivers | no run folder | pass, 897 of 897 | — |
| `asset-bindings.cjs --check`; edge checks 06, 07, 08 | no run folder | 180; 132, 168 and 164 | — |

The first four rows are the repeats of the failures by a time limit. Each ran once and passed. In all four no process stood still for a second or more after its start. In the first pass they stood still for up to 8.7 s. This agrees with the cause above: the load of the PC.

**Which commit counts.** The rows of the first pass ran on `55d53b29`. After it only three files outside `.planning/` changed: the script of `campaign.headless.retaliation`, its self-tests, and one comment in `MenuKeyTests.cs`. After `9e3b815b` none changed. So those rows need no new run. These commands show it:

```bash
git diff --name-only 55d53b29..HEAD -- . ':(exclude).planning'
git diff --name-only 9e3b815b..HEAD -- . ':(exclude).planning'
```

### Rows with a window, first pass

All on `420ea24852c0046c314188d4970851150d8e807a` (reviewed revision `9e3b815b`), on 2026-12-26 from 06:38 to 08:37. The other session that shares the desktop had agreed beforehand.

| Run | Rows | ID | Result | Time |
| --- | --- | --- | --- | --- |
| 1 | `campaign.solo.map` | `f08be75d` | 1 of 1 | 91 s |
| 2 | `campaign.inspection` | `ee529da2` | 11 of 11. A first start (`5d344f33`) was refused before a window opened: `EVIDENCE_SOURCE_DRIFT`, one driver file had other line ends on disk than in the commit | 14.5 min |
| 3 | `campaign.solo` | `5e347262` | 6 of 6 | 445 s |
| 4 | `campaign.lan` | `10790e6e` | 3 of 3 | 410 s |
| 5 | `camp.solo` | `8a3e9e14` | **7 of 8**, red: `camp.solo.repairs` | 314 s |
| 6 | `camp.lan`, `survivors.solo`, `survivors.lan` | `1a1f52a4` | 12 of 12 | 260 s |
| 7 | `camp.inspection` | `db1b4a14` | 6 of 6 | 584 s |
| 8 | `gameplay-checks.rendered`, `lan-checks.rendered`, hub | `cbbe57c1` | **19 of 20**, red: `asset-pipeline.rendered.hub-navigation` | 786 s |
| 8, repeat | hub alone | `ea708824` | 1 of 1, 15 of 15 stations | 227 s |
| 9 | `survivors.inspection` in three calls | `697ccf1a`, `c2e93e49`, `449cffaa` | 4 of 4, 6 of 6, 8 of 8 | 1,186, 461 and 687 s |
| Measurement | `campaign.solo.night` with fast frames, no credit | `7238167b` | 1 of 1 | 190 s |

- `camp.solo.repairs`, `CAMP_WAIT arrow impact on right.wall.1`: fault of the script, older than this phase. It asked for the next arrow after 1,084 ms; the bow needs 1,200 ms; it did not read the refusal.
- `hub-navigation`, `RENDERED_HELPER_DEADLINE`: the 180 s of the row also held the copy, the import and the build (96 s), and other programs worked beside it. The repeat needed 168.5 s, so the limit was too narrow in any case.

**What the pictures showed, although the rows passed.** Two agents looked at them, the second one at full size: the hint and the player list lay behind portals and trees; a portal broke with a jump, and its stones lay in the earth; the burst of a bloater flew into the earth; the banner of the rally stood behind a tree; the prompt counted the warriors of a returning squad wrongly and said "1 archers"; sun and moon stood in front of the clouds; the hint broke between a key and its action; a name label shone through the open map; a label stood without a body for a moment after joining; messages of the hub covered its title. Older faults that `dev` has too are filed as #52 and #53 (U-112).

### Second pass, declared before it starts

| Point | Value |
| --- | --- |
| Reviewed revision | `c2d1ae82`, clean in round 16. The declaration first named `bc631855`. Before any window opened, the red row below led to two more commits, and the creator merged pull request #54 into `dev`, which came into this branch |
| Base | `origin/dev` at `31d43a0a`, merged on 2026-12-26 |
| Tested commit | The commit that adds this section |
| Rows | The complete selection again, because packages 16 to 20 changed game code that nearly every row draws. It has 183 rows now, 98 without a window and the same 85 with one. New since the first declaration, by changed inputs of the inspection hub: `asset-pipeline.layouts.camp`, `.layouts.map-warnings`, `.world.map`, `.world.effects`, `.world.inspector` and `.world.replacement`. `.content.census` runs too, as plan 08-41 asks |
| Order | `basic.strict-build`, `basic.headless` and the rows of `campaign.headless` about rally, return and defeat; then all 85 rows with a window, the campaign first; then every other row without a window, `verification.rules` last |
| New pictures | The controls page, the pointer at the victory card, the flash of a hit, a portal of the left side from the first hit to the ruin, a damaged portal at night, the refusal in the notice slot |
| Rule for a repeat | As before: once, alone, only for a proved cause in the environment. Both results stay here |

**Before the windows, 2026-12-26 from 12:03.**

| Run | Commit | Rows | Result |
| --- | --- | --- | --- |
| `711fd551` | `a441e86e` | `basic.strict-build` | Passed |
| `187c8e4a` | `a441e86e` | `basic.headless`, `campaign.headless.assault`, `.returns`, `.defeat`, `.lan.orders` | **4 of 5**, red: `campaign.headless.returns`, "the whole squad is well inside" |
| `1c57b55a` | `a441e86e` | `campaign.headless.returns` alone | Passed |
| `b845b9b4` | `9c027374` | The same row with the repair | Passed |
| `26a43db3` | `6bfaa347` | `basic.strict-build` and the same row | 2 of 2 passed |
| `3d1631f8` | `02b4f955` | `basic.strict-build`, `basic.repository` after the merge of `dev` | 2 of 2 passed |
| `d97d572a` | `02b4f955` | `basic.headless`, `campaign.headless.defeat`, `camp.headless.clock`, `survivors.headless.inventory`, `.combat`, `.bow-draw` | 6 of 6 passed |
| `49b7ae34` | `02b4f955` | `asset-pipeline.data.foundation`, `.data.items-combat`, `.text.catalog`, `.text.compatibility` | 4 of 4 passed |

The cause was the script, not the game. It wanted every member of the squad more than 3 u inside the border, but read the places while the squad already walks 3 u/s. Builds of another session ran beside it (gaps between two records up to 275 ms instead of 21 ms), and one member was 0.017 u past that line, 3 u inside the real border.

### Second pass, first start

On `2c02a516` (reviewed revision `c2d1ae82`), 2026-12-26 from 13:03 to 13:20. The other sessions had stopped their work beforehand.

| Run | Rows | ID | Result | Time |
| --- | --- | --- | --- | --- |
| 1 | `campaign.solo.map` | `14cbfdcd` | 1 of 1 | 82 s |
| 3 | `campaign.solo` | `0205b48a` | **5 of 6**, red: `campaign.solo.rally` | 419 s |
| 4 | `campaign.lan` | `fae2e528` | **2 of 3**, red: `campaign.lan.rally` | 382 s |

Both rows ended with `RENDERED_DEADLINE ... rally-returning (its state)`. The cause is the script. Since U-108 the prompt hides the target and the squad while a squad comes back, but both rows still wanted these two texts to fit. The game was right in every recorded draw of that state (72 in solo, 56 and 64 in LAN). The queue stopped before run 5, because the repair changes scripts that all campaign rows use. `b4dc72b2` repairs it: one rule names the lines and their words, and a self-test runs it over real draws of every state. After the repair the rule accepts all these draws.

### Second pass, complete

On `37e2a3a5`, with the reviewed revision `b4dc72b2`, 2026-12-26 from 13:46 to 15:39. All 85 rows ran again: **84 passed**.

| Run | Rows | ID | Result | Time |
| --- | --- | --- | --- | --- |
| 1 | `campaign.solo.map` | `35c7fc35` | 1 of 1 | 87 s |
| 3 | `campaign.solo` | `e1982c2e` | 6 of 6 | 8 min |
| 4 | `campaign.lan` | `b9875db0` | 3 of 3 | 8 min |
| 5 | `camp.solo` | `f1c19dbf` | **7 of 8**, red: `camp.solo.people` | 5 min |
| 6 | `camp.lan`, `survivors.solo`, `survivors.lan` | `08d25cd2` | 12 of 12 | 201 s |
| 8 | `gameplay-checks.rendered`, `lan-checks.rendered`, hub | `428f3b7d` | 20 of 20; the hub row asks for a look at its pictures, as always | 782 s |
| 2 | `campaign.inspection` | `5607b58d` | 11 of 11 | 832 s |
| 7 | `camp.inspection` | `cd6f2168` | 6 of 6 | 584 s |
| 9 | `survivors.inspection` in three calls | `a3dc85e3`, `e10ad5d3`, `8f301678` | 4 of 4, 6 of 6, 8 of 8 | 1,173, 476 and 703 s |
| Measurement | `campaign.solo.night` with fast frames, no credit | `c06a5a39` | 1 of 1 | 194 s |

`camp.solo.people`, "one cue entry for JobAssigned 11": the cause is the script. The game plays a sound of one kind at most once in 100 ms, on purpose. The script gave out two jobs 79 ms apart and wanted two sounds. In the first pass the closest pair was 107 ms apart, so that pass was luck. `0e64e2d3` lets the script wait as the row of the sales does, and `9bdd3667` puts the wait into one helper that the LAN purchase uses too. No game code changed.

**Repeat after the repair.** The commit that adds these lines runs the rows whose scripts changed or use the changed file again: all of `camp.solo` and `camp.lan`. The other 74 rows keep their pass: the campaign rows load the same files, but use none of the changed functions, and the rest does not load them.

## Repairs

| Commit | Change | Test | Review |
| --- | --- | --- | --- |
| `d9beeb79` | `campaign.headless.retaliation` follows the next zombie when an archer kills one before its first step ended. A zombie that comes into view without a step still fails the row. The judge `farSteps` and all limits are unchanged | Three `FollowSteps_...` self-tests in `campaign-drivers.test.cjs` | round 8: R8-L01-01, repaired below |
| `9fc5802a` | The summary of one test in `MenuKeyTests.cs` names the present rule of the focus. Round 7 had suggested it for the next change of code | none, only a comment | round 8: accepted |
| `180e1891` | R8-L01-01: the wait of the same row ends also with a step or with the time, begins at 38 u and counts both sides. `farSteps` names a zombie that comes near without a step | `FollowSteps_...` and `FarSteps_...` self-tests in `campaign-drivers.test.cjs` | round 9: clean |
| `676c4def` | R8-L01-01: `farSteps` allows that several people who come into view at once wait some frames for their figures | `FarSteps_SeveralInViewAtOnce_WaitForTheirFigures` | round 9: clean |
| `13e8bb4d` to `9497f3f4` (package 16) | What the first window pass and its pictures showed: the pace of the arrows, layers of hint and player list, destruction of a portal (U-107), rally prompt (U-108, U-111), burst and acid at night (U-109), banner, clouds (U-110), open map, figures of players first, hub messages, limits | Each with its own tests; the commits name them | round 10: seven small findings |
| `2425a055` to `647331ac` (package 17) | New pictures in the window drivers | Self-tests with good and bad samples | round 11: two findings |
| `2af9bb85` to `a78d3d1e` (package 18) | The findings of round 10 and of lane L01 of round 11 (U-113) | Five new or changed tests failed on the old code | round 11: two findings |
| `dc547de7` to `da09c90a` (package 19) | The findings of round 11; the race in `survivors.lan.conflicts`; the stones on the hub page | Self-tests, `Message_NextSquadWithTheAnswer_NeverStarts` | round 12: one finding |
| `bc631855` (package 20) | The clip and the ruin on the hub page | `Clips_OnThePageOfTheHub_HaveThePlaceOfTheGame`; `asset-pipeline.world.effects` red once with the old number of pictures (`69157fab`), then passed (`8e157730`) | round 13: clean |
| `9c027374`, `6bfaa347` | `campaign.headless.returns`: a judge over all records replaces the comparison with one place. The two rally rows with a window call the squad back 3 u outside instead of 0.5 u | `EndedInside_MemberOutsideOrOpenOrder_Violates` | round 14: one finding; round 15: clean |
| `b4dc72b2` | Both rally rows with a window want only the lines of the prompt that show in its state | `PromptFits_EachState_WantsTheLinesThatShow` | round 17: clean |
| `0e64e2d3`, `9bdd3667` | A job and a host recruit wait until the game plays their sound again | `CuesReady_SecondJob_WaitsTheJobAndPaymentCooldown` | round 18: clean, R18-L01-01 repaired |
| `03b7ba9f` to `e50653d3` (package 22) | The UI review of the pictures: a light line around the markers of camp, portals and ruins, the colour of the "!", the words "Ready arrows" | New tests in `MapViewTests` and `campaign-window.test.cjs` | round 19: clean |

The first four repairs change functions of `campaign-headless.cjs` that only this row uses. So the 16 rows that passed in run `69ca23ec` keep their pass.

## Final run

None yet.

## Measurements

None yet. The frame times with a crowd come from the window rows (part of step 4b). They are a report without a pass limit.

## Judgements

None yet. The title of the filled section is "Judgements by an agent; the creator's review is open".

## How to reproduce

Written at the end of the phase.
