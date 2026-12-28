# Phase 9: Persistence and complete player experience - Pattern Map

**Mapped:** 2026-12-29, at commit `cf67880c`
**Files analyzed:** 60 file groups from plans 09-01 to 09-23
**Analogs found:** 57 good or partial / 60

This file names the existing code to copy for each group of new or changed files. The plan cut and the single-writer orders are in [09-RESEARCH.md](09-RESEARCH.md) (lines 242 to 460) and are not repeated here.

Paths are relative to `src/godot-game/`. `F/` means `game/foundation/`. Line numbers are from the commit above. A plan that runs after another plan on the same file must find the member by name, not by line. Excerpts keep the code but may leave out lines, marked with `...`.

## 1. File Classification

New file names are proposals of the plan cut.

### Core

| New/Modified File | Plan | Role | Data Flow | Closest Analog | Match |
| --- | --- | --- | --- | --- | --- |
| `core/content/RunDocuments.cs` (new) | 03 | model | file-I/O | `RunDefinitions.Load(read)` in `core/content/RunDefinitions.cs` | role-match |
| `core/content/SessionSettings.cs` (new) | 03 | model, reader | file-I/O | `core/content/StartSettings.cs`, `core/campaign/definitions/ProgressionReader.cs` | exact |
| `core/content/RunSettings.cs` (new) | 11 | model | transform | `ProgressionReader.ReadSchedule` 26-44 for limits | partial |
| `core/content/DefinitionFault` (new) | 10 | utility | transform | `Refuse` in `core/campaign/definitions/CampaignFields.cs` 119-129 | exact |
| `core/session/RunPin`, `RunResume` (new) | 03 | service | transform | `CaptureRunSnapshot`, `TryRestoreRunSnapshot` in `core/session/SessionPersistence.cs` 27-64 | exact |
| `core/session/SessionOpening.cs` | 03 | service | request-response | its own `CreateFromResources` 24-46 | exact |
| `core/snapshot/` codec and documents | 03, 09, 14 | model | file-I/O | their own members | exact |
| `core/saves/SavedRun.cs`, `SaveContainer`, `SaveHeader`, `SaveReason` (new) | 03, 04 | model, utility | file-I/O | `F/network/FoundationWireFrame.cs` for header and compression; `core/snapshot/RunSnapshotCodec.cs` for strict JSON | role-match |
| `core/saves/SaveConversions.cs` (new) | 09 | utility | transform | `core/inventory/RunSavedLayout.cs` 59-88 | partial |
| `core/inventory/` layout, rules, stash | 09 | service | CRUD | their own members | exact |
| `core/camp/RunCampPolicy.cs`, `core/camp/duty/RoleDuty.cs` | 09 | service | event-driven | their own `Deposit`, `DepositGear` | exact |
| `core/session/SessionRoster.cs` | 10, 13, 14 | service | CRUD | its own `AddParticipant` 35-64, `RemoveParticipant` 83-107 | exact |
| `core/population/RunPopulation.cs` | 13, 14 | service | event-driven | its own `Reserve` 92-114 | exact |
| `core/population/RunSuccession.cs` | 14 | service | batch | its own `Settle` 59-96, `Choose` 223-241 | exact |

### Client

| New/Modified File | Plan | Role | Data Flow | Closest Analog | Match |
| --- | --- | --- | --- | --- | --- |
| `F/saves/SaveStore.cs` (new) | 04 | service | file-I/O | `F/menu/LocalProfileStorage.cs` | role-match |
| `F/LocalFile.cs`, `F/RootPlaces.cs` | 04 | utility | file-I/O | themselves | exact |
| `F/saves/SaveService.cs` (new) | 05, 07, 08 | service | event-driven, batch | none in the game; `game/proofs/MainThreadGateway.cs` | partial |
| `F/setup/RunFlow.cs` (new) | 05 on | controller | event-driven | `F/campaign/OutcomeChoice.cs`; the code moves out of `F/FoundationRoot.cs` | role-match |
| `F/setup/RunExit.cs` (new) | 08 | store | event-driven | `F/campaign/OutcomeChoice.cs` | exact |
| `F/setup/LoadModel.cs`, `SetupModel.cs` (new) | 06, 11 | store | event-driven | `F/menu/RunMenuModel.cs` | exact |
| `F/setup/SetupRow.cs` (new) | 11 | model | transform | `F/menu/ControlsPageSpot.cs` | role-match |
| `F/setup/LoadScreen.cs`, `SetupScreen.cs` (new) | 06, 11 | component | request-response | `F/menu/RunMenuPanel.cs`, `F/menu/RunMenuControlsPane.cs` | exact |
| `F/setup/LoadingScreen.cs` (new) | 15 | component | event-driven | `F/campaign/surfaces/DefeatScreen.cs` | role-match |
| `F/menu/` in-run menu files | 05, 08, 16, 18 | store, component | event-driven | themselves | exact |
| `F/menu/` main menu and browser files | 06, 11, 12, 16, 18 | component | request-response | themselves | exact |
| `F/notices/NoticeLedger.cs` (new) | 07, 14 | store | event-driven | `F/camp/CampAlarmWatch.cs` | partial |
| `F/notices/NoticePanel.cs` (new) | 07 | component | event-driven | `F/camp/tabs/CampNotice.cs`, `F/campaign/surfaces/RallyPanel.cs` (wrapping) | role-match |
| `F/campaign/Outcome*.cs`, `surfaces/DefeatScreen.cs`, `OutcomeCard.cs` | 06, 11, 12 | store, component | event-driven | themselves | exact |
| `F/network/` protocol files | 12 to 15 | utility | request-response, streaming | `world-part` and `view-part` in `F/network/ProtocolFrame.cs` | exact |
| `F/network/DiscoveryCodec.cs`, `LanDiscoveryService.cs` | 12 | utility, service | pub-sub | themselves | exact |
| `F/session/SessionReason.cs` (new) | 12 | model | transform | enum plus `TextId` as in `F/campaign/OutcomeState.cs` | role-match |
| `F/session/` admission, lifetime, replica | 12 to 15 | controller | event-driven | themselves | exact |
| Frozen documents on a guest | 15 | service | streaming | `F/session/FoundationPublicWorld.cs` 96-167 | exact |
| `InventoryDocuments`, `FoundationAppearanceAssets`, `SplashView`, `CampBuildingFacts`, `GameSound` | 15 | utility | file-I/O | the `read` delegate of `RunDefinitions.Load` | role-match |
| `F/saves/OpenRunRecord.cs` (new) | 16 | service | file-I/O | `F/controls/ControlBindingFile.cs` | exact |
| `SoundPreferenceFile`, `ControlBindingFile` | 16 | service | file-I/O | themselves | exact |
| `F/campaign/TargetChoice.cs` and panel (new) | 17 | store, component | request-response | `F/campaign/RallyReach.cs`, `F/campaign/surfaces/RallyPanel.cs` | role-match |
| `F/hud/` panes and cover | 07, 19 | component | transform | themselves | exact |
| Theme and `F/style/` | 18 | config | transform | themselves | exact |

