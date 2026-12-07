# Structure, code style and architecture review

This page is a review that the project's creator requested on 2026-12-07 (quick task 261207-shh). It is a dated report and not a rule authority; the [code index](README.md) lists the authorities. It covers the game runtime C# in `src/godot-game/core`, `src/godot-game/game` and `src/godot-game/multiplayer-abstractions`: 186 files with 66033 lines at revision `13a969f0`. Tests, analyzers and tools were read only to evaluate the project's own rules. The aim is code that is easy to read and understand. The review changed no code and no rule, and every rule choice it names is the creator's to make.

## What is good

| What | Evidence | Guideline it meets |
| --- | --- | --- |
| The three projects follow the dependency rule, and checks enforce it. | The [project policy](../../src/godot-game/tools/verification/projects.json) allows `core` and `multiplayer-abstractions` no project reference and lets `game` reference both. The checks named on the [boundaries page](../architecture/boundaries.md) read the evaluated build items and the compiled types. | Robert C. Martin, [The Clean Architecture](https://blog.cleancoder.com/uncle-bob/2012/08/13/the-clean-architecture.html): "source code dependencies can only point inwards." |
| The game rules do not reference the engine. | Files with a `using Godot` line: 0 of 80 in `core`, 0 of 7 in `multiplayer-abstractions`, 48 of 99 in `game`. Five of the 84 top-level types of `game` derive from a Godot type; the others are plain objects. One limit: `ContentPack` in `core` checks the text of Godot scene files and names node types as strings, so `core` knows the engine's file format without referencing the engine. | Godot's [node alternatives page](https://docs.godotengine.org/en/4.7/tutorials/best_practices/node_alternatives.html): "Godot provides more lightweight objects for creating APIs which nodes use." |
| No autoload singleton exists. | `src/godot-game/game/project.godot` has no `autoload` section. | Godot's [autoloads page](https://docs.godotengine.org/en/4.7/tutorials/best_practices/autoloads_versus_regular_nodes.html) names the problem an autoload brings: "one object is now responsible for all objects' data". |
| In `core` and `multiplayer-abstractions` the build, not a reviewer, enforces the mainstream style. | The root `.editorconfig` sets these to error: file-scoped namespaces, `using` order, four spaces, Allman braces, naming, the `var` rules and sealed types. Documentation comments on public members are required, because warnings are errors. One difference from Godot's guide: lines may be 120 characters long, where the guide suggests 100. | Microsoft's [C# conventions](https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/coding-style/coding-conventions) and Godot's [C# style guide](https://docs.godotengine.org/en/4.7/tutorials/scripting/c_sharp/c_sharp_style_guide.html). |

The section "Rules that are missing" shows why the last row leaves out the game project. Two more enforced rules, one top-level type per file and the limit on member bodies, are described where they fall short: in the sections "Nested types used as a grouping device" and "No limit on file or type size".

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

### Project rules that hurt readability

Five project rules ask for more than the guidelines cited below and make the code longer or harder to scan. Changing a rule is the creator's choice; each option is listed with its cost.

**SCR0001, a name on every argument.** The analyzer `NamedArgumentAnalyzer` (register rule R-38) requires a name on every argument of every call. It exempts `params` elements, extension receivers and attribute, indexer and delegate arguments. From `Accrue` in `core/RunCampSites.cs`:

```csharp
        ImmutableArray<string> workers = Contributors(candidate: candidate, definitions: definitions, targetId: id,
                kind: RunCampPeople.ActivityKind.Building, x: structure.X,
                reachSubunits: ReachSubunits(definitions: definitions, world: candidate.World, structure: structure));
        decimal done = Math.Min(val1: total, val2: order.WorkDone
                + (workers.Length * WorkMilliseconds(candidate: candidate, interval: interval, x: structure.X)
                        / 1000));
```

Microsoft's page on [named and optional arguments](https://learn.microsoft.com/en-us/dotnet/csharp/programming-guide/classes-and-structs/named-and-optional-arguments) presents names as a tool for ambiguous calls: "it makes sense to use named arguments to disambiguate the two". Neither Microsoft's C# conventions nor the [.NET runtime coding style](https://github.com/dotnet/runtime/blob/main/docs/coding-guidelines/coding-style.md) asks for a name on every argument. On a method with one parameter the name repeats what the method name says. The five most frequent calls of that kind:

| Call | Occurrences |
| --- | --- |
| `.Select(selector:` | 369 |
| `.Add(item:` | 316 |
| `.Where(predicate:` | 195 |
| `.Any(predicate:` | 180 |
| `ArgumentNullException.ThrowIfNull(argument:` | 148 |
| Sum | 1208 |

The counts match method and parameter names, so a project method with the same names counts too.

**Option: keep it.** Cost: every call keeps its names, and lines stay long (row SCR0009 below).

**Option: narrow it.** Require a name only on a literal argument and on arguments whose neighbouring parameters have the same type. The excerpt then reads:

```csharp
        ImmutableArray<string> workers = Contributors(candidate, definitions, id, RunCampPeople.ActivityKind.Building,
                x: structure.X, reachSubunits: ReachSubunits(definitions, candidate.World, structure));
        decimal done = Math.Min(val1: total, val2: order.WorkDone
                + (workers.Length * WorkMilliseconds(candidate, interval, structure.X) / 1000));
```

`Math.Min` keeps its names, because both of its parameters are `decimal`. Cost: a change to the analyzer and its tests. Code written under the present rule stays valid, so the code is mixed until it is rewritten.

**Option: drop it.** Cost: bare literals and neighbouring arguments of the same type become legal again, and nothing at the call says which value is which.

R-38 was retained unchanged from the LangProj back-end rules, which the [register](register.json) records as its source.

**Four more rules.**

| Rule | It requires | Mainstream position | Cost measured here | Narrower option and its cost |
| --- | --- | --- | --- | --- |
| SCR0003 (R-23, R-24) | No primary constructor on a class or struct, and no positional record. | Microsoft's C# conventions show the positional form: `public record Person(string FirstName, string LastName);`. | The code has 223 records with 4106 lines, 6.2% of all lines. The median record has 5 members and 15 lines; in the positional form such a record is one statement. | Allow positional records and keep the ban on primary constructors of classes and structs. Cost: an analyzer change with its tests. Present records stay valid until rewritten. |
| SCR0002 (R-36) | No comment inside a member body. | The same conventions accept such comments and only say where they go: "Place the comment on a separate line, not at the end of a line of code." | The 66033 lines hold 14 `//` comment lines, in 7 files, beside 2975 lines of documentation comments. A step that is not obvious has no place for its reason. | Allow a comment on its own line above a statement. Cost: an analyzer change. Nothing checks that a comment stays true. |
| SCR0008 (R-33) | Members ordered by access first, then by kind; nested types last. | The .NET runtime coding style puts fields at the top of a type. StyleCop's [SA1201](https://github.com/DotNetAnalyzers/StyleCopAnalyzers/blob/master/documentation/SA1201.md) orders by kind first. | Private fields follow all public and internal members. In five of the ten reviewed types the first field or constant comes more than 100 lines after the opening line of the type: `CharacterPreview` 407, `WorldPreview` 321, `FoundationCoordinator` 285, `FoundationCampWindow` 203, `FoundationInventoryWorkspace` 150. The first nested type of `WorldPreview` comes 2074 lines after it. | Order by kind first: constants and fields, constructors, then the rest by access. Cost: an analyzer change and one reordering pass over almost every type, which conflicts with every open branch. |
| SCR0009 (R-09) | A continuation line is indented 8 spaces. | Microsoft's C# conventions: "indent them one tab stop (four spaces)." | 7385 lines, 11.2% of all, are longer than the 100 characters that Godot's guide suggests. Named arguments lengthen a call, and each continuation line starts four columns further right than under Microsoft's convention. | Indent by four. Cost: an analyzer change and a pass that re-indents every wrapped statement. |

### Rules that are missing

None of the checks in the table was tried on the real projects: each needs a change to a tracked build or rule file, which this review does not make.

| Missing check | What it would catch here | Source | Setting or mechanism, and what adding it costs |
| --- | --- | --- | --- |
| A nested type used outside its container, or a cap on the nested types of a type | See the section "Nested types used as a grouping device", which also shows why MA0048 and CA1034 do not cover it. | The Framework Design Guidelines on nested types, quoted in that section. | A new custom analyzer beside the twelve in `src/godot-game/tools/code-rules`. The cap is the simpler form: it reads one type, while "used outside" needs the whole compilation. Cost: at error it fails on the present code, so it starts with a list of exempt types that may only shrink. |
| Namespace matches folder | Nothing today, because each folder has one namespace. Once subfolders exist: every file whose namespace does not follow its folder. | [IDE0130](https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/style-rules/ide0130): "This style rule uses the folder structure of the project to enforce namespace naming requirements." | `dotnet_style_namespace_match_folder = true` and `dotnet_diagnostic.IDE0130.severity = error`. Command-line builds also need `<CompilerVisibleProperty Include="RootNamespace" />` and `<CompilerVisibleProperty Include="ProjectDir" />` in the build files. The folder name decides the result. A probe on SDK 10.0.404, made in the research for this review, showed: a folder named with one lowercase word accepts a PascalCase namespace segment (`camp` with `Camp`); a snake_case folder forces a snake_case segment; a kebab-case folder gets no diagnostic at all. |
| A limit on the length of a file or type and on the number of members | See the size table of the section "No limit on file or type size" for what a limit at each size flags today. | The research found no Microsoft threshold for file length, type length or member count. Tool defaults, not standards: [NDepend](https://www.ndepend.com/default-rules/NDepend-Rules-Explorer.html?ruleid=ND1000) flags a type with more than 200 lines of code, more than 20 methods or more than 15 fields; [MA0051](https://github.com/meziantou/Meziantou.Analyzer/blob/main/docs/Rules/MA0051.md) flags a method with more than 60 lines or 40 statements. | A custom check that sums the parts of a partial type. Cost: the same list of exempt types as in the first row. |
| Complexity, maintainability and coupling | Not known: the rules were not run. | Microsoft's documented defaults: [CA1502](https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/quality-rules/ca1502) reports cyclomatic complexity above 25, [CA1505](https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/quality-rules/ca1505) a maintainability index below 10, [CA1506](https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/quality-rules/ca1506) class coupling of 95 for a type and 40 for other symbols. | One `dotnet_diagnostic` severity line each. The three rules are off by default in .NET 10, and `AnalysisLevel` `10.0-recommended` does not turn them on. Other thresholds go into an additional file named `CodeMetricsConfig.txt`. Cost: one build shows how many members they report. |

**Configured rules that do not reach the game project.** The tracked file `src/godot-game/game/.editorconfig` has four lines and starts with `root = true`. A compiler probe on SDK 10.0.404 showed the effect of such a file: the same expression-bodied method got error IDE0022 in the project folder and no diagnostic in a subfolder that held a copy of that file. So the `[*.cs]` lines of the root `.editorconfig` do not apply to the 99 files of the game project: formatting, naming, the `var` rules, braces, expression bodies, sealed types and the severities set for the Meziantou rules. The code agrees. `core` has no method with an expression body; the game project has five, four in `FoundationNativeRegression.cs` and one in `InspectionRoot.cs`, although the [rule matrix](rule-matrix.md) lists R-22, which forbids them, with no exemption. Two groups of rules still hold there: a rule whose default severity is a warning, such as MA0048, because warnings are errors in every project, and the twelve custom analyzers, which report errors by default. Not measured: how many diagnostics the game project gets once the root file applies, because that needs a change to a tracked file. Options: remove the `root = true` line and correct what the build then reports, or copy the `[*.cs]` rules into that file and keep the two copies equal by hand.

## What to improve

### Order of work

1. Make the checkers independent of file paths. Every later step moves or renames files, and each move breaks one of the pins in the table.

| Pin | What it pins | Counted |
| --- | --- | --- |
| [EngineAccessPolicy](../../src/godot-game/tests/verification/EngineAccessPolicy.cs) | A member may call the engine only when its file is `foundation/`, `inspection/` or `proofs/` plus the type name and `.cs`, the namespace is the single namespace of that folder, and the type is not nested. A part file or a nested type therefore gets no engine access. A second list names file, type and member. | 3 folder rules; 35 files in the list |
| [FoundationLinkedSources](../../src/godot-game/tests/verification/FoundationLinkedSources.cs) | The runtime files that the proof project compiles, each by its path. | 47 paths: 41 in `game/foundation`, 6 in `multiplayer-abstractions` |
| [required-cases.json](../../src/godot-game/tools/verification/required-cases.json) | The source inventory of the verification catalog, with a content hash for each source file. Its tool rewrites it after a move. | all 186 runtime files |
| [visibility-exemptions.json](visibility-exemptions.json) | Each public type, by file path and full type name with its namespace. | 19 types: 9 in `core`, 3 in `game`, 7 in `multiplayer-abstractions` |
| The `Compile Remove` item of [KingdomZombies.csproj](../../src/godot-game/game/KingdomZombies.csproj) | Files left out of release builds, by path. | 2 paths |
| Script paths in `.tscn` scenes | The path of each attached script. | 5 scenes, 4 scripts |

In all, 35 C# files of the verification project and 16 `.cjs` and `.json` files under `src/godot-game/tools` contain the path of a runtime file. The pins should come from one manifest, or from namespaces, before any file moves.

2. Add the folders and sub-namespaces of the target trees. A move changes no type, so it can be reviewed as a move, and the types split in step 4 need a folder to land in.
3. Enable IDE0130. From then on the build keeps folder and namespace together while files are added. Before step 2 it has nothing to check.
4. Split the types, and move the nested types that are used outside their container into files of their own. This is the largest change. Done after steps 2 and 3, every new file gets its final folder and namespace at once.
5. Add the missing rules. A limit that the code already meets needs no list of exempt types, and it keeps the result.

The configuration of the game folder is independent of this order. Earlier is cheaper, because every file written before the correction can add diagnostics to it. The options for that file and for every other rule are in the sections "Project rules that hurt readability" and "Rules that are missing".

### Target folder trees

Each folder line gives the folder and its namespace. Where the folder name does not show it, the line below says what the folder collects. A name with `*` stands for the files with that prefix. Folder names are single lowercase words, for the reason in the IDE0130 row of the section "Rules that are missing". The files are assigned by their names and, where a name shows no feature, by the names of their members; no file was read for the assignment.

```text
core/                 KingdomZombies.Core
                        identity, time and random inputs, proof and example types
  camp/               KingdomZombies.Core.Camp
                        RunCamp*
    definitions/      KingdomZombies.Core.Camp.Definitions
    duty/             KingdomZombies.Core.Camp.Duty
  combat/             KingdomZombies.Core.Combat
                        RunCombat*, RunDamage, RunDeathAndLoot, RunProjectiles, RunTrajectoryContact
  content/            KingdomZombies.Core.Content
                        ContentPack, RunDefinitions
  inventory/          KingdomZombies.Core.Inventory
                        RunInventory*, RunItem*, RunStash, RunSavedLayout, RunQuickReferences,
                        RunExternalAccess, RunFood
  population/         KingdomZombies.Core.Population
                        RunPopulation, RunSuccession, RunVitals, AppearanceState, CharacterPresentation
  projections/        KingdomZombies.Core.Projections
  session/            KingdomZombies.Core.Session
                        the Foundation* files of core, without FoundationSnapshot
  snapshot/           KingdomZombies.Core.Snapshot
                        Snapshot*, RunSnapshot*, FoundationSnapshot
  world/              KingdomZombies.Core.World
                        RunWorld*, RunLocomotion
```

`camp` holds more than fifteen files even without its two subfolders. The parts of `RunCampActions` and of `RunCampResources` could form two more subfolders. `content`, `projections` and `world` hold fewer than five files until their types are split.

```text
game/                 no namespace
                        the two files with assembly attributes
  foundation/         KingdomZombies.Foundation
                        FoundationRoot, FoundationInput, FoundationCopy, FoundationDisplay
    automation/       KingdomZombies.Foundation.Automation
                        FoundationAutomation, FoundationNativeRegression, FoundationRegressionDiscovery,
                        FoundationDiagnostics, FoundationCapturePublication, FoundationObservationScope,
                        FoundationDraw*
    camp/             KingdomZombies.Foundation.Camp
                        FoundationCamp*, FoundationSitePanel
    hud/              KingdomZombies.Foundation.Hud
                        FoundationHud*, FoundationSpectator*
    inventory/        KingdomZombies.Foundation.Inventory
                        FoundationInventory*, FoundationEquipmentProjection
    menu/             KingdomZombies.Foundation.Menu
                        FoundationMenu, FoundationBrowser, LocalProfile*, FoundationEphemeralProfile
    network/          KingdomZombies.Foundation.Network
                        FoundationProtocol, FoundationEnvelope, FoundationWireFrame, FoundationEndpoint,
                        EnetConnectionService, LanDiscoveryService, DiscoveryCodec
    session/          KingdomZombies.Foundation.Session
                        FoundationCoordinator*, FoundationAdmissionHistory, FoundationPeerBinding,
                        FoundationRuntimeState, FoundationServices, FoundationView*, FoundationRun*,
                        FoundationPublicWorld
    world/            KingdomZombies.Foundation.World
                        FoundationActor*, FoundationAppearance*, FoundationWorldInput, FoundationPresentation
  inspection/         KingdomZombies.Inspection
                        InspectionRoot and the files not named below
    character/        KingdomZombies.Inspection.Character
                        CharacterPreview and the types split from it
    world/            KingdomZombies.Inspection.World
                        WorldPreview and the types split from it
  proofs/             KingdomZombies.Proofs
```

`foundation`, `inspection` and `proofs` stay the top level, and the four attached scripts stay at the top of their folders, so no scene path changes. `foundation/camp` holds more than fifteen files; the parts of `FoundationCampWindow`, with the types that only the window uses, could form a subfolder. `foundation/session` reaches fifteen. `inspection` gets more subfolders as its other types are split. `proofs` needs none.

```text
multiplayer-abstractions/    KingdomZombies.Multiplayer.Abstractions
```

The seven files of this project need no subfolder.

The trees place the files of today. Step 4 of the order of work adds a file for every nested type that moves out, so the folders divide again at that step.

### Types to split first

Five of the reviewed types, in the order proposed. The review table in the section "Types with several responsibilities" gives their splits.

1. `RunCampDuty`: `RunCampDuty.Build.cs`, `RunCampDuty.Gather.cs`, `RunCampDuty.Haul.cs`, `RunCampDuty.Hunt.cs`, `RunCampDuty.Roles.cs`, `RunCampDuty.Upkeep.cs`. The cheapest split: each nested class becomes a top-level type and no member moves between types. It tries the whole path of folder, sub-namespace and checker pins on six files.
2. `RunCampDefinitions`: `RunCampDefinitions.cs`, `RunCampDefinitions.Jobs.cs`, `RunCampDefinitions.Structures.cs`, `RunCampDefinitions.World.cs`. Its three readers already sit in three files, and its nested records are the settings that the other camp types read.
3. `ContentPack`: `ContentPack.cs`. The largest type, in one file, so nothing shows its concerns before the split. After it, the check of Godot scene text is one type, and whether it belongs in `core` can be decided.
4. `FoundationCoordinator`: `FoundationCoordinator.cs`, `FoundationCoordinator.Admission.cs`, `FoundationCoordinator.GuestPublication.cs`, `FoundationCoordinator.Lifetime.cs`, `FoundationCoordinator.RunWire.cs`. The hardest of the five: its 46 fields and constants are open to all five parts, so the split has to give each field one owner. It comes after the three splits that move no state.
5. `FoundationCampCueState`: `FoundationCampCueState.cs`. Moving `Art` out separates the art definitions from the cue rules and removes the `using` aliases through which other files reach it.

The same table holds the other five reviewed types; the two previews among them are also in the list below.

The five longest files that hold none of these types:

- `game/inspection/WorldPreview.cs`, type `WorldPreview`: reviewed. It ranks lower because it is a developer view: no game rule and no network message depends on it.
- `game/inspection/CharacterPreview.cs`, type `CharacterPreview`: reviewed; the same reason.
- `game/inspection/IdentityKit.cs`, type `IdentityKit`: not reviewed. Most of the file is one nested class, `ResourceView`; it needs a review of its members before a split is proposed.
- `game/inspection/InventoryLayouts.cs`, type `InventoryLayouts`: not reviewed.
- `core/FoundationSession.cs`, type `FoundationSession`: not reviewed. It is the first to read next: its documentation comment calls it the single writer of the run and its camp.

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
- Rules and checkers: each statement about a rule, an analyzer or a checker was confirmed in its file. Path pins, comment lines and line widths are text counts over the same files and the files named in the pin table.
- Compiler probe: a throwaway project built with SDK 10.0.404, with one `.editorconfig` in its folder and a byte copy of the game folder's file in a subfolder. It was not kept.
