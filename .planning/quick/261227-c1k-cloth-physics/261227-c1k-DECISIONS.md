# Quick task 261227-c1k decisions made without the creator

The creator wrote on 2026-12-27: "Work autonomously till finished". This task follows the rule in
docs/workflow/unattended-decisions.md.

## U-01: The method of the downloaded project is written anew in C#
- **Step:** plan
- **Kind:** design
- **Question or problem:** The downloaded project is GDScript with one scene node per point and per link. Its author names 7 by 7 points as the largest sheet for weak computers. The game is C#, has crowds, and its code rules cover C# only.
- **Options:** put the GDScript nodes into the game; write the method anew in C#.
- **Chosen:** Written anew in C# on plain arrays, with wind, tearing and contact added, which the project does not have. The source file and the asset credits name the project and its MIT license.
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
