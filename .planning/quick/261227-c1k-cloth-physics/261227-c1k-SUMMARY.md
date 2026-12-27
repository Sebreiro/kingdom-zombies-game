---
phase: quick-261227-c1k
plan: 01
subsystem: presentation-cloth-items
tags: [cloth, cloak, flags, wind, equipment, camp, rig]
status: complete
requires: [quick-261219-m5e, quick-261223-m4l]
provides:
  - "A cloth simulation in C# with wind, tearing, loose scraps and contact with bodies"
  - "Item IT-30, a cloak with an equipment slot of its own, worn above jacket, armor and backpack"
  - "Two flags on the main building that arrows tear and that fray with the building"
  - "A washing line in the camp that whoever passes pushes aside"
metrics:
  completed: 2026-12-27
---

# Quick Task 261227-c1k: cloth physics for a cloak, flags and a washing line Summary

The game has cloth that hangs, waves in the wind and tears. A survivor can wear a cloak above the jacket, two flags wave on the main building, and a washing line stands in the camp. The rules are in specification section 17.11, the choices in the [decisions record](261227-c1k-DECISIONS.md), the parts in the [plan](261227-c1k-PLAN.md).

## What it does

| Part | Behavior |
| --- | --- |
| Cloth | A grid of points with links between them, moved by the method of [Godot-2D-Cloth-and-Verlet-Physics-Simulator](https://github.com/coffe789/Godot-2D-Cloth-and-Verlet-Physics-Simulator) (MIT), written anew in C#. Added here: wind with gusts, tearing, loose scraps, contact with bodies. Cloth outside the view does not move |
| Cloak | Hangs from the shoulders, streams behind a runner, swings on a turn, falls with its wearer. A blow tears a small hole. Over a backpack it is wider and hangs behind the pack |
| Flags | Wave to the left like the painted banners. An arrow that passes tears a hole. They fray while the main building loses health, and are new at dawn |
| Washing line | Four pieces that people and zombies push aside, and that arrows tear |

The cloth is a picture on each computer. It is not in a save or a network message, and it changes no rule. The cloak itself is an item like every other: it is saved, moved, buried and sent to guests, so the network version is 8 (`dev` has 7 since the ragdolls).

## Repaired on the way

- A zombie corpse in a cloak froze the picture of the world, because the reader of the corpse rows refused the letter of the twelfth layer. The reviewer found it before any test did. A test now reads every letter.
- Two rows failed before this task too, which a run on `dev` showed. `campaign.headless.belongings` counted eaten food as a loss of the stash (U-11). `layouts.camp` saw that the night picture of the People page did not know that it was night (U-12).

## Review

An independent reviewer read the branch six times, each time only what was new:

| Review | Result |
| --- | --- |
| First, of the whole branch | 10 findings, the most serious one the frozen picture named above; all repaired |
| Second, of these repairs | 4 findings, all repaired |
| Third, up to `192a85d5` | Clean; three old item counts in texts, corrected since |
| Fourth, up to `ff2fa52b` | 4 minor findings, one of them that the new stash rule would have passed lost money; all repaired |
| Fifth, up to `8d3100a0` | 1 minor finding: the limit of a search was one unit too wide; repaired |
| Sixth, up to `ce3eec46` | Clean |

After `ce3eec46` only two time limits of the code-rule checks (U-14) and these records changed. No reviewer read these two numbers.

These six reviews were before the join with the ragdolls.

## Join with the ragdolls

The creator had pull request #57 merged first, so this branch took in `dev` at `6fda4d97`:

- The cloak falls with the body, settles and then lies still. It looks the same when the player comes back, and it stays on when somebody takes the backpack (U-15).
- A dropped cloak lies on the ground with its own picture.
- The network version is 8.

An independent reviewer read the join (1 fault, 2 risks, 2 wordings; all repaired), then the repairs (1 finding in a test; repaired), then the later repairs of tests (2 small risks in one of them; repaired). The last review, of `97fd404e`, is clean. After it only these records changed.

Only the cases that the join could change ran again: 125 of them.

| Part | Cases | First run | After repairs |
| --- | --- | --- | --- |
| Without a window | 76 | 75 passed (`e4dd43f3`, `75fb02c1`, `562cb1f3`) | 76 |
| Windows: survivors, nights, camp, LAN | 34 | 34 passed (`35293e39`, `96cba1c9`, `724077c9`, `2096a1c4`) | 34 |
| Windows: characters and items in the inspection hub | 15 | 15 passed (`9f879d6d`, `88f835fc`) | 15 |

The one failed case was `campaign.headless.archetypes`. The test was wrong at three points, not the game (U-16, U-17). It failed in `75fb02c1`, `050fe787` and `9e4cbb1a`, and passed three times in a row after the repairs (`69c81a2c`, `3ea90be2`, `562cb1f3`). The runs without a window used `3f02942c`, except `562cb1f3` with `97fd404e`; the window runs used `dc307f5e`. Between them the cloth, the cloak and the LAN text changed in the repairs of the review. So the LAN cases, the packaged game, the corpses and the crowds ran again after them (`050fe787`).

## Checks before the join

The whole selection ran once: 225 cases. After a repair only the failed cases ran again, as the creator asked. The runs without a window used `192a85d5`, the window runs `ce3eec46`. Between them the game code changed only in the inspection hub.

| Part | Cases | First run | After reruns |
| --- | --- | --- | --- |
| Campaign without a window | 18 | 15 passed (`bf77c8e7`) | 18 |
| Everything else without a window | 119 | 115 passed (`4dab103e`) | 119 |
| Windows: survivors, camp, campaign, LAN, basics, inspection hub | 88 | 87 passed | 88 |

| Failed case | Cause | Passed in |
| --- | --- | --- |
| `campaign.headless.nights`, `campaign.headless.retaliation` | Probably load: the PC was at 100 %, and both passed again without a change | `cbe026dc` |
| `campaign.headless.belongings` | Test, also on `dev` (U-11) | `faf7baba` |
| `asset-pipeline.layouts.camp` | Inspection hub, also on `dev` (U-12) | `0e41deb3` |
| `camp.headless.foraging` | Test, by chance (U-13) | `af5f936d` |
| `survivors.packaged` | This task: the test still expected 29 items | `faf7baba` |
| `verification.rules`, 4 of its 365 checks | Tight time limits (U-14) | `dee5bfc1` |
| `camp.lan.buildings` | The PC was at full load: the host computed 3 updates per second instead of 27 | `02cc93d0` |

`asset-pipeline.rendered.hub-navigation` always asks for a look at its pictures. All 15 show the right page.

## Not tested

- Nobody has played with the cloth for a long time. How it looks was judged from pictures and short films of the camp, of a runner, of a turn and of a siege.
- The inspection library still shows its older sample inventory without the cloak (U-09).
