# Phase 8 saved scenarios

The [specification](08-SPEC.md) defines what the campaign does. These scenarios show it in the running game. Every fact with an exact limit is proven by a pure test; a scenario shows that the finished game follows the same rule. The [outline](08-PLAN-OUTLINE.md) says which plan adds which row.

Run a group with the shared checker, for example `node src/godot-game/tools/game-tests/check.cjs --group campaign.headless`. No row of a headless group opens a window.

## Shared terms

| Term | Meaning |
| --- | --- |
| Host time | `survivors.Brief.Elapsed` in ms, which every frame record has. `fixture-step` moves it. Real time also moves it a little |
| Complete record | A frame record with `survivors.World`. Up to 64 living and dead people and zombies every record is complete. Above that only one record per 100 ms is, and the others hold `Brief`. Cues, notices, HUD, own views and the `campaign` block are in every record |
| Near step | At most 1,000 ms, and 300 ms in a melee approach. Used while an event is awaited and within 5,000 ms of an edge |
| Far step | At most 180,000 ms, only when nothing is awaited |
| Clock `full` | The default day of 600 s and night of 300 s. The row crosses at least one boundary because a check asks for it |
| Clock `short` | The same clock, but the row stays inside the first daylight. No fixture changes the length of a day, so no row can hide a clock fault |
| Audit row | One line of `campaign-audit.ndjson` in the folder of the solo or host process. A row is written only when something changed, so the newest row can be older than the host time. "No wave" means: the host time went on and no row shows a new one |
| Exact edge | A pair such as 29,999 and 30,000 ms. Real time also runs, so a live row cannot hit it. A pure test proves it, and the row shows one value clearly below and one at or above |

## Setups and actions for tests

They exist only in a debug build and only in the owned folder of a test run.

| Name | What it gives |
| --- | --- |
| Mode `camp` | The authored camp with nothing built and two passive stand-ins outside the left border |
| Mode `camp-siege` | Wall 1 on both sides, one left tower, six armed warriors, 7,000 money and weapons for 20 more warriors. No stand-in |
| Mode `camp-last-portal` | As `camp`, but only `right.portal.1` lives |
| Action `fixture-step` | Moves the run by up to 180,000 ms |
| Action `fixture-portal-attack` | One hit of the host's survivor on a living portal, with a damage above 0 and at most 10,000. The normal rules do the rest. The answer, also a refusal, is `runAction.status` of the frame record |
| Action `campaign-continue` | Closes the victory card like its button |

The seed of a run comes from the name of its mode, so every run of one mode gets the same waves.

## Rules for every row

- **Reset.** Only `resetRun` leaves a run. It takes the button on the defeat screen, closes an open map first, and leaves everything else through the in-run menu. It fails with the name of the surface it could not leave. The last row of a group ends the same way, because `close` uses it too.
- **Wait.** Every wait has a limit and says what it waited for. No row waits for a guessed time. A row that finds itself outside its calculated times fails with `CAMPAIGN_TIME`.
- **Walk.** A row walks only with `walk`. It puts the pointer on the side of the travel first, because a survivor who looks back walks slower.
- **Lost run.** If the camp falls although the row does not want it, the row fails with `CAMPAIGN_RUN_ENDED`, the causes and the host time.
- **Judges.** Each rule is judged by a function of its own. It refuses an empty list, a missing record and a missing field, and a self-test shows one good and several bad samples for it. Expected values come from the content files and from this page, never from the audit that is judged.
- **Evidence.** Each row writes its own record with the judged facts and its steps. The frame records, the audit file, the output and the end record of the process stay beside it.

## Values for the times

| Value | Number |
| --- | --- |
| Zombie speed in u/s | bloater and brute 1.0, spitter 1.2, armored 1.3, archer 1.4, shambler 1.5, runner 2.7 |
| Survivor | walks 3 u/s, sprints 5 u/s, 100 health |
| From the spawn point of portal 1, 2 or 3 to the outer face of wall 1 | 74, 164 or 254 u; to the main building 102, 192 or 282 u |
| Release | Defense: ready 2,000 ms after the hit, window 10,000. Retaliation: ready at once, window 60,000. Regular: window 90,000. Spawn i of n comes at start + i × window / n. The source is free at the end of the window |

## Headless group `campaign.headless`

One solo process runs the rows in their order. Every row starts a fresh run from the ordinary menu. The driver is `src/godot-game/tests/scenarios/campaign-headless.cjs`.

| ID and order | Mode and clock | Checks | Actions | Expected result |
| --- | --- | --- | --- | --- |
| `campaign.headless.defenders`, 3 | `camp`, `short`, ends before 120,000 | AC-19, AC-23, AC-24, AC-56 | Walk to +76 u, stay 5,000 ms, hit `right.portal.1` with 0 and with 10 damage. Walk home. Hit it again below and above 30 s after the first hit. Hit `left.portal.2` and `left.portal.3` with 1 damage | Nearness and the refused hit call nobody. The hit with 10 damage calls six defenders of stage 0, ready after 2,000 ms, without a cue, a notice, a warning or danger music before the first one. The hit below 30 s calls nobody, the later one calls wave 2. The farther portals call 10 defenders of stage 1 and 14 of stage 2 while `left.portal.1` lives |
| `campaign.headless.retaliation`, 4 | `camp-siege`, `short`, ends before 400,000 | AC-25 to AC-28, AC-56 | 16 warriors. Destroy `left.portal.1`, 10 s later `left.portal.2`. Hit `right.portal.1` with 1 damage. Send the lethal hit on `left.portal.1` again | Each destruction commits one wave at the nearest living portal of each side, ready at once and silent. The rest of the destroyed source is cancelled. At `right.portal.1` the defense starts before the retaliation that was ready earlier, both after the running release. The repeated hit is refused and changes nothing. The second release has the same times as the first one, although many zombies live |

**Evidence kept.** Every row keeps the judged samples, the waves with `ReadyAt` and `StartedAt`, each spawn with the host time at which the audit first showed it, and the steps of host time.

### Times

**`campaign.headless.defenders`.** T is the hit with 10 damage. This mode has no warriors, so the row ends before the zombies are at the camp.

| What | Host time |
| --- | --- |
| Hit T | About 35,000: 28 s of walking, 5 s of waiting |
| Six spawns | T + 2,000 to T + 10,333. The survivor walks away in front of them. A runner is slower than he is |
| Hit within the cooldown | T + 20,000 to T + 28,000 |
| Hit after the cooldown | T + 30,500 to T + 33,000 |
| Hits on the farther left portals | Up to T + 36,000 |
| Last check | Before T + 40,000, when the first runner can be at the main building |

**`campaign.headless.retaliation`.** T0 is the first destruction.

| What | Host time |
| --- | --- |
| Second destruction T1 | T0 + 10,000 to T0 + 15,000, in the middle of the release at `left.portal.2` |
| Hit on `right.portal.1` | T0 + 20,000 to T0 + 40,000. Its defense is ready later than the waiting retaliation of T1 |
| Free moments of `right.portal.1` | T0 + 60,000 for the defense, T0 + 70,000 for the retaliation |
| Last check | T0 + 130,500, after the last spawn at T0 + 120,000 |

### What only a pure test proves

- A real hit that takes no health: `PortalDefenseTests`. The fixture refuses a damage of 0, so the row shows only that a refused hit changes nothing.
- Two destructions in exactly one moment: `RetaliationTests`. Each request of a driver is a moment of its own.
- The exact edges at 2,000 and 30,000 ms: `PortalDefenseTests`.
