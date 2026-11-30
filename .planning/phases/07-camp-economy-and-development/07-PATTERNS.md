# Phase 7: Camp economy and development - Pattern Map

**Mapped:** 2026-11-30 (replaces the stale 2026-11-18 map, which pointed at pre-Phase-6 code and old paths)
**Tree:** `feature/07-camp-economy-and-development` @ `2390d88`. All paths are relative to the checkout root and git-tracked; all game paths are under `src/godot-game/`.
**Files analyzed:** 62 (34 new, 28 modified shared files)
**Analogs found:** 60 / 62 (2 have no direct analog: camp clock/dawn-event section and the production audio cue player)

Line numbers were read on this revision. They drift as soon as the seam plans land, so plans should cite the method/member name next to each line number.

## File Classification

Abbreviations: `core/` = `src/godot-game/core/`, `gf/` = `src/godot-game/game/foundation/`, `tv/` = `src/godot-game/tests/verification/`, `ts/` = `src/godot-game/tests/scenarios/`, `gt/` = `src/godot-game/tools/game-tests/`.

### Core (pure, internal, R-34: no new public type)

| New/Modified file | Role | Data flow | Closest analog | Match |
|---|---|---|---|---|
| `core/FoundationSession.cs` (M) | root/single writer | request-response + step | itself: `RunPublication` (:1034-1060), `TryPublish` (:958-993), `FinishStep` (:860-877), `MovementControl` (:928-939), `ConsumeFood` (:584-627), receipt journals (:703-770) | exact |
| `core/RunCamp.cs` (N) | model (aggregate) + tick order | transform/batch | `core/RunSuccession.cs` `State`/`Frame` records (:401-433) | role-match |
| `core/RunCamp<Section>.cs` (N; Clock, Territory, Structures, Orders, People, Plants, Wildlife, Guards) | model + pure Advance | transform | `RunSuccession.State` (:401-418) for state; `RunFood.Prepare` (`core/RunFood.cs:8-46`) for pure candidate-building | role-match |
| `core/RunCampActions*.cs` (N) | service (command handlers) | request-response | `core/RunFood.cs` (Prepare + Status enum + Request/Result) and `FoundationSession.ConsumeFood` (:584-627) | exact |
| `core/RunCampDefinitions.cs` (N) | config reader | file-I/O | `core/RunDefinitions.cs` `Load` (:73-86), `ReadVitals` (:236-254), helpers `Field/Array/Flag/Require` (:520-560) | exact |
| `core/RunDefinitions.cs`, `core/KingdomZombies.Core.csproj` (M) | config | file-I/O | `DocumentPaths` (:50-51), path consts (:88-93), `<EmbeddedResource>` (csproj :16) | exact |
| `core/RunSnapshotDocument.cs` (M) | DTO | file-I/O | `SuccessionData` (:282-288), optional-member precedent (:130-134), `LocationKind` (:23) | exact |
| `core/RunSnapshotCodec.cs` (M) | codec/validator | transform | `Decode` (:21-56), `Capture` (:58-81), `ValidateRun` (:111-122), `ValidateSuccession` (:369-390), `Capture/Restore(Succession)` (:1084-1101), `ValidSurvivor` (:169-188) | exact |
| `core/RunProjections.cs` (M) + `core/RunProjections.Camp.cs` (N partial) | projection | request-response | `Public` (:31-78), `Dispatch` (:141-173), `Food` handler (:575-582), partial `core/RunProjections.Hud.cs` | exact |
| `core/RunWorld.cs` (M) | model | transform | `Defense` (:249-267), `CoordinatesValid` (:166-175), `Foundation`/`DefaultRanges` (:41-46) | exact |
| `core/RunLocomotion.cs` (M) | utility (movement) | transform | ±59000 clamp segments (:115-125, also :190, :237) | exact |
| `core/RunProjectiles.cs`, `core/RunDamage.cs`, `core/RunCombat.cs` (M) | service (combat) | event-driven | `Launch` (:11-33), defense contacts (:159-170), `Apply` (:182-201) | exact |
| `core/RunStash.cs`, `core/RunPopulation.cs`, `core/RunInventory*.cs` (M) | service (items/pop) | CRUD | `RunStash.AddStartingStack` (:23-31), `FindStashCell` (:158-175), `RunPopulation.Add` (:125-129) | exact |
| `core/RunCombatFixture.cs` (M, DEBUG) | test fixture | event-driven | itself (:18-35 mode whitelist + `TryAddHostile`) | exact |
| `core/FoundationSnapshot.cs` (M, public) | model | — | bounds literal at :68 only (no new public member) | exact |

### Godot adapter (`gf/` only; any other folder fails `evidence.cjs` and `SELECTION_UNKNOWN_IMPACT`)

