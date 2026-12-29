# Quick task 261228-g7t: decisions made without the creator

Run: the quick task started by hand on 2026-12-28 with the instruction to work autonomously until it is finished.
Rule: docs/workflow/unattended-decisions.md

## U-01: The ground line lies at screen row 624
- **Step:** plan
- **Kind:** design
- **Question or problem:** How far the ground goes down. The creator asked that only the quick slots and the interface fit below it and that the gap disappears
- **Options:** keep row 540; row 624, directly above the action row; a row between them
- **Chosen:** Row 624. The action row begins at row 648 and the map strip lies at rows 700 to 716, so 24 px of earth stay visible above the slots and nothing of the interface lies on the surface.
- **Follow-up:** none

## U-02: Seven kinds of ground with five new step sounds
- **Step:** plan
- **Kind:** design
- **Question or problem:** Which kinds of ground there are and how each sounds
- **Options:** three or four kinds; seven kinds
- **Chosen:** Camp yard, grass, forest floor, gravel, mud, ash and stone. Yard and stone keep the two step sounds the game had; grass, leaves, gravel, mud and ash each get walk, run and backward steps of their own.
- **Follow-up:** the creator listens to the 15 new sounds; an agent cannot hear them

## U-03: Where each kind lies is fixed and follows the map
- **Step:** plan
- **Kind:** design
- **Question or problem:** Whether the stretches are random for each world or the same in every game
- **Options:** from the seed of the world; one fixed list
- **Chosen:** One fixed list in `content/world/ground.json`: yard in the camp, ash and stone around the portals, forest floor at the clearings, mud and gravel between them. The map of version 0.1 is fixed as well, every player of a LAN game hears and sees the same without a new field in the network protocol, and saves stay unchanged.
- **Follow-up:** none

## U-04: The ground is one generated picture, made by a tool in the repository
- **Step:** implementation
- **Kind:** design
- **Question or problem:** How the pictures of the ground are made
- **Options:** drawn by hand in files; a generator that is checked in
- **Chosen:** `tools/ground-art` writes the atlas and the map and can check that both are current. The creator asked that the pictures are made here, and the other art of the game is generated the same way.
- **Follow-up:** none

## U-05: The earth below the surface is part of the same tile
- **Step:** implementation
- **Kind:** design
- **Question or problem:** What replaces the one dark colour below the ground
- **Options:** a second layer of its own; the lower part of each ground tile
- **Chosen:** Each tile has 6 rows above the line and 32 below with roots, stones, layers or bones of its kind, and fades into one deep colour that fills the rest.
- **Follow-up:** none

## U-06: The rally prompt moves to the top of the screen
- **Step:** implementation
- **Kind:** design
- **Question or problem:** The prompt of the rally stood where the ground is now
- **Options:** keep it over the ground; above the action row; at the top under the hint
- **Chosen:** At the top, from row 140 downward, and 4 px below the hint, the transfer notice and the roster when they show. Camp cues are drawn over it, and it hides while a panel, the map or the victory card is open.
- **Follow-up:** none

## U-07: The stored draw samples of the campaign window stay as they are
- **Step:** verification
- **Kind:** scope
- **Question or problem:** `tests/scenarios/campaign-window/draws.json` holds recorded rows of the old prompt, and the repository has no tool that records them again
- **Options:** edit the numbers by hand; leave them
- **Chosen:** Left. The self-tests that read them pass, because they check the reader and not the rows.
- **Follow-up:** record them again when a recorder exists

## U-08: The ground goes on beyond the edges of the map
- **Step:** verification
- **Kind:** bug
- **Question or problem:** A window wider than 16:9 showed bare earth beside the last tile
- **Options:** leave it as before the task; repeat the edge tiles
- **Chosen:** Repeated, commit `0e0f46ab`.
- **Follow-up:** none

## U-09: Background trees are moved down by their two empty rows
- **Step:** verification
- **Kind:** bug
- **Question or problem:** The old white ground line hid a gap of 3 to 4 px under the trees of the backdrop
- **Options:** cut the pictures again; correct the position
- **Chosen:** The position, commit `16c2b6c5`.
- **Follow-up:** none
