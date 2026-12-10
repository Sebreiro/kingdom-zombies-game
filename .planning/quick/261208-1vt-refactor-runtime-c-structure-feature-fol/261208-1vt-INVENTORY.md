# Quick Task 261208-1vt: Runtime C# inventory for the structure refactor

**Researched:** 2026-12-08, at `13a969f0` (branch `feature/261208-1vt-code-structure-refactor`)
**Scope:** `src/godot-game/core`, `src/godot-game/game`, `src/godot-game/multiplayer-abstractions` (bin, obj, .godot skipped)
**Companion:** analyzer tooling, `.editorconfig`, CA rules, NDepend definitions, Godot partial requirement and verification commands are in the other researcher's file. This file covers measurements, pins and the plan cut.
**Confidence:** HIGH for counts (Roslyn semantic model, see Method); MEDIUM for split estimates and plan sizing; reflection lists in minified native cases are regex-based (MEDIUM).

## Method

- A scratch Roslyn tool (Microsoft.CodeAnalysis.CSharp 5.0.0) built three compilations: core and multiplayer-abstractions with no errors, game against GodotSharp 4.7.2 plus the two projects (3 errors, all from Godot-generated `SignalName.Pulse` in `LifecycleFixture`). A fourth compilation held the verification project with its 47 linked files and a Core reference; xunit and Shouldly were left out, so only KingdomZombies symbols were resolved there. [VERIFIED: tool run this session]
- It reproduces the review's baseline exactly: 186 files, 66033 lines, 41 files over 500 lines, 155 top-level and 381 nested types, 256 nested types used in runtime files outside their container. [VERIFIED: tool run]
- **Counting rules (from CONTEXT):**
  - Type lines run from the first line of the declaration span (attributes included, documentation comment excluded) to the closing brace. Nested types count toward their container. Partial parts are summed.
  - Methods are `MethodDeclaration` plus `ConstructorDeclaration` declared directly in the type. Operators, conversions and finalizers are counted apart: there are none in a type near the limit.
  - Fields are instance fields (readonly or not) plus mutable static fields. Constants, `static readonly` fields and field-like events are excluded.
- **NDepend difference:** NDepend's own description of ND1001 says constructors are not counted ([NDepend rules explorer](https://www.ndepend.com/default-rules/NDepend-Rules-Explorer.html?ruleid=ND1002); [CITED], query text not seen). That moves only two types from "breaks" to "at the limit": `RunWorld` and `IdentityKit` (20 methods + 1 constructor each). For fields, counting mutable fields only would drop 6 types (`FoundationActorArt`, `FoundationCampCueState.Art`, `FoundationRoot`, `BuildingPreview`, `CrowdPreview`, `DataTextPreview`); they break under CONTEXT's definition, which counts readonly instance fields. The planner records the final definition. The numbers below use CONTEXT's definition.

## 1. Violation inventory

### Totals per rule

| Rule | Types breaking it | Top-level | Nested | Notes |
| --- | --- | --- | --- | --- |
| Lines > 500 (type) | 43 | 41 | 2 (`FoundationCampCueState.Art` 1177, `IdentityKit.ResourceView` 925) | |
| Lines > 500 (file) | 41 files | — | — | No file over 500 lines holds only types under 500 lines (none found). |
| Methods > 20 (methods + constructors) | 47 | 43 | 4 (`RunCampDuty.Hunt.Trip` 23, `RunCampDuty.Roles` 21, `Art` 55, `ResourceView` 40) | 45 (41 top-level) if constructors are excluded |
| Fields > 15 | 16 | 14 | 2 (`Art` 29, `ResourceView` 32) | |
| Any of lines, methods or fields | 51 | 47 | 4 | The 47 top-level types hold 48600 of the 64055 type lines (76%). |
| `partial` on a non-Godot type | 13 | 13 | 0 | 12 multi-part types over 41 part files, plus `FoundationInventoryInteraction`, which has a single part and needs only the keyword removed |
| Non-private nested type | 319 | — | 319 | In 50 containers. 62 nested types are already private. |
| Top-level types with any violation (self, size of a nested type, or a non-private nested type) | 72 of 155 | | | |

All 319 non-private nested types must become top-level types. Only 256 are named in runtime files outside their container. 29 more are named only by tests. The remaining 34 are named nowhere outside, but every one of them is the type of a non-private member of a type that stays visible (for example `RunCampTerritory.PortalData` through `RunCampTerritory.Data.Portals`). Making them `private` therefore gives CS0050–CS0053 unless those members become private too. [VERIFIED: semantic exposure scan]

### Violating top-level types

Columns:
- *Parts* is the number of files the type is declared in.
- *Linked* says whether the parts are compiled into the verification project through `Compile Include`.
- *Breaks*: L is lines, M methods, F fields, P partial, N a non-private nested type.

| Type | Folder | Parts | File lines | Type lines | Methods | Fields | Nested | Non-private nested | Godot | Partial | Linked | Breaks | Nested types breaking L/M/F |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Core.ContentPack | core | 1 | 3454 | 3438 | 119 | 0 | 0 | 0 | n | n | n | LM | |
| Core.RunCampDuty | core | 6 | 2217 | 2176 | 0 | 0 | 11 | 8 | n | y | n | LPN | Hunt.Trip (303 L, 23 M, private); Roles (415 L, 21 M) |
| Foundation.FoundationInventoryWorkspace | game/foundation | 4 | 2180 | 2138 | 118 | 47 | 2 | 0 | n | y | n | LMFP | |
| Inspection.WorldPreview | game/inspection | 1 | 2122 | 2106 | 100 | 37 | 2 | 1 | n | n | n | LMFN | |
| Inspection.CharacterPreview | game/inspection | 1 | 2058 | 2043 | 82 | 33 | 0 | 0 | n | n | n | LMF | |
| Foundation.FoundationCoordinator | game/foundation | 5 | 1939 | 1893 | 97 | 44 | 0 | 0 | n | y | y (5/5) | LMFP | |
| Foundation.FoundationCampCueState | game/foundation | 1 | 1860 | 1843 | 34 | 6 | 17 | 12 | n | n | y | LMN | Art (1177 L, 55 M, 29 F) |
| Foundation.FoundationCampWindow | game/foundation | 4 | 1881 | 1813 | 82 | 31 | 7 | 0 | n | y | n | LMFP | |
| Core.RunCampDefinitions | core | 4 | 1770 | 1714 | 55 | 0 | 35 | 33 | n | y | n | LMPN | |
| Inspection.IdentityKit | game/inspection | 1 | 1343 | 1329 | 21 | 7 | 1 | 1 | n | n | n | LMN | ResourceView (925 L, 40 M, 32 F) |
| Inspection.InventoryLayouts | game/inspection | 1 | 1278 | 1264 | 52 | 12 | 0 | 0 | n | n | n | LM | |
| Core.FoundationSession (public) | core | 1 | 1265 | 1252 | 61 | 10 | 1 | 1 | n | n | n | LMN | |
| Inspection.BuildingPreview | game/inspection | 1 | 1260 | 1246 | 59 | 28 | 0 | 0 | n | n | n | LMF | |
| Foundation.FoundationCampAudio | game/foundation | 2 | 1218 | 1186 | 36 | 13 | 12 | 11 | n | y | 1/2 | LMPN | |
| Core.RunSnapshotCodec | core | 1 | 1172 | 1159 | 81 | 0 | 0 | 0 | n | n | n | LM | |
| Inspection.CampLayouts | game/inspection | 1 | 1135 | 1120 | 53 | 10 | 0 | 0 | n | n | n | LM | |
| Core.RunProjections | core | 3 | 1123 | 1093 | 55 | 0 | 13 (private) | 0 | n | y | n | LMP | |
| Core.RunCampResources | core | 3 | 1033 | 1004 | 32 | 0 | 12 | 10 | n | y | n | LMPN | |
| Inspection.AudioPreview | game/inspection | 1 | 1003 | 988 | 54 | 29 | 0 | 0 | n | n | n | LMF | |
| Core.RunCampActions | core | 4 | 1016 | 983 | 43 | 0 | 6 | 1 | n | y | n | LMPN | |
| Foundation.FoundationCampSites | game/foundation | 1 | 999 | 980 | 52 | 5 | 7 | 5 | n | n | y | LMN | |
| Foundation.FoundationCampRoster | game/foundation | 1 | 993 | 976 | 39 | 3 | 13 | 9 | n | n | y | LMN | |
| Inspection.SessionLayouts | game/inspection | 1 | 897 | 884 | 48 | 7 | 0 | 0 | n | n | n | LM | |
| Inspection.DataTextPreview | game/inspection | 1 | 826 | 810 | 43 | 24 | 0 | 0 | n | n | n | LMF | |
| Core.RunCampSites | core | 1 | 799 | 790 | 37 | 0 | 12 | 12 | n | n | n | LMN | |
| Inspection.CrowdPreview | game/inspection | 1 | 806 | 790 | 34 | 18 | 0 | 0 | n | n | n | LMF | |
| Core.RunDefinitions | core | 1 | 784 | 772 | 41 | 0 | 7 | 7 | n | n | n | LMN | |
| Foundation.FoundationInventoryInteraction | game/foundation | 1 | 776 | 765 | 41 | 3 | 10 | 10 | n | y | y | LMPN | |
| Core.RunItemActions | core | 1 | 702 | 694 | 26 | 2 | 17 | 15 | n | n | n | LMN | |
| Foundation.FoundationCampInteraction | game/foundation | 1 | 692 | 677 | 32 | 5 | 11 | 11 | n | n | y | LMN | |
| Foundation.FoundationProtocol | game/foundation | 1 | 682 | 670 | 40 | 0 | 0 | 0 | n | n | y | LM | |
| Inspection.InspectionRoot (public, scene script) | game/inspection | 1 | 723 | 669 | 18 | 27 | 1 (private) | 0 | y | y | n | LF | |
| Core.CharacterPresentation (public) | core | 1 | 632 | 622 | 29 | 29 | 0 | 0 | n | n | n | LMF | |
| Foundation.FoundationRoot (public, scene script) | game/foundation | 1 | 609 | 597 | 19 | 22 | 0 | 0 | y | y | n | LF | |
| Foundation.FoundationCampQuote | game/foundation | 1 | 594 | 576 | 31 | 1 | 5 | 5 | n | n | y | LMN | |
| Core.RunCampPeople | core | 1 | 579 | 571 | 21 | 0 | 12 | 12 | n | n | n | LMN | |
| Core.RunCampGuards | core | 1 | 583 | 570 | 24 | 0 | 8 | 8 | n | n | n | LMN | |
| Foundation.FoundationCampCopy | game/foundation | 2 | 574 | 554 | 26 | 1 | 2 | 1 | n | y | 1/2 | LMPN | |
| Core.RunCampPolicy | core | 1 | 535 | 524 | 21 | 0 | 3 | 2 | n | n | n | LMN | |
| Foundation.FoundationHud | game/foundation | 2 | 527 | 509 | 23 | 28 | 2 | 0 | n | y | n | LMFP | |
| Foundation.FoundationMenu | game/foundation | 1 | 516 | 504 | 34 | 14 | 0 | 0 | n | n | n | LM | |
| Core.RunStash | core | 1 | 445 | 437 | 23 | 0 | 1 | 1 | n | n | n | MN | |
| Core.RunCombatFixture | core | 2 | 465 | 428 | 22 | 0 | 0 | 0 | n | y | n | MP | |
| Core.RunCampTerritory | core | 1 | 420 | 411 | 22 | 0 | 7 | 7 | n | n | n | MN | |
| Core.RunCampEquipment | core | 1 | 409 | 396 | 22 | 0 | 1 | 1 | n | n | n | MN | |
| Core.RunWorld | core | 1 | 376 | 366 | 21 | 0 | 8 | 8 | n | n | n | MN | (20 methods + 1 constructor) |
| Foundation.FoundationActorArt | game/foundation | 1 | 283 | 270 | 12 | 22 | 0 | 0 | n | n | n | F | |