### Tests, tools and content

| New/Modified File | Plan | Role | Data Flow | Closest Analog | Match |
| --- | --- | --- | --- | --- | --- |
| Shared start step in `tools/lan-checks/`, `tools/gameplay-checks/` | 01 | utility | event-driven | `tools/gameplay-checks/run-menu.cjs` 24-46 | exact |
| New persistence drivers | 01, 05 to 21 | test | event-driven | `tests/scenarios/campaign-headless.cjs`, `campaign-headless-lan.cjs` | exact |
| Judges N-01, N-02 and samples | 01 | test | transform | `tests/scenarios/campaign-prohibitions.cjs` | exact |
| `tests/scenarios/persistence-inspection.cjs` (new) | 20 | test | batch | `tests/scenarios/campaign-inspection.cjs` | exact |
| `tools/game-tests/catalog.json`, `catalog.cjs` | many | config | batch | rows of group `campaign.headless` | exact |
| Tier 1 classes | all | test | request-response | `tests/verification/RunMenuModelTests.cs`, `SoundSettingsTests.cs`, `FoundationLanAdmissionTests.cs` | exact |
| `game/content/config/`, `schema/`, `data-*.cjs` | 02, 10 | config | file-I/O | `tools/asset-pipeline/cases/data-campaign.cjs` | exact |
| `text-data.cjs`, catalogs, packs | 02, 10, 18 | config | file-I/O | its own `CAMPAIGN_COPY` | exact |
| Scan for text in code | 18 | utility | batch | none | none |

## 2. Rules the Analyzers Force

Each item is a build error. The full text is in the [code index](../../../docs/code/README.md).

| Rule | Limit or correct form |
| --- | --- |
| Size | 500 lines per file and per type, 20 methods (constructors count), 15 fields (`const` and `static readonly` do not count) |
| Complexity and coupling | 25 per member; 40 coupled types per member, 95 per type |
| Arguments | Named everywhere, also in lambdas and calls of delegates: `_leave()`, `_start(obj: host)`, `publish(arg1: a, arg2: b)` |
| Comments | Only doc comments above members. None inside a body |
| Lines | 120 characters, continuation indent 8 |
| Types | One per file. A nested type is private. `partial` only for engine types. No primary constructor, `#region` or null-forgiving `!` |
| Variables | `var x = new T()`; an explicit type for everything else |
| Order of members | public, internal, private fields, private static methods, private methods |
| Folder | One lower-case word. The namespace follows it and must not repeat a type name |

**Forbidden by `build/BannedSymbols.txt`:** `DateTime`, `DateTimeOffset`, `Stopwatch`, `Environment.TickCount`, `Random.Shared`, `new Random()`, `Console`, `Thread.Sleep`, `Task.Wait*`, `Task.Result`, every awaiter `GetResult`.

So:
- The time of a save comes in as a number from the engine layer. `core/saves` and `SaveService` take it as an argument.
- No code waits for a worker by blocking. It looks into a queue once per frame.
- `Task.Run` and `ConcurrentQueue` are allowed.

**Seam between engine and rules:** `core` never opens a file. It takes `Func<string, int, byte[]?> read` (path, size limit). Frozen documents of a save use the same seam.

## 3. Files at Their Limits

Counts are lines / methods / fields, own count at the commit above. `#if` members count in every branch.

### Full: something must move out first

| File | Count | What moves out or what to change instead |
| --- | --- | --- |
| `F/FoundationRoot.cs` | 485 / 18 / 15, and 95 of 95 coupled types | Plan 05 moves start, join, return and quit to `RunFlow` in its own commit without a change of behavior. `Enter` keeps `TakeFixture` (269) and `ShouldFailEntry` (274) beside the real start |
| `F/RootScene.cs` | 310 / 20 / 15 | Nothing can be added. `Restore(directory)` 256-260 is changed in place. Notices and saves belong to `RunFlow` or a new owner like `F/RootCampaign.cs` |
| `F/menu/FoundationMenu.cs` | 302 / 20 / 14 | Move `Attach` and `Detach` (54-99) or `Advertise` (284-301) before a Load button or a setup screen |
| `F/menu/FoundationRunMenu.cs` | 351 / 20 / 14 | Only `Apply` 287-302 changes. A new page gets its own glue class |
| `F/menu/RunMenuPanel.cs` | 411 / 20 / 14 | Split a page group out, as `RunMenuControlsPane` did, before the Save entry |
| `core/snapshot/RunSnapshotCodec.cs` | 154 / 6 / 0, `Decode` at 40 of 40 coupled types | Split a private method out, as `RestoreCampaign` was. New record types go into it |
| `core/camp/RunCampPolicy.cs` | 493 / 19 / 0 | Move `Deposit` (95-132) or another whole block to a new class first |
| `core/camp/duty/UpkeepDuty.cs`, `HuntDuty.cs` | 499 and 493 lines | Do not touch, or split first |
| `core/content/JsonFields.cs` | 141 / 19 / 0 | `DefinitionFault` is its own type |
| `core/campaign/definitions/CampaignFields.cs` | 158 / 20 / 0 | Full by 08-04 |
| `core/campaign/CampaignChecks.cs` | 351 / 20 / 0 | Full by 08-06 |
| `core/camp/definitions/CampWorldReader.cs` | 389 / 20 / 0 | New reader class |
| `core/session/FoundationSession.cs` | 287 / 19 to 20 / 8 | At most one public call. Put the body in `SessionPersistence` or `RunResume` |
| `F/session/FoundationCoordinator.cs` | 370 / 16 / 15 | No free field. The kind of entry and the documents go to `FoundationHostAdmission`, `FoundationGuestReplica` or a new part |
| `F/hud/HudRunScene.cs` | 373 / 20 / 10 | No new method |
| `F/hud/FoundationSpectatorPanel.cs` | 340 / 20 / 14 | The waiting card needs a new class or an existing method changed |
| `F/world/FoundationWorldInput.cs` | 402 / 20 / 15 | Full |
| `F/automation/FoundationDiagnostics.cs` | 349 / 20 / 6 | New observation rows in a new class |
| `F/inventory/InventoryPanePointer.cs` | 498 / 20 / 15 | Full |
| `F/inventory/FoundationInventoryWorkspace.cs` | 480 / 20 / 13 | Full |
| `F/camp/tabs/FoundationCampWindow.cs` | 500 / 19 / 15 | Not one line free |

