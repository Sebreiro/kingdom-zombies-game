# Structure, code style and architecture review

This page is a review that the project's creator requested on 2026-12-07 (quick task 261207-shh). It is a dated report and not a rule authority; the [code index](README.md) lists the authorities. It covers the game runtime C# in `src/godot-game/core`, `src/godot-game/game` and `src/godot-game/multiplayer-abstractions`: 186 files with 66033 lines at revision `13a969f0`. Tests, analyzers and tools were read only to evaluate the project's own rules. The aim is code that is easy to read and understand. The review changed no code and no rule, and every rule choice it names is the creator's to make.

## What is bad

### Flat folders and one namespace per project

The creator's first observation holds: no folder groups files by feature. Each folder is a flat list with one namespace.

| Folder | `.cs` files | Namespace | Subfolders with C# files |
| --- | --- | --- | --- |
| `core` | 80 | `KingdomZombies.Core` | 0 |
| `game` | 2 | none | 3 |
| `game/foundation` | 76 | `KingdomZombies.Foundation` | 0 |
| `game/inspection` | 15 | `KingdomZombies.Inspection` | 0 |
| `game/proofs` | 6 | `KingdomZombies.Proofs` | 0 |
| `multiplayer-abstractions` | 7 | `KingdomZombies.Multiplayer.Abstractions` | 0 |

The two files in the `game` root hold assembly attributes and declare no type.

The feature of a file is written into its name. The next table counts the files of a folder by the leading words of their names. A longer prefix is also counted under the shorter one. The parts of a type that is split over several files count as files of one type.

| Folder | Prefix | Files | Top-level types |
| --- | --- | --- | --- |
| `core` | `Run` | 59 | 43 |
| `core` | `RunCamp` | 29 | 16 |
| `core` | `RunCombat` | 5 | 4 |
| `core` | `Foundation` | 6 | 6 |
| `core` | `Snapshot` | 4 | 4 |
| `game/foundation` | `Foundation` | 71 | 58 |
| `game/foundation` | `FoundationCamp` | 17 | 12 |
| `game/foundation` | `FoundationInventory` | 7 | 4 |
| `game/foundation` | `FoundationRun` | 3 | 3 |
| `game/foundation` | `FoundationHud` | 3 | 2 |

The first word repeats on most files of its folder, so it separates nothing. The feature starts at the second word.

