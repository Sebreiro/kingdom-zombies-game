---
quick_id: 261223-m4l
row: 34b
title: Three camp cases with a game window, and the documents of row 34
status: complete
requires: [row 31, row 32, row 33, row 34a]
provides: [camp.solo.buildings, camp.solo.night-inside, camp.lan.buildings, their readers and self-tests, document updates]
key-files:
  created:
    - src/godot-game/tests/scenarios/camp-building-views.cjs
  modified:
    - src/godot-game/tests/scenarios/camp-solo.cjs
    - src/godot-game/tests/scenarios/camp-lan.cjs
    - src/godot-game/tests/scenarios/survivors-headless.cjs
    - src/godot-game/tests/scenarios/camp-drivers.test.cjs
    - src/godot-game/tools/game-tests/catalog.json
    - src/godot-game/tools/game-tests/catalog.test.cjs
    - specs/0.1/assets-and-resources.md
    - docs/content/README.md
    - docs/content/production.md
    - docs/architecture/repository-layout.md
    - src/godot-game/tools/README.md
    - src/godot-game/game/docs/README.md
    - src/godot-game/game/content/packs/delivery.json
    - src/godot-game/game/content/pack-index.json
actuals:
  tokens: 31300
  tasks: 3
  commits: 3
plan_head_before: 2db7615a7a351d6e5da6505a0d1b866d00602432
plan_head_after: b53b6e5ba72674d07843702157efec5835ca6d39
completed: 2026-12-25
---

# Quick task 261223-m4l, row 34, part B: summary

The three cases with a game window are written and registered: `camp.solo.buildings`, `camp.solo.night-inside` and
`camp.lan.buildings`. The documents of the row are updated. **No case has been run in the game.** What this summary says
about a case comes from reading the drivers and the game code, and from the self-tests of the judges.

| Commit | Content |
| --- | --- |
| `fed7d60f` | The three cases, the readers, the self-tests, the catalog rows |
| `2a00cbe7` | Six documents |
| `b53b6e5b` | The hash chain after `docs/content/README.md` |

## Files with their tests

| File | Change | Test |
| --- | --- | --- |
| `camp-building-views.cjs` (new) | Readers of panels, labels and sign; judges of the building picture, the saw and the tool at the door | `camp-drivers.test.cjs` |
| `camp-solo.cjs` | Two cases, helpers `pressLine`, `buildFromPanel`, `orderProduct`, `settledStepTo`; the trail records works, actors and sounds | `camp-drivers.test.cjs` |
| `camp-lan.cjs` | One case; the pending text can be one line of a longer text | `camp-drivers.test.cjs` |
| `survivors-headless.cjs` | `privacy` can count the People rows (see below) | `camp-drivers.test.cjs`, `survivors-drivers.test.cjs` |
| `catalog.json` | Three rows, and the planned `camp.lan.buildings.four-player` for Phase 11 | `catalog.test.cjs` |

### Changed pins in `catalog.test.cjs`

| Fact | Old | New | Reason |
| --- | --- | --- | --- |
| Rows of `camp.solo` | 8 | 10 | two new cases |
| Rows of `camp.lan` | 3 | 4 | one new case |
| Rows of `camp.lan.four-player` | 3 | 4 | the planned variant |
| Slices of the LAN driver | 3 | 4 | the new case body |
| Required window rows at the phase end | 11 | 14 | the three cases |

No rule, tolerance or selection of an older case changed.

## Bug found and fixed

`run.privacy` in `survivors-headless.cjs` demanded exactly six bodies in the world. The camp `camp-jobs` has 40 people,
and some are inside a building without a body. `camp.lan.buildings` would have failed at its start. The function now
takes the number of people when the camp does not begin with the starting survivors. Older callers keep the old rule.
This was a fault of the test tools, not of the game. No fault of the game was found.

## What each case proves, and what it cannot

| Case | Proves | Cannot prove |
| --- | --- | --- |
| solo.buildings | Each building is bought in its panel for its price; the texts of offer, frame, sawmill and bench fit the state; places go from 6 to 16; the job list has limits 2 and 1; the picture follows the state; axes are in the hands before the door closes; the saw moves only during work; one click gives one trip and ten arrows for no money | The panel of a standing barracks by day |
| solo.night-inside | 37 people inside two buildings and two guards outside; labels and panel give the counts; one ringing, one sound, an end after 20 s; clubs and bows are borrowed; the sign in the camp window and in the HUD, and its end | An alarm with a living zombie near the camp (`camp.headless.bell` has it) |
| lan.buildings | Both windows show the same job list, sawmill and queue; one job change and one eighth product; the late click sends nothing; the guest can ring; one alarm for both | The answers `JobChanged` and `QueueFull` to a late request; the end of the alarm, because the stand-ins live |