| New/Modified file | Role | Data flow | Closest analog | Match |
|---|---|---|---|---|
| `gf/FoundationProtocol.cs` (M) | protocol/allowlist | request-response | `Version` (:18), `ValidateWorld` (:42-45), `KnownAction` (:295-300), `ValidScope` (:302-306), public part header (:547), `ValidatePublicRow` (:557-569), `Shape` (:652-665) | exact |
| `gf/FoundationCampProtocol.cs` (N, engine-free, linked into tests) | protocol table | transform | `ValidatePublicRow` field arrays (`FoundationProtocol.cs:559-567`) | role-match |
| `gf/FoundationPublicWorld.cs` (M) | transport | streaming | `_collections` (:83), `Header` (:121-131) | exact |
| `gf/FoundationViewInbox.cs`, `gf/FoundationCoordinator.RunWire.cs` (M) | transport | request-response | `ReadRunRender` (:69-95), `RequestRunWindows` (:97), `ReceiveRunAction` (:236), `DispatchPeerAction` (:285) | exact |
| `gf/FoundationAutomation.cs` (M, DEBUG) | test driver hook | request-response | kind whitelist (:190-193), `fixture.request` 1–16 bytes (:42-50) | exact |
| `gf/FoundationCampInteraction.cs` (N, engine-free) | view model | event-driven | `gf/FoundationInventoryInteraction.cs` (:11-50) | exact |
| `gf/FoundationCampWindow*.cs` (N partials: Stash/People/Food/Main tabs) | component (presenter) | request-response | `gf/FoundationInventoryWorkspace.cs` (:14-60) + `.Layout.cs` (:32-160) | exact |
| `gf/FoundationCampLayout.cs` (N, extracted helpers) | utility (layout) | — | private helpers in `FoundationInventoryWorkspace.Layout.cs` (`Bounds` :32, `Flow` :76, `Compact` :91, `Caption` :110, `ScrollFlow` :120, `ButtonAt` :131, `LabelAt` :141) | exact |
| `gf/FoundationSitePanel.cs` (N) | component | request-response | same as camp window (right-docked variant) | role-match |
| `gf/FoundationCampWorld.cs` / structure, plant, wildlife, portal, work-cue presenters (N) | component (world) | streaming | `gf/FoundationView.cs` `ProjectRoster` (:14-40) static presenter with gateway param; art loading `gf/FoundationAppearanceAssets.cs` (:25-60) | role-match |
| `gf/FoundationCampCopy.cs` (N) — TXT-01 reader | utility | file-I/O | `gf/FoundationCopy.cs` (call shape) + `FoundationAppearanceAssets.Required(path)` (Godot `FileAccess` reading packaged JSON) | partial |
| `gf/FoundationCampAudio.cs` (N) | component (audio) | event-driven | none in production (only `game/inspection/AudioPreview.cs`, which production must not reference) | none |
| `gf/FoundationHud.Live.cs`, `gf/FoundationHudState.cs` (M) | component + engine-free state | streaming | `Observe` (Live :29-40), `FoundationHudState.Read` (:51-60) | exact |
| `gf/FoundationRoot.cs`, `gf/FoundationWorldInput.cs`, `gf/FoundationInput.cs` (M) | composition/input | event-driven | ctor wiring (`FoundationRoot.cs:16-33`), slot `WorkspaceInput` (:220), `IWorkspace` (`FoundationInput.cs:16-19`), `HandleWorkspace` (`FoundationWorldInput.cs:100-166`) | exact |
| `gf/FoundationView.cs`, `gf/FoundationSpectator.cs`, `gf/FoundationWorld.tscn`, `gf/FoundationNativeRegression.cs` (M) | presenter | — | camera clamp `FoundationView.cs:89`, `FoundationSpectator.cs:356`, ±59000 at `FoundationNativeRegression.cs:263` | exact |

### Tests, drivers, catalog, content

| New/Modified file | Role | Data flow | Closest analog | Match |
|---|---|---|---|---|
| `tv/Phase07<Feature>Tests.cs` (N, ~12 classes, E001–E168) | test (Tier 1) | — | `tv/Phase06StashTests.cs` (:1-60) | exact |
| `tv/Phase07CampInteractionTests.cs` (N, engine-free model) | test | — | `tv/Phase06InventoryInteractionTests.cs` + `tv/Phase06UiStateTests.cs` | exact |
| `tv/Phase06SnapshotTests.cs`, `Phase06PublicationTests.cs`, `FoundationLanProtocolTests.cs`, `FoundationMovementTests.cs` (M) | pinned-value tests | — | version pins (:36, :179), bounds pins (`FoundationMovementTests.cs:78,85`, `Phase06SnapshotTests.cs:48,60`), `Phase06_E122` (:208) | exact |
| `tv/EngineAccessPolicy.cs` (M) | policy registry | — | `_presenters` tuples (:127-160) | exact |
| `tv/KingdomZombies.Phase1.Tests.csproj` (M) | build config | — | `<Compile Include=... Link=...>` rows (:10-49) | exact |
| `ts/phase07-<group>.cjs` (N: headless, headless-lan, solo, lan) + `ts/phase07-drivers.test.cjs` | test driver | event-driven | `ts/phase06-headless.cjs` (:1-40 helpers, :640-649 exports), `ts/phase06-drivers.test.cjs` | exact |
| `ts/phase06-headless.cjs`, `phase06-solo.cjs`, `phase06-lan.cjs`, `phase06-drivers.test.cjs` (M) | regression drivers | — | Stash-opening path (`phase06-solo.cjs:165,197`, `phase06-lan.cjs:198`, `phase06-headless.cjs:493`) | exact |
| `gt/catalog.json` (M: rows, `impact.phase07`, groups) | config | — | `phase06.headless.world` row (:562-596), `impact.phase06` (:1008) | exact |
| `gt/catalog.cjs`, `gt/catalog.test.cjs` (M: owner-7 handoff) | config builder | transform | `assetRows` `phase06` branch (:250-278) | exact |
| `ts/phase07-inspection.cjs` (N, D-24 hub rows) | test driver | event-driven | `ts/phase06-inspection.cjs` (:1-40, :547-548) | exact |
| `.planning/phases/07-.../07-SCENARIOS.md` (N) | procedure doc | — | `.planning/phases/06-survivors-inventory-and-combat/06-SCENARIOS.md` | exact |
| `tools/gameplay-checks/rendered.cjs` (M) | regression | — | `rendered.world` RIGHT_CLAMP (:260-278) | exact |
| `game/content/text/en.json`, `expanded.json`, `content/packs/text-data.json`, `docs/content/fields.md` (generated, D-23) | content | file-I/O | generator `tools/asset-pipeline/cases/text-data.cjs` (`COPY` :19-34, `author` :62, `authorDocumentation` :64-67) | exact |
| `docs/code/engine-generated-spans.json`, asset/ac08 bindings (regenerated) | generated | — | 06-24-SUMMARY deviation 5 order | exact |
| edge census | — | — | `gt/edge-check.cjs` (:29-45); no registration file | n/a |

