---
phase: quick-261222-q4v
plan: 01
subsystem: characters-sound-menu
tags: [animation, rig, facing, bow, ballistics, sound, music, menu, specification]
status: complete
requires: [quick-261219-m5e, quick-261220-r7k, quick-261221-xc4]
provides:
  - "Survivors face the pointer and walk backward; the host owns the facing"
  - "Held bow draw and falling arrows, with a preview of the player's own shot"
  - "58 generated clips per character: gaits, turns, skid, jump, landing, exhaustion, fidgets, different blows of each hand, bag, eating, reaching"
  - "363 generated character sounds in 82 cues, three pieces of music and two outdoor beds"
  - "In-run menu with four saved volumes; Escape no longer leaves the run"
  - "Specification amendment 17.5"
metrics:
  completed: 2026-12-22
---

# Quick Task 261222-q4v: living characters, falling arrows, sound and an in-run menu Summary

Survivors and zombies now move like bodies with weight, every character action has its own sound, the bow is drawn by holding the button and its arrows fall, and Escape opens a menu with sound settings. All motion, drawings, character sounds and music of this task are computed by the two generators in the repository, without recorded or third-party material. The rules are in amendment 17.5 of the [specification](../../../specs/0.1/initial-spec.md), the steps in the [plan](261222-q4v-PLAN.md) and the choices made without the creator in the [decisions](261222-q4v-DECISIONS.md).

## What was built

| Request | Result |
| --- | --- |
| Walking and running | Own gaits for walk, jog, run and backward walk. The feet follow the real speed, so they do not slide. The normal speed shows a light jog (U-16) |
| Out of stamina | From half the stamina down the body sinks and pants. When it is empty the survivor leans on its thighs until it has some breath back |
| Walking backward | The survivor faces the pointer and moves with the keys, backward at 2 u/s. The host owns the facing, so blows go where the survivor looks |
| Turning | A weight shift on the spot, and a skid when the direction changes at speed |
| Jumps | Crouch, flight, reach for the ground, and a landing that absorbs the fall |
| Own additions | Breathing, looking around and other idle life, guard after a fight, reactions to hits, leaning into acceleration and braking, eating, reaching, falling when they die |
| Opening the inventory | The backpack swings to the front and opens, or the survivor searches the pockets; the window follows after about 0.55 s |
| Right and left strikes | Punch, thrust and swing for each hand with two blows each, and combined blows with two weapons |
| Bow | A full draw takes 0.8 s and gives 30 to 100 % of the arrow speed. Every arrow falls. The path of the own shot shows during the draw, and arrows stay in the ground for a short time |
| Sound | Footsteps by ground and gait, breath, cloth, swings, hits, bow, bag, eating and more, placed where they happen |
| Music | Day, night and danger. The pieces fade into each other: danger comes within 2.5 s and leaves slowly after the fight. The start menu plays the calm night piece |
| Escape | Closes an open panel first, otherwise opens the menu: continue, sound, leave the run. The world keeps running (U-07) |

Other archers aim along an arc that meets their target, so camp defense keeps its strength (U-04). Guests are drawn between two states of the host, about 30 ms behind, so other survivors no longer stutter (U-17).

## Found and fixed on the way

- A guest that had just joined could miss that the host ended the session and showed a lost connection after 10 seconds. The host also did not notice that its guests had left and always waited the whole time. Both are older than this task. The host now waits longer for a slow guest and closes as soon as all guests are gone (U-20).
- On a guest the own character vanished at its death (U-12).
- The export check refused the package because it is now 69.3 MiB (U-19).

## Review

Three fresh agents reviewed `4ddfe37e..0d1b43d2` (rig and drawing; core and network; sound and menu). They found no P0 or P1 finding, and their findings are fixed. A fourth agent reviewed every later change in contiguous steps up to `9a747527`. It found one P2, a host that kept its port after the end of a session (U-20), which is fixed. It calls `9a747527` clean of P0, P1 and P2 findings. One P3 stays open: a newer sound preferences file over 64 KiB, or nested too deeply, is overwritten without a copy.

## Checks

`5f13fb13` is the last commit that changes the game. `9a747527` adds two corrected asset checks and documents.

| Check | Revision | Result |
| --- | --- | --- |
| Hosted "Basic game checks", Windows and Ubuntu | `9a747527` | passed |
| `--pr` | `5f13fb13` | 4/4 |
| `survivors.headless`, `camp.headless`, `camp.headless.lan` | `5f13fb13` | 7/7, 12/12, 3/3 |
| Network cases of `lan-checks` | `5f13fb13` | 5/5 |
| `survivors.packaged` | `5f13fb13` | passed alone |
| `hub.source`, `text.compatibility`, `hub.lifecycle` | `9a747527` | passed |
| Window tests, all 64 | `9a747527` | 63 passed; `hub-navigation` passed its 15 checkpoints and the runner reports NEEDS_REVIEW, because four questions about its pictures are for a person. The creator answered them on 2026-12-22 (see below) |
| Music and sound files against a new generation (`generate.cjs --check`) | `5f13fb13` | 7 files current |
| `--tier 2` in one run | `9a747527` | 83/84; `export.portability` was stopped at its 60 s export limit and passed when repeated alone |

**Picture questions P1 to P4 of `hub-navigation`:** accepted by the creator on 2026-12-22 ("They look right"), on four of its pictures: `source-details`, `category-0`, `category-3` and `death-step`. An agent looked at the others and saw no objection.

Repeated window tests, without a change in between:

- The first run of the nine `gameplay-checks` cases failed before any input was sent, because a File Explorer window kept the focus.
- The first run of `hub-navigation` ended at its limit of 180 s after 12 of 15 checkpoints, with the processor at 99 %. The second took 172 s.

`export.portability`, the one failure of the last `--tier 2` run, stopped while the export ran `dotnet publish`. That step took 10 to 30 s in nine other runs. The logs do not tell whether it was load or a hang.

Checks that this task had made stale, all corrected without weakening them:

- The hub probe allowed 120 frames for a load. The hub reads one file per frame, so the bound now follows the number of declared files (131 today).
- The native text probe counted 4709 data fields; there are 4716 now.
- The field schemas named the hash of an older specification text.

## How to reproduce

The commands are in the "How to reproduce" section of [pull request 36](https://github.com/Sebreiro/kingdom-zombies-game/pull/36). The local reports were deleted after this record was written.

## Known small flaws

Not fixed here, because a change of the game would have made the finished window tests void:

- The first frame of a run or a join shows the placeholder figure, a yellow block, until the rig is drawn. Older than this task: the appearance is created in one frame and drawn in the next.
- "Respawn available shortly" wraps, and its second line is behind the buttons. Not changed by this task.
- Red fruit floats beside and above the trees. Not changed by this task.
- At both edges of the world the rock hides the survivor and the name label. Not changed by this task.
- The "Control transferred" banner covers the second line of the hint, and the Brute's head and raised weapons are cut off in the hub preview. Their origin was not checked.
- In the inspection hub, long clip names of this task run into the "Body" label, and the dash of the title is drawn as "ù". The title is older.
- In `camp.lan.sites` the guest draws workers far behind their state, because that driver moves the host's clock faster than real time. The game never does.

## Not covered

- Nobody has listened to the sounds and the music. They were measured only.
- The older camp, building and interface sounds are unchanged, and a blow on a wall has no sound of its own.
- `--full`, `--phase-end`, Linux beyond the hosted checks, and a network of several computers were not run.
- Four players at once were not tested; that belongs to Phase 11.