### Little room

| File | Count | Free |
| --- | --- | --- |
| `F/network/FoundationProtocol.cs` | 392 / 19 / 0 | 1 method. New frame checks go to `ProtocolFrame` (142 / 13 / 0) or a new class |
| `F/hud/FoundationSpectator.cs` | 389 / 19 / 11 | 1 method |
| `F/automation/FoundationDrawObserver.cs` | 428 / 19 / 13 | 1 method. Its lists of names can grow |
| `F/inventory/InventoryPaneExternal.cs` | 234 / 19 / 11 | 1 method |
| `F/hud/HudPaneVitals.cs` | 188 / 8 / 13 | 2 fields |
| `F/style/StyleTheme.cs` | 348 / 19 / 3 | 1 method |
| `core/inventory/RunStash.cs`, `RunInventory.cs` | 373 / 19 / 0 and 201 / 19 / 2 | 1 method each |
| `core/population/RunPopulation.cs` | 199 / 17 / 0 | 3 methods |
| `core/camp/duty/RoleDuty.cs` | 375 / 18 / 0 | 2 methods |
| `F/session/FoundationRunRequests.cs` | 350 / 17 / 10 | 3 methods |
| `F/camp/FoundationCampInteraction.cs` | 321 / 17 / 4 | 3 methods |
| `F/menu/RunMenuModel.cs` | 274 / 17 / 3 | 3 methods |
| `core/content/RunDefinitions.cs` | 381 / 16 / 0 | 4 methods |
| `core/snapshot/SnapshotPopulationValidation.cs` | 199 / 16 / 0 | 4 methods |
| `F/controls/ControlBindings.cs` | 196 / 15 / 1 | 5 methods |
| `F/campaign/surfaces/RallyPanel.cs` | 299 / 15 / 12 | 3 fields |
| `F/campaign/surfaces/SplashView.cs` | 283 / 14 / 10 | enough |
| `F/session/FoundationGuestReplica.cs` | 299 / 14 / 11 | 4 fields |
| `F/sound/players/GameSound.cs`, `F/hud/HudPaneCover.cs`, `HudPaneActions.cs` | 194 / 10 / 12, 285 / 13 / 12, 249 / 9 / 12 | 3 fields each |
| `F/session/FoundationConnectionLifetime.cs` | 265 / 10 / 9 | enough |

Plenty of room: `F/session/FoundationHostAdmission.cs` 233 / 9 / 2, `core/session/SessionRoster.cs` 211 / 13 / 2, `core/session/SessionPersistence.cs` 163 / 5 / 1, `core/session/SessionOpening.cs` 123 / 4 / 0, `F/campaign/CampaignWorkspace.cs` 181 / 10 / 6, `F/campaign/OutcomeChoice.cs` 66 / 3 / 3, `F/campaign/OutcomeState.cs` 144 / 9 / 0, `F/menu/MenuBrowserPane.cs` 183 / 8 / 6, `F/menu/MenuProfilePane.cs` 106 / 9 / 3, `F/RootCampaign.cs` 176 / 9 / 10, `F/session/FoundationView.cs` 141 / 5 / 0.

## 4. Where New Things Must Be Registered

| New thing | Register it in |
| --- | --- |
| Client file that touches the engine | A `Compile Remove` in `tests/verification/KingdomZombies.Verification.Tests.csproj` 14-27. Covered already: `Root*.cs`, `campaign/surfaces/**`, `Menu*Pane.cs`, `HudPane*.cs`, `InventoryPane*.cs`, `style/**`. Not covered: `F/setup/*Screen.cs`, `F/setup/RunFlow.cs`, `F/notices/NoticePanel.cs`. Add all lines in one plan, because an edit of this file selects every test group |
| Client file without the engine | Nothing. It is compiled into the tests by the pattern in line 11 |
| Top layer of the scene | `KeepInFront` in `F/campaign/surfaces/SurfaceContext.cs` 53-66; the list in `FoundationDrawObserver.cs` 173-175; `textLayers` in `tests/scenarios/survivors-rendered.cjs` 89-91; `F/hud/HudPaneCover.cs` 62-77 if it covers the HUD |
| Fixed control of the main menu scene | `_controlPaths` in `FoundationDrawObserver.cs` 71-76; focus order in `tools/gameplay-checks/menu-navigation.cjs` |
| Member of `RunPublication` or of the snapshot document | Capture, restore, install, validation, and the member count in `tests/verification/CampaignConvergenceTests.cs`; debug members in `CampaignFixtureTests` |
| Rule table read by the game | `RunDefinitions.DocumentPaths` 61-65, the embedded list in `core/KingdomZombies.Core.csproj`, the case script and its schema |
| Text key used in code | `text-data.cjs` and `RequiredIds` in `F/camp/FoundationCampCopy.cs` 22-116; the count is pinned in `CampCopyTests` |
| Driver | A row in `catalog.json`; its self-test in `repositoryControls` of `tools/game-tests/basic.cjs` 20-33 |
| Driver that kills the game | The allowed case IDs in `tools/lan-checks/terminal.cjs` 23 |
| Inspection rows | `handoffActivations` in `tools/game-tests/catalog.cjs` 319 |
| Edge | A test named `Phase09_E001_Description`; checked by `tools/game-tests/edge-check.cjs 09` |

## 5. Pattern Assignments

### 5.1 Engine-free model with a thin Godot panel

**Apply to:** `LoadModel` + `LoadScreen`, `SetupModel` + `SetupScreen`, `TargetChoice` + panel, notices, loading screen.

**Analog:** three files. `F/menu/RunMenuModel.cs` decides, `F/menu/RunMenuPanel.cs` draws, `F/menu/FoundationRunMenu.cs` connects them.

Model: the entries of a page are data, a key goes in, an action comes out (34-46, 111-147).

```csharp
internal static ImmutableArray<RunMenuEntry> EntriesOf(RunMenuPage page)
{
    return page switch
    {
        RunMenuPage.Main => [RunMenuEntry.Resume, RunMenuEntry.Sound, RunMenuEntry.Controls, RunMenuEntry.Leave,
            RunMenuEntry.Quit],
        ...
        RunMenuPage.Leave or RunMenuPage.Quit => [RunMenuEntry.Stay, RunMenuEntry.Confirm],
        _ => throw new ArgumentOutOfRangeException(paramName: nameof(page)),
    };
}

internal RunMenuAction Press(RunMenuKey key, long now)
```