## Pattern Assignments

### Core seam: `core/FoundationSession.cs` — `RunPublication` gains `RunCamp Camp`

**Analog:** `core/FoundationSession.cs:1034-1060`. Add one constructor parameter and one property; update the four construction sites (`:373` ctor, `:874` `FinishStep`, `:983` `TryPublish`, `core/RunSnapshotCodec.cs:51` `Decode`).

```csharp
internal sealed class RunPublication
{
    internal RunPublication(FoundationSnapshot snapshot, RunWorld world, long elapsedMilliseconds,
            RunDefinitions definitions, RunPopulation population, RunInventory inventory, RunCombat.State combat,
            RunDeathAndLoot.State loot, RunSuccession.State succession)
    { Snapshot = snapshot; World = world; /* ... */ Succession = succession; }
    internal RunSuccession.State Succession { get; }
}
```

**TryPublish optional-parameter pattern** (`:958-993`) — add `RunCamp? camp = null` and pass `camp ?? current.Camp`, exactly like `combat ?? current.Combat`:

```csharp
private bool TryPublish(IEnumerable<FoundationParticipantState> participants, RunWorld? world = null,
        RunPopulation? population = null, RunInventory? inventory = null, RunCombat.State? combat = null,
        RunDeathAndLoot.State? loot = null, RunSuccession.State? succession = null)
{
    try
    {
        world?.Validate();
        RunPublication current = _publication;
        // ... Reconcile, RefreshRest, RunSuccession.Settle ...
        _publication = new RunPublication(snapshot: snapshot, world: settledWorld,
                elapsedMilliseconds: current.ElapsedMilliseconds, definitions: current.Definitions,
                population: assigned.Population, inventory: items, combat: combat ?? current.Combat,
                loot: settledLoot, succession: assigned.State);
        return true;
    }
    catch (Exception error) when (error is InvalidDataException or OverflowException)
    {
        return false;
    }
}
```

**Camp tick hook** goes in `FinishStep` (`:860-877`) before `RunSuccession.Settle`, building the candidate bundle from `flight.*`; never call `TryPublish`/`PublishInventory`/`TryEditInventory`/`AttackUncontrolled` from the tick (`Step` at `:266-278` assigns `_publication = FinishStep(...)` and overwrites them).

**NPC intent hook** in `MovementControl` (`:928-939`): today every unleased survivor returns `(null, 0)`. Add the camp intent lookup only on the `lease is null` branch; keep generation 0 so `SprintFence` stays null (passes `ValidSurvivor` :184-185):

```csharp
RunPopulation.Lease? lease = current.Population.Leases.FirstOrDefault(predicate: live =>
        StringComparer.Ordinal.Equals(x: live.SurvivorId, y: survivor.Id));
FoundationHeldIntent? intent = lease is not null
        && RunExternalAccess.Controller(current: current, lease: lease) is not null
        && _intents.TryGetValue(key: lease.BindingId, value: out (long generation, FoundationHeldIntent intent) held)
        && held.generation == lease.Generation ? held.intent : null;
return (intent, lease?.Generation ?? 0);
```

**Camp receipt journal** — copy `_foodRequests` declaration (`:706-707`), capture (`:724-729`), install (`:756-766`), and the idempotency check from `ConsumeFood` (`:601-608`):

```csharp
if (_foodRequests.TryGetValue(key: lease.BindingId,
        value: out (long generation, long sequence, RunFood.Status status) previous)
        && previous.generation == lease.Generation && sequence <= previous.sequence)
{
    bool replayed = sequence == previous.sequence;
    return new RunFood.Result(status: replayed ? previous.status : RunFood.Status.StaleRequest,
            survivor: survivor, replayed: replayed);
}
```

**Commit seam for a camp action** — copy the whole `ConsumeFood` shape (`:584-627`): `lock (_gate)` → `CurrentControl` (AccessLost) → `sequence <= 0` (StaleRequest) → receipt check → pure `Prepare` on `current` → `PublishInventory(...)` (or `TryPublish(..., camp:)`) → `Rejected` on publish failure → record receipt.

---

### `core/RunCamp.cs` and `core/RunCamp<Section>.cs` (model, transform)

**Analog:** `core/RunSuccession.cs:401-433` — immutable `sealed record` with internal ctor, get-only properties and `With*` copy helpers; a separate `Frame` record bundles the multi-part result of a pure step.

```csharp
internal sealed record State
{
    internal State(ImmutableArray<Wait> waiting, int seed, long drawPosition)
    { Waiting = waiting; Seed = seed; DrawPosition = drawPosition; }
    internal ImmutableArray<Wait> Waiting { get; }
    internal int Seed { get; }
    internal long DrawPosition { get; }
    internal State WithWaiting(ImmutableArray<Wait> waiting)
    { return new State(waiting: waiting, seed: Seed, drawPosition: DrawPosition); }
}
internal sealed record Frame
{
    internal Frame(RunPopulation population, ImmutableArray<FoundationParticipantState> participants, State state) {...}
}
```

Wildlife random stream: copy `Seed` + `DrawPosition` (a second `ReplayRandom` stream), and the codec's `RANDOM_CONTINUATION` check (`RunSnapshotCodec.cs:373-375`, `ReplayRandom.PinnedRuntimeContract`). Keep `RunSuccession`'s stream unchanged.