The other 25 top-level types break only the nested-visibility rule (N). The number after each name is its count of non-private nested types:

- Core: `RunSnapshotDocument` 39, `RunSuccession` 11, `RunInventory` 11, `RunCamp` 9, `RunLocomotion` 7, `RunCombat` 6, `RunProjectiles` 5, `RunDeathAndLoot` 5, `RunCampClock` 4, `RunFood` 4, `RunCombatDefinitions` 3, `RunPopulation` 2, `RunVitals` 2, `RunDamage` 2, `RunExternalAccess` 2, `RunCombatRefill` 1, `RunCampLoot` 1, `RunCampSafety` 1, `RunItemTransfer` 1.
- Foundation: `FoundationEquipmentProjection` 4, `FoundationHudState` 2, `FoundationInput` 2, `FoundationSpectator` 1, `FoundationPresentation` 1, `FoundationActorNode` 1.

[VERIFIED: tool run]

### What the work creates (estimate)

| Item | Count | Basis |
| --- | --- | --- |
| Nested types promoted to top-level files | 319 (9210 lines) | All non-private nested types (see above). 10 of them are nested two deep: `RunCampDuty.Build.PaidWork`, `RunCampDuty.Roles.Post`, and 8 records inside `FoundationCampCueState.Art`. |
| Types still over a size limit after their nested types leave | 50 | `RunCampDuty` dissolves into its six classes; `Roles` and `Hunt.Trip` still need splits. |
| New types from splits | about 108 | For each type: max(lines ÷ 400, methods ÷ 18, fields ÷ 13), at least 2, applied to the residual after promotion |
| Part files that disappear | 42 (41 files of the 12 multi-part types; `FoundationInventoryInteraction` is one file) | They become files of real types |
| Runtime files after the task | about 600 (186 + 319 + about 108, minus the part files replaced one for one) | |

Residual size after promotion, largest first, in lines and methods:

| Type | Lines | Methods |
| --- | --- | --- |
| ContentPack | 3438 | 119 |
| FoundationInventoryWorkspace | 2138 | 118 |
| WorldPreview | 2101 | 100 |
| CharacterPreview | 2043 | 82 |
| FoundationCoordinator | 1893 | 97 |
| FoundationCampWindow | 1813 | 82 |
| InventoryLayouts | 1264 | 52 |
| BuildingPreview | 1246 | 59 |
| FoundationSession | 1223 | 61 |
| RunSnapshotCodec | 1159 | 81 |
| CampLayouts | 1120 | 53 |
| RunCampDefinitions | 1112 | 55 |
| RunProjections | 1093 | 55 |
| Art | 1052 | 55 |

## 2. Nested types

### By container (non-private nested types only)

| Container | Non-private nested | Named in runtime files outside | Named only by tests | Named nowhere outside (exposed through signatures) | Runtime files naming them | Test files naming them | Most used (runtime files) |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Core.RunSnapshotDocument | 39 | 39 | 0 | 0 | 3 | 0 | AttackReceiptData (2), CampReceiptData (2) |
| Core.RunCampDefinitions | 33 | 26 | 1 | 6 | 18 | 8 | Role (5), SiteMap (4), StructureTier (3) |
| Core.RunItemActions | 15 | 14 | 0 | 1 | 8 | 31 | Controller (6), Status (3) |
| Core.RunCampPeople | 12 | 7 | 1 | 4 | 15 | 21 | ActivityKind (10), State (10), Activity (9) |
| Core.RunCampSites | 12 | 11 | 0 | 1 | 11 | 15 | SiteKind (7), State (5), OrderKind (4) |
| Foundation.FoundationCampCueState | 12 | 11 | 1 | 0 | 5 | 2 | Art (5) |
| Core.RunInventory | 11 | 11 | 0 | 0 | 27 | 43 | Item (22), Equipment (12), ContainerCell (10) |
| Core.RunSuccession | 11 | 9 | 0 | 2 | 4 | 11 | Status (3), State (2), View (2) |
| Foundation.FoundationCampAudio | 11 | 1 | 10 | 0 | 2 | 3 | Requests (2) |
| Foundation.FoundationCampInteraction | 11 | 10 | 1 | 0 | 8 | 4 | Outcome (4), Tab (4), Terms (4) |
| Core.RunCampResources | 10 | 4 | 1 | 5 | 4 | 4 | Animal (2), State (2) |
| Foundation.FoundationInventoryInteraction | 10 | 8 | 1 | 1 | 17 | 7 | Rect (15), Item (5) |
| Core.RunCamp | 9 | 7 | 1 | 1 | 25 | 28 | Bundle (17), Interval (16), Status (10) |
| Foundation.FoundationCampRoster | 9 | 6 | 2 | 1 | 1 | 3 | |
| Core.RunCampDuty | 8 | 6 | 1 | 1 | 4 | 1 | Build (3), Roles (2) |
| Core.RunCampGuards | 8 | 2 | 3 | 3 | 1 | 2 | |
| Core.RunWorld | 8 | 8 | 0 | 0 | 27 | 33 | Access (14), Anchor (11), Point (11) |
| Core.RunCampTerritory | 7 | 3 | 0 | 4 | 4 | 1 | |
| Core.RunDefinitions | 7 | 7 | 0 | 0 | 16 | 31 | Item (16), Size (7) |
| Core.RunLocomotion | 7 | 6 | 1 | 0 | 9 | 12 | Block (4) |
| Core.RunCombat | 6 | 6 | 0 | 0 | 13 | 17 | Aim (11) |
| Core.RunDeathAndLoot | 5 | 5 | 0 | 0 | 8 | 5 | |
| Core.RunProjectiles | 5 | 4 | 0 | 1 | 7 | 10 | |
| Foundation.FoundationCampQuote | 5 | 4 | 0 | 1 | 1 | 1 | |
| Foundation.FoundationCampSites | 5 | 3 | 1 | 1 | 3 | 1 | View (3) |
| Core.RunCampClock | 4 | 4 | 0 | 0 | 5 | 5 | |
| Core.RunFood | 4 | 4 | 0 | 0 | 5 | 4 | |
| Foundation.FoundationEquipmentProjection | 4 | 4 | 0 | 0 | 5 | 1 | Frame (4), Subject (4) |
| Core.RunCombatDefinitions | 3 | 3 | 0 | 0 | 9 | 0 | Attack (6) |
| Core.RunCampPolicy, RunDamage, RunExternalAccess, RunVitals | 2 each | 2, 2, 2, 1 | 0, 0, 0, 1 | 0 | 6, 6, 3, 1 | 6, 6, 9, 1 | |
| Core.RunPopulation | 2 | 2 | 0 | 0 | 41 | 31 | Survivor (40), Lease (7) |
| Foundation.FoundationHudState, FoundationInput | 2 each | 2, 2 | 0 | 0 | 2, 5 | 1, 3 | WorkspaceCommand (5), IWorkspace (4) |
| Core.FoundationSession | 1 | 1 | 0 | 0 | 33 | 34 | RunPublication (33) |
| Core.RunCampActions, RunCampEquipment, RunCombatRefill | 1 each | 0 | 1 each | 0 | 0 | 10, 1, 2 | |
| Core.RunCampLoot | 1 | 0 | 0 | 1 | 0 | 0 | |
| Core.RunCampSafety, RunItemTransfer, RunStash | 1 each | 1 each | 0 | 0 | 1, 3, 2 | 1 each | |
| Foundation.FoundationActorNode, FoundationCampCopy, FoundationPresentation, FoundationSpectator | 1 each | 1 each | 0 | 0 | 1, 5, 1, 1 | 1, 3, 1, 1 | Argument (5) |
| Inspection.IdentityKit (ResourceView), WorldPreview (ItemScenes) | 1 each | 1 each | 0 | 0 | 1 each | 0 | InspectionRoot uses both |

