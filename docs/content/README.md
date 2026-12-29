# KingdomZombies resource inspection

Use the Windows inspection package to browse the production resource library. The package opens in the Inspection hub. Start with Items or choose Characters, Buildings/world, UI, Data/text or Audio. Register lists the 180 required asset entries. The startup selection shows the retained `common.bow` resource. Choose `IT-07` in Items for the completed Bow preview. [Windows inspection and launch guide](windows-inspection.md)

The summary shows the selected ID, name and status. Use **Show details** for provenance and editing data. For an unavailable resource, preserve the exact ID, path, field and reason with **Copy details**. Open another entry to continue inspecting, then use **Recheck resources** after restoring the required bytes.

## Content reference

| View | Content |
| --- | --- |
| DT-18 | Designer field reference and configurable defaults |
| DT-19 | Source, version, provenance and delivery bindings |
| DT-20–DT-23 | Animation and fitting, world assembly, native layouts and sound event libraries |
| DT-26 | Saved fixture and scenario catalog |
| DT-27 | Windows package and source guides |
| TXT-01 and TXT-02 | English messages and an expanded-text inspection fixture |

Five generators make a part of this library from code: the [character rigs and item icons](../../src/godot-game/tools/character-rig/docs/README.md), the [character and camp sounds](../../src/godot-game/tools/character-audio/docs/README.md), the [interface sheet](../../src/godot-game/tools/interface-art/docs/README.md), the [camp buildings](../../src/godot-game/tools/building-art/docs/README.md) and the [ground](../../src/godot-game/tools/ground-art/docs/README.md). The packs `camp-buildings` and `items-25-30` and the document `content/world/ground.json` came after the register and add no entry to its 180 rows.

The production references explain how to edit definitions and trace them to the source assets. The published game assets are the source of truth; the original authoring bundles remain only in Git history. [Production contracts](production.md) · [Designer fields](fields.md) · [Asset and resource plan](../../specs/0.1/assets-and-resources.md)