Named-argument style everywhere (`StringComparer.Ordinal.Equals(x:, y:)`, `checked(...)`, `ImmutableArray`), one `/// <summary>` per type.

---

### `core/RunCampActions*.cs` (service, request-response)

**Analog:** `core/RunFood.cs` (whole file, 87 lines). Pure `Prepare(current, survivor, request, out candidate...)` returning a `Status` enum; nested `Request`/`Result` records; no publishing.

```csharp
internal static Status Prepare(FoundationSession.RunPublication current, RunPopulation.Survivor survivor,
        Request request, out RunInventory? inventory, out RunPopulation.Survivor? fed)
{
    inventory = null; fed = null;
    // validate terms against current state; return a rejection status with nothing changed
    if (survivor.FoodAvailableAt is { } ready && current.ElapsedMilliseconds < ready) { return Status.Cooldown; }
    inventory = RunQuickReferences.SpendCarriedFood(...);
    if (inventory is null) { return Status.StaleFood; }
    fed = survivor with { /* ... */ };
    return Status.Consumed;
}
internal enum Status { Consumed, AccessLost, StaleRequest, InvalidFood, StaleFood, Cooldown, Rejected }
```

Payment source rule: carried money = `inventory.CarriedBy(survivorId).Where(item => item.DefinitionId is "IT-01")` (`core/RunProjections.Hud.cs:30-31`). Minting: extend `RunStash` beside `AddStartingStack` (`core/RunStash.cs:23-31`; throws `RUN_STARTING_STASH_FIT`) using `FindStashCell` (`:158-175`). Recruits: `RunPopulation.Add` (`core/RunPopulation.cs:125-129`), IDs `survivor-{ordinal:D2}` from `Create` (`:28-32`).

---

### `core/RunDefinitions.cs` + `core/RunCampDefinitions.cs` + Core csproj (config, file-I/O)

**Analog:** `core/RunDefinitions.cs:50-51, :73-93`.

```csharp
internal static ImmutableArray<string> DocumentPaths { get; } =
        [InventoryPath, SurvivorsPath, ItemsPath, RunPath, CombatPath, FoodPath];
...
ImmutableDictionary<string, RunFood.Nutrition> food = Read(path: FoodPath, id: "DT-08", read: read,
        parse: root => ReadFood(root: root, items: items));
...
private const string FoodPath = "content/config/food-wildlife.json";
```

Add `TimePath` (DT-02 `time.json`), `JobsPath` (DT-07), `MapSitesPath` (DT-09), `StructuresPath` (DT-10), `TowersPath` (DT-11) to `DocumentPaths`; parse each with `Read(path:, id:, read:, parse:)`. Field readers copy `ReadVitals` (`:236-254`): `Field`, `Array`, `Flag`, `Number(parent:, field:, minimum:, maximum:)`, `Milliseconds(root:, name:)`, `Require(condition:, field:)`, `IndexById` (`:520-527`). The Core csproj `<EmbeddedResource Include="../game/content/config/run.json;...;../game/content/config/food-wildlife.json" LogicalName="content/config/%(Filename)%(Extension)" />` (`KingdomZombies.Core.csproj:16-17`) gains the five paths in the same task; `FoundationRoot.cs:272` and `tv/BuildFixture.cs:38` iterate the same list automatically.

---

### `core/RunSnapshotDocument.cs` + `core/RunSnapshotCodec.cs` (DTO/codec)

**Document analog** (`RunSnapshotDocument.cs:6-21`, `:282-288`): every member `public required ... { get; init; }`; nested `internal sealed class XData`.

```csharp
public required SuccessionData Succession { get; init; }
...
internal sealed class SuccessionData
{
    public required WaitData[] Waiting { get; init; }
    public required int Seed { get; init; }
    public required long DrawPosition { get; init; }
    public required string RuntimeContract { get; init; }
}
```

Add `public required CampData Camp { get; init; }` and `public required CampReceiptData[] CampReceipts { get; init; }` (required, not optional: a run without camp data must reject). Keep `Version = 1` (`RunSnapshotCodec.cs:83`) unless the plan also edits `Phase06_E122` (`tv/Phase06SnapshotTests.cs:208`). `LocationKind` (`:23`) gains the animal-meat location in the wildlife plan only.

**Codec analog** (`RunSnapshotCodec.cs:1084-1101`, `:111-122`, `:369-390`):

```csharp
private static SuccessionData Capture(RunSuccession.State row)
{
    return new SuccessionData
    {
        Waiting = [.. row.Waiting.OrderBy(keySelector: item => (item.At, item.Slot)).Select(selector: Capture)],
        Seed = row.Seed, DrawPosition = row.DrawPosition, RuntimeContract = ReplayRandom.PinnedRuntimeContract,
    };
}
private static RunSuccession.State Restore(SuccessionData row) { ... }
// ValidateRun: ValidatePopulation, ValidateLoot, ValidateCombat, ValidateSuccession, ValidateReceipts ...
Require(valid: <predicate>, problem: "WAITING_SUCCESSOR");
```

Each camp section supplies its own `Capture`/`Restore`/`Validate*` in its section file; the hub calls `ValidateCamp(root, document)` once from `ValidateRun`. Ordered capture (`OrderBy` with ordinal comparers) is mandatory for deterministic bytes. Bounds edit: `survivor.PositionSubunitsExact is >= -59000 and <= 59000` (`:173`) is owned by the world plan. Arrow/hit source validation (`:305-366`) is owned by the structural-guard plan.

---

### `core/RunProjections.cs` + `core/RunProjections.Camp.cs` (projection, request-response)

