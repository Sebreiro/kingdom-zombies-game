# Quick task 261227-r4g: decisions made without the creator

Run: the quick task started by hand on 2026-12-27 with the instruction to work autonomously. Rule:
docs/workflow/unattended-decisions.md

## U-01: Own solver instead of the physics of the engine
- **Step:** plan
- **Kind:** design
- **Question or problem:** Who computes the falls: Godot's rigid bodies or a small solver of the game
- **Options:** `RigidBody2D` with pin joints; a solver in plain C#
- **Chosen:** A solver in plain C#. It follows the game clock, so it stops with a pause; it can be tested without the
  engine; it computes the resting place of a body that was dead before the player came in one call; and it has no part
  that can wake up again after it has stopped.
- **Follow-up:** none

## U-02: Bodies and items meet only the ground
- **Step:** plan
- **Kind:** design
- **Question or problem:** Whether bodies and items also push each other while they fall
- **Options:** collisions with everything; collisions with the ground only
- **Chosen:** The ground only. An item that comes to rest on a body would hang in the air when that body disappears,
  and heaps of bodies are where such physics trembles. The creator asked for neither.
- **Follow-up:** none

## U-03: What falls out of dying hands still belongs to the body
- **Step:** plan
- **Kind:** design
- **Question or problem:** Whether the weapon of a dead character becomes a loot pile of its own
- **Options:** a pile of its own; a part of the loot of the corpse that only lies beside it
- **Chosen:** It stays part of the loot of the corpse. Specification 5.4 says that a corpse keeps exactly what the
  person had, and the player finds everything in one window.
- **Follow-up:** none

## U-04: Everybody sees what lies in a pile
- **Step:** plan
- **Kind:** design
- **Question or problem:** The public world told only where a pile is, so nobody could see what was dropped
- **Options:** one picture for every pile; the kinds of the items in the public world
- **Chosen:** The kinds of the items, without their condition, number or contents. An item that lies on the ground is
  visible to everybody who stands there. The network protocol gets a new version.
- **Follow-up:** none
