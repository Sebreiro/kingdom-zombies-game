# Notes: review findings about the scenarios, the hub page and the tests

Branch `feature/261230-0l7-fixes-c`, cut from `13706c37`. Paths are relative to `src/godot-game/`.

## Findings

| # | Result | Commit |
| --- | --- | --- |
| 1 | Fixed. `cancelledBlow` holds Ctrl before the approach. A round that lost the race with the clock is repeated in a new run, at most 3 rounds, and named `LATE ROUND` in the output and `late` in the evidence. Every assertion about the game stays. | `ba6243c9` |
| 2 | Fixed. See "Start of a run". | `aa06a312` |
| 3 | Fixed. The page mutes in `FightStage.Open()`, disposes after every failure, and a missing or mistyped field is `FIGHT_FIELD <name> ...`. The field errors have 5 cases in `FightHubTests`. The muting and the disposal need the engine: checked by reading only. | `7968ed59` |
| 4 | Fixed. `stepOut` is repeated when the step came too late (`STEP_OUT_LATE`). | `3e05be30` |
| 5 | Fixed, but the window case was not run. The draw record has `drops` and `spots`, and the picture `fight-down` needs more than 0 of them together. | `7c305552` |
| 6 | Fixed. The jump must reach the game before `Fall.Until`. | `fb88d2f4` |
| 7 | Fixed. A situation that the numbers do not allow is the status of the page. Checked by reading and by the build only, because the page needs the engine. | `546e1f40` |
| 8 | Fixed. The loop ends with a clear failure at 100 steps. | `933362d6` |
| 9 | Commented. The rules of the fights moved the counts; no defect. See "Changed counts". | `4950edb2` |
| 10 | No defect: see below. Only a test was added. | `354f9318` |
| 11 | Fixed. The comment names `presentation.json` and `common.json`. | `8ab4e28e` |

Finding 5: `FoundationDrawFigures` reads the private `_scene` of `FoundationRoot` with `UnsafeAccessor`, because the root and
the effects were outside this task. A small program outside the repository called the accessor on the compiled game and
got the right object. No run of the game has used it yet. If the owner of `FoundationRoot` can offer an internal reader,
that is simpler.

Finding 10: a person without a weapon strikes with a punch, and a punch always goes to the head. So the picture and the
sound meet the helmet in every playing (since `96ff92b3`). The new test proves 20 playings.

Finding 11: `data-foundation.cjs` changed. No file of the repository has its SHA-256, before or after the change. The
checksum recipe was not run.

## Start of a run (finding 2)

The time of the one frame that starts the run of the host, without a window, while other builds used the computer:

| Code | Fixture | Starts | Least | Mean | Most |
| --- | --- | --- | --- | --- | --- |
| Base `56780202` | `field` | 10 | 1695 ms | 3135 ms | 4835 ms |
| This branch | `field` | 10 | 1755 ms | 3348 ms | 5822 ms |
| This branch | `fight-group` | 5 | 1762 ms | 2749 ms | 4106 ms |

The load of the computer makes the spread. The least times differ by 60 ms, so these numbers show no notable slowdown by
the branch. One start was longer than the old shared limit of 5 s. The start now has its own limit of 12 s, about twice
the slowest one, and the message `RUN_START_SLOW`. In the runs below one start took 5561 ms, so the old limit would have
failed it. The acknowledgement of an input can no longer be lost: it is written again in the next frames.

## Changed counts (finding 9)

Each rule was switched off in a temporary copy, and the 33 capture points ran again.

- Pushes, staggers, falls and the spent state off, and blows that land at once: all old counts come back exactly.
- Only the push off: "dawn 3" has its old counts. So the push alone moved those three rows.
- The first commit of the rules (`a1547a0d`) moved "stage change" from 7 living and 28 dead to 9 and 26.
- Blows that land at once, with everything else on: 26 dead again. So the wind-up made it 25. Its length does not matter
  here, because these tests go on in steps of 1000 ms.

## Checks

- Strict build of the solution: 0 warnings, 0 errors.
- `CampaignCoherenceTests` 140, `CampaignSoundTests` 22, `FightHubTests` 32: all pass.
- Drivers of the survivors, camp and campaign: 845 pass. `tools/asset-pipeline/*.test.cjs`: 10 pass. `tools/lan-checks`
  (before the later findings, which did not touch it): 13 pass.
- Not run: window cases, the full selection.

Runs after the last change of the code, one at a time:

| Case `survivors.headless.*` | Run 1 | Run 2 | Run 3 | Late rounds |
| --- | --- | --- | --- | --- |
| `zombie-blow` | pass, 109 s | pass, 79 s | pass, 129 s | 0 |
| `heavy-blow` | pass, 143 s | pass, 86 s | pass, 122 s | 0 |
| `shove` | pass, 78 s | pass, 89 s | pass, 95 s | 0 |
| `weapon-force` | pass, 103 s | pass, 106 s | pass, 98 s | 0 |
| `lan-fight` | pass, 96 s | pass, 106 s | pass, 81 s | 0 |

Before that, `zombie-blow` and `heavy-blow` passed once each after findings 1, 2, 4 and 6, and `lan-fight` once before any
change. No run failed. No round was late, so only the driver tests have used the repetition so far.

## Open

- Run `survivors.solo.fight` in a window: it is the first real use of the blood counts.
- Open the hub page "world.fights" once with a wrong number in `combat.json`, to see findings 3 and 7 in the engine.