Panel: the constructor builds all nodes once and only reports what was pressed (28-65).

```csharp
gateway.RequireThread();
_theme = ResourceLoader.Load<Theme>(path: "res://assets/ui/InspectionTheme.tres")
        ?? throw new InvalidDataException(message: "RUN_MENU_THEME_MISSING");
_overlay = new Control
{
    Name = "RunMenu",
    Theme = _theme,
    ZIndex = LayerZ,
    MouseFilter = Control.MouseFilterEnum.Stop,
    TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
    Visible = false,
};
root.AddChild(node: _overlay);
_overlay.SetAnchorsAndOffsetsPreset(preset: Control.LayoutPreset.FullRect);
_card = new PanelContainer { Name = "Card", CustomMinimumSize = new Vector2(x: CardWidth, y: 0) };
```

- Use containers, so a long text makes the card taller.
- `Show` (92-133) calls `_overlay.MoveToFront()` when the overlay is not the last child.
- The glue (`Present` 304-341) remembers which control had the focus and gives it back.
- A page with many fields becomes its own pane: `F/menu/RunMenuControlsPane.cs`, 189 lines.
- Put checks and text choice in the model. A class that touches the engine cannot be tested in Tier 1.

**Test:** `tests/verification/RunMenuModelTests.cs` 19-45.

### 5.2 State machine with given actions: `RunExit`, `RunFlow`

**Analog:** `F/campaign/OutcomeChoice.cs`, whole file. It gets its actions in the constructor and is called once per frame.

```csharp
internal void Step(CampaignRequest request, bool hosting, bool closed, bool busy)
{
    if (request is not CampaignRequest.None)
    {
        _next = request is CampaignRequest.NewRun ? hosting : null;
        _leave();
    }
    else if (busy)
    {
        _next = null;
    }
    else if (closed && _next is { } host)
    {
        _next = null;
        _start(obj: host);
    }
}
```

For `RunExit` the facts per frame are: save pending, save result, old session closed. The two ways out are given actions. Nothing waits in a loop.

**What moves into `RunFlow`** from `F/FoundationRoot.cs`: `Enter` 241-292, `JoinAddress` 308-344, `ShowWorld` 352-395, `ReturnToMenu` 422-444, `Quit` 446-454. `Quit` calls `Close` without a drain today. A host with guests must go through `RequestClose` of the coordinator (164).

### 5.3 File written safely

**Apply to:** `SaveStore`, rename, `OpenRunRecord`, profile preferences.

**Analog:** `F/LocalFile.cs` 14-35.

```csharp
internal static void Replace(string path, byte[] bytes, Action<string, string>? publish = null)
{
    string directory = Path.GetDirectoryName(path: path) ?? throw new IOException(message: "LOCAL_FILE_FOLDER");
    Directory.CreateDirectory(path: directory);
    string temporary = Path.Combine(path1: directory, path2: Path.GetFileNameWithoutExtension(path: path) + "."
            + Guid.NewGuid().ToString(format: "N") + ".tmp");
    try
    {
        using (var stream = new FileStream(path: temporary, mode: FileMode.CreateNew, access: FileAccess.Write,
                share: FileShare.None))
        {
            stream.Write(buffer: bytes);
            stream.Flush(flushToDisk: true);
        }

        (publish ?? Publish)(arg1: temporary, arg2: path);
    }
    finally
    {
        File.Delete(path: temporary);
    }
}
```

- `publish` is the seam for a test that makes the last step fail: `SoundSettingsTests.cs` 161-168 does that and then counts the files in the folder.
- A caller catches `IOException or UnauthorizedAccessException`, nothing wider. Copy the filter from `F/LocalSettingsFile.cs` 58.
- A killed game leaves a `.tmp` file. The save list must ignore it by its name.

**Folder checks and lock:** `F/menu/LocalProfileStorage.cs`. `Lock()` opens a lock file with `FileShare.None` and refuses links (`PROFILE_ROOT_LINK`, `PROFILE_FILE_LINK`). `Read` checks the size before it reads. IDs go through `Guid.TryParseExact` with format `N`. Copy all four into `SaveStore`.

### 5.4 Small JSON document

There are two kinds. Choose by what a broken file must do.

**A. Broken means default: `OpenRunRecord`, volumes, keys.** Analog `F/LocalSettingsFile.cs` with `F/controls/ControlBindingFile.cs` as its user.

```csharp
internal T Read<T>(string section, Func<JsonElement, T> read, T fallback)
{
    try
    {
        using JsonDocument? document = Load();
        return document is not null && SchemaOf(document: document) == _schema
                && document.RootElement.TryGetProperty(propertyName: section, value: out JsonElement found)
                && found.ValueKind is JsonValueKind.Object ? read(arg: found) : fallback;
    }
    catch (Exception error) when (error is IOException or UnauthorizedAccessException
            or InvalidOperationException)
    {
        return fallback;
    }
}
```

**B. Broken means a named error: session settings, rule tables, save header.** Analog `Read<T>` in `core/content/RunDefinitions.cs` 185-210.

```csharp
byte[]? bytes = read(arg1: path, arg2: MaximumDocumentBytes);
if (bytes is null || bytes.Length == 0 || bytes.Length > MaximumDocumentBytes)
{
    throw Invalid(field: "bytes");
}

_ = _utf8.GetCharCount(bytes: bytes);
using var document = JsonDocument.Parse(utf8Json: bytes,
        options: new JsonDocumentOptions { MaxDepth = 16 });
JsonElement root = document.RootElement;
CheckUniqueProperties(value: root);
Require(condition: StringComparer.Ordinal.Equals(x: Text(parent: root, field: "id"), y: id)
        && Integer(parent: root, field: "version", minimum: 1, maximum: 1) == 1, field: "header");
return parse(arg: root);
```

The order is fixed: size, encoding, depth, double names, header, fields. All faults become one `InvalidDataException` with the prefix `RUN_DEFINITION_INVALID <path>: `.

**Error with field, value and reason** (`DefinitionFault`): `core/campaign/definitions/CampaignFields.cs` 119-129.

```csharp
internal static InvalidDataException Refuse(string field, string value, string reason)
{
    return new InvalidDataException(message: field + ", value "
            + (value.Length > MaximumShown ? value[..MaximumShown] : value) + ", " + reason);
}
```