**Public analog** (`RunProjections.cs:31-78`): one anonymous object serialized with `JsonSerializer.SerializeToElement`; collections are LINQ `Select` to anonymous rows.

```csharp
var data = new
{
    Elapsed = root.ElapsedMilliseconds, OriginX = world.Origin.X, Ground = ..., CampLeft = world.CampBorders.left,
    CampRight = world.CampBorders.right,
    Actors = ..., Corpses = ...,
    Defenses = world.Defenses.Select(selector: defense => new
    { defense.Id, defense.Contact.X, defense.Contact.Y, defense.Living, defense.Completed, defense.IsWall }),
    Loot = ..., Arrows = ...,
};
return (root.Snapshot, JsonSerializer.SerializeToElement(value: data));
```

**Partial-file analog:** `core/RunProjections.Hud.cs` (`internal static partial class RunProjections`, private `LivingHud(root, owner)` returning `JsonElement`). Put camp header fields, camp collections and the private `camp` scope builder in `RunProjections.Camp.cs`. Stash stock/money go only in the private scope (P02).

**Dispatch analog** (`:141-173`) — add camp kinds as switch arms routed to one `CampAction(...)` that calls a `FoundationSession` method (like `Food` at `:575-582`):

```csharp
"food" => Food(session: session, root: root, controller: controller, sequence: sequence,
        input: Read<FoodData>(request: request)),
...
private static (string status, bool replayed) Food(FoundationSession session,
        FoundationSession.RunPublication root, RunItemActions.Controller controller, long sequence, FoodData input)
{
    var request = new RunFood.Request(expected: Expected(inventory: root.Inventory, item: input.Item),
            quickSlot: input.QuickSlot);
    RunFood.Result outcome = session.ConsumeFood(controller: controller, sequence: sequence, request: request);
    return (outcome.Status.ToString(), outcome.Replayed);
}
```

Request DTOs are `private sealed class XData` read via `Read<T>` with `_strict` options (`:175-180`, `:722`, `:753`). Not-yet-implemented kinds return `"Unavailable"`.

---

### World extent: `core/RunWorld.cs`, `core/RunLocomotion.cs`, codec `:173`, `FoundationSession.cs:522`, `core/FoundationSnapshot.cs:68`, `gf/FoundationNativeRegression.cs:263`, `gf/FoundationView.cs:89`, `gf/FoundationSpectator.cs:356`, `tools/gameplay-checks/rendered.cjs:260-278`

**Analog** (`RunWorld.cs:166-175`, `RunLocomotion.cs:115-125`) — the literal to replace with one shared constant checked against DT-09 `edges` (±320 units ×1000):

```csharp
const long ActorTravelLimit = 59000;            // RunWorld.CoordinatesValid
decimal limit = velocity > 0 ? 59000 : -59000;  // RunLocomotion segment clamp
```

Camera: `world.Position = new Vector2(x: 640 - Math.Clamp(value: camera, min: -320, max: 320), y: 0);` → clamp `edge × 16 − 640` px. Portal blockers reuse `RunWorld.Blocker` (`:269`+); survivor blocker collision is added to the same segment generator. Update pinned tests in the same plan (`FoundationMovementTests.cs:78,85`, `Phase06SnapshotTests.cs:48,60`, `FoundationLanProtocolTests.cs` `"59001"`).

---

### Structures and damage: `core/RunWorld.cs` `Defense`, `core/RunProjectiles.cs`

**Analog** (`RunWorld.cs:249-267`):

```csharp
internal readonly record struct Defense
{
    internal Defense(string id, Point contact, bool completed, bool living, bool isWall, decimal health = 100)
    { Id = id; Contact = contact; Completed = completed; Living = living; IsWall = isWall; Health = living ? health : 0; }
    internal bool Living { get; init; }
    internal decimal Health { get; init; }
}
```

Extend with kind/tier/maximum/frame as new ctor parameters with defaults (keeps Phase 6 call sites compiling). **Damage path** (`RunProjectiles.cs:159-170`, `:189-201`) — change `defense is { Completed: true, Living: true }` to `Living` so frames are hittable; health write-back pattern:

```csharp
decimal health = Math.Max(val1: 0, val2: defense.Health - contact.Arrow.Damage);
frame.World = frame.World.WithDefenses(defenses: frame.World.Defenses.Replace(oldValue: defense,
        newValue: defense with { Health = health, Living = health > 0 }));
return new Impact(contact: contact, damage: defense.Health - health);
```

Borders stay `RunWorld.Borders()` (`:199-223`, completed living walls only) — do not add a second border fact.

---

### Non-survivor arrow sources (structural guards): `core/RunProjectiles.cs`, `core/RunDamage.cs`, codec

**Analog** `RunProjectiles.Launch` (`:11-33`): origin, `sourceId` and `hostile` come from the shooter survivor.

```csharp
(decimal x, decimal y) origin = RunCombat.Contact(world: current.World, survivor: shooter);
...
return new Arrow(id: checked(current.Combat.LastArrowId + 1), sourceId: shooter.Id, hostile: shooter.Hostile,
        damage: damage, launchedAt: current.ElapsedMilliseconds,
        expiresAt: current.ElapsedMilliseconds + rule.Lifetime, position: origin,
        velocity: (dx * rule.Speed / distance, dy * rule.Speed / distance), aim: aim);
```

Add an overload taking `(string sourceId, SourceKind kind, (decimal x, decimal y) origin, bool hostile)` that both paths share; add the discriminator to `Arrow`, `RunDamage.Hit` and their DTOs; validate structure sources against camp slots in the codec where `survivors.TryGetValue(key: arrow.SourceId, ...)` is checked today (`:314-315`, `ValidHit` `:360`).