**Guidelines.** The [Framework Design Guidelines on namespace names](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/names-of-namespaces) build a namespace from a company name, a product or technology, then an optional feature and an optional sub-namespace, and say: "Organize the hierarchy of namespaces around groups of related technologies." The project's namespaces name the product and the assembly and have no feature level. Steve Smith's [article on feature folders](https://learn.microsoft.com/en-us/archive/msdn-magazine/2016/september/asp-net-core-feature-slices-for-asp-net-core-mvc), written for web applications, describes a feature folder as one with "perhaps five to 15 items in it, all of which are closely related to one another." Godot's [project organization page](https://docs.godotengine.org/en/4.7/tutorials/best_practices/project_organization.html) gives the same direction for a game's own files: "group assets as close to scenes as possible".

**Effect on a reader.** To find a feature, a reader filters a folder's file list by prefix. The namespace of a type names its assembly and tells nothing about its feature. A prefix does not name the project either: the `Foundation` files in `core`, for example `FoundationSession.cs`, carry the name of a folder and a namespace of the game project.

**Effect on the architecture.** The 64 top-level types of `core` (55 internal, 9 public) share one namespace, so each of them can use every other. Nothing separates camp, combat, inventory and snapshot code. A check of the boundaries between features cannot be written before the features have sub-namespaces.

**Project rules.** No project rule asks for the flat layout. The [layout policy](../architecture/repository-layout.md) covers the workspace level only and says nothing about folders inside a project.

### Nested types used as a grouping device

The creator's second observation holds in effect and not in letter. No file declares two top-level types: MA0048 is set to error in the [.editorconfig](../../.editorconfig). The other types of a file are nested inside its one top-level type. The code has 155 top-level types and 381 nested types; the nested types sit in 77 of the 186 files.

| Nested types | Count |
| --- | --- |
| All | 381 |
| Records | 202 |
| Classes | 128 |
| Enums | 33 |
| Record structs | 17 |
| Interfaces | 1 |
| Internal | 319 |
| Private | 62 |
| Direct children of a top-level type | 365 |
| Nested deeper | 16 |
| Used outside their container | 256 |
| of these, named with the container's name | 186 |
| of these, reached only through a `using` alias | 32 |
| of these, reached only through `using static` | 38 |
| Used in three or more files outside their container | 80 |

Every nested type that is used outside is internal. The most used are `RunPopulation.Survivor`, named in 40 files outside `RunPopulation`, and `FoundationSession.RunPublication`, named in 33.

| Type | Folder | Files | Nested types | Used outside | Lines |
| --- | --- | --- | --- | --- | --- |
| `RunSnapshotDocument` | `core` | 1 | 39 | 39 | 375 |
| `RunCampDefinitions` | `core` | 4 | 35 | 26 | 1714 |
| `FoundationCampCueState` | `game/foundation` | 1 | 17 | 11 | 1843 |
| `RunItemActions` | `core` | 1 | 17 | 14 | 694 |
| `RunProjections` | `core` | 3 | 13 | 0 | 1093 |
| `FoundationCampRoster` | `game/foundation` | 1 | 13 | 6 | 976 |
| `FoundationCampAudio` | `game/foundation` | 2 | 12 | 1 | 1186 |
| `RunCampResources` | `core` | 3 | 12 | 4 | 1004 |

`RunCampSites` and `RunCampPeople` also hold 12 nested types each. `RunProjections` is the case the guideline allows: all its nested types are private. `RunCampDuty` shows the device most plainly: it is a static partial class with no member of its own, and each of its six files holds one nested static class. It does the work of a namespace.

**Guideline.** The [Framework Design Guidelines on nested types](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/nested-types) say: "DO NOT use nested types if the type is likely to be referenced outside of the containing type." They also say: "DO NOT use public nested types as a logical grouping construct; use namespaces for this." The second sentence speaks of public nested types and these are internal, and the page warns that its content may be dated; the cost to a reader is the same.

**Effect on a reader.** No file is named after a nested type, so a search by file name does not find it. Its definition sits inside the file of another type, and every use carries the container's name or hides it behind an alias.

**Why nesting is cheap.** One top-level type per file (R-32) makes each new top-level type a new file. Types are internal unless registered (R-34), and an internal nested type is visible to the whole assembly. So a data type, an enum or a state record costs least as a nested type: no new file and no loss of access.

**No rule covers it.** One top-level type per file is already enforced, so a second rule of that kind would change nothing. [MA0048](https://github.com/meziantou/Meziantou.Analyzer/blob/main/docs/Rules/MA0048.md) looks at top-level types only: it is at error and the merged code holds these nested types. [CA1034](https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/quality-rules/ca1034) reports only nested types that are visible outside the assembly and exempts enums, so it would report none of them.

### Types with several responsibilities

The creator's third observation holds for eight of the ten types reviewed. The principle, in [Robert C. Martin's wording](https://blog.cleancoder.com/uncle-bob/2014/05/08/SingleReponsibilityPrinciple.html): "Gather together the things that change for the same reasons. Separate those things that change for different reasons." The [Framework Design Guidelines on type design](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/type) ask the same of a type: "DO ensure that each type is a well-defined set of related members, not just a random collection of unrelated functionality." A reason to change is taken here as one source of change requests: a game rule, a file format, a screen or a network message.

Of the other two, `RunSnapshotDocument` has one reason to change, and `RunCampDuty` has none of its own, because it only contains six classes. None of the ten is cohesive and merely long. The ten were chosen for size and nesting, so the result says nothing about the top-level types that were not read.

The table names members as evidence; a name such as `Build.Decide` is a member of a nested class. The proposed type names are examples, and each folder is a feature folder inside the type's current folder. The type table of the section "No limit on file or type size" gives the sizes.

| Type and folder | Responsibilities found, with members as evidence | Proposed split |
| --- | --- | --- |
| `RunCampDuty`, `core` | None of its own: it has no member. It contains six survivor duty rules, one per nested class, each with its own `Act`: `Build` (`Build.Decide`, `Build.StructureWork`), `Gather` (`Gather.Trip`), `Haul` (`Haul.Trip`), `Hunt` (`Hunt.Shoot`, `Hunt.Trip`), `Roles` (`Roles.GuardPost`, `Roles.Engage`), `Upkeep` (`Upkeep.Eat`, `Upkeep.Equip`). | Six top-level types, for example `BuildDuty`, `GatherDuty`, `HaulDuty`, `HuntDuty`, `RoleDuty` and `UpkeepDuty`, in folder `camp`. A sub-namespace takes the place of the container. |
| `FoundationCoordinator`, `game/foundation` | Several. Session start and the frame step: `Start`, `Join`, `Update`. Host admission of peers: `ReceiveHost`, `Admit`, `Reserve`. Guest copy of the host state: `ReceiveGuest`, `InstallBaseline`, `InstallState`. Timeouts and closing: `Expire`, `BeginClose`, `DrainEnd`. Run actions and the views sent to each peer: `SubmitRunAction`, `ReceiveRunAction`, `PublishPeerRunViews`. Feedback kept for the HUD: `RememberHudFeedback`, `ActionHudFeedback`. A test fixture entry: `FixtureAction`, `FixtureName`. | `SessionCoordinator` (start, step, send and receive), `HostAdmission`, `GuestReplica`, `ConnectionLifetime`, `RunActionRouter` and `RunViewPublisher` in folder `session`. `FixtureAction` moves to a fixture type. |
| `RunSnapshotDocument`, `core` | One: the shape of the saved run. Its members are the sections of the document (`World`, `Population`, `Camp`) and its nested classes hold properties only (`SurvivorData`, `ItemData`). It has no behavior. | No split. As top-level types in folder `snapshot`, the nested classes get files of their own names. |
| `RunCampDefinitions`, `core` | Several. The holder of the camp settings: `Opening`, `Jobs`, `Structures`, `Sites`. Reading and range checks of the JSON definitions for three areas: jobs (`ReadJobs`, `ReadRoles`, `ReadHauling`), structures and guards (`ReadStructures`, `ReadTierRow`, `ReadGuards`), food, wildlife and sites (`ReadFood`, `ReadWildlife`, `ReadSites`). Fixed rule tables: `KnownDawnEvents`, `UnassignedPriorities`, `RoleIds`. The settings data model as nested records: `Role`, `StructureTier`, `SiteMap`. | `CampDefinitions` (holder and tables), `CampJobsReader`, `CampStructuresReader` and `CampWorldReader` in folder `camp`; each settings record in its own file. |
| `ContentPack`, `core` | Several. Pack index and lookup: `Load`, `Search`, `Paths`, `ResourcePath`. Expected content and its diagnostics: `Census`, `ReadExpected`, `Diagnostics`. PNG checks: `CompletedPng`, `CompletedPngChunk`, `CompletedPaeth`. WAV checks: `CompletedWave`, `CompletedWaveFormat`. Font file checks: `CompletedFont`, `CompletedCmapSegments`, `CompletedSimpleGlyph`. Checks of Godot scene and resource text: `CompletedNativeSections`, `CompletedNativeNode`, `CompletedNativeTheme`. Rules per content category: `CompletedSelectorsAU`, `CompletedPrimaryActors`, `CompletedKindWorld`. | `ContentPack` (index and lookup), `ContentCensus`, `PngCheck`, `WaveCheck`, `FontCheck`, `NativeSceneCheck` and `ContentCategoryRules` in folder `content`. |
| `FoundationInventoryWorkspace`, `game/foundation` | Several. The state of the screen is already a separate type, `FoundationInventoryInteraction`. What remains: drawing (`Draw`, `DrawEquipment`, `DrawSlot`, `DrawBags`); pointer input, drag preview and menus (`ItemInput`, `PointerRelease`, `PaintPreview`, `SplitMenu`); nearby and external containers (`OpenNearby`, `DrawNearbySelector`, `DrawPager`, `Browse`); a marker drawn in the game world (`UpdateTargetMarker`, `WorldTarget`); sending actions and reporting the result (`Send`, `CompleteAction`, `ReportAction`); the camp stash mode (`OpenCamp`, `CloseCamp`); layout helpers (`Put`, `Flow`, `ButtonAt`). | `InventoryScreen` (drawing), `InventoryPointer`, `NearbyPanel`, `TargetMarker` and `InventoryActions` in folder `inventory`. |
| `WorldPreview`, `game/inspection` | Several. Its two constructors make two tools: `Open` starts the world preview and `OpenInspector` the library inspector. Checks of the world definition: `ValidateBindings`, `ValidateWorld`, `ValidateEffects`, `ValidatePortals`. The library inspector: `SelectInspector`, `ProjectInspectorItem`, `StateInspector`, `ZoomInspector`. Drawing the world scene: `ProjectMap`, `ProjectGeometry`, `ProjectPortals`, `ProjectMinimap`. Effect playback: `Trigger`, `Contact`, `Advance`, `ProjectEffect`. | `WorldDefinitionCheck`, `LibraryInspector`, `WorldScene` and `EffectPlayback` in folder `world`. |
| `CharacterPreview`, `game/inspection` | Several. Reading and checking definitions: `ReadDefinition`, `ReadPresentation`, `ValidateFitting`, `ValidateWork`. Layering body and gear sprites: `Compose`, `AddBody`, `AddItem`, `FitGeometry`. Combat poses: `BowPose`, `GuardArms`, `ProjectSpit`. Work animation: `WorkPose`, `AdvanceWork`, `ProjectWork`. The control panel: `AnimationControls`, `WorkControls`, `BodyChoice`, `Play`. The composition view: `OpenComposition`, `DrawComposition`, `RestoreComposition`. | `CharacterDefinitions`, `CharacterLayers`, `CombatPoses`, `WorkAnimation`, `CharacterControls` and `CompositionView` in folder `character`. |
| `FoundationCampCueState`, `game/foundation` | Several. Choosing and placing cues: `Build`, `SiteCue`, `Interrupts`, `Arrange`. Reading the world readback JSON: `Sites`, `Actors`, `Events`, `ReadSite`. Colors and sizes of the cue display: `Backplate`, `HealthFill`, `BarSize`. The nested class `Art` is a separate subject and most of the file: it reads thirteen art definition documents (`Art.Parse`, `Art.ReadDefenses`, `Art.ReadMap`, `Art.Validate`) and serves lookups to five other files (`Art.Structure`, `Art.Plant`, `Art.Animal`). | `CampCues`, `CampReadback` and `CampCueStyle`; `CampArt` (lookups) and `CampArtReader`; the art records in their own files. Folder `camp`. |
| `FoundationCampWindow`, `game/foundation` | Several, and the mildest case. The state of the window is a separate type, `FoundationCampInteraction`. `DrawContent` and `UpdateTab` pick the methods of one tab by the active tab, and each tab has its own fields, constants and control class. Window shell: `Open`, `Close`, `SelectTab`, `DrawHeader`. Food tab: `DrawFood`, `ApplyQuote`, `SellQuote`, `FoodControls`. Main tab: `DrawMain`, `ApplyMainOrders`, `PlaceMainOrder`, `MainControls`. People tab: `DrawPeople`, `ApplyRoster`, `BuyRecruit`, `PeopleControls`. Site panel: `ObserveSite`, `ChooseSite`, `PlaceSiteOrder`. | `CampWindow` (shell), `CampFoodTab`, `CampMainTab`, `CampPeopleTab` and `CampSitePanel` in folder `camp`. |

**What repeats.** Where a reviewed type is split over files, the parts already follow its responsibilities (`FoundationCoordinator.Admission.cs`, `FoundationCampWindow.Food.cs`, `RunCampDefinitions.Jobs.cs`), so the split turns existing parts into types. Five of the ten types carry their own readers of JSON fields: `Text` in `ContentPack`, `WorldPreview`, `CharacterPreview` and `FoundationCampCueState`, and `RequireText` in `RunCampDefinitions`. They could share one.

**Effect on a reader.** To change one concern, for example the PNG checks, a reader opens a type that holds six others and has to find which members belong to the concern. Every private field and method of the type is open to all its concerns, so the code does not show where one ends.

**Scene scripts.** Godot's [C# basics page](https://docs.godotengine.org/en/4.7/tutorials/scripting/c_sharp/c_sharp_basics.html) says: "the class you wish to attach to your node should have the same name as the `.cs` file." Five of the ten `.tscn` files attach a script, and the scripts are four classes: `FoundationRoot`, `InspectionRoot`, `LifecycleFixture` and `Phase1`. Each is one file. No type that is split over several files derives from a Godot type or is attached in a scene. The reviewed ones in `game/foundation` are plain objects: `FoundationRoot.cs` creates `FoundationInventoryWorkspace` and `FoundationCampWindow` with `new` and passes itself as their root node, and `FoundationServices.cs` creates `FoundationCoordinator`. So the repository does not show whether Godot accepts an attached script that is split over `Type.Part.cs` files. Until a probe shows it, each of the four scripts stays in one `Type.cs` file, and it shrinks by moving code into plain types.

### No limit on file or type size

No rule limits the length of a file, the length of a type or the number of its members. SCR0006 limits a member body to 60 lines, so a large type shows as many short members and many nested types, not as long methods.

| More than | Files | Share of the 186 files | Top-level types, parts summed |
| --- | --- | --- | --- |
| 200 lines | 106 | 57.0% | 82 |
| 400 lines | 57 | 30.6% | 49 |
| 600 lines | 34 | 18.3% | 33 |
| 1000 lines | 11 | 5.9% | 18 |

The ten largest types follow, and below them the one reviewed type that is not among them. Members are those declared directly in the type; the members of its nested types are not counted. The last column marks the ten types judged in the section "Types with several responsibilities".

| Type | Folder | Files | Lines | Members | Nested types | Reviewed |
| --- | --- | --- | --- | --- | --- | --- |
| `ContentPack` | `core` | 1 | 3438 | 128 | 0 | yes |
| `RunCampDuty` | `core` | 6 | 2176 | 0 | 11 | yes |
| `FoundationInventoryWorkspace` | `game/foundation` | 4 | 2138 | 188 | 2 | yes |
| `WorldPreview` | `game/inspection` | 1 | 2106 | 148 | 2 | yes |
| `CharacterPreview` | `game/inspection` | 1 | 2043 | 116 | 0 | yes |
| `FoundationCoordinator` | `game/foundation` | 5 | 1893 | 168 | 0 | yes |
| `FoundationCampCueState` | `game/foundation` | 1 | 1843 | 64 | 17 | yes |
| `FoundationCampWindow` | `game/foundation` | 4 | 1813 | 138 | 7 | yes |
| `RunCampDefinitions` | `core` | 4 | 1714 | 70 | 35 | yes |
| `IdentityKit` | `game/inspection` | 1 | 1329 | 29 | 1 | no |
| `RunSnapshotDocument` | `core` | 1 | 375 | 18 | 39 | yes |

Twelve types are split over 41 files named `Type.Part.cs`. MA0048 cuts a file name at its first dot, so the parts pass the file-name check. The split hides the size of a type from a reader of one file: in the first table of this section, more types than files exceed 1000 lines.

**Effect on a reader.** A type with more than a hundred members cannot be held in mind as one thing. To follow one field of a split type, a reader searches every part.

## How it was measured

- Scope: the 186 `.cs` files of the three folders at revision `13a969f0`, without `bin`, `obj` and `.godot`. Measured on 2026-12-07.
- Tool: a throwaway script that counted syntax without a compiler, after blanking comments, string and character literals and preprocessor lines. It was not kept.
- Lines of a file: its newline characters. Lines of a type: from the first line of its declaration to the line of its closing brace, without the documentation comment above it. A `partial` type is one type; the lines of its parts are summed.
- Type: a `class`, `struct`, `interface`, `enum` or `record` declaration, identified by namespace, containing types, name and generic arity. The two delegate declarations in scope count neither as types nor as members.
- Nested type: a type declared inside the body of another type.
- Members: fields, constants, properties, indexers, events, methods, constructors and operators declared directly in a type, over all its parts. Nested types and enum values are not members.
- Used outside its container: a scoped file that declares no part of the same top-level type names the nested type through its container's name, a `using` alias or `using static`. Test code is outside the scope and does not count as a user.
- Prefix: the leading PascalCase words of a file name before its first dot.
- Reviewed types: the two types with the most files, the two with the most nested types, then the largest by summed lines, with at most three from `game/inspection`.
- Responsibilities: judged from the full member list of each reviewed type (name, kind and length of every member) and from 591 lines of member bodies, read where a name did not show the purpose. Not every body was read.
