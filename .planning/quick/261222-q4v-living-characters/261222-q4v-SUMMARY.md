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
  - "52 generated clips per character: gaits, turns, skid, jump, landing, exhaustion, fidgets, different blows of each hand, bag, eating, reaching"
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

- A guest that had just joined could miss that the host ended the session and showed a lost connection after 10 seconds. The host also never noticed that its guests had left, and kept its port (U-20). Both are older than this task.
- On a guest the own character vanished at its death (U-12).
- The export check refused the package because it is now 69.3 MiB (U-19).