---

### Wildlife: `core/RunCampWildlife.cs` (N), `core/RunProjectiles.cs` (contacts), codec `ValidImpact` (`:341-354`), `LocationKind`

**Analog for contacts:** survivor contact loop in `RunProjectiles.cs:172-179` (`target.Hostile != arrow.Hostile`) — add a wildlife loop for friendly arrows only, with a new `Kind.Wildlife` impact. **State analog:** `RunSuccession.State` (random stream). Wildlife is a camp collection, never `RunPopulation` rows (would leak into `Candidates()`, `RunExternalAccess.Nearby`, recruitment counts).

---

### NPC autonomy in the step: `core/RunCampPeople.cs` (N) + fixtures `core/RunCombatFixture.cs`

**Analog for discrete actions:** pure operations only — `RunFood.Prepare` (above), `RunItemTransfer.Move/Split/Merge/RemoveOne`, `RunStash.Deposit` (`core/RunStash.cs:33-61`), `RunCombat.Prepare`. **Fixture analog** (`RunCombatFixture.cs:22-35`):

```csharp
if (mode is not ("field" or "bow" or "life" or "far" or "wire"))
{
    throw new InvalidDataException(message: "FIXTURE_MODE");
}
var session = new FoundationSession(sessionId: sessionId, playerId: playerId, actorId: actorId,
        world: World(ranges: definitions.Ranges, wire: mode is "wire"), definitions: definitions, fixtureMode: mode);
Require(applied: session.TryAddHostile(id: First, position: -7110, facing: -1, health: definitions.MaximumHealth));
```

Add `camp`, `camp-breach`, `camp-portal` modes (≤ 16 bytes for `fixture.request`) and a `fixture-structure-attack` trigger beside `"fixture-attack" => RunCombatFixture.Trigger(...)` in `RunProjections.Dispatch` (`#if DEBUG` block).

---

### Protocol v3: `gf/FoundationProtocol.cs` + `gf/FoundationCampProtocol.cs`

**Analog** (`FoundationProtocol.cs:18, :42-45, :295-306, :557-569`):

```csharp
internal const int Version = 2;   // -> 3
Shape(value: body, names: ["Elapsed", "OriginX", "Ground", "CampLeft", "CampRight", "Actors", "Defenses",
    "Loot", "Arrows", "Corpses"]);
private static bool KnownAction(string action)
{
    return action is "move" or "attack" or "food" or "select" or "browse" or "close" or "drop" or "quick"
            or "place" or "merge" or "respawn" or "window" or "assign" or "workspace" or "nearby-page"
            or "external-items-page";
}
string[] fields = collection switch
{
    "Defenses" => ["Id", "X", "Y", "Living", "Completed", "IsWall"],
    _ => throw new InvalidDataException(message: "WIRE_PUBLIC_COLLECTION"),
};
```

Put camp row field arrays (`Sites`, `Plants`, `Wildlife`, `Portals`, `People`, header extension, `camp` scope body) as `internal static readonly string[]` in `FoundationCampProtocol.cs`, referenced from these switch arms. Same names go into `FoundationPublicWorld._collections` (`:83`) and its `Header` copier (`:121-131`). Version bump updates `tv/Phase06PublicationTests.cs:36` and `tv/FoundationLanProtocolTests.cs:179`. DEBUG kinds: `FoundationAutomation.cs:191-192`:

```csharp
return kind is "select" or "browse" or "quick" or "place" or "merge" or "drop" or "assign" or "food" or "close"
        ? coordinator.SubmitRunAction(kind: kind, request: request.GetProperty(propertyName: "request"))?.sequence : null;
```

---

### Godot: camp window, site panel, interaction model (`gf/`)

**Workspace analog** (`gf/FoundationInventoryWorkspace.cs:14-60`): `internal sealed partial class ... : FoundationInput.IWorkspace, IDisposable`, every engine method opens with `_gateway.RequireThread();`, ctor takes `(Control root, MainThreadGateway gateway, Func<FoundationCoordinator?> coordinator)`.

```csharp
public bool CapturesWorld => _model.Open;
public bool Handle(FoundationInput.WorkspaceCommand command)
{
    _gateway.RequireThread();
    if (command is FoundationInput.WorkspaceCommand.Escape) { return Escape(); }
    if (_epoch <= 0) { return false; }
    ...
    _dirty = true; RefreshWindows(); Project(); return true;
}
```

**Engine-free model analog** (`gf/FoundationInventoryInteraction.cs:11-50`): `internal sealed partial class` with `Open`, `Show(...)`, `Close()`, `Projected(version)` — no Godot `using`; linked into tests. View-only state (tab, selection, typed quantity, bag positions) lives here, never in the root (B-12).

**Composition** (`gf/FoundationRoot.cs:16-33`, `:220`): construct presenters in the `FoundationRoot()` ctor and assign the single slot `WorkspaceInput`; Phase 7 routes E at the main building to the camp window, which embeds the inventory workspace on the Stash tab.

```csharp
_inventory = new FoundationInventoryWorkspace(root: this, gateway: _gateway, coordinator: () => _coordinator);
_hud = new FoundationHud(root: this, gateway: _gateway, open: () => { if (_inventory.Handle(...)) { ... } });
WorkspaceInput = _inventory;
```

**Layout helpers** (`gf/FoundationInventoryWorkspace.Layout.cs:76-118`) — extract into a shared `FoundationCampLayout` (or a partial reachable by both) rather than re-implementing:

```csharp
private void Flow(float left, float top, float height, Control[] controls)
{
    _gateway.RequireThread();
    float x = left;
    foreach (Control control in controls)
    {
        Vector2 minimum = control.GetCombinedMinimumSize();
        control.Position = new Vector2(x: x, y: top);
        control.Size = new Vector2(x: Math.Max(val1: control.Size.X, val2: minimum.X), y: Math.Max(val1: height, val2: minimum.Y));
        x += control.Size.X + RowGap;
    }
}
private Label Caption(Control parent, string text, int height)
{   // created unwrapped (06-26 repair)
    var label = new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.Off, ... };
}
```

---

### Godot: world presenters (structures, plants, wildlife, portals, work cues)

**Analog:** `gf/FoundationView.cs:14-40` (`internal static class`, methods take `MainThreadGateway gateway` and call `gateway.RequireThread()` first; children named `Actor_<id>` are reconciled by name and `QueueFree`d when absent). Positions: `PositionSubunits * 16f / 1000`. Art: load packaged packs via `gf/FoundationAppearanceAssets.cs:25-60` (`Required(path: "content/packs/...json")`, `SpriteTexture(pack:, rows:, identity:, key:, expectedPath:)`). Packs: `content/packs/main-buildings.json`, `defenses.json`, `guards.json`, `corpses-wildlife.json`, `effects-portals.json`, `content/animation/work-special.json`.

### Godot: HUD clock (`gf/FoundationHud.Live.cs`, `gf/FoundationHudState.cs`)

**Analog:** `FoundationHud.Observe` (Live :29-40) reads the `status` scope through engine-free `FoundationHudState.Read(view, survivor, generation)` (`FoundationHudState.cs:51-60`). The clock reads the public header (`Day`, `Phase`, `PhaseRemaining`) — parse it in the engine-free state class, render in `.Live.cs`.

### Godot: engine access registration (`tv/EngineAccessPolicy.cs`) and test links

Every new engine-touching method needs an exact tuple (`:127-160`), and each such method must start with the captured `MainThreadGateway.RequireThread()`:

```csharp
"src/godot-game/game/foundation/FoundationHud.Live.cs|KingdomZombies.Foundation.FoundationHud|"
        + "Dispose()",
```

Engine-free files are linked into tests (`tv/KingdomZombies.Phase1.Tests.csproj:28-29,44`):

```xml
<Compile Include="../../game/foundation/FoundationInventoryInteraction.cs" Link="FoundationInventoryInteraction.cs" />
<Compile Include="../../game/foundation/FoundationHudState.cs" Link="FoundationHudState.cs" />
```

One Godot plan per wave edits these two files.

### TXT-01 copy and its binding chain (D-23)

**Copy source today:** `gf/FoundationCopy.cs` (hard-coded English, `internal static class`, `Error(string reason)`). Production does not read TXT-01; only `core/ContentPack.cs:2959` maps `"TXT-01" => "content/text/en.json"` for the inspection hub. Phase 7 adds a `gf/` reader that loads `content/text/en.json` once (Godot `FileAccess`, same as `FoundationAppearanceAssets.Required`) and formats `{placeholder}` rows; keep the lookup/format logic engine-free so tests can link it.

**Authoring analog:** `en.json` is generated, not hand-edited. Rows come from the `COPY` map in `src/godot-game/tools/asset-pipeline/cases/text-data.cjs:19-34` and `catalogRows()`; `--author` (`:62`, `:88`) rewrites `en.json` and `expanded.json` (TXT-02 with the "Extended inspection label" suffix); `authorDocumentation` (`:64-67`) rewrites `content/packs/text-data.json` bindings and `docs/content/fields.md`. Row shape (`en.json`):

```json
{ "id": "action.unavailable", "text": "{action} unavailable: {reason}.",
  "placeholders": { "action": "text", "reason": "text" },
  "sources": [ { "file": ".planning/phases/04-asset-production/04-UI-SPEC.md", "path": "Copywriting Contract" } ] }
```

Phase 7 rows cite `.planning/phases/07-camp-economy-and-development/07-UI-SPEC.md` / `Copywriting Contract`.

**Rederivation order** (from `.planning/phases/06-survivors-inventory-and-combat/06-24-SUMMARY.md` deviation 5): (1) `src/godot-game/tools/verification/current-replay.cjs --write` after any game C# change; (2) `src/godot-game/tools/verification/asset-bindings.cjs --write` plus identity-closure pins and `text-data.cjs --author-documentation` when FoundationRoot.cs or a content pin changes; (3) `src/godot-game/tools/verification/ac08-bindings.cjs --write` last. Expect the 23 reselected asset rows and the known Phase 4 failures listed in 07-RESEARCH "Known pre-existing failures". Do this in one plan that owns all text rows.

### Tier-1 tests `tv/Phase07<Feature>Tests.cs`

**Analog:** `tv/Phase06StashTests.cs:1-30`.

```csharp
using KingdomZombies.Core;
using Shouldly;
using Xunit;
namespace KingdomZombies.Phase1.Tests;

/// <summary>Proves the production stash's placement, navigation and transfer outcomes.</summary>
[Trait("Tier", "1")]
public sealed class Phase06StashTests
{
    /// <summary>Fresh setup chooses an earlier page that can fit the item legally rotated.</summary>
    [Fact]
    public void Phase06_E070_StartupUsesTheEarliestFittingOrientation()
    { FoundationSession session = Start(stacks: [...]); ... .ShouldBe(expected: ...); }
}
```

Method names must match `^Phase07_(E[0-9]{3,})_[A-Za-z0-9_]+$` in a `[Trait("Tier", "1")]` class (`gt/edge-check.cjs:34`); one method per edge, no duplicates across classes. Snapshot round-trip tests copy `tv/Phase06SnapshotTests.cs` (internal `CaptureRunSnapshot`/`TryRestoreRunSnapshot`); wire tests copy `tv/Phase06PublicationTests.cs`; fixture tests copy `tv/Phase06FixtureTests.cs`.