Two physical clicks are at least one change of the front window apart, so the later player sees the new state first.
`camp.headless.lan.races` has the race for `JobChanged`. `camp.headless.workshop` reads `QueueFull` from one player.
**No case races `QueueFull` between two players.**

Seen by a person only: looks of the pictures, loudness, the mouse wheel, and the notice at the start and end of an alarm.
The full list is in `07-SCENARIOS.md`.

## Steps that reading could not check

- Whether hauling empties the bodies of the two stand-ins early enough before the night.
- Whether exactly six clubs and six bows are borrowed within 20 seconds.
- Whether the workshop is still a frame when the first picture of `camp.solo.buildings` is taken.
- Whether nobody becomes hungry in the middle of a far step.

## Documents

| Document | Change |
| --- | --- |
| `assets-and-resources.md` | Dated note that names 17.9; BL-14 and A-10 to A-13: 8 / 12 / 16 are seats in the picture and no limit; DT-07: prices and tools of the seven jobs; AN-10: unemployed. K16, BL-01 to BL-03, UI-16 and UI-18 were already right from row 23b |
| `docs/content/README.md` | The four generators and the two packs outside the 180 rows. This file is bound by hash |
| `docs/content/production.md` | New section "Generated content" |
| `repository-layout.md` | The four generator folders |
| `tools/README.md` | The camp sounds and the item icons. The building generator was already listed |
| `game/docs/README.md` | The 40 camp samples on five surfaces, the camp sounds, and a table of the five debug camps with `camp-jobs` |

Planning files, changed and **not committed**:

- `.planning/PROJECT.md`: note at the requirement about survivors and jobs.
- `.planning/REQUIREMENTS.md`: notes at CHAR-01, NPC-02, NPC-07 and BUILD-01, and one line at the end. No ID, owner or
  status changed.
- `07-SCENARIOS.md`: the new section "Cases with a window"; the older rows now agree with `catalog.json` and the drivers.
- `06-SCENARIOS.md`: six starting survivors in two lines. `04-SCENARIOS.md`: 40 states and five compositions.
- `261223-m4l-34b-PLAN.md` and this summary (new).

## Checks run, with result

| Check | Result |
| --- | --- |
| `camp-drivers.test.cjs` | 462 passed, 0 failed (439 before) |
| `survivors-drivers.test.cjs` | 197 passed, 0 failed |
| `catalog.test.cjs` | 45 passed, 0 failed |
| `basic.test.cjs` | 7 passed, 0 failed |
| `node --check` on the four changed drivers | ok |
| `check.cjs --list` | works |
| `asset-bindings.cjs --check` | `PASS asset-bindings valid=180` |
| `--check` of the four generators | all files current |
| Links and anchors of the eleven changed documents (own script) | 176 links; the only report is an older link to an HTML anchor that exists |
| Strict build on `b53b6e5b` | PASS 1/1, run `9c3f22b8-7ad2-407e-b584-7f1f706c507d` |

The documentation group of the verification runner starts `dotnet test`, so it did not run.

## Expected to fail until later

Nothing is known to fail. The three cases and the documentation group have had no run yet: rows 36 to 38.

## For rows 35 to 38

- Row 36: run the documentation group and `basic.repository`. No catalog case runs `camp-drivers.test.cjs`; start it by
  hand.
- Rows 37 and 38 must measure the real time of the three cases. Estimates: 150 s, 110 s and 150 s. Limits: 230 s, 170 s
  and 360 s.
- `camp.solo` now needs exactly its 55 minutes (3 300 000 ms). A case that needs more time needs a decision about the
  group.
- Measure one step of 1 s with 40 people, and the memory and speed of recording 40 actors in every frame.
- After the first run remove the sentence "None of the three cases has run yet" from `07-SCENARIOS.md`.

## Deviations

- The commits name Claude Opus 5.6 as co-author, by the rule of this session. The brief names another model.
- The cases, their rows and the pins are one commit, because `catalog.test.cjs` needs them together.
- `camp.lan.buildings.four-player` was not asked for by name. The catalog plans a four-player form of every LAN case.
- STATE.md and ROADMAP.md were not changed, as the task says. No new decision was needed.

## Self-Check: PASSED

The new file exists, the three commits are in the branch, and nothing under `src`, `docs` or `specs` is uncommitted.