Total: 319 non-private nested types. 256 are named in runtime files outside their container, 29 only by tests, and 34 nowhere outside but exposed through member signatures.

**How the outside uses reach them.** Runtime mechanisms:

| Mechanism | Uses |
| --- | --- |
| Container-qualified name (`RunPopulation.Survivor`) | about 3100 |
| `using` alias | 34 directives (FoundationCampWindow.\*, FoundationCampSites, FoundationSitePanel, FoundationCampCues, FoundationCampWorld, FoundationCampCueState, FoundationCampInteraction, FoundationCampQuote, FoundationCampRoster, FoundationHud.Live, FoundationInventoryWorkspace.\*, RunWorldGeometry) |
| `using static` | 6 directives: `RunSnapshotDocument` in RunSnapshotCodec and FoundationSession; `RunDefinitions` in the 4 RunCampDefinitions parts |

In the verification project there are about 3165 nested-type references in 62 test files, plus 29 aliases (Phase06/Phase07 test files: `Model`, `Rect`, `Art`, `Cue`, `CueKind`, `Audio`, `Sites`, `Argument`, `Quote`, `Roster`, `Command`, `Align`, `State`, `Inventory`). [VERIFIED: tool run]

The aliases whose names stay valid after promotion are those pointing at a top-level type (`Model => FoundationInventoryInteraction` or `FoundationCampInteraction`, `Sites`, `Quote`, `Roster`, `Interaction`, `Audio`). The aliases pointing at nested types (`Rect`, `Art`, `Site`, `Cue`, `CueKind`, `Argument`, `Point`, `Blocker`, `Hud`, `Command`, `Align`) must be retargeted or removed. `Hud` in `FoundationHud.Live.cs` must be renamed in any case once the namespace `KingdomZombies.Foundation.Hud` exists.

### Name collisions a promotion causes