Use in a reader, `core/campaign/definitions/ProgressionReader.cs` 30-36:

```csharp
int graceDays = Whole(parent: root, field: "openingWaveFreeDays", minimum: 0, maximum: 1000);
int firstNight = Whole(parent: root, field: "firstScheduledNight", minimum: 1, maximum: 1001);
if (firstNight != graceDays + 1)
{
    throw Refuse(parent: root, field: "firstScheduledNight",
            reason: "must be the night after the openingWaveFreeDays");
}
```

The older `JsonFields.Invalid` (115-118) gives the field name only. Plan 10 changes that.

**Limit of 600 seconds:** `RunDefinitions.MaximumDurationSeconds` (21) is used in `JsonFields.Milliseconds` 19-23, `CampaignFields.Time` 71-75, four camp work classes and `SnapshotPopulationValidation` 168. A field that allows 1800 needs a call with its own maximum. Do not raise the constant.

**Player limit:** `PlayerLimit` exists in the definitions, but the number 4 also stands in `RunPopulation.cs` 94, `FoundationSnapshot.cs` 38 and 69, `FoundationProtocol.cs` 337, `DiscoveryCodec.cs` 46 and `FoundationMenu.cs` 46.

**C. Header with a compressed body: `SaveContainer`.** Analog `F/network/FoundationWireFrame.cs` 14-81. It writes marker bytes, a version, a flag and the unpacked length, then the body. Its reader checks the unpacked length against a limit before it unpacks, and then demands an exact end:

```csharp
byte[] decoded = new byte[length];
using var decoder = new BrotliDecoder();
OperationStatus status = decoder.Decompress(source: body, destination: decoded,
        bytesConsumed: out int consumed, bytesWritten: out int written);
if (status != OperationStatus.Done || consumed != body.Length || written != length)
{
    throw new InvalidDataException(message: "FRAME_BROTLI");
}

return decoded;
```

Take this order of checks. Do not take its limit of 32768 bytes or its class: it belongs to the network. The format is decided in 09-RESEARCH.md (line 178): gzip and SHA-256, not Brotli. A `GZipStream` does not stop at a limit by itself, so read at most the length from the header plus one byte. The list of saves reads the header only, never the body.

### 5.5 Pin and restore a run

**Analog:** `core/session/SessionPersistence.cs` 27-37. Take the immutable document under the lock, encode it outside.

```csharp
internal byte[] CaptureRunSnapshot()
{
    RunSnapshotDocument document;
    lock (Gate)
    {
        _owner.Roster.RequireActive();
        document = CaptureRunDocument();
    }

    return RunSnapshotCodec.Encode(document: document);
}
```

- `RunPin` returns the document itself, so `Encode` can run on the worker.
- `TryRestoreRunSnapshot` 39-64 shows the catch list of a restore. It keeps the definitions of the running session. A load with frozen tables needs a new way in beside it.
- About 54 test files use these two calls. Keep both meanings.
- The document options are strict (`RunSnapshotCodec.cs` 108-113): no double names, no unknown members, no null where none is allowed. Use the same options for the save header.

### 5.6 Background worker with a queue read on the main thread

**There is no production worker in `core` or `game/foundation` today.** `SaveService` is the first. `ClothSheet` "Thread" is cloth, not a thread.

**Nearest allowed pattern:** the proof code. Producer, `game/proofs/ProofSequence.cs` 103-104:

```csharp
_worker = Task.Run(action: () => Gateway.Enqueue(lifetime: _first, value: 99,
        apply: value => _first.Value = value, barrier: _barrier));
```

Reader on the main thread, `game/proofs/MainThreadGateway.cs` 32-50:

```csharp
internal void Drain()
{
    RequireThread();
    int count = _queue.Count;
    for (int index = 0; index < count && _queue.TryDequeue(result: out (LifetimeToken Lifetime, int Value,
            Action<int> Apply, ManualResetEventSlim? Barrier) item); index++)
    {
        ...
        if (item.Lifetime.IsOpen)
        {
            item.Apply(obj: item.Value);
        }
    }
}
```

Rules for `SaveService`:
1. Give it its own `ConcurrentQueue<SaveResult>`. The queue of the gateway carries an `int`. Do not extend the proof type.
2. Do in the frame: pin the document, read the clock, choose the file name. Do in the worker: encode, compress, hash, `LocalFile.Replace`.
3. The worker touches no engine object, no session and no field that the main thread writes. It gets its values as arguments.
4. The worker catches the known errors and always queues a result. A lost result would leave `RunExit` waiting for ever.
5. Give each job a number. The main thread compares it, as the lifetime does above, so a late result of an old run changes nothing.
6. One job at a time. A second request waits as one pending job.
7. No blocking wait, also not at quit: `Task.Wait`, `Task.Result` and `GetResult` are banned. The exit goes on in the frame that reads the result.
8. Give the start of the job as a delegate to the constructor, so a Tier 1 test runs it at once or holds it back.

### 5.7 New protocol message

**Apply to:** documents in parts, reasons, name of the previous survivor, build facts.

1. **Kind and limits in one place.** `F/network/ProtocolFrame.cs` 16-38. A kind that needs a frame stands in both lists.

```csharp
if (envelope.Game is not { } frame)
{
    return envelope.Kind is not ("action" or "action-result" or "view-part" or "view-revoke" or "world-part");
}
...
return envelope.Kind switch
{
    ...
    "state" or "baseline" => StateFrame(frame: frame),
    "world-part" => ValidPublicPart(frame: frame),
    _ => false,
};
```

2. **Check of one part**, `ValidPublicPart` 120-127: every unused field must be empty, and the part number must lie inside its limit.

```csharp
if (frame.Body is not { } header || frame.Epoch != 0 || frame.View != 0 || frame.Token != 0
        || frame.Scope.Length != 0 || !NoActionFields(frame: frame) || frame.Rows.IsEmpty
        || frame.Parts is < 1 or > FoundationPublicWorld.MaximumParts || frame.Part >= frame.Parts)
{
    return false;
}
```

3. **Encoder:** `FoundationProtocol.EncodeView` 97-127 fills parts up to `MaximumBytes - NativeHeaderBytes` (32768 - 8). `Encode` 31-40 throws `WIRE_SIZE` above it.
4. **Decoder:** `Decode` 69-95 checks the size, then the version, then the exact set of 14 names with `Shape`. A new field of the envelope changes `Shape`, every peer and `Version` (now 8).
5. **Collecting parts:** `F/session/FoundationPublicWorld.cs` 96-167. Copy the limits and the reset when a new set starts.
6. **Dispatch:** `FoundationHostAdmission.ReceiveHost` 31-84, `FoundationGuestReplica.ReceiveGuest` 39-100.
7. **Test:** `tests/verification/FoundationLanAdmissionTests.cs` 17-51 with `FoundationHarnessConnection`: put an envelope in, call `Update`, read `Sent`. No network.

