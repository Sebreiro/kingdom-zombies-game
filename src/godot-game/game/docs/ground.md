# Ground

The map has seven kinds of ground: the yard of the camp, grass, forest floor, gravel, mud, ash and stone. The [ground art generator](../../tools/ground-art/docs/README.md) draws them into `assets/world/ground.svg` and writes `content/world/ground.json`, which says where each picture is on the sheet, which kind lies where and which step it has. Never edit these two files by hand.

- [GroundLoader](../foundation/ground/GroundLoader.cs) opens the document and [GroundReader](../foundation/ground/GroundReader.cs) checks it. A wrong document stops with an error that starts with `WORLD_GROUND` and names the field.
- [GroundLayout](../foundation/ground/GroundLayout.cs) places the pictures and the ragged borders between two kinds. [GroundMap](../foundation/ground/GroundMap.cs) holds the result and answers which step a place has.
- [GroundView](../foundation/ground/GroundView.cs) draws it once in each new world, into the node `GroundArt` of `FoundationWorld.tscn`. The node `Ground` is the dark earth below the pictures. The light of the day falls on both.

## Steps

A step sounds like the ground under the foot. [SoundTerrain](../foundation/sound/characters/SoundTerrain.cs) decides it: first a structure (boards at a wooden wall, tower or floor, plates at a metal one, the stones of a known portal), then the kind of ground at that place. The surfaces are `ground`, `grass`, `leaves`, `gravel`, `mud`, `ash`, `stone`, `wood` and `metal`; each has a cue `step.<surface>.<walk|run|back>`. Zombies keep their own step.

## Limits

The ground is only a picture and a sound. It changes no rule, no save and no network message.

## Ground line

In a view of 1280 by 720 px the ground line lies at screen row 624 ([WorldCamera](../foundation/hud/WorldCamera.cs), `GroundScreenPixels`). Below it are only the action row and the map strip. Inside the world the line has the y 540 (`GroundWorldPixels`), which is no screen row.

[Godot integration reference](README.md)