**The same target namespace** (with the report's trees: camp, combat, inventory and so on). There are 12 groups, and at least 22 renames are required:

| Target namespace | Simple name | Types |
| --- | --- | --- |
| Core.Camp | Data | RunCamp, RunCampClock, RunCampGuards, RunCampPeople, RunCampResources, RunCampSites, RunCampTerritory (7) |
| Core.Camp | State | RunCampClock, RunCampGuards, RunCampPeople, RunCampResources, RunCampSites, RunCampTerritory (6) |
| Core.Camp | Row | RunCampPeople, RunCampSites |
| Core.Combat | State | RunCombat, RunDeathAndLoot |
| Core.Combat | Frame | RunDeathAndLoot, RunProjectiles |
| Core.Inventory | Request, Status | RunFood, RunItemActions |
| Foundation.Camp | Cue | FoundationCampAudio, FoundationCampCueState |
| Foundation.Camp | Route | FoundationCampAudio, FoundationCampInteraction |
| Foundation.Camp | Site | FoundationCampCueState, FoundationCampSites |
| Foundation.Camp | Header | FoundationCampInteraction, FoundationCampRoster |
| Foundation.Camp | View | FoundationCampQuote, FoundationCampRoster, FoundationCampSites |

**The same project, different namespaces.** These give CS0104 in any file that imports both namespaces (for example RunSnapshotCodec, FoundationSession or RunProjections, which read everything).

- Core:
  - `Candidate` (RunCamp, RunCombat)
  - `Change` (RunCampEquipment, RunItemTransfer)
  - `Clearing`, `Plant`, `Portal`, `Side` (RunCampDefinitions vs RunCampTerritory, RunCampResources, RunCampSites)
  - `Equipment` (RunCampDefinitions, RunInventory)
  - `IntentData` (RunCampPeople, RunSnapshotDocument)
  - `Item` (RunDefinitions, RunInventory)
  - `Outcome` (RunCampPolicy, RunCombat, RunItemActions, RunSuccession)
  - `Request` (RunFood, RunItemActions, RunSuccession)
  - `Result` (RunCombatRefill, RunFood)
  - `Settings` (RunLocomotion, RunVitals)
  - `State` (9 containers)
  - `Status` (RunCamp, RunCombat, RunFood, RunItemActions, RunSuccession)
  - `Target` (RunDeathAndLoot, RunExternalAccess)
  - `View` (RunItemActions, RunSuccession)
- Game:
  - `Item` (FoundationHudState, FoundationInventoryInteraction)
  - `Cue`, `Header`, `Route`, `Site`, `View` (above)

**Engine and BCL names.** A promoted type would shadow or clash with these in files that have `using Godot;`:

- `FoundationCampCueState.Art.Node` and `Art.Tree` (Godot `Node`, `Tree`)
- `FoundationCampInteraction.Signal` (Godot `Signal`)
- `FoundationInventoryInteraction.Window` (Godot `Window`)
- `RunLocomotion.Input` (Godot `Input`). It is in core, which has no Godot reference, so it is safe there but confusing.

`FoundationCampAudio.Progress` meets `System.Progress<T>`, which has a different arity, so there is no clash.

No promoted name equals a proposed namespace segment (Camp, Combat, Content, Inventory, Population, Projections, Session, Snapshot, World, Automation, Hud, Menu, Network, Character, Definitions, Duty), and none equals an existing top-level type name. [VERIFIED: tool run against GodotSharp.xml and ref-pack XML type lists]

**Recommendation.** Give every promoted type a project-unique name that carries its feature, for example `CampPeopleState`, `ClockData` or `DeathFrame`. Count of generic names among the 319:

| Name | Types |
| --- | --- |
| State | 9 |
| Data | 7 |
| View | 5 |
| Status | 5 |
| Outcome | 5 |
| Item | 4 |
| Frame | 4 |
| Site, Row, Request | 3 each |
| 21 others | 2 each |

Renaming only on collision leaves the cross-namespace ambiguities, which surface file by file as a split adds `using` lines. Folder size is a second reason: Core.Camp would hold 82 types and Foundation.Camp 64 (both including promotions), so the camp folders need per-feature subfolders (people, sites, resources, guards, territory, clock, actions, definitions, duty) no matter how the types are named.

### Record ToString and simple names

Every promoted record keeps its generated `ToString`, which prints the type's **simple** name. A namespace move does not change it, but a rename does. No runtime path writes a record's `ToString` into a save, a wire message or a compared report (see section 5), but keep renames off records until the tests pass after each batch.

## 3. Partial types

| Partial type | Base | Godot | Parts | Summed lines | Parts linked into tests | Disposition |
| --- | --- | --- | --- | --- | --- | --- |
| Core.RunCampActions | object | n | 4 (`.Build`, `.Clear`, `.Economy`, main) | 983 | — | separate real types |
| Core.RunCampDefinitions | object | n | 4 (`.Jobs`, `.Structures`, `.World`, main) | 1714 | — | separate real types |
| Core.RunCampDuty | object | n | 6 (`.Build`, `.Gather`, `.Haul`, `.Hunt`, `.Roles`, `.Upkeep`) | 2176 | — | dissolves into 6 types |
| Core.RunCampResources | object | n | 3 (`.Plants`, `.Wildlife`, main) | 1004 | — | separate real types |
| Core.RunCombatFixture | object | n | 2 (`.Camp`, main) | 428 | — | separate real types (22 methods) |
| Core.RunProjections | object | n | 3 (`.Camp`, `.Hud`, main) | 1093 | — | separate real types |
| Foundation.FoundationCampAudio | object | n | 2 (`.Player`, main) | 1186 | main only | `.Player` uses the engine and is **not** linked into the tests. The split keeps the engine part as its own unlinked type. |
| Foundation.FoundationCampCopy | object | n | 2 (`.Load`, main) | 554 | main only | the same: `.Load` touches the engine (1 presenter entry) and is unlinked |
| Foundation.FoundationCampWindow | object | n | 4 (`.Food`, `.Main`, `.People`, main) | 1813 | — | separate real types |
| Foundation.FoundationCoordinator | object | n | 5 (`.Admission`, `.GuestPublication`, `.Lifetime`, `.RunWire`, main) | 1893 | all 5 | separate real types, each one linked |
| Foundation.FoundationHud | object | n | 2 (`.Live`, main) | 509 | — | separate real types |
| Foundation.FoundationInventoryInteraction | object | n | 1 | 765 | yes | remove `partial`; the type is split anyway |
| Foundation.FoundationInventoryWorkspace | object | n | 4 (`.External`, `.Input`, `.Layout`, main) | 2138 | — | separate real types |
| Foundation.FoundationRoot | Godot.Control | y | 1 | 597 | — | keeps `partial` and its path; shrinks |
| Inspection.InspectionRoot | Godot.Node2D | y | 1 | 669 | — | keeps `partial` and its path; shrinks |
| Proofs.LifecycleFixture | Godot.Node | y | 1 | 129 | — | unchanged |
| Proofs.Phase1 | Godot.Node | y | 1 | 52 | — | unchanged |
| Proofs.ProofResource | Godot.Resource | y | 1 | 27 | — | unchanged (it is attached through a `.tres`) |

No runtime file uses `[GeneratedRegex]`, `[JsonSerializable]`, `[LibraryImport]` or `[LoggerMessage]`, so no non-Godot type needs `partial` for a source generator. [VERIFIED: grep of the runtime folders]

The linked/unlinked boundary is a design fact the splits must keep. The verification project compiles 41 `game/foundation` files and 6 `multiplayer-abstractions` files without Godot [VERIFIED: KingdomZombies.Phase1.Tests.csproj lines 10-55]. Every type split from a linked file must:
- stay engine-free;
- get its new file added to both the `Compile Include` list and `FoundationLinkedSources.Paths`;
- reference only linked files, core or multiplayer-abstractions.

## 4. Pins outside the runtime code

### Pin table

How each pin fails when it goes stale:
- *Loud*: a build or a test in the proof set fails.
- *Latent*: only a tool outside the CONTEXT proof set fails when it runs (asset pipeline, rendered checks).
- *Silent*: nothing fails.

| Pin (file) | Pins by | Count | Consumed by | When stale |
| --- | --- | --- | --- | --- |
| `tests/verification/EngineAccessPolicy.cs` — `_production`, `_adapters`, `_inspection` folder rules | path built from folder + nearest type name + `.cs`, namespace text, not-nested, member name (inspection: name and parameter types) | 15 types, 109 members (8 production: FoundationRoot 17, FoundationView 2, FoundationHud 1, EnetConnectionService 6, FoundationAutomation 1, FoundationNativeRegression 2, FoundationDrawObserver 8, FoundationMenu 20; 4 adapters: Phase1 4, LifecycleFixture 8, ProofResource 2, ProofSequence 6; 3 inspection: InspectionRoot 18, InspectionInput 2, InspectionShell 12) | `EngineBoundaryTests` (`Repository().ShouldBeEmpty()`) | Loud: `ENGINE_ACCESS <path>(line,col)` for every engine call in a moved member |
| the same file — `_presenters` | `path\|FullTypeName\|Name(ParamTypes)` | 476 entries, 35 files (9 part files), 30 types (1 nested: `IdentityKit.ResourceView`, 25) | the same | Loud for a removed member. A stale extra entry is silent: nothing checks that an entry still exists. |
| `tests/verification/ContentNativePermissionTests.cs` theory `Check_PresenterNative_RequiresExactGuardedMember` | the same tuple format | 252 `InlineData` rows (all inspection presenters) | the theory itself | Loud (`Single` fails or the file is missing) |
| `tests/verification/FoundationLinkedSources.cs` and `Compile Include` in `KingdomZombies.Phase1.Tests.csproj` | full path, and `../../` relative path with `Link` | 47 + 47 | `SuppressionTests.CheckLinkedOwnership` (the lists must be equal), `ExemptionValidator.RequireOwners`, `BuildFixture` copies | Loud |
| `docs/code/visibility-exemptions.json` + `ArchitecturePolicy.Visibility` expected array (lines 22-47) | `path\|FullTypeName` | 19 + 19 (must be equal; count fixed at 19) | `ArchitectureRuleTests` | Loud (`R-34: invalid or expanded exact visibility registry`) |
| `game/KingdomZombies.csproj` line 15 `Compile Remove` | relative path | 2 (`foundation/FoundationAutomation.cs`, `foundation/FoundationNativeRegression.cs`) | MSBuild Release/ExportRelease | **Silent**: the files return to release builds |
| `tools/verification/required-cases.json` ac-08 `repositoryStages` | path + sha256 + owners, stage ids | 189 + 186 + 186 path strings | `ac08-bindings.cjs --check`, ExemptionTests repository stage | Loud; rebuilt by `ac08-bindings.cjs --write` (last in the chain; needs a clean tree) |
| `docs/code/engine-generated-spans.json` `currentProducerReplay` | historical game inputs by logical path (57), every changed or added game source as base64 | 98 inputs, 71 snapshots | `current-replay.cjs --check`, `EngineGeneratedTests` | Loud. **Moving or deleting any of the 57 historical game files breaks `current-replay.cjs` ("historical input missing", lines 56-60)**. The C# side requires the replay to list every historical input first (`ReplaySnapshotPaths`, EngineGeneratedTests.cs 259-273) and compiles every input's `.cs` (`ReplaySources` 366-371), so a deleted file's snapshot would compile beside its replacement. |
| `tools/code-rules/EngineGeneratedSyntax.cs` `_spans` + `engine-generated-spans.json` `local` rows | generated-file suffix + whole-text sha256 + line/column/length | about 440 rows: InspectionRoot 221, LifecycleFixture 116, ProofResource 53, FoundationRoot 50 | the analyzer's `IsPermitted` in the game build; `EngineGeneratedTests` | Loud. Any change to the members of `FoundationRoot` or `InspectionRoot` changes the Godot-generated `ScriptMethods`, `ScriptProperties` and `ScriptSerialization` text, so all rows for that type stop matching. |
| `game/GeneratedCallSiteAdapters.cs` + `docs/code/generated-callsite-adaptations.json` | `~M:` doc IDs of generated members of FoundationRoot (8), InspectionRoot (8), Proofs (12) | 28 | build and `GeneratedCallSiteAdapterTests` | Loud only if a generated member disappears. The names (`GetGodotMethodList` and so on) are generator-fixed. |
| `tools/asset-pipeline/content.cjs` line 347, `game/content/packs/ui-identity.json` `bindingSources`, `game/content/pack-index.json` | byte count + sha256 of `FoundationRoot.cs`, `InspectionInput.cs`, `FoundationInput.cs` (logical path `src/godot-game/foundation/...`) | 3 files | `asset-bindings.cjs --check` (`SUPPORT_SOURCE_IDENTITY`) | Loud in the binding chain. Any byte change to these three files requires the "FoundationRoot identity closure" of 07-30. |
| `tools/asset-pipeline/required-cases.json` `moduleSha256` | sha256 of each asset case module | per module | `asset-bindings.cjs` | Loud if a case module is edited |
| Asset-pipeline native cases (`tools/asset-pipeline/cases/*.cjs`, minified C# run in Godot) | full type name via `game.GetType("KingdomZombies...")` and member names through reflection (NonPublic) | 13 types: InspectionRoot, AudioPreview, BuildingPreview, CampLayouts, CharacterPreview, CorpsePreview, CrowdPreview, DataTextPreview, IdentityKit, InventoryLayouts, SessionLayouts, WorldPreview, Proofs.MainThreadGateway. Members, for example: world.cjs `Open Attach Epoch Restore EventCount TransientCount Advance Trigger Contact Reset Time Close`; animation.cjs `Open Attach Detach Tick _presentation TryContact Frame`; ui-session.cjs `_generation Open Project Close Read Bind Endpoint RequestConfirmation`; text-data.cjs `IsPlaying _audio Close Parse Documentation` | asset pipeline runs | **Latent**: not in the game-tests catalog, so not in `--pr` or the CONTEXT proof set |
| `game/content/packs/*.json` + `world/*-assemblies.json` `presenter` | full type name | `KingdomZombies.Inspection.BuildingPreview` (guards.json, defense-assemblies, main-assemblies), `CampLayouts` (ui-camp, ui-map-warnings), `InventoryLayouts` (ui-inventory, ui-legacy-stash), `SessionLayouts` (ui-session) | `cases/main-buildings.cjs` line 114 compares `presenter.type` and `method==='Attach'`; also documentation | Content data must not change (CONTEXT), so **these four types keep their full names** |
| Reflection in the verification tests | `assembly.GetType("KingdomZombies.Inspection.X")` + `GetMethod(name, NonPublic\|Static)` | WorldInspectorTests (WorldPreview: InspectorAccepts, InspectorReadComplete, InspectorReadLength, InspectorResourcePath, NextInspectorEpoch); AudioPresentationTests (AudioPreview: IsMuted, NextEpoch, ResolveSource, VariantIndex); CampLayoutTests (Capacity, PortalVisible, RallyReason, Read, SaleMoney, SpectatorReason, WarningText); InventoryLayoutTests (Footprint, ResolveQuick, SavedLayout, SlotIds, TargetIds); SessionLayoutTests (Bind, Departure, Validate); BuildingPresentationTests (FunctionalTier, FunctionalCapacity, FunctionalGuards, ReadDefinition); CharacterFitTests (FitItem, ReadDefinition); HubResourceRetentionTests (HubResources.Keep); ContentNativePermissionTests (BuildingPreview.DefenseWorkPrice); ContentInspectorTests (`KingdomZombies.Core.ContentPack`); Phase06PublicationTests (`typeof(FoundationCoordinator).GetField("_session")`); Phase06InventoryInteractionTests (`ItemPress.Branch`, `ItemPress.Split`) | tests | Loud (`throwOnError: true`, `!`) |
| `HubResourceRetentionTests.Load_EveryHubLoadSite...` (lines 59-66) | `Directory.GetFiles("game/inspection", "*.cs")`, **top directory only**; asserts 25 load sites and site names such as `"WorldPreview.ProjectInspectorItem ..."`, `"WorldPreview.Attach ..."` | 1 test | tests | Loud (the count drops when files move into subfolders; the names change when members move) |
| `Phase06InventoryInteractionTests` lines 250-251 and 383 | `GetFiles("game/foundation", "FoundationInventoryWorkspace*.cs")`, top only; reads `FoundationInventoryWorkspace.Input.cs` | 2 | tests | Loud |
| `FoundationServiceSubstitutionProof.CoreHashes` (lines 179-186) | `GetFiles("core", "*.cs")`, top only | 1 | tests (a before/after no-mutation check) | **Silent weakening**: files in core subfolders drop out of the check |
| `tests/scenarios/phase06-drivers.test.cjs`, `phase07-drivers.test.cjs` (Node, source-text regex) | `path.join(__dirname,'../../game/foundation')` + file names: FoundationInventoryWorkspace{,.External,.Layout}.cs, FoundationCampLayout.cs, FoundationCampWindow.cs, FoundationSpectatorPanel.cs, FoundationDrawObserver.cs, FoundationSpectator.cs, inspection/IdentityKit.cs, CharacterPreview.cs, SessionLayouts.cs; asserts text such as `private void Flow(float left, float top, float height, Control[] controls)` | about 16 | `node --test` | Loud when run |
| `tools/game-tests/catalog.cjs` lines 15-27, `catalog.json`, `catalog.test.cjs` | full path impact inputs (CharacterPresentation.cs, CharacterPreview.cs, InspectionRoot.cs, AppearanceState.cs, CorpsePreview.cs, CrowdPreview.cs, WorldPreview.cs, RunCombat.cs, RunCamp.cs, FoundationRoot.cs, SessionLayouts.cs) | about 16 | catalog selection, catalog self-tests | Loud in `catalog.test.cjs`; impact selection goes quietly wrong otherwise |
| Phase-1 proof tests: SnapshotTests (14 `location:` labels + reads), RandomContractTests (path-keyed `ReplayRandom.cs`), RestoreAtomicityTests, StateInputTests, ArchitectureRuleTests, RegisterValidator line 172 / RuleDefinitions 50-51 (`core/SnapshotCodec.cs`), `docs/code/register.json` (10), `rule-matrix.md` (6 links), `review.md` (4 links) | path | about 60 | tests + documentation link checks | Loud (reads, rule identity, links); the `location:` labels are only text |
| Path-moved negative engine tests | `tree.WithFilePath("…/Adjacent.cs")` must lose permission | FoundationPermissionTests 2, FoundationLanPermissionTests 1, ContentInspectorTests 2+, ContentNativePermissionTests 1, EngineBoundaryTests 2 | tests | Must be rewritten if permission becomes path-free (see the proposal) |
| `.tscn` / `.tres` script paths, `project.godot` | `res://` path | 6 files: Foundation.tscn, Inspection.tscn, Phase1.tscn, ValidFixture.tscn, InvalidFixture.tscn, ProofResource.tres | Godot | Untouched while the 5 Godot scripts keep their paths |
| `docs/workflow/engine-defects.md` | links to WorldPreview.cs, InspectionRoot.cs, HubResources.cs | 3 | documentation link check | Loud |

In all, 27 verification C# files and 12 tool files contain a full runtime path; the table above adds the relative and per-name forms. 94 verification files name a runtime type, and 62 name a nested type. [VERIFIED: tool run; file reads cited inline]

### EngineAccessPolicy, precisely

Source: `src/godot-game/tests/verification/EngineAccessPolicy.cs` (1181 lines), read this session.

1. **What is checked** (`CheckTree`, lines 35-71). The engine symbols are every invocation, object creation, method reference, property, field and event reference whose symbol's assembly is `"GodotSharp"` or `"GodotSharpEditor"`. A method-group reference (`IMethodReferenceOperation`) to an engine method is always an error.
2. **Folder rules** (`Allowed`, lines 1092-1120). Let `type` be the nearest `TypeDeclarationSyntax` identifier and `name` the enclosing method or constructor name.
   - production: `path == "src/godot-game/game/foundation/" + type + ".cs"`, first namespace `== "KingdomZombies.Foundation"`, exactly one type ancestor, and `_production[type]` contains `name`;
   - inspection: `path == "src/godot-game/game/inspection/" + type + ".cs"`, namespace `"KingdomZombies.Inspection"`, one type ancestor, and `_inspection[type]` contains `name(param types, MinimallyQualifiedFormat)`;
   - adapters: `path == "src/godot-game/game/proofs/" + type + ".cs"`, namespace `"KingdomZombies.Proofs"`, one type ancestor, and `_adapters[type]` contains `name`.
3. **Second list** (`Presenter`, lines 1135-1148). It allows a method when `path + "|" + host.ContainingType.ToDisplayString() + "|" + name(param types)` is in `_presenters`. Here a nested type, a part file and any namespace are allowed. The OR sits inside the `inspection` operand, so a presenter match counts as `inspection == true`.
4. **Common conditions**, all required:
   - not inside a lambda or a local function, and the method is not `async`;
   - the method body has an `ExpressionStatement` before the node that calls `RequireThread` on `KingdomZombies.Proofs.MainThreadGateway`;
   - for inspection rules and presenters, that guard must be the **first statement**;
   - the receiver is one of: static `ProofSequence.Gateway` (no setter), an instance readonly field named exactly `_gateway`, or a parameter named exactly `gateway` that is never assigned (`CapturedGuard`, lines 1150-1179).
   - Property accessors and field initializers are never allowed, because only `BaseMethodDeclarationSyntax` hosts count.
5. **Second copies.**
   - `ProductionTuples` and `InspectionTuples` expose the dictionaries.
   - `ContentInspectorTests` filters `InspectionTuples` by path prefix (lines 90, 112).
   - `ContentNativePermissionTests` repeats the 252 inspection presenter tuples as `InlineData` and checks each by `ContainingType.ToDisplayString() + "|" + signature` (lines 1384-1396).
6. Guard usage in game code today: `_gateway.RequireThread()` 664, `gateway.RequireThread()` 27, `Gateway.RequireThread()` 21. 34 types declare `MainThreadGateway _gateway`.

### Proposal: make the pins independent of file paths (least churn)

| Pin | Proposal | Churn |
| --- | --- | --- |
| EngineAccessPolicy (all four lists) | One permission set keyed `FullTypeName\|Signature`. The signature is the same `Name(MinimallyQualified param types)` already used by `_inspection` and `_presenters`, with constructors keyed by the simple type name. `Allowed` resolves `model.GetDeclaredSymbol(method).ContainingType.ToDisplayString()` and drops the `path ==`, namespace-text and one-ancestor tests. The type identity replaces them: two declarations of the same full name do not compile. Keep every guard, lambda, async and method-group rule unchanged. Keep the data in the C# file (as today) or move it to `docs/code/engine-access.json`. A JSON manifest is easier for the split executors to edit, but adds a reader. **Recommended: keep it in C#, one `HashSet<string>`, about 585 entries.** Add a check that every entry resolves to a declared method in the game compilation, so stale entries become loud. | Edit about 585 strings once (mechanical: remove the path prefix and expand the 15 folder-rule types to signatures). Rewrite the "wrong path loses permission" negative tests as "same body in another type or member loses permission" (FoundationPermissionTests, FoundationLanPermissionTests, ContentInspectorTests, ContentNativePermissionTests, EngineBoundaryTests: about 8 assertions). Change `ProductionTuples` and `InspectionTuples` to the new key; ContentInspectorTests filters by type, not path. |
| ContentNativePermissionTests theory | Key the 252 rows `FullTypeName\|Signature`, and find the source file by locating the method's declaring syntax in the actual game compilation (`ConsumerCompilation`), not by `File.ReadAllText(fields[0])`. Or drive it with `[MemberData]` from the policy filtered to `KingdomZombies.Inspection*`. Keeping an independent copy matches the project's "independent permission controls" style; then only the key format changes. | 252 rows edited once; splits later edit the type part only |
| FoundationLinkedSources + `Compile Include` | Paths are inherent here. Keep both lists, but let a plan move or split a linked file with a single scripted edit of both: the order-insensitive equality is already checked loudly. Option: put the engine-free foundation files in dedicated folders and use `Compile Include="../../game/foundation/<folder>/**/*.cs"` globs, with `FoundationLinkedSources` derived the same way. That only fits once the folders exist, and the linked set crosses features (camp, session, network, menu). | low |
| visibility-exemptions.json + ArchitecturePolicy expected list | Key by full type name. The path only repeats MA0048's file-name rule. Moving a public type then changes only its namespace in 2 places. Splitting FoundationSession or CharacterPresentation must not add public types: R-34's registry is "exact" (fixed at 19). | low |
| `Compile Remove` (release exclusions) | Either keep `FoundationAutomation.cs` and `FoundationNativeRegression.cs` where they are, or add a verification check that every `Compile Remove` and `Compile Include` literal in the game csproj matches an existing file (turns the silent failure loud). Both files are also `_production` folder-rule types. | low |
| current producer replay (`current-replay.cjs` + EngineGeneratedTests) | Teach both sides that a historical input may be **absent** in the current tree. Record it in `currentProducerReplay` (for example `removedInputs: [path…]`), exclude it from `ReplaySources` and `MatchesRoot`, and keep `REPLAY_HISTORICAL_INPUTS` ordering for the inputs still present. Moved files then appear as removed plus added. Do not edit historical cohorts (07-08 notes they stay byte-identical). **Without this, plan 4 (game folder move) and every game split fails `current-replay` and its tests.** | medium: 1 tool + about 3 C# methods + their negative tests |
| Folder scans in tests | `HubResourceRetentionTests`, `FoundationServiceSubstitutionProof.CoreHashes` and `Phase06InventoryInteractionTests` use `SearchOption.AllDirectories`, or select files by the declared type (parse every game file and pick the type). Re-express HubResourceRetention's site names as `Type.Member` of the types after the split. | low |
| Node source-text tests (phase06/07 drivers) | Locate the file declaring a named type (walk `game/` recursively and match `class <Name>\b`) instead of fixed file names. When a split moves a method such as `Flow`, the test follows the type that now declares it. | low to medium |
| Asset-pipeline native cases + content `presenter` names | No change. **Keep the 13 reflected inspection and proof types at their full names and paths, and keep the reflected members on them** (facade members may delegate). Editing a case module forces an `asset-bindings` rebind and is only checked latently. | none if respected |
| SnapshotCodec/ExampleState family (phase-1 proofs) | Leave the phase-1 proof and example files in the `core` root: ExampleState, ExampleStateStore, ReplayRandom, ProofKind, ProofValue, StableIdentity, IElapsedInput, IRandomInput, SnapshotCodec, SnapshotJson, SnapshotDto, SnapshotWriter, FoundationHeldIntent. The report's `core/snapshot` should hold only RunSnapshot\* and FoundationSnapshot. This avoids about 60 rule, register and test pins. | none |
| ac-08, asset, replay hashes | Regenerate with their tools in the binding chain (below). No design change. | per chain run |

## 5. Runtime name dependencies

| Dependency | Where | Changed by a namespace move? | Changed by a split or rename? | Keep unchanged by |
| --- | --- | --- | --- | --- |
| `GetType().FullName` written to node meta `inspection_runtime` | `game/inspection/InspectionRoot.cs:69-71`; read by `tools/asset-pipeline/check.cjs:369`, `native-observer.cjs:114`, `export.cjs:312` (they expect `KingdomZombies.Inspection.InspectionRoot`) | yes, if InspectionRoot moves | no | keep InspectionRoot at `inspection/InspectionRoot.cs`, namespace `KingdomZombies.Inspection` (CONTEXT already requires it) |
| `AssemblyLoadContext...GetType().FullName` | `FoundationDiagnostics.cs:195` | no (a BCL type) | no | — |
| `typeof(RunDefinitions).Assembly.GetManifestResourceStream` | `core/RunDefinitions.cs:232` | no (logical names are fixed in the csproj `LogicalName`) | no, if the call stays in a core type | — |
| System.Text.Json (`Serialize`, `SerializeToElement`, `SerializeToUtf8Bytes`) | 44 call sites in core and game (RunProjections 30, FoundationCoordinator.RunWire 5, FoundationInventoryInteraction 8, inspection previews …) | no: no `[JsonDerivedType]`, `[JsonPolymorphic]` or `$type`; output depends on property names and declared shapes only | **yes, if a serialized object's shape changes** (for example an anonymous or record projection loses or renames a property, or `this` is serialized) | splits must not change serialized property names, order or nesting. RunProjections, FoundationCoordinator.RunWire, FoundationProtocol and RunSnapshotCodec are the wire and save surfaces. The tests compare JSON property names. |
| `nameof(...)` | 40 uses, all of parameters or properties (`Money`, `Food`, `Teammates`, `Left`, `RightAttack` …) | no | yes, if a property is renamed | do not rename those properties |
| Reflection by full type name | verification tests + asset native cases (section 4) | yes | yes | facade-in-place for the 13 inspection and proof types, `ContentPack`, and `FoundationCoordinator._session` / `FoundationInventoryInteraction.ItemPress` members, or update the test strings |
| `[Export]`, `[Signal]` | `LifecycleFixture.cs:87-91,132`, `ProofResource.cs:28-30` | — | — | untouched (under the limits) |
| Godot generated code identity | generated file names `KingdomZombies.<ns>.<Type>_Script*.generated.cs` for the 5 Godot types | yes, if a Godot type's namespace changes | yes, if its members change | keep namespaces; regenerate the span rows when FoundationRoot or InspectionRoot shrink |
| `[GlobalClass]`, `ClassName`, autoloads | none | — | — | — |
| Record `ToString` (simple type name) | no runtime output found that writes it | no | yes, on rename | rename only when the tests stay green |
| Embedded content and `res://` paths | content JSON, `.tscn` | no | no | — |

Conclusion: a namespace move changes observable behaviour only for InspectionRoot's meta string (excluded by CONTEXT) and for reflection pins (tests and tools). A split changes behaviour only if it alters a serialized shape. [VERIFIED: grep of runtime code; InspectionRoot.cs read]

## 6. Engine access per split type

Measured "engine-touching members" means methods and properties whose bodies reference a GodotSharp member. There are 558 in the game.

| Type | Engine-touching members | Current permission | What a split must update |
| --- | --- | --- | --- |
| FoundationInventoryWorkspace | 45 (4 files) | 56 presenter entries (cs 8, Input 19, Layout 15+2, External 12) | Each new type needs its own `readonly MainThreadGateway _gateway` (or a `gateway` parameter), and every engine method keeps the guard as its **first** statement. Re-key the entries to the new type names. Phase06 drivers read `Flow(...)` from the Workspace files. |
| FoundationCampWindow | 34 | 34 presenters (cs 8, Food 8, Main 6, People 12) | the same; the aliases `Model`, `Rect`, `Sites`, `Roster`, `Quote` in its parts |
| WorldPreview | 42 | 42 presenters + 42 theory rows | Keep `WorldPreview` (same full name and path) as the facade. It keeps static `Open(Node2D, gateway, Func<string,byte[]?>)` and `OpenInspector`, the reflected statics (`InspectorAccepts`, `InspectorReadComplete`, `InspectorReadLength`, `InspectorResourcePath`, `NextInspectorEpoch`), and the native-case members (`Attach Epoch Restore EventCount TransientCount Advance Trigger Contact Reset Time Close`). HubResourceRetention's site names `WorldPreview.ProjectInspectorItem` and `WorldPreview.Attach` change if those methods move. |
| CharacterPreview | 44 | 44 presenters + 44 theory rows | Facade keeps `Open`, `Attach`, `Detach`, `Tick`, `Frame`, `TryContact`, `TryRelease`, `Snapshot`, `Changed`, `FitItem`, `ReadDefinition` and the field `_presentation` (reflected by animation.cjs and bow-work.cjs). The Node driver test reads `inspection/CharacterPreview.cs`. |
| IdentityKit (+ ResourceView) | 7 + 25 | 7 + 25 presenters (ResourceView is nested: `KingdomZombies.Inspection.IdentityKit.ResourceView`) | Promoting ResourceView changes 25 full names. ui-kit.cjs reflects IdentityKit. |
| BuildingPreview, CampLayouts, InventoryLayouts, SessionLayouts, AudioPreview, DataTextPreview, CrowdPreview | 31, 20, 17, 23, 15, 11, 9 | the same number of presenters + theory rows | Full names fixed by content packs and native cases. The reflected statics listed in section 4 stay on the facade. |
| FoundationRoot (scene script) | 14 | `_production["FoundationRoot"]`, 17 names | Moved engine methods go to new plain types as permission entries with the guard first. **Regenerate the 50 generated-span rows** (`EngineGeneratedSyntax._spans` + `engine-generated-spans.json` `local`) and run the FoundationRoot identity closure (content.cjs, ui-identity.json, pack-index, delivery, text-data `--author-documentation`). |
| InspectionRoot (scene script) | 14 | `_inspection["InspectionRoot"]`, 18 signatures | The same, with **221 generated-span rows**. Keep `_selected`, `_category`, `Selection()` and `Recheck()` (reflected by animation.cjs), `GetType().FullName`, and the `HubResources` and `ResourceView` use. HubResourceRetentionTests parses `InspectionRoot.cs`. |
| LifecycleFixture, Phase1 | 8, 2 | `_adapters` | not split (129 and 52 lines) |
| FoundationHud (+ `.Live`) | 1 + 18 | `_production` 1 + 18 presenters | split; FoundationHud.Live's alias `Hud` |
| FoundationMenu | 20 | `_production`, 20 names | split into types under 20 methods; all 20 names become type-keyed entries |
| FoundationCampAudio.Player | 8 | 11 presenters | becomes its own unlinked type |
| FoundationCampCopy.Load | 1 | 1 presenter | becomes its own unlinked type |
| FoundationActorArt | 4 | 4 presenters | field split only (22 fields) |
| FoundationCoordinator, FoundationCampCueState, FoundationProtocol, FoundationCampInteraction, Quote, Roster, Sites, FoundationInventoryInteraction | 0 | linked, engine-free | They must stay engine-free and stay linked. |

## 7. Work breakdown

Ordering follows the report, refined by the pins above. Each plan runs in a fresh executor.

**Per-plan gate:** strict build + verification tests. Record the baseline of binding-dependent failures (EngineGeneratedTests replay, ExemptionTests ac-08 stage, asset-binding tests) in plan 1 and require "no new failures" until the binding plan.

**Shared tooling for every split plan:** a scratch Roslyn codemod (not committed) that does three things:
- extracts a nested type to its own file with namespace and usings;
- rewrites `Container.Nested` references in runtime and tests;
- retargets aliases and `using static`.

For 319 promotions over about 150 runtime and 62 test files, this saves most of the hand edits.

| # | Plan | Lines moved / touched | Key pins and risks |
| --- | --- | --- | --- |
| 1 | **Path-free engine access.** One `FullTypeName\|Signature` permission set; ContentNativePermissionTests rows re-keyed; negative "wrong path" tests rewritten; stale-entry check. Record the baseline test failures. | test code only (about 1500 lines in 6 files) | EngineAccessPolicy and its 6 test files |
| 2 | **Other path pins.** Replay `removedInputs` (current-replay.cjs + EngineGeneratedTests); visibility registry keyed by type; `Compile` literal existence check (or keep the 2 automation files in place); recursive and type-based folder scans (HubResourceRetention, CoreHashes, Phase06 workspace); Node driver tests locate the file by type; catalog impact paths reviewed. | tools + tests | current-replay design (medium risk) |
| 3 | **Core folders and namespaces** (`git mv` only, no body changes). core/camp (+ definitions, duty), combat, content, inventory, population, projections, session, snapshot (RunSnapshot\*, FoundationSnapshot), world. The phase-1 proof files and the files pinned by full path stay in the root. Add usings in core and in about 86 test files. | 80 files; 63 core files need new usings | visibility rows for moved public core types; ac-08 drift (expected) |
| 4 | **Game folders and namespaces.** foundation/{automation, camp, hud, inventory, menu, network, session, world}; inspection stays flat for now (presenters pinned); proofs unchanged. Update the linked `Compile Include` + FoundationLinkedSources, `Compile Remove`, and the `Hud` alias. Keep FoundationRoot.cs, FoundationInput.cs, InspectionInput.cs, InspectionRoot.cs and the 13 reflected inspection and proof types in place. | 99 files, about 52 need usings | relies on plan 2's replay support; engine permissions are already path-free |
| 5 | **Game `.editorconfig` + IDE0130** (other researcher's content) + fix what the build reports in game. Optionally add the new size/partial/nested analyzer at severity `none`, so later plans can measure with it. | unknown; game project's first exposure to root rules | `game/.editorconfig` is a replay recipe path (`_producerRecipePaths`) and a catalog hash |
| 6 | **RunCampDuty** → BuildDuty, GatherDuty, HaulDuty, HuntDuty, RoleDuty, UpkeepDuty in core/camp/duty; split Roles (21 methods) and Hunt.Trip (23); promote PaidWork and Post. The path-finder plan. | 2176 | callers: RunCampPolicy (6), RunCampTerritory, RunProjections.Camp; 6 test files |
| 7 | **RunCampDefinitions + RunDefinitions + shared JSON field reader.** Holder + 3 readers; 33 + 7 records promoted; `using static RunDefinitions` removed. Put one `JsonFields` reader in core for the five `Text`/`RequireText` copies (game types can use it later). | 1714 + 772 | 18 + 16 runtime files, 8 + 38 test files |
| 8 | **ContentPack** (public; keep `core/ContentPack.cs`, `KingdomZombies.Core.ContentPack` as the facade with `Load`, `Search`, `Paths`, `ResourcePath`, `Mappings`; checks in core/content: PngCheck, WaveCheck, FontCheck, NativeSceneCheck, ContentCensus, ContentCategoryRules) | 3438 | visibility row; ContentInspectorTests reflection; asset tools hash `core/ContentPack.cs` (latent) |
| 9 | **FoundationCoordinator** (linked; 44 fields; tests reflect `_session`) → coordinator + HostAdmission, GuestReplica, ConnectionLifetime, RunActionRouter, RunViewPublisher | 1893 | 18 test files (214 refs) call 18 methods; all new files must be linked; wire JSON shape unchanged |
| 10 | **FoundationCampCueState + Art** (linked) → CampCues, CampReadback, CampCueStyle, CampArt, CampArtReader + 10 Art records + 12 cue records | 1843 | aliases in FoundationCampCues and FoundationCampWorld, and 5 aliases in Phase07WorldCueTests; Godot name clashes `Node`, `Tree` |
| 11 | **Core camp A:** RunCampActions (partial ×4), RunCampResources (partial ×3), RunCampSites, RunCampPeople, RunCampPolicy | about 3870 | 17 + 22 + 28 test files; camp subfolders; `State`/`Data` renames |
| 12 | **Core camp B:** RunCamp, RunCampGuards, RunCampTerritory, RunCampEquipment, RunCampClock, RunCampLoot, RunCampSafety (+ promotions) | about 2600 | RunCamp nested types in 25 runtime and 28 test files |
| 13 | **Snapshot + projections:** RunSnapshotDocument (39 promotions, `using static` removed), RunSnapshotCodec (81 methods), RunProjections (partial ×3, 55 methods; JSON shape!) | 2627 | save format and projection JSON must be byte-identical |
| 14 | **FoundationSession (public) + population:** RunPopulation, RunSuccession, RunVitals. FoundationSession keeps the game-facing public surface (the game calls about 11 of its methods) under 20 methods; core-internal work moves to internal types; tests (67 files, 28 methods) retarget. | about 2100 | visibility registry must stay at 19 public types; heaviest test churn |
| 15 | **Core inventory:** RunItemActions, RunInventory (46 test files), RunStash, RunItemTransfer, RunExternalAccess, RunFood | about 1850 + promotions | `Item`/`Status`/`Request` renames |
| 16 | **Core combat + world:** RunWorld, RunCombat, RunCombatFixture (partial), RunDeathAndLoot, RunProjectiles, RunLocomotion, RunDamage, RunCombatDefinitions, RunCombatRefill, CharacterPresentation (public, 29 fields) | about 3300 | CharacterPresentation path in catalog.cjs and asset cases; RunWorld 45 test files |
| 17 | **FoundationCampWindow** (partial ×4; 34 presenter entries) → CampWindow shell + Food, Main and People tabs + SitePanel pieces | 1813 | Node driver test reads FoundationCampWindow.cs |
| 18 | **Camp model A** (linked): FoundationCampInteraction (30 externally used methods), FoundationCampQuote, FoundationCampRoster | 2229 | 630 test references; `Header`/`View`/`Route`/`Signal` renames |
| 19 | **Camp model B:** FoundationCampSites (linked), FoundationCampCopy (partial; `.Load` unlinked), FoundationCampAudio (partial; `.Player` unlinked; 10 test-only nested types) | 2720 | keep the linked/unlinked boundary |
| 20 | **Game inventory:** FoundationInventoryWorkspace (partial ×4, 56 presenters), FoundationInventoryInteraction (linked, single-part partial, 31 external methods), FoundationEquipmentProjection | about 3200 | Phase06 tests (`ItemPress.Branch`/`Split`, Workspace file scan), Node `Flow` test |
| 21 | **HUD, menu, network, world:** FoundationProtocol (linked), FoundationHud (partial; `Hud` alias), FoundationMenu (20 production names), FoundationActorArt (22 fields), FoundationSpectator, FoundationInput, FoundationPresentation and FoundationActorNode promotions | about 2600 | FoundationInput.cs is in the identity closure; the wire encode/decode shape is unchanged |
| 22 | **Scene scripts:** FoundationRoot + InspectionRoot shrink into plain types. Regenerate the 271 generated-span rows (analyzer `_spans` + json `local`); FoundationRoot identity closure. | about 1270 + generated rows | highest procedural risk: follow the 07-09/07-25/07-30 procedure |
| 23 | **WorldPreview** (facade in place; types in inspection/world) + DataTextPreview | 2916 | 42 + 11 presenters and rows, reflection, world.cjs and text-data.cjs members |
| 24 | **CharacterPreview** (facade in place; types in inspection/character) + CrowdPreview | 2833 | 44 + 9 presenters, `_presentation` field reflection |
| 25 | **IdentityKit + ResourceView + InventoryLayouts** | 2593 | 32 + 17 presenters; ResourceView renamed |
| 26 | **BuildingPreview + CampLayouts** | 2366 | content `presenter` names fixed; `DefenseWorkPrice`, `Functional*` reflection |
| 27 | **AudioPreview + SessionLayouts** (+ CorpsePreview untouched) | 1872 | `IsMuted`, `NextEpoch`, `ResolveSource`, `VariantIndex`; `Bind`, `Departure`, `Validate`, `_generation` |
| 28 | **New rules at error:** size limits (500 lines per file and type, 20 methods, 15 fields), partial-only-for-GodotObject, nested-must-be-private; CA1502/1505/1506 at defaults; register, rule matrix and docs; fix what CA reports. | analyzer + docs | CA counts unknown until built |
| 29 | **Binding chain + proof + PR ready**, in the 07-30 order: current-replay `--write` → registry/MTP csproj pin → FoundationRoot identity closure (content.cjs, ui-identity, pack-index, delivery, text-data `--author-documentation`) → asset-bindings `--write` → theory rows → ac08-bindings `--write` last, each committed alone; then the full proof set from CONTEXT. | generated | `--write` refuses dirty trees |

**Estimated plan count: 29.** Possible merges bring it to about 26: 26 with 27, 12 with 15, 1 with 2 if the executor's context allows. Do not merge 9, 14 or 22.

Order dependencies:
- 1 and 2 come before 3 and 4.
- 4 comes before every game split.
- 5 comes before the splits; IDE0130 then keeps the new files honest.
- 6–10 are the report's first five, in its order.
- 22 must come after 21, because FoundationInput is in the same identity closure. It may otherwise run anywhere after 5.
- 28 comes after every split.
- 29 comes last. An optional intermediate binding run after plan 4 confirms plan 2's replay support early.

## 8. Risks and open questions

1. **Generated-span regeneration (plan 22).** No tool regenerates `EngineGeneratedSyntax._spans` and the `local` rows. `current-replay.cjs` derives only `currentProducerReplay`. Find how 07-09 and 07-25 handled FoundationRoot changes (their summaries mention the identity closure, not new span rows). If the rows must be written by hand from a build's diagnostics, budget that plan generously, or keep FoundationRoot's and InspectionRoot's member and field sets as stable as the limits allow. [ASSUMED: the generated text depends on the member set]
2. **Linked files and IDE0130.** The verification project compiles game files through `Link="X.cs"`. Whether IDE0130 reports them in the test project, with an expected namespace of `KingdomZombies.Phase1.Tests` for a root-level link, is not verified. Probe in plan 5 by building the test project with IDE0130 at error. [ASSUMED]
3. **Interim red tests.** Until plan 29 the binding-dependent tests fail, as they did across Phase 7 until 07-30. Each executor needs the baseline list from plan 1.
4. **`FoundationSession` public surface.** R-34 fixes the public type list at 19 (ArchitecturePolicy.cs:58). The split must keep the public API on FoundationSession, under 20 methods, without new public types, unless the creator expands the registry.
5. **Promoted names.** The number of renames (minimum 22; about 50 to remove every same-project duplicate; more for generic names) is the planner's call. Fewer renames give more CS0104 surprises in later plans.
6. **Asset-pipeline cases stay unexercised.** They are not in the proof set, so a broken facade member would be found only in a later asset run. The facade lists in sections 4 and 6 come from regex over minified C#; executors grep the case file when they touch one of the 13 types.

## Sources

- Measurement: scratch Roslyn tool (Microsoft.CodeAnalysis.CSharp 5.0.0, SDK 10.0.404, GodotSharp 4.7.2), run this session; outputs not kept.
- Files read this session:
  - `EngineAccessPolicy.cs` (1-150, 1080-1181)
  - `ArchitecturePolicy.cs` (14-103)
  - `ContentNativePermissionTests.cs` (590-604, 1360-1459)
  - `EngineGeneratedTests.cs` (226-375, 800-879)
  - `current-replay.cjs` (all)
  - `layout.cjs` (all)
  - `KingdomZombies.Phase1.Tests.csproj` (all)
  - `KingdomZombies.csproj` (all)
  - `SuppressionTests.cs` (85-120)
  - `ExemptionValidator.cs` (100-130)
  - `HubResourceRetentionTests.cs` (55-70)
  - `FoundationServiceSubstitutionProof.cs` (170-186)
  - `FoundationPermissionTests.cs` (40-160)
  - `content.cjs` (340-352)
  - `ui-identity.json` (1040-1060)
  - `tools/README.md`
  - `07-30-SUMMARY.md` (binding chain)
- [NDepend rules explorer](https://www.ndepend.com/default-rules/NDepend-Rules-Explorer.html?ruleid=ND1002): ND1001/ND1002 exclusions, page summary only.
