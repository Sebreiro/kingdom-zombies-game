# Quick task 261227-c1k decisions made without the creator

The creator wrote on 2026-12-27: "Work autonomously till finished". This task follows the rule in
docs/workflow/unattended-decisions.md.

## U-01: The method of the downloaded project is written anew in C#
- **Step:** plan
- **Kind:** design
- **Question or problem:** The downloaded project is GDScript with one scene node per point and per link. Its author names 7 by 7 points as the largest sheet for weak computers. The game is C#, has crowds, and its code rules cover C# only.
- **Options:** put the GDScript nodes into the game; write the method anew in C#.
- **Chosen:** Written anew in C# on plain arrays, with wind, tearing and contact added, which the project does not have. The source file and specification section 17.11 name the project and its MIT license.
- **Follow-up:** none.

## U-02: The cloth is a picture on each computer
- **Step:** plan
- **Kind:** design
- **Question or problem:** In a LAN game each computer could show the same folds and holes, or its own.
- **Options:** send the cloth over the network; simulate it on each computer.
- **Chosen:** Each computer simulates its own cloth. The cloak itself (who has it, who wears it) is game state like every other item. Folds and holes have no effect on the rules, so they are not worth network traffic.
- **Follow-up:** none.

## U-03: The cloak has an equipment slot of its own
- **Step:** plan
- **Kind:** design
- **Question or problem:** The jacket uses the torso clothing slot. A cloak in that slot would replace the jacket instead of being worn above it.
- **Options:** the torso clothing slot; the backpack slot; a new slot.
- **Chosen:** A new slot `cloak`, so a character wears jacket, armor, backpack and cloak together.
- **Follow-up:** none.

## U-04: The creative addition is a laundry line
- **Step:** plan
- **Kind:** design
- **Question or problem:** The creator left one addition to Claude.
- **Options:** a laundry line in the camp; torn banners at the portals; a rope bridge.
- **Chosen:** A laundry line. It shows what flags and a cloak do not: people and zombies push the cloth aside when they pass. It also makes the camp look lived in.
- **Follow-up:** none.

## U-05: Holes in a cloak are only a picture
- **Step:** implementation
- **Kind:** design
- **Question or problem:** A blow tears a hole in the cloak. The item could wear out by it, or stay whole.
- **Options:** a condition for the cloak that falls with every blow; a hole that is only drawn.
- **Chosen:** Only drawn. The specification says that ordinary clothes do not wear out. The cloak is whole again when it is put on anew. Blows stop tearing it when a fifth of it is gone.
- **Follow-up:** none.

## U-06: Flags are new each dawn
- **Step:** implementation
- **Kind:** design
- **Question or problem:** Arrows tear flags, and nobody in the game repairs them.
- **Options:** torn for the rest of the run; new each dawn; an order in the main building.
- **Chosen:** New each dawn. Holes are not saved, so a loaded game would have whole flags in any case.
- **Follow-up:** none.

## U-07: The wind always comes from the right
- **Step:** implementation
- **Kind:** design
- **Question or problem:** The first version turned the wind round every few minutes. The painted white banners of the camp always blow to the left, so the flags blew against them half of the time.
- **Options:** change the painted banners; keep the wind on one side.
- **Chosen:** The wind keeps its side and changes only its strength.
- **Follow-up:** none.

## U-08: Five cloaks lie in the starting stash
- **Step:** implementation
- **Kind:** design
- **Question or problem:** A new item needs a source.
- **Options:** loot; a workshop product; the starting stash.
- **Chosen:** Five in the starting stash, because specification section 17.4 gives at least five of every item there. No zombie carries one, so the loot tables are unchanged.
- **Follow-up:** none.

## U-09: The inspection library keeps its sample screens
- **Step:** implementation
- **Kind:** scope
- **Question or problem:** The sample inventory of the inspection library shows eleven slots and the first 24 items. The five items of quick task 261223-m4l are not in it either.
- **Options:** rebuild the samples; leave them.
- **Chosen:** Left as they are. The rig panel of the library does show the cloak.
- **Follow-up:** none.
