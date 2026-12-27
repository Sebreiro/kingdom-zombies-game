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

## U-05: Legs lose their grip after a moment
- **Step:** build
- **Kind:** design
- **Question or problem:** Many bodies ended on their knees with the hips up, because the feet were planted under them
- **Options:** softer joints; weaker joints; limbs that slip; do nothing
- **Chosen:** Arms and legs lose their grip on the ground from 0.4 seconds on, and the hips straighten while the body
  lies on its face. A real leg would tip over to the side, which a view from the side cannot show. Of 150 measured
  falls of each body, no more than 3 of 100 now end with raised hips, and 9 of 100 with a backpack.
- **Follow-up:** none

## U-06: A body that nobody saw falling lies at once
- **Step:** build
- **Kind:** design
- **Question or problem:** What a player sees who joins later or walks to an old corpse
- **Options:** the body falls when it comes into view; it lies there
- **Chosen:** It lies there, in one of twelve poses that its number chooses.
- **Follow-up:** none

## U-07: A field to drop things while dragging
- **Step:** build
- **Kind:** design
- **Question or problem:** Dropping was only in the right-click menu, where it is easy to miss
- **Options:** keep the menu only; drop on every release outside the grids; a field that takes the item
- **Chosen:** A field "Drop on the ground" that is there only during a drag. Specification 13.2 asks for a confirmed
  target and forbids the second option. The menu entry stays.
- **Follow-up:** none

## U-08: The own inventory shows loot in reach
- **Step:** build
- **Kind:** design
- **Question or problem:** The creator wants to pick items up "by opening inventory". The key of the own inventory
  showed only the own things; loot opened with Interact
- **Options:** keep it; show loot in reach in the own inventory too
- **Chosen:** The own inventory shows the third panel when a corpse or a loot pile is in reach. The stash and other
  survivors still open only with Interact.
- **Follow-up:** none

## U-09: Animals keep their way of dying
- **Step:** build
- **Kind:** design
- **Question or problem:** Whether deer and rabbits also fall as ragdolls
- **Options:** ragdolls for them too; keep the drawn motion
- **Chosen:** Keep it. The creator named characters, zombies and NPCs. Animals are pixel pictures without bones, so
  there is nothing that could bend.
- **Follow-up:** none

## U-10: A body sinks when its backpack is taken
- **Step:** code review
- **Kind:** bug
- **Question or problem:** A body that had fallen on its backpack stayed in the air when somebody took the backpack
- **Options:** leave it; let a body fall through its pack from the start; let it fall once more
- **Chosen:** It falls once more from the pose in which it lies, without a push, and so does a body on which somebody
  puts a backpack. This is the one movement after the end of a fall.
- **Follow-up:** none

## U-11: The own inventory offers only loot
- **Step:** code review
- **Kind:** design
- **Question or problem:** Beside the main building the list of the third panel also named the stash and the people
  near it, so a dropped item needed one more choice
- **Options:** name everything in reach; name only corpses and loot piles
- **Chosen:** Only corpses and loot piles. With one of them in reach it opens at once. The panel is decided when the
  window opens; an open window does not change its layout while the player drags. The list comes from the first 32
  places in reach, and a new window begins with them. Corpses are the last in that order, so a dropped item is not
  behind the many dead of an attack.
- **Follow-up:** none

## U-12: The defeat scenario checks where the survivor stands
- **Step:** full test run
- **Kind:** test repair
- **Question or problem:** `campaign.headless.defeat` failed once with "survivor-06 stands after 13 blows". On the busy
  computer the key went up 0.3 seconds late, the survivor stopped 0.04 units behind the attacker, and every blow went
  the other way.
- **Options:** run it again; stop further away; check the place and walk again
- **Chosen:** The script walks again until the survivor stands before the attacker and in its reach, at most six
  times. It never repeats a blow, so a blow that wrongly misses still fails the scenario. A run with a forced overrun
  passed.
- **Follow-up:** none

## U-13: The repair of a fault of `dev` is taken over from pull request 58
- **Step:** full test run
- **Kind:** bug repair
- **Question or problem:** `asset-pipeline.layouts.camp` failed in seven texts of the People page, on `dev` too. The
  night sample of the inspection hub had no clock, so it said "Staying inside: danger nearby" where "Sheltering for the
  night" belongs. The session of pull request 58 found and repaired the same fault.
- **Options:** leave the case red until pull request 58 is merged; write a repair of its own; take over that repair
- **Chosen:** Take it over, with the same lines in the same three files. So this pull request is green on its own, and
  the two do not collide there.
- **Follow-up:** none

## U-14: A verification case may take 150 seconds instead of 90
- **Step:** full test run
- **Kind:** test repair
- **Question or problem:** `R-47.positive` compiles the whole test project twice. On `dev` that takes 86 of the allowed
  90 seconds on an idle computer. With the new code and tests of this task it takes just over 90, so it always failed.
- **Options:** repeat it until it passes; compile less; allow more time
- **Chosen:** 150 seconds, with an outer limit of 152. The project grows, so the old limit would have stopped the next
  task too. The 60 seconds for a single build inside a case are raised in pull request 58, as agreed with its session.
- **Follow-up:** none