Places that change with it:
- `InstallBaseline` 269-298 sends `ack` at once (294). Plan 15 must hold it back until the documents are whole. The limit for joining runs in that time.
- `ReceiveHost` ignores an unknown kind of a bound guest without counting it. Plan 12 wants it counted, so the last `else` must be added.
- `LanDiscoveryService.cs` 56 has the version inside the query text `"KZ8?"`. An old host does not answer a new query, so it cannot be shown as incompatible unless this changes.
- `CampWireTests` pins the version.
- The join limit 30000 stands three times: `FoundationConnectionLifetime.cs` 177 and `FoundationHostAdmission.cs` 101 and 225. Plan 12 reads it from the session settings once.

### 5.8 Reason as a code, text at the edge

**Analog:** `F/campaign/OutcomeState.cs` 46-54 maps an enum to a request, and its `TextId` maps a state to a text key. Its private `Dated` (140-143) shows a text with a value:

```csharp
return copy.Format(id: id, arguments: CampCopyArgument.Integer(name: "day", value: day ?? 0));
```

`SessionReason` is an enum on the wire side. A separate method maps it to a key. Behavior (which screen, which focus) compares the enum, never the text.

### 5.9 Debug switch read once

**Analog for a folder:** `F/RootPlaces.cs` 13-20. The save folder is `<profile root>/saves`, so no new variable is needed.

```csharp
string directory = Path.Combine(path1: OS.GetUserDataDir(), path2: "profiles");
#if DEBUG
directory = System.Environment.GetEnvironmentVariable(variable: "KZ_PROFILE_ROOT") ?? directory;
#endif
return directory;
```

**Analog for a fault:** `ShouldFailEntry` in `F/session/FoundationCoordinator.cs` 189-196. The whole method is inside `#if DEBUG`, and the value must match the nonce of the run, so a variable left over on a computer does nothing.

- Read it once at start and pass a value or a delegate on. Do not read a variable per frame.
- `F/automation/FoundationAutomation.cs` is not in a release build. Every use of it stands inside `#if DEBUG`.
- `FoundationObservationScope.Directory()` checks folder, nonce and root. Use it for each switch that writes files.

**`fixture-step` in plan 01:** `F/session/FoundationFixtureEntry.cs` 63 refuses it when `FixtureName` is null, so runs that start from a save or from the settings screen cannot be stepped. Open only this action, and only while `FixtureOwned()` is true. Keep the limit of 180000 ms (71). `DeliverFixture` in `FoundationAutomation.cs` 186-201 throws `DRIVER_ACTION` in the driver when the answer is false.

### 5.10 Notices

**Once per event:** `F/camp/CampAlarmWatch.cs` 21-37. It keeps the last seen value per run and gives no news for the first one.

```csharp
if (run is null || alarm is not { } now || now == _seen)
{
    return null;
}

bool first = _seen is null;
_seen = now;
return first ? null : now ? "camp.bell.active" : "camp.bell.ended";
```

`NoticeLedger` copies the reset per run and the rule for the first value, so a guest that joins gets no old news. The stack, the times and the kinds are new code. Keep them in the engine-free class; `now` is an argument.

**Drawing:** `F/camp/tabs/CampNotice.cs` 31-55. It holds one label. Take the slot, the style and the removal by time. Do not take "a new text replaces the old one". Long texts must wrap: copy the wrapping of `F/campaign/surfaces/RallyPanel.cs`, not of `StyleDecor.Notice`.

**Owner:** `F/RootCampaign.cs` (`Observe` 105-128, `Route` 147-150, `Reset` 152-164) with `SurfaceContext`.

### 5.11 Rule files with a second reader (plan 15)

These read the packaged file and would ignore the frozen documents of a run:

| Reader | Lines | Files |
| --- | --- | --- |
| `F/inventory/InventoryDocuments.cs` | 14-15 | items, combat |
| `F/world/FoundationAppearanceAssets.cs` | 97-101 | structures, towers, inventory, buildings |
| `F/campaign/surfaces/SplashView.cs` | 94 | zombies |
| `F/camp/CampBuildingFacts.cs` | 18 | buildings |
| `F/sound/players/GameSound.cs` | 146 | buildings |

Give each the same `Func<string, int, byte[]?>` that `RunDefinitions.Load` takes. Pictures, sounds and texts stay packaged. A cache must be cleared when the run changes. `F/RootResources.cs` 18-38 is the packaged source. It skips a missing file without an error, and the core reports it later.

### 5.12 Roster, control and return

- `core/session/SessionRoster.cs` 27-29 `HasPlace` asks for a free survivor. A guest who joins as a spectator needs that condition gone, and `Availability_EachState_SaysWhetherAGuestGetsAPlace` in `FoundationLanAdmissionTests.cs` 57-64 has a row "no free survivor" with "Unavailable" that must change.
- `core/population/RunPopulation.cs` 92-114 `Reserve` takes the first candidate. The random choice exists in `RunSuccession.Choose` 223-241 (saved seed and draw position; one candidate draws nothing). Use that one, so the result is the same after a load.
- `RunSuccession.Check` 165-169 demands a death. A player who joined without a survivor has none.
- `core/snapshot/SnapshotPopulationValidation.cs` 56-64 refuses a participant with neither control nor a death.
- `RemoveParticipant` 83-107 is the place to keep who had which survivor.

### 5.13 Headless driver

**Analog:** `tests/scenarios/campaign-headless.cjs`. Start of a run, `tests/scenarios/survivors-headless.cjs` 99-107:

```javascript
async function enter(state, role, mode = null) {
  const peer = await launch(state, role);
  seed(peer, mode);
  await activate(state, peer, role === 'host' ? 'Menu/Host' : 'Menu/Start');
  const first = await observe(state, peer, row => row.ready && row.survivors.FixtureName === mode,
    role + ' current initial authority');
  assert(!fs.existsSync(path.join(peer.directory, 'fixture.request')), 'owned fixture request was consumed');
  return {peer, first};
}
```

What every driver exports (end of `campaign-headless.cjs`):

```javascript
module.exports = {
  open: native.open, reset: state => resetRow(state), close: state => closeCampaign(state), budgetMs, cases,
  endFiles: native.endFiles,
```