### Edge-check registration

None needed: `gt/edge-check.cjs 7` discovers `.planning/phases/07-*/07-SPEC.md ## Edge Coverage` (168 resolved rows) and lists Tier-1 tests from the built test assembly (`:29-58`). No catalog row, case ID or evidence file per edge (D-41).

### Scenario drivers `ts/phase07-*.cjs` and `07-SCENARIOS.md`

**Analog:** `ts/phase06-headless.cjs` — helper header (`:1-40`: `network`, `terminal`, `key` codes, `wait`, `inject`, `activate`), and export shape (`:640-649`):

```js
module.exports = {open, reset, close: state => close(state), cases: tracked({
  'phase06.headless.world': world,
  ...
}), helpers: {open, close, ...}};
```

Rendered drivers that time themselves export `budgetMs(ids)` (`ts/phase06-inspection.cjs:26-36`). Driver self-tests copy `ts/phase06-drivers.test.cjs`. Procedure doc copies `06-SCENARIOS.md` structure.

### Catalog rows, impact and owner-7 handoff (`gt/catalog.json`, `gt/catalog.cjs`, `gt/catalog.test.cjs`)

**Row analog** (`catalog.json:562-596`):

```json
{ "id": "phase06.headless.world", "adapter": "scenario", "group": "phase06.headless", "runGroup": "phase06.headless",
  "order": 1, "owner": 6, "tier": 2, "title": "...", "requirements": ["CHAR-01"], "importance": "High",
  "rationale": "...", "tags": ["phase06", "headless"],
  "procedure": ".planning/phases/06-survivors-inventory-and-combat/06-SCENARIOS.md",
  "driver": "src/godot-game/tests/scenarios/phase06-headless.cjs",
  "setup": "...", "actions": ["..."], "expected": "...", "reset": "...", "roles": ["solo"],
  "evidence": ["current scoped observations", "owned process and terminal records"], "phaseEnd": true }
```

Add `phase07.*` to `groups`/`runGroups` (`:3-4`) and `"phase07": [...]` beside `impact.phase06` (`:1008`, include `07-SCENARIOS.md`). **Handoff (D-24, hub not production):** generalize `assetRows` (`catalog.cjs:250-278`) from `const phase06 = originalOwner === 6;` to an owner→{group, runGroup, driver, tags} map so owner 7 rows become `required` in group `phase07.inspection` with driver `ts/phase07-inspection.cjs`; that driver copies `ts/phase06-inspection.cjs` with `require('../../tools/asset-pipeline/handoff.json')['7']` and its own `caseAllowanceMs`. The `UIH.UI-FORMS-CONTROLS.*` hub cases already exist in `tools/asset-pipeline/cases/ui-kit.cjs` / `ui-session.cjs`. Add matching assertions to `catalog.test.cjs`.

## Shared Patterns

### Thread guard (all Godot presenters)
**Source:** every method in `gf/FoundationInventoryWorkspace*.cs`, `gf/FoundationHud.Live.cs`, `gf/FoundationView.cs`.
```csharp
_gateway.RequireThread();   // or gateway.RequireThread() in static presenters
```
Plus an `EngineAccessPolicy._presenters` tuple per method.

### Rejection without change (all camp commands)
**Source:** `core/RunFood.cs` + `FoundationSession.ConsumeFood`. Status enum names travel as strings (`outcome.Status.ToString()`), current values arrive through projections; failed publish → `Rejected`.

### Strict input
**Source:** `RunProjections._strict` (`:175-180`) and `RunSnapshotCodec._options` (`:84-89`): `AllowDuplicateProperties = false`, `RespectNullableAnnotations = true`, `UnmappedMemberHandling = Disallow`; wire `Shape(...)` throws `WIRE_SHAPE`.

### Errors as codes
`throw new InvalidDataException(message: "UPPER_SNAKE_CODE")` caught as `when (error is InvalidDataException or OverflowException)` (`FoundationSession.cs:989`); codec uses `Require(valid:, problem:)`; definitions use `Require(condition:, field:)` wrapped as `RUN_DEFINITION_INVALID <path>`.

### Single authority
Health in `RunWorld.Defense`, borders from `RunWorld.Borders()`, role on `Survivor.Role`, food cooldown on `Survivor.FoodAvailableAt`, money as IT-01 items, cargo ownership in `RunInventory`. Camp sections hold only what has no existing owner.

## No Analog Found

| File | Role | Data flow | Reason / fallback |
|---|---|---|---|
| `core/RunCampClock.cs` | model | batch (time boundaries) | No day/night or dawn-event code exists. Use RESEARCH Pattern 2 (DT-02 `dawnEvents` order, processed event IDs in the same candidate, split accruals at boundaries); state shape still follows `RunSuccession.State`. |
| `gf/FoundationCampAudio.cs` | component | event-driven | No production audio player; `game/inspection/AudioPreview.cs` exists but production must not reference `game/inspection/` types. Build a small `AudioStreamPlayer` presenter keyed by committed event IDs (play once, never on republish/reinstall), registered in `EngineAccessPolicy`. |

## Metadata

**Analog search scope:** `src/godot-game/core/`, `src/godot-game/game/foundation/`, `src/godot-game/tests/verification/`, `src/godot-game/tests/scenarios/`, `src/godot-game/tools/game-tests/`, `src/godot-game/tools/asset-pipeline/`, `src/godot-game/game/content/text/`, `.planning/phases/06-*`.
**Files scanned:** ~45
**Pattern extraction date:** 2026-11-30
