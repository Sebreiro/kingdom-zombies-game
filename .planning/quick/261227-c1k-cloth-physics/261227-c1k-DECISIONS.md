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

## U-10: The network version goes from 6 to 7
- **Step:** implementation
- **Kind:** design
- **Question or problem:** A player with the older game has no twelfth slot and no cloak, so their PC refuses the rows of the host.
- **Options:** keep the version; raise it.
- **Chosen:** Version 7. The LAN list still shows a host of the other version, but the join is refused as incompatible, so nobody enters a run that they cannot read.
- **Follow-up:** the creator had the ragdolls merged first, and they took version 7 on `dev`. The join of both has version 8, so a game with only one of the two is refused.

## U-11: The row `campaign.headless.belongings` counts eaten food as a loss
- **Step:** full test run
- **Kind:** test repair
- **Question or problem:** The row failed three times with `item 56 left the stash to nobody`, two times on this branch and once on `dev` without the cloth. Item 56 is a stack of five meat. The rules of the game end the ID of such a stack in two ways: a person adds the last pieces to a stack that they carry, or eats the last piece. The records show the first way for stack 55. For the last piece of stack 56 they show no owner: `survivor-13` refilled at the stash in a gap of one second between two audit rows and had two pieces after it, not the usual three. So they most probably ate it at once, but no row proves it. No zombie held it.
- **Options:** leave the row red; forgive every missing item; forgive every item that can be stacked; forgive food and arrows only.
- **Chosen:** Food and arrows only, because people of the camp use up nothing else by themselves. Money, wood, metal, tools, clothes, weapons and bags must still be in the stash or with a person. To make up for it the row now reads the items of every zombie in every audit row, not only in its first and last one. Three self-tests hold that. The first version of this repair forgave every stackable item, and the reviewer showed that lost money would have passed.
- **Follow-up:** none.

## U-12: The night picture of the People page did not know that it is night
- **Step:** full test run
- **Kind:** bug repair
- **Question or problem:** `layouts.camp` failed here and on `dev`. The game says "Sheltering for the night" at night and "Staying inside: danger nearby" by day. The inspection hub gave the clock to its building samples only, so the night sample of the People page showed the text of the day. The game itself was right.
- **Options:** change the expected text; give the People samples their clock.
- **Chosen:** Every camp sample gets its clock from its own time of day. A fast unit test holds it, because only the slow row had seen the fault.
- **Follow-up:** none.

## U-13: The row `camp.headless.foraging` allowed the last step of a walk on one side only
- **Step:** full test run
- **Kind:** test repair
- **Question or problem:** The row failed once with `a search 14638 outside the border`. The searcher's spot is 4 to 14 units outside the camp. A case moves the clock of the game in uneven steps, there one of 26 ms and then one of 1000 ms. The game asks in the short step whether the spot is one short step away, and the long step then goes past it. The row allowed 3 units before the spot, but nothing past it, so it failed by chance when the drawn distance was near 14 units.
- **Options:** even steps in the case; the length of a step on both sides; the reach of the search on both sides.
- **Chosen:** 2 units on both sides, because the game counts a search only within that reach of the spot. So the row is stricter than before at the near end. The pure tests of the game compare the drawn distance itself. In a real game a step is one frame, so nobody visibly walks past a spot.
- **Follow-up:** none.

## U-14: More time for the code-rule checks
- **Step:** full test run
- **Kind:** test repair
- **Question or problem:** Four of the 365 checks of `verification.rules` (R-46 and R-47) stopped at the limit of 60 seconds for one build while other tests ran beside them. Alone, one of them needs 76 seconds of the 90 that a whole check may take, and R-47.positive needs 86 seconds on `dev`. So the cloth is not the cause.
- **Options:** leave the limits; raise only the limit of a build; raise both.
- **Chosen:** Both: 120 seconds for one build, 150 seconds for a whole check. With only the first, R-46.negative stopped at 90 seconds beside window tests; with both it passed in 89. The result of a check does not depend on its time.
- **Follow-up:** `dev` has the same change of the 150 seconds since pull request #57.

## U-15: The cloak on a body that falls and lies
- **Step:** join with the ragdolls
- **Kind:** design
- **Question or problem:** Since the ragdolls a body really falls, can lie in any pose, and falls once more when its backpack is taken. The cloak of this branch knew only the drawn animation of a death.
- **Options:** a stiff cloak on the body; cloth that goes on for ever; cloth that settles and then stops.
- **Chosen:** The cloth falls with the body, settles for at most three seconds after the body stopped, and then does not move, so many bodies cost nothing. The world keeps this cloth with the resting pose, so the body looks the same when the player comes back. On a body that lay there before, the cloth lies along it at once. When a backpack is put on or taken off, the cloth gets its new width at once and keeps its place, motion and holes. This holds for the living too; before, the cloth hung anew.
- **Follow-up:** none.

## U-16: The row `campaign.headless.archetypes` lost the shot of a spitter that walked on
- **Step:** join with the ragdolls, test run
- **Kind:** test repair
- **Question or problem:** The row failed once with `spit 197 ended and never flew`. No record showed this spit in the air, because it flew and hit between two records. For such a spit the row looks for a shot that fits in time and distance. It took the place of the spitter anew from every record while the strike lasted. This spit killed its victim, so the spitter walked on for two more seconds, and its distance no longer fitted its own shot. The recording shows that the first place fits: 6.75 units of way, 6.85 units of flight.
- **Options:** a wider tolerance; the place of the first record of the strike.
- **Chosen:** The place of the first record. The tolerance stays, so the row is as strict as before. A fast test has the numbers of the recording and failed before the repair.
- **Follow-up:** none. The fault is older than this task and shows only when a spit both flies unseen and kills.

## U-17: The row `campaign.headless.archetypes` missed an arrow and a last blow
- **Step:** join with the ragdolls, test run
- **Kind:** test repair
- **Question or problem:** The row counts what a wall or a survivor lost beside an acid stain, and compares it with the arrows and blows in the records. It failed twice, each time by chance. First, `right.wall.1 lost 66 health, explained 44`: the game shows the end of an arrow for 1000 ms, and the wait after a shot of the player was one step of 1000 ms, so one arrow was in no record. Then, `survivor-24 lost 100 health, explained 81.1`: a runner struck the survivor dead at 491909 ms and died itself at 492209 ms, between two records that are 404 ms apart, so its last blow was in no record.
- **Options:** accept a loss without a cause; shorter steps; shorter steps and the possible last blow of a zombie that died.
- **Chosen:** The last one. A step takes at most 800 ms, and 300 ms while a stain is there. A zombie that died between two records can have struck once more, if its last strike had ended before its death, and only at what it could reach from its place in one of the two records or from where it fell. Every other loss without a cause still fails the row. The reviewer took 5 health from a survivor at 1706 moments of the recordings, and the row saw it in all but 35. Fast tests have the numbers of the second recording and each limit.
- **Follow-up:** none. The faults are older than this task.