- `cases = tracked({...})` maps the catalog ID to its function.
- Time limit of a row: 1.4 times the slowest measured pass, rounded up to 10 s, at least 60 s.
- Every wait has a limit and a name. Every time step obeys `nextStep`. Use the exported `helpers`; do not copy them.
- **Restart with the same files:** `launch(context, role, port, retainedRoot)` in `tools/lan-checks/network.cjs` 85. It makes the folder of the role and fails if it exists, so a second start needs a new role name and the `profileRoot` of the first peer.
- **Real kill:** `terminateExpected(peer, caseId, reason)` in `tools/lan-checks/terminal.cjs` 50. The ID must be in the list in line 23.

**Shared start step (plan 01).** Plan 11 puts the settings screen between "Start" and the run. These places press the menu buttons on their own today:

| File | Lines |
| --- | --- |
| `tools/game-tests/headless.cjs` | 289, 618 |
| `tools/lan-checks/network.cjs` | 209, 252, 311, 405, 421, 435 |
| `tools/lan-checks/scenarios.cjs` | 47, 49, 382 |
| `tools/lan-checks/terminal-fixture.cjs` | 16 |
| `tests/scenarios/camp-headless.cjs` | 277 |
| `tests/scenarios/survivors-headless.cjs` | 102 |
| `tests/scenarios/survivors-rendered.cjs` | 416, 445 |
| `tests/scenarios/camp-solo.cjs` | 632, 1906 |
| `tests/scenarios/survivors-drivers.test.cjs` | 81, 197, 832, 837, 956 |

Model for one shared path: `leaveRun` with `LEAVE_STEPS` in `tools/gameplay-checks/run-menu.cjs` 24-46. It counts key presses from the end of the menu, so Leave and Quit must stay the last two entries.

**Catalog row:** copy `campaign.headless.nights`. Fields: `id`, `adapter`, `group`, `runGroup`, `order`, `owner`, `tier`, `title`, `requirements`, `sourceIds`, `importance`, `rationale`, `tags`, `procedure`, `driver`, `setup`, `actions`, `expected`, `reset`, `roles`, `evidence`, `phaseEnd`. A window row has tier 3, `needsGameWindow` and `freshProcessReason`. A planned four-player row has `status: "planned"`, `variantOf` and owner 11.

**Self-test:** `tests/scenarios/campaign-drivers.test.cjs` tests what the driver decides without a game.

### 5.14 Judge with a good and a bad sample

**Analog:** `tests/scenarios/campaign-prohibitions.cjs` 41-48. A sample with a missing part is a violation, never "nothing wrong found".

```javascript
const judge = (shape, rule) => subject => lacks(subject, shape) ?? rule(subject) ?? null;
const first = (list, violation) => {
  for (const [index, entry] of list.entries()) {
    const found = violation(entry, index);
    if (found) return found;
  }
  return null;
};
```

Samples: `tests/scenarios/campaign-prohibitions/<rule>.good.json` and `.bad.json` with `rule`, `source`, `note`. The note of the bad one ends with ` The rule answers: ` and the exact answer. The test (`campaign-prohibitions.test.cjs` 70-94) checks the answer and that both samples differ in exactly one place. `GSD_PROHIB_SUBJECT` points it at one other file. For N-01 and N-02 make a folder and a test of their own, because the campaign test counts exactly eight rules.

### 5.15 Content table

**Analog:** `tools/asset-pipeline/cases/data-campaign.cjs`. `session-save.json` (DT-16), `presentation.json` (DT-17) and `local-preferences.json` (DT-25) are already in it (163-185). The baseline stands a second time in the script, so a change goes into both.

One field of the schema, made by `fieldsFor` 57-64: `id`, `path`, `type`, `meaning`, `unit`, `default`, `allowed`, `dependencies`, `source` (document, section, exact sentence of the specification), `referenceKind`. For these three tables it stands inside the file as `fieldDocumentation`; the others have `content/schema/fields-*.json`.

Order of one content change, in one plan:
1. Merge `dev`.
2. Edit the specification, the tables, the case scripts and `text-data.cjs`.
3. Renew `SOURCE_PINS` (line 33) of each changed section, the pins of `data-foundation.cjs` and `data-camp.cjs`, and `sourceSha256` in `fields-foundation.json` and `fields-items-combat.json`.
4. Correct the total of fields in `fieldUnion` of `text-data.cjs` (now 5139, twice). Added or removed fields change it.
5. `node src/godot-game/tools/asset-pipeline/cases/text-data.cjs --author`. Commit.
6. `node src/godot-game/tools/verification/asset-bindings.cjs --write` in its own commit. It refuses other open changes.
7. `--check` of the same script (4 seconds).

The pull request check stays green with stale pins, so step 7 is the only quick proof. A sentence of the specification that a field quotes must keep its exact words or be changed in the script.

Other readers of these three tables: `core/content/CompletedIndexReader.cs`, `core/content/ObligationSources.cs`, `F/sound/SoundVolumes.cs`, `game/inspection/SessionLayouts.cs`, `game/inspection/data/DataTextSource.cs`, `cases/audio.cjs`, `cases/ui-session.cjs`.

### 5.16 Text key from the script to the screen

1. Add the key to a block in `tools/asset-pipeline/cases/text-data.cjs`. `COPY` 17-43 already has keys that start with `save.` and `session.`; look there first. A new block follows `CAMPAIGN_COPY` with `campaignRow` 241, which checks the singular.
2. A new placeholder gets its kind in `TYPES`. A text with `{count}` needs a singular: `{text: '...', one: '...'}`.
3. Run `--author`. It writes `en.json`, `expanded.json`, the pack and `fields.md`.
4. Add the key to `RequiredIds` in `F/camp/FoundationCampCopy.cs` 22-116 and correct the count in `CampCopyTests`.
5. Use it: `copy.Text(id: "...")` without placeholders, `copy.Format(id:, arguments:)` with them. `Text` throws for a key with placeholders or a plural.

`RootScene` loads the catalog once (55). Pass `RootScene.Copy` on. A second loader costs a coupled type in `FoundationRoot`.

### 5.17 Unit test with a shared fixture

```csharp
[Trait("Tier", "1")]
public sealed class RunMenuModelTests
{
    /// <summary>Escape steps back page by page to the entry that opened it, then closes; it never acts.</summary>
    [Fact]
    public void RunMenu_Escape_StepsBackAndNeverLeaves()
```

- **There is no `IClassFixture` in the project.** Something costly is a `Lazy` in the class, `tests/verification/CampaignConvergenceTests.cs` 430-437:

```csharp
private static readonly Lazy<RunDefinitions> _definitions = new(valueFactory: () => RunDefinitions.Load(
        read: SurvivorsLoadTests.Resource));
private static readonly Lazy<byte[]> _squad = new(valueFactory: () => Squad().CaptureRunSnapshot());
```

- Put it in a class that has the trait. A helper file without a trait selects all test groups.
- **A changed table:** `CampDefinitionsTests.RejectChange` 461-469 (internal) replaces one text in one file and expects the path and the field in the message.
- **Same result after a load:** `CampCoherenceTests.Restore` 755 and `LockStep` 766 (both internal).
- **Files:** `SoundSettingsTests.cs`, own folder per test, faults through `publish`.
- **Timing-sensitive class:** the collection `CampSerialGroup`.

## 6. Shared Patterns

| Concern | Source | Apply to |
| --- | --- | --- |
| Main thread only | `_gateway.RequireThread();` as first line of each engine method | every panel and engine owner |
| Time | `long now` as argument, from `Time.GetTicksMsec()` in the root | notices, guards, limits |
| Late first press | `OutcomeState.Guard` 35-40 (buttons open 500 ms later) | screens that appear by themselves |
| Texts compare | `StringComparer.Ordinal.Equals(x:, y:)` | everywhere |
| Host rights | the host calls the session; a guest message for a host action is refused | Save, Load, Continue |
| Messages of errors | a fixed code in capitals, then the detail | core and files; never shown to a player |

## 7. Conventions that Broke Builds or Tests in Phase 8

| What happened | Correct form |
| --- | --- |
| A release build failed: code read a member of `FoundationAutomation` outside `#if DEBUG` (08-32). `basic.strict-build` builds Debug only | Put each use inside `#if DEBUG`. Plans with debug switches build Release once |
| `RunSnapshotCodec.Decode` went over 40 coupled types | Split a private method out before adding a record |
| `FoundationRoot` went over 95 coupled types and 15 fields (08-30) | Take a type out before one goes in |
| `CampaignFields` and `CampaignChecks` were full (08-04, 08-06) | A new class for new checks |
| Two types in one file | Plan one more file for each enum and record |
| Checks in `campaign/surfaces/` could not be tested (08-30) | Put them into an engine-free class one folder up |
| A new member of `RunPublication` was missed in a copy | Make it a required constructor argument, so the compiler finds all places |
| New namespaces or dependencies broke the architecture tests | Run `ArchitectureRuleTests`, `NamespaceRuleTests`, `EngineBoundaryTests` once after they appear (about 5.5 minutes) |
| Two builds in one worktree locked each other (08-01) | One build or test run at a time |
| `GODOT_MISSING` (08-44) | Set `KZ_GODOT` in the same command |
| A long notice ran out of its box (08-29) | The caller wraps the text. The label style adds 7 px per line |

## 8. Wrong Analogs

| Do not copy | Why |
| --- | --- |
| `F/LocalSettingsFile.cs` for saves or rule tables | A broken file silently becomes the default. A save must say what is wrong |
| `game/proofs/MainThreadGateway.Enqueue` for save results | It carries an `int` and belongs to the proofs |
| `F/FoundationCopy.cs` | It finds the meaning of a reason by the start of an English sentence |
| `Farewell` in `F/campaign/OutcomeState.cs` | Compares `"The host ended"`. It must read the reason code |
| `Recover` in `F/menu/FoundationMenu.cs` 161-175 | Chooses the focus by `message.Contains("profile")` |
| `F/menu/RunMenuCopy.cs`, `F/controls/ControlCopy.cs`, `FailureReason` in `F/menu/LocalProfileService.cs` | Player texts in code. Plan 18 removes them |
| `FoundationMenu.Advertise` 284-301 and `JoinSelected` 43-52 | Fixed port 47778, name built from the profile, fixed 4 |
| `RunPopulation.Reserve` for the choice of a survivor | Takes the first one, not a random one |
| `RunCampPolicy.Deposit` as a model for a safe transfer | A null result keeps the cargo, but an invalid inventory that is not null is accepted |
| `ReferenceEquals` in `RunSavedLayout.AllowsContinuation` 61 | Means "same object". After a load the objects are always new |
| `CampNotice` for a stack | It replaces the old notice |
| `FoundationRoot.Quit` for leaving with a save | Closes at once without telling the guests |
| `F/RootResources.cs` for frozen documents | Skips a missing file without an error |
| `ClothSheet` "Thread" | Cloth |
| `docs/` or research tables for DT-12 and DT-13 | One research table swaps them. In the code zombies is DT-12 and zombie-loot is DT-13 |

## 9. Points Where the Plan Cut Does Not Fit the Code

1. **Plan 01:** `fixture-step` works only in a run with a fixture name (5.9).
2. **Plan 05:** the worker is the first of the game. Its tests need a delegate that starts the job (5.6).
3. **Plan 07:** `SurfaceContext.KeepInFront` knows two top layers. A notice above the in-run menu loses its place in the child order unless it is added.
4. **Plans 05 to 21:** each driver that kills the game needs its ID in `terminal.cjs` 23.
5. **Plan 10:** the 600 second limit sits in shared readers. A field with 1800 needs its own call (5.4).
6. **Plan 12:** the discovery query contains the protocol number, and unknown kinds of bound guests are not counted (5.7).
7. **Plan 13:** `HasPlace` and the snapshot validation refuse a player without a survivor (5.12).
8. **Plan 15:** the guest confirms the baseline at once (5.7).
9. **Variable for saves:** the test research proposes `KZ_SAVE_ROOT`. The decision in 09-RESEARCH.md is `KZ_PROFILE_ROOT` with the folder `saves`.
10. **Plans 02 and 10:** the total of 5139 fields in `text-data.cjs` is pinned and changes with every added field.

## 10. No Analog Found

| File or part | Role | Data Flow | Reason |
| --- | --- | --- | --- |
| `SaveService` worker | service | batch | No worker in the game. Use 5.6 |
| Stack of notices with times and kinds | store | event-driven | Only single notices exist |
| Scan for player texts in code | utility | batch | No such script. Register it like the other checks in `basic.cjs` |

## Metadata

**Analog search scope:** `core/`, `game/foundation/`, `game/proofs/`, `multiplayer-abstractions/`, `tests/`, `tools/`, `game/content/`, Phase 8 summaries.
**Method:** reading only. No build, test or game was run for this file. Counts come from a small script and match the client research table where both name a file.
**Pattern extraction date:** 2026-12-29
