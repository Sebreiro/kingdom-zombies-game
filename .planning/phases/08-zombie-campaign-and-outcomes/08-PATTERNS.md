# Phase 8: Zombie campaign and outcomes - Pattern Map

**Mapped:** 2026-12-22, at commit `9a5352f6`
**Files analyzed:** 45 file groups from the 42 planned pieces
**Analogs found:** 38 good or partial / 45

This file names the existing code to copy for each group of new or changed files. The plan list, the seams S1 to S16 and the single-writer order are in [08-RESEARCH.md](08-RESEARCH.md) and are not repeated here.

Paths are relative to `src/godot-game/`. `F/` means `game/foundation/`. Line numbers are from the commit above. A plan that runs after another plan on the same file must find the member by name, not by line.

## File Classification

New file names are proposals. Folder names come from the research.

### Core

| New/Modified File | Role | Data Flow | Closest Analog | Match Quality |
| --- | --- | --- | --- | --- |
| `core/campaign/RunCampaign.cs` | model (aggregate) | event-driven | `core/camp/RunCamp.cs` | exact |
| `core/campaign/<area>/` state records and rules | model, service | transform | `core/camp/territory/RunCampTerritory.cs`, `core/camp/territory/TerritoryPortal.cs` | exact |
| `core/campaign/` moment and frame types | model | transform | `core/camp/CampInterval.cs`, `core/camp/CampBundle.cs` | exact |
| `core/campaign/` snapshot records | model | file-I/O | `core/camp/territory/CampTerritoryRecords.cs` | exact |
| `core/session/SessionRevisions.cs`, `core/session/RunPublication.cs` | service | event-driven | their own camp calls | exact |
| `core/campaign/definitions/` readers | utility | file-I/O | `core/camp/definitions/CampStructuresReader.cs` | exact |
| `core/campaign/waves/` queue and release | service | batch | `core/camp/clock/RunCampClock.cs` | partial |
| `core/campaign/loadout/` generator | utility | transform | `core/inventory/RunInventory.cs`, `core/camp/resources/RunCampResources.cs` | partial |
| `core/campaign/zombies/` profile | utility | transform | none; callers in `core/world/RunLocomotion.cs` | none |
| `core/campaign/zombies/` movement goal and strikes | service | event-driven | `core/camp/CampActionPhase.cs`, `core/camp/RunCampPolicy.cs` | role-match |
| `core/campaign/portals/`, `core/combat/RunProjectiles.cs` | service | event-driven | wildlife branch in `RunProjectiles` | exact |
| Spit in `core/combat/RunProjectiles.cs` | service | event-driven | `LaunchFrom` in the same file | role-match |
| `core/campaign/army/` duties | service | event-driven | `core/camp/duty/RoleDuty.cs`, `core/camp/duty/HuntDuty.cs` | exact |
| `core/campaign/army/` send and recall commands | controller | request-response | `core/camp/actions/CampClearActions.cs` | exact |
| `core/campaign/discovery/` spans | service | transform | none | none |
| `core/campaign/outcome/` | service | event-driven | commit-once events in `RunCampTerritory.Accrue` | partial |
| `core/projections/` campaign rows | utility | transform | `core/projections/CampProjections.cs` | exact |
| Continue call in `core/session/FoundationSession.cs` | controller | request-response | none as host-only; shape of its own methods | partial |
| DEBUG fixture and audit read | utility | request-response | `core/combat/CampCombatFixture.cs` | exact |

### Client

| New/Modified File | Role | Data Flow | Closest Analog | Match Quality |
| --- | --- | --- | --- | --- |
| Campaign wire checks | utility | request-response | `F/camp/FoundationCampProtocol.cs` | exact |
| `Hostiles` and `Bodies` chunks | utility | streaming | `F/session/FoundationPublicWorld.cs` (parts only) | partial |
| One world build per revision | service | streaming | `HostPublication` in `F/session/FoundationRunPublisher.cs` | exact |
| `F/RootCampaign.cs` | provider | event-driven | `F/RootScene.cs` | exact |
| Composite workspace, M key | hook | event-driven | `F/IInputWorkspace.cs`, `F/world/FoundationWorldInput.cs` | role-match |
| `F/campaign/` pure view models | store | transform | `F/camp/FoundationCampInteraction.cs` | exact |
| `F/campaign/surfaces/` rally prompt and banner | component | request-response | `F/camp/tabs/CampSiteFlow.cs`, `F/camp/CampWindowRequests.cs`, `F/camp/tabs/CampNotice.cs` | role-match |
| HUD clock, minimap pane | component | transform | `F/hud/HudPaneVitals.cs`, `F/hud/HudRunScene.cs` | exact for the clock |
| Portal view | component | event-driven | `F/camp/cues/FoundationCampWorld.cs`, `F/camp/cues/CampArtCatalog.cs` | exact |
| Art loader and rect reader | utility | file-I/O | `F/camp/cues/CampArtReader.cs` | exact |
| Spit, burst and stain views | component | event-driven | `ProjectArrows` in `F/world/FoundationAppearance.cs` | role-match |
| Zombie bodies and poses | component | transform | `F/rig/RigBodies.cs`, `F/rig/RigMotion.cs`, `F/rig/RigActor.cs` | exact |
| Crowd turns | utility | transform | `Flinch` in `F/rig/RigMotion.cs` | partial |
| Sky, sun, moon | component | transform | none | none |
| Map and minimap markers | component | transform | `game/inspection/camp/CampMapView.cs` (idea only) | none |
| Victory card and defeat screen | component | request-response | small panel shape in `F/camp/tabs/CampNotice.cs` | partial |
| Cues | service | event-driven | `F/camp/audio/FoundationCampAudio.cs`, `F/camp/audio/CampAudioLedger.cs` | exact |
| Observations | utility | file-I/O | `F/automation/FoundationDiagnostics.cs` | exact |
| Text | config | file-I/O | `tools/asset-pipeline/cases/text-data.cjs`, `F/camp/FoundationCampCopy.cs` | exact |

### Tests and tools

| New/Modified File | Role | Data Flow | Closest Analog | Match Quality |
| --- | --- | --- | --- | --- |
| Tier 1 classes in `tests/verification/` | test | request-response | `tests/verification/CampClearingTests.cs` | exact |
| Coherence and convergence tests | test | batch | `tests/verification/CampCoherenceTests.cs`, `tests/verification/CampConvergenceTests.cs` | exact |
| `tests/scenarios/campaign-headless.cjs` | test | event-driven | `tests/scenarios/camp-headless.cjs` | exact |
| `tests/scenarios/campaign-headless-lan.cjs` | test | event-driven | `tests/scenarios/camp-headless-lan.cjs`, `tests/scenarios/survivors-headless.cjs` | exact |
| Solo and LAN window drivers | test | event-driven | `tests/scenarios/camp-solo.cjs`, `tests/scenarios/camp-lan.cjs` | exact |
| Driver self-tests | test | request-response | `tests/scenarios/camp-drivers.test.cjs` | exact |
| Catalog rows and contract tests | config | batch | `tools/game-tests/catalog.json`, `tools/game-tests/catalog.test.cjs` | exact |
| Prohibition judges, subjects, target | test | transform | `judgeRace` in `tests/scenarios/camp-headless-lan.cjs` | partial |

## Rules the Analyzers Force

The full text is in the [code index](../../../docs/code/README.md). Every item below is a build error.

| Rule | Limit or shape |
| --- | --- |
| Size of a file and of a type | 500 lines each |
| Methods of a type | 20. Constructors count. Accessors, local functions and lambdas do not |
| Fields of a type | 15. `const` and `static readonly` do not count |
| Complexity | 25 for a member; coupling 95 for a type and 40 for a member |
| `partial` | Only for types that derive from a Godot object |
| Nested types | Private only; a `[Signal]` delegate is the exception |
| Arguments | Every call names its arguments, lambdas too: `predicate:`, `selector:`, `value:` |
| Comments | Only above members, never in a body |
| Lines | 120 characters; a continuation line is indented 8 more spaces |
| Locals | `var x = new T(...)`, but the explicit type in all other cases |
| Order of members | Public, internal, private. Private fields come after the internal methods, then private static methods, then private instance methods |
| Not allowed | Null-forgiving `!`, primary constructors, `#region`, `this.` without need, banned clocks and random sources |
| Namespace | Follows the folder. A folder is one lowercase word and does not repeat a type name |
| Suppression | `[SuppressMessage]` with a justification at the site. The only one today is in `game/GeneratedReportAdapter.cs` |

The size and complexity rules cover `core/`, `game/` and `multiplayer-abstractions/`. Tests and tools are free of them, but not of the style rules.

**Types with no room.** Put new behavior in a new type and call it from these:

| Type | State |
| --- | --- |
| `RunCamp`, `RunCampSupplies`, `CampEconomyActions` | 20 of 20 methods |
| `RunCampPolicy`, `UpkeepDuty`, `SessionCommands`, `SessionCalls`, `JsonFields`, `CampStructuresReader`, `FoundationRoot` | 19 methods |
| `FoundationSession` | 18 methods. Pieces 20 and 31 take the last two |
| `FoundationCampWindow`, `FoundationRoot`, `FoundationInventoryWorkspace` | 483, 471 and 471 lines |
| `HuntDuty`, `UpkeepDuty`, `CampBuildActions`, `RunCampPolicy`, `FoundationDrawObserver` | 456, 451, 445, 442 and 436 lines |

## Where New Files Must Be Registered

| What | Place |
| --- | --- |
| A configuration table | `core/KingdomZombies.Core.csproj:16-17` (one list of embedded files) **and** `core/content/RunDefinitions.cs:58-62` (`DocumentPaths`) with its path constant and `Load`. `tests/verification/CampDefinitionsTests.cs:36-47` pins the exact list. A document is at most 65,536 bytes |
| A client file that touches the engine | One `Compile Remove` in `tests/verification/KingdomZombies.Verification.Tests.csproj:11-23`. Add `../../game/foundation/campaign/surfaces/**` like `camp/tabs/**` on line 16. `Root*.cs` on line 14 already covers `RootCampaign.cs` |
| A drawn layer | Fixed names in `F/automation/FoundationDrawObserver.cs:208-215`; world kinds at line 126. An unnamed layer is not visible to the drivers |
| A public collection or header field | `F/session/FoundationPublicWorld.cs:89-90` and `Header` 128-139; `F/network/FoundationProtocol.cs` `ValidateWorld` 46-66, `ValidatePublicRow` 195-218, `_publicCollections` 230-231; `F/network/ProtocolFrame.cs` `ValidPublicPart` 116-136 |
| The protocol number | `F/network/FoundationProtocol.cs:22`. `tests/verification/CampWireTests.cs:109-113` pins the numbers 3 and 2 as text |
| An action kind | `core/camp/RunCamp.cs:25-29`, `core/camp/actions/RunCampActions.cs:54-69`, `core/projections/RunActionDispatch.cs:41-43`, `F/camp/FoundationCampProtocol.cs:40-44`, all in one plan |
| A status, activity or event kind | The core enum, new values last, and the list in `F/camp/FoundationCampProtocol.cs:51-69`. `CampWireTests.cs:267-283` compares names and order |
| A fixture action | `core/projections/RunActionDispatch.cs:44-50` and the list in `F/automation/FoundationAutomation.cs:178` |
| A text | `CAMP_COPY` and `TYPES` in `tools/asset-pipeline/cases/text-data.cjs:44,111`, then generate; `RequiredIds` in `F/camp/FoundationCampCopy.cs:22-67`, whose count is pinned by `CampCopyTests` |
| A scenario row | `tools/game-tests/catalog.json`: `groups`, `runGroups`, `cases`, `impact`, `impactsByTag`; contract in `tools/game-tests/catalog.test.cjs` |
| Inspection rows of the hand-off | **Not** in `catalog.json`. Add one entry to `handoffActivations` in `tools/game-tests/catalog.cjs:295-306`; the rows come from `tools/asset-pipeline/handoff.json` |

## Pattern Assignments

### 1. Aggregate root (`core/campaign/RunCampaign.cs`)

**Analog:** `core/camp/RunCamp.cs`: `Advance` 52-69, `Reconcile` 71, `Capture` 88, `Restore` 107, `Validate` 119, `Copy` at the end.

A sealed class with get-only sections and a private constructor. A change goes through one private `Copy` with optional arguments, which returns the same instance when no section changed:

```csharp
bool same = ReferenceEquals(objA: clock, objB: Clock) && ...;
return same ? this : new RunCamp(events: Events, ...);
```

Keep this property. The publisher, the caches and the snapshot code compare by reference. All checks use `RunCamp.Require(valid:, problem:)`, which throws `InvalidDataException("RUN_SNAPSHOT_CAMP_" + problem)`; the campaign needs its own prefix. Identities pass `ValidId` (not blank, at most 128 characters) and positions pass `ValidX`.

### 2. State record and section rules (`core/campaign/<area>/`)

**Analog:** `core/camp/territory/TerritoryPortal.cs:5-19`

```csharp
internal sealed record TerritoryPortal
{
    internal TerritoryPortal(string id, SiteSide side, long x, bool active)
    {
        Id = id;
        Side = side;
        X = x;
        Active = active;
    }

    internal string Id { get; }
    internal SiteSide Side { get; }
```

**Analog for the rules:** `core/camp/territory/RunCampTerritory.cs`, a static class beside its state record: `Initial` 23, `Authored` gate 56-59, `WithClearing` 144-151 (replace by ID, keep ordinal order), `InReach` 175-185 (checked squared distance, inclusive), `Advance` 193-205 (same instance when nothing changes), `Accrue` 251-285 (exact progress, event once).

**Validation** (`RunCampTerritory.Validate` 216-244):

```csharp
var portals = new HashSet<string>(comparer: StringComparer.Ordinal);
foreach (TerritoryPortal portal in state.Portals)
{
    RunCamp.Require(valid: RunCamp.ValidId(id: portal.Id) && portals.Add(item: portal.Id)
            && Enum.IsDefined(value: portal.Side) && RunCamp.ValidX(x: portal.X), problem: "PORTAL");
}
```

An unauthored territory means a legacy test world. Every camp rule returns its input for it, and the campaign must do the same.

### 3. Tick and settle calls

**Analog:** `core/session/SessionRevisions.cs`: `Step` 26-46 (lock, check, build, one assignment), `TryPublish` 70-107 (a bad candidate gives `false`), `FinishStep` 123-156, `AdvanceCamp` 158-187, `ActCamp` 190-207.

```csharp
var interval = new CampInterval(previous: current.ElapsedMilliseconds, now: elapsed,
        definitions: current.Definitions);
(CampBundle tick, LootState loot) = ActCamp(current: current, snapshot: snapshot,
        loot: flight.Loot, tick: RunCamp.Advance(candidate: candidate, interval: interval), interval: interval);
if (!ReferenceEquals(objA: tick.Inventory, objB: candidate.Inventory))
{
    if (!ValidInventory(current: current, candidate: tick.Inventory, population: tick.Population))
    {
        throw new InvalidDataException(message: "RUN_CAMP_INVENTORY");
    }
```

- An interval is (previous, now]. The previous time is exclusive and the current time is inclusive.
- A new root member goes through every `RunPublication` construction: `core/camp/RunCampPolicy.cs:171`, `core/session/SessionOpening.cs:83`, `core/session/SessionRevisions.cs:97,153,193`, `core/snapshot/RunSnapshotCodec.cs:64`. Make the constructor argument required, so the compiler finds them all.
- The first state is built in `SessionOpening.StartCamp` 88-113, only for an authored camp.

### 4. Clock markers, nights and the release queue

**Analog:** `core/camp/clock/RunCampClock.cs`: `Advance` 46-60, `DawnEventId` 63-66, `Segments` 81-111, `Dawn` 183-208 (once per identity), `Turn` 211-254.

`Segments` splits an interval at each day and night edge. Use it to find a nightfall inside a long step:

```csharp
long? nightfall = RunCampClock.Segments(state: candidate.Camp.Clock, interval: interval)
        .FirstOrDefault(predicate: segment => segment.Night && segment.From > interval.Previous)?.From;
```

(from `core/camp/RunCampPolicy.cs:44-45`)

Identities are plain text built from the day (`"dawn." + day + "." + event`), and a processed identity is stored. Copy this for a wave ID. The queue itself, with an exact time for each spawn, has no analog.

### 5. Configuration readers

**Analog:** `core/content/JsonFields.cs`: `Number` 100-105, `Integer` 88-98, `Milliseconds` 19-23, `IndexById` 30-40, `Require` 107-113, `RequireText`, `RequireFlag` and `RequireSame` 120-134, `Subunits` 136-140. `RunDefinitions.Read<T>` 146-172 checks size, UTF-8, depth, unique names and the header.

A table with rows adds the row ID in front of the error (`core/camp/definitions/CampStructuresReader.cs:97-108`):

```csharp
catch (InvalidDataException error)
{
    throw new InvalidDataException(message: id + "." + error.Message, innerException: error);
}
```

The final text is `RUN_DEFINITION_INVALID <path>: <field>`. Existing tests check the start of it with `ShouldContain`, so add the value and the reason **after** the field. For a value stored in two tables, copy the `RequireSame` check at 137-139. Tower guards are read in this same file (62-79); no `CampTowersReader` exists.

### 6. Snapshot section

**Analogs:** `core/camp/territory/TerritoryPortalData.cs:5-11` (`public required ... { get; init; }`) and `core/camp/territory/CampTerritoryRecords.cs:41-45`:

```csharp
Portals = [.. state.Portals.OrderBy(keySelector: item => item.Id, comparer: StringComparer.Ordinal)
        .Select(selector: item => new TerritoryPortalData
        {
            Id = item.Id, Side = item.Side, X = item.X, Active = item.Active,
        })],
```

- `core/snapshot/RunSnapshotDocument.cs`: a new required member.
- `core/snapshot/RunSnapshotCodec.cs`: `Capture` 74-101, `Decode` 32-72, options 104-109 (unknown and repeated members are refused), `ValidateRun` 130-142. The campaign check goes after `RunCamp.Validate`, because it reads portals and people.
- Lists are stored in ordinal ID order. The restored state must capture to the same bytes.
- Checks that must learn about zombies: `core/snapshot/SnapshotHistoryValidation.cs:253-276`. It accepts a `Survivor` or `Structure` source only, and compares `HealthBefore` with the one global maximum health.

### 7. Actor profile, entry and removal

No profile exists. Today one global value is used in several places; `core/session/SessionAuthority.cs:173-198` (`TryAddHostile`) compares with `Definitions.MaximumHealth` and adds a `WorldHostile` contact. Shape the lookup as a pure static function that returns a small record, like `RoleDuty.GuardPost` in section 11.

For IDs copy `core/population/RunPopulation.cs:42-60`: `SurvivorId` writes and `Ordinal` reads one canonical form. New people enter through `Admit` 155-165, which keeps ordinal order.

### 8. Belongings and the batch insert

**Analog for the insert:** `core/inventory/RunInventory.cs:87-108` (`MintStacks`):

```csharp
long next = checked(NextItemId + stacks);
var items = Items.ToBuilder();
for (int index = 0; index < stacks; index++)
{
    items.Add(item: new InventoryItem(id: NextItemId + index, definitionId: definition.Id, ...));
}

return WithItems(items: items.ToImmutable(), nextItemId: next);
```

Check first, then add all items in one step. `RunPopulation.CreateInitialInventory` 62-90 shows a batch of worn items. Do not use `RunStash.Mint`, `PlaceNewCarried` or `EquipNew` for each item: every call checks the whole inventory.

**Analog for the seed:** `core/camp/resources/RunCampResources.cs:21-31`, a FNV-1a hash of a fixed prefix and the session key. The draws come from `core/ReplayRandom.cs:12-51`:

```csharp
uint hash = 2166136261;
foreach (char unit in "camp.wildlife:" + sessionKey)
{
    hash = unchecked((hash ^ unit) * 16777619);
}
```

Use a different prefix with the wave ID and the spawn index. `ReplayRandom` allows at most 1,000,000 draws and replays them from the start, so one short stream for each zombie is right.

### 9. Portal as a target, and the spit

**Analog:** the wildlife branch in `core/combat/RunProjectiles.cs`. All its parts are needed: health dictionary 86-88, `HitsWildlife` 129-132, `CanApply` 153-165, contact order 205-208, trace 255-267, apply 278-284.

```csharp
if (contact.Kind == ProjectileKind.Wildlife)
{
    decimal remaining = wildlife[contact.TargetId];
    decimal damage = Math.Min(val1: remaining, val2: contact.Arrow.Damage);
    wildlife[contact.TargetId] = remaining - damage;
    return new ProjectileImpact(contact: contact, damage: damage);
}
```

The contact order uses the enum value, so `Portal` is the last value of `ProjectileKind`. Structure damage is the branch at 286-299. `LaunchFrom` 48-62 fires without an item and is the model for the spit.

Melee: `core/combat/RunCombat.cs`, `StrikeTargets` 178-211 and `PickTarget` 213-232 (distance, then ordinal ID). A player's melee hit is its own revision (`SessionCommands.PublishAttack` 257-273), not a step.

### 10. Movement and blocking

**Analog:** `core/world/RunLocomotion.cs:149-162`. This is the one place that stops an actor, and `Trace` 96-147 uses it too:

```csharp
if (world is null || direction == 0 || survivor.Hostile || survivor.Health <= 0
        || BarrierFace(barriers: world.SurvivorBarriers,
                contactX: world.Origin.X + survivor.PositionSubunitsExact,
                direction: direction) is not { } face)
{
    return limit;
}
```

`survivor.Hostile` is the clause to replace with the zombie barriers. The direction of an actor without a player comes from `SessionRevisions.MovementControl` (line 241), which asks `Camp.IntentFor`. Add the campaign intent there.

### 11. Strikes and duties after the tick

**Analog:** `core/camp/CampActionPhase.cs:24-79`. Zombie strikes copy its `Strike`: find the living attacker, turn it, build a frame, call the shared `RunCombat.Prepare`, keep the frame when the shot is refused.

```csharp
(CombatStatus status, CombatCandidate? candidate) = RunCombat.Prepare(current: frame, attacker: turned,
        aim: new CombatAim(x: (double)to.x, y: (double)(to.y + RunTrajectoryContact.CentreSubunits)));
return status != CombatStatus.Accepted || candidate is null ? frame : Frame(root: frame,
        bundle: new CampBundle(camp: frame.Camp, population: candidate.Population,
                inventory: candidate.Inventory, world: frame.World, combat: candidate.Combat));
```

A zero-length step does nothing. Copy the guard of `core/camp/duty/HuntDuty.cs:73`: `interval.Now <= interval.Previous`.

**A duty** has two halves: `Decide` before movement returns `CampPolicyOutcome?` (null means "not my case"), and `Act` runs after movement. `RunCampPolicy.Duties` 236-281 calls each one through `Hook`. A new assault duty is one more block there, before `RoleDuty`:

```csharp
if (!turn.Done)
{
    turn = Hook(context: context, survivor: survivor, turn: turn, outcome: RoleDuty.Decide(
            context: At(context: context, turn: turn), survivor: survivor, activity: turn.Activity));
}
```

- `RunCampPolicy.Apply` 125-154 turns the outcome into an intent. It stops every activity except `Guarding` and `Defending` at the safety gate, so an assault activity must join that exception (135-136).
- Guard position: `core/camp/duty/RoleDuty.cs:80-98` (nearest wall, ordinal tie, moved inward). Side rules change this function and its tests.
- Closing on a target: `RoleDuty.Engage` 249-266. Shooting from a stance: `HuntDuty.Shoot` 87-124. Threat answers: `RunCampPolicy.DefenseSlot` 332-348.
- `Frame` 160-175 rebuilds the root from a bundle. It must carry the campaign.

### 12. Commands with receipts and reasons

**Analog:** `core/camp/actions/CampClearActions.cs`: `Clear` 23-60, `ClearEligibility` 67-87, `ClearBlock` 95-116 (reasons in a fixed order, reach first), private request class 119-123.

```csharp
CampActionStatus status = ClearBlock(root: current, actor: actor, clearing: clearing, site: site);
if (status == CampActionStatus.Accepted && terms.Price != price.Price)
{
    status = CampActionStatus.StaleQuote;
}

if (status != CampActionStatus.Accepted)
{
    return new PreparedCampAction(status: status, candidate: null);
}
```

- The eligibility row and the command use the same `...Block` function. Do the same for a rally order, or the prompt and the host will not agree.
- Payment is the last call: `core/camp/RunCampPayment.cs:54-78` (`Charge`), carried money of the actor only.
- `Charge` builds a **new** `CampCandidate` (76-77). If `CampCandidate` gets a campaign member, this line drops it without any error. Add the member there in the same plan.
- Receipts: `core/session/SessionCommands.cs:147-182` (`ApplyCampAction`): lost access, bad sequence, repeat with the same sequence and kind, then prepare and publish. `CommitCamp` 297-317 also needs the new member.
- `RunCampActions.Parse` 41-45 refuses unknown JSON members.

### 13. Host-only Continue and the end of play

No host-only gameplay call exists. Keep the thin public shape of `core/session/FoundationSession.cs`, with the work in one of its parts:

```csharp
public bool MarkReady(string bindingId)
{
    return Roster.MarkReady(bindingId: bindingId);
}
```

Take the lock and publish once, as `SessionRevisions.Step` does. The method must be public, because the game project cannot see Core internals.

### 14. Projections

**Analog:** `core/projections/CampProjections.cs:63-68` (rows from anonymous objects), `CampEvents` 106-116, `CampView` 131-163 (private eligibility rows, without `OutOfReach`). `core/projections/RunProjections.cs:39-94` builds the public world.

Public rows carry facts for everybody. Price and reason go only into the private `camp` view. The filter by explored terrain belongs here and not in the client.

### 15. DEBUG fixtures

**Analog:** `core/combat/CampCombatFixture.cs`, whole file inside `#if DEBUG`. `TriggerStructure` 38-62 is the model for `fixture-portal-attack`:

```csharp
if (session.FixtureMode is null || controller.BindingId is not "local" || sequence <= 0)
{
    return ("AccessLost", false);
}
```

It then uses the normal attack path, `session.AttackUncontrolled`, and never writes health itself. `CreateCamp` 64-88 and `DestroyedPortals` 124-130 are the model for the two new modes. A mode name has at most 16 characters.

### 16. Wire rows with checks

**Analog:** `F/camp/FoundationCampProtocol.cs`: field tables 19-69, `ValidateRow` 88-126, `ValidCampScope` 132-159.

```csharp
case "Portals":
    FoundationProtocol.Shape(value: row, names: Fields(names: PortalFields));
    _ = (Id(value: row, name: "Id"), Integer(value: row, name: "X"), Flag(value: row, name: "Active"));
    break;
```

`Shape` refuses missing and extra fields, so projection, field table and check change together. A rule across fields uses `Require(..., code: "WIRE_CAMP_...")`.

**One build for each revision:** copy `HostPublication` in `F/session/FoundationRunPublisher.cs:37-52`:

```csharp
if (ReferenceEquals(objA: snapshot, objB: _hostSource) && _hostPublished is not null)
{
    return _hostPublished;
}
```

Parts and their assembly are in `F/session/FoundationPublicWorld.cs`: `Offer` 36-67, `Complete` 141-165. A frame is at most 32,768 bytes. Rows stored as columns in a chunk have no analog.

### 17. Client composition and input (`F/RootCampaign.cs`)

**Analog:** `F/RootScene.cs`: `Dispose` 20-31, constructor 33-55, `ProjectCues` 89-104, `ProjectWorld` 106-135, `Report` 142-156, `Reset` 158-170, fields 177-186. It owns the parts, passes the readback on and holds no rule. The step order is in `F/FoundationRoot.cs:342-375` (`ShowWorld`).

**Input:** `F/IInputWorkspace.cs` has `CapturesWorld` and `Handle(command)`. `F/world/FoundationWorldInput.cs:149-152` and `HandleWorkspace` 211-241 turn a key into a command:

```csharp
InputWorkspaceCommand command = key.Keycode is Key.Escape
        ? InputWorkspaceCommand.Escape : key.PhysicalKeycode is Key.E
                ? InputWorkspaceCommand.Interact : InputWorkspaceCommand.Inventory;
```

Every other key falls into `Inventory` here, so `Key.M` needs its own branch. It also joins the filter at 149 and the poll list in `FoundationRoot.PollKeys` (line 380). `Refresh` 95-122 stops movement when a visible control has the focus, so buttons of a passive card need `FocusMode` None.

### 18. Pure view models (`F/campaign/`)

**Analog:** `F/camp/FoundationCampInteraction.cs`: copy IDs as constants 17-30, `Read` 87-99, `Observe` 154-171, `Decide` from 181.

```csharp
if (epoch <= 0 || readback is null || !readback.Views.TryGetValue(key: CampScope,
        value: out FoundationRunView? view) || view.Epoch != epoch ...)
{
    return null;
}
```

A missing or old view gives null, and null hides the surface. The class uses no engine type, so Tier 1 can test it. `F/hud/HudStateClockView.cs` shows the small display record that goes to the view.

### 19. Rally prompt, panel and banner

- **E order:** `FoundationCampInteraction.Decide` from 181; the plain E on a single nearby target is `FoundationWorldInput.SelectNearby` 275-290.
- **Panel flow:** `F/camp/tabs/CampSiteFlow.cs:50-85` observes the scope, closes on lost access with a notice and closes on malformed data with the general line.
- **Request in flight:** `F/camp/CampWindowRequests.cs`. `Track` 20-37 stores a guest's `Pending` request; `Resolve` 43-53 matches the result by sequence. Reuse this class, do not write a second one.
- **Sending:** `FoundationCoordinator.SubmitRunAction(kind, request)` in `F/session/FoundationRunRequests.cs:53-94`.
- **Reasons:** `F/camp/CampOrderLines.cs:172-196`, one `switch` from status to text; an unknown status reads `camp.error.unavailable`.
- **Banner:** `F/camp/tabs/CampNotice.cs:23-46` (z 52, one label, removed by time).

### 20. HUD panes

**Analog:** `F/hud/HudPaneVitals.cs`: constructor 15-19, `BuildVitals` 21-46, update 48-84.

```csharp
_clockBackplate = _owner.Fill(parent: parent, name: "ClockBackplate",
        at: new Rect2(x: 636, y: 8, width: 290, height: 24), color: new Color(r: 0.094f, g: 0.145f, b: 0.169f));
_clock = _owner.Text(parent: _clockBackplate, name: "Clock",
        at: new Rect2(x: 24, y: 0, width: 262, height: 24));
```

- Fixed rectangles, named nodes, and `_gateway.RequireThread()` as the first line of every method that touches a node.
- Hiding for spectators is in `F/hud/HudRunScene.cs:56-60`: without living control the whole HUD hides. The clock and the minimap need a rule before this return.
- The countdown text comes from `F/hud/FoundationHudState.cs:106-127`. The new text changes `tests/verification/CampClockTests.cs:41,53,64-69` and `tests/scenarios/camp-drivers.test.cjs:761-787`.
- `HudRunScene` places the `Hint` label at (636, 36, 290, 97) and the `Roster` at x 936. Check new rectangles against both.

### 21. World presenter and art

**Analog:** `F/camp/cues/FoundationCampWorld.cs:59-94` (portal view, stains):

```csharp
_groups.Begin();
try
{
    Art art = _assets.CampArt();
    ...
    _root.Visible = true;
}
catch (Exception error) when (error is InvalidDataException or KeyNotFoundException
        or InvalidOperationException or FormatException)
{
    _root.Visible = false;
    _drawn.Clear();
    _drawn.Add(item: "fault:" + error.Message);
}

_groups.Prune();
```

Nodes are matched by ID between `Begin` and `Prune`. One bad row hides the **whole** camp layer, so a new portal field must reach the projection, the check and the art decision in one plan. The art decision is a pure function: `CampArtCatalog.Portal` in `F/camp/cues/CampArtCatalog.cs:216-232`, with `F/camp/cues/CampPortalArt.cs` as its result.

**Loader:** `F/camp/cues/CampArtReader.cs`: `Parse` 23-45, `Load` 85-111 (size limit, code `CAMP_CUE_ART`), `ReadRects` 114-143. For a text or JSON file, `F/camp/CampCopyLoader.cs:10-28`.

### 22. Projectiles and actors on screen

**Analog for the spit:** `ProjectArrows` in `F/world/FoundationAppearance.cs:163-194`. One node for each ID, created on first sight, removed when the ID is gone. The scale is 16 px for one unit (`Point` 196-201).

**Bodies:** `F/rig/RigBodies.cs:18-26` picks a zombie body from a hash of the ID; replace that with the archetype. `F/rig/RigMotion.cs`: `Upper` 88-111 for the spit pose, and the death pose by time at 26-36. `Project` in `FoundationAppearance` 55-86 builds one new rig in a frame and hides the layer until all exist (76, 82-85). That is too slow for a crowd, and the plan changes it.

**Reading the rows:** `F/inventory/FoundationEquipmentProjection.cs:14-41`. It refuses a repeated ID with `RUN_APPEARANCE_DUPLICATE`.

### 23. Cues

**Analog:** `F/camp/audio/FoundationCampAudio.cs`: table 32-52, `EventCue` 105-118.

```csharp
new CampAudioCue(key: "night", category: "AU-20", routeId: "warning.day-night-retaliation-assault.night"),
```

`EventCue` returns null for a kind without a sound. This is how defenders and retaliation stay silent: the kind has no entry, and a test pins that. `F/camp/audio/CampAudioLedger.cs:24-72` plays an event once by (ID, kind, time) and skips old events for a late guest. The hearing range is in `F/camp/audio/CampAudioProgress.cs:17`.

### 24. Observations for the drivers

**Analog:** `F/automation/FoundationDiagnostics.cs:60-127`. `Observe` already has 23 parameters. Pass one campaign observation record, as `CampWindowObservation` does for the window. The host audit is a DEBUG read like `ReadSurvivors` 134-193, but its separate file has no analog.

### 25. Tier 1 tests

**Analog:** `tests/verification/CampClearingTests.cs:23-64`. A `///` summary on the class and on every test, `[Trait("Tier", "1")]` on the class, Shouldly with named arguments, tuples for several values:

```csharp
[Trait("Tier", "1")]
public sealed class CampClearingTests
{
    /// <summary>A player among a clearing's trees buys it with one priced command that commits once.</summary>
    [Fact]
    public void ClearTracer_FirstClearing_StartsPaidOrder()
```

| Need | Copy from |
| --- | --- |
| A refused order changes nothing | `Blocked` cases from `CampClearingTests.cs:66` |
| An edge test | `CampCoherenceTests.cs:134-164`; new names are `Phase08_E066_...`. One method for each edge; `tools/game-tests/edge-check.cjs` refuses a missing, repeated or unknown ID |
| Changed configuration is refused | `CampDefinitionsTests.cs:408-438` (`RejectChange`, `ReadChanged`) |
| Restore gives the same future | `CampCoherenceTests.cs`: `Restore` 741, `LockStep` 752, `Schedule` 771, `Rejects` 798, `Populate` 850 |
| Wire rows and bad values | `CampWireTests.cs:285-312` |
| Clock text through the real session | `CampClockTests.cs:46-54` |
| Time measurement | `CampConvergenceTests.cs:35,500` with `[Collection(name: nameof(CampSerialGroup))]`, so that it runs alone |

`RejectChange` needs the original text to occur exactly once in the file. Keep a helper inside a class that has the trait: a changed helper file without a trait selects every verification group.

### 26. Headless drivers

**Analog:** `tests/scenarios/camp-headless.cjs`: stream 69-90, `sample` 98-108, `advance` 122-131, `ledger` 181-195, `cueEntries` 198-204, `convergence` 206-226, `content` 228-234, `enter` 253-261, `campAction` 273-281, a full case `clock` 438-518.

```javascript
const frames = stream(state, peer, {frame: first.frame - 1}, reduce);
let opening;
try {
  opening = await sample(state, peer, row => world(row).Clock?.PhaseEndsAt !== null
    && world(row).Wildlife.length > 0, 'opening dawn');
  await advance(state, peer, target, clockEdges(dayMs, nightMs, target));
  frames();
} finally {
  frames.stop();
}
```

- Expected values come from the content files, not from numbers in the driver.
- `advance` uses small steps close to known edges. Add the release times and dawns of the campaign to the edges.
- The module exports `{open, reset, close, budgetMs, cases: tracked({...}), helpers}`; the keys of `cases` must equal the catalog rows in order.
- LAN: `tests/scenarios/camp-headless-lan.cjs:57-106` for the privacy check and the comparison at one common time. It has a host and one guest. For four peers copy `launch` and `join` in `tests/scenarios/survivors-headless.cjs:80-124` and `lanPrivacy` from 465.

### 27. Window drivers

**Analog:** `tests/scenarios/camp-solo.cjs`: `warnedOpen` 654-669 (a precondition error, steps to an edge, one picture with a condition on row and draw), `slim` 676-695, `record` 699-711, `stopRecording` 715-720. LAN: `tests/scenarios/camp-lan.cjs`. `warnedOpen` reads `campClock.Warning`; keep that field when the clock text changes.

### 28. Driver self-tests and prohibition judges

**Analog:** `tests/scenarios/camp-drivers.test.cjs`: the case list equals the catalog group (112-120). A judge is a pure function over plain data, like `judgeRace` in `camp-headless-lan.cjs:35-51`:

```javascript
function judgeRace(race, outcomes, before, after) {
  const fail = detail => { throw new Error('CAMP_RACE ' + race.name + ' ' + detail); };
  const won = outcomes.filter(entry => race.win.includes(entry.status));
  if (won.length !== 1) fail(won.length + ' winners ' + JSON.stringify(outcomes));
```

The scenario and the self-test call the same judge. How a prohibition test receives its bad or good subject has no analog in the game. Read `.claude/gsd-core/bin/lib/prohibition-enforcement.cjs` at the repository root first.

### 29. Catalog rows

**Analog:** the row `camp.headless.clock` in `tools/game-tests/catalog.json`. Fields: `id`, `adapter: "scenario"`, `group`, `runGroup`, `order`, `owner`, `tier`, `title`, `requirements`, `sourceIds`, `importance: "High"`, `rationale`, `tags`, `procedure`, `driver`, `setup`, `actions`, `expected`, `reset`, `roles`, `evidence`.

| Kind | Extra fields | Tags in the camp rows |
| --- | --- | --- |
| Headless | `tier: 2`, `phaseEnd: true` | `camp`, `headless` |
| Window | `tier: 3`, `needsGameWindow: true`, `freshProcessReason`, no `phaseEnd` | `camp`, `rendered`, `solo-rendered`, `inspection`; LAN adds `lan` |
| Planned four-player | `owner: 11`, `status: "planned"`, `variantOf`, run group `....four-player` | as its base row |

New rows use `owner: 8` and the tag `campaign`, **not** `camp`. The `CampCatalog_*` tests from `tools/game-tests/catalog.test.cjs:508` take every row with the tag `camp` and expect owner 7. Copy those tests for the campaign.

### 30. Inspection rows of the hand-off

**Analog:** key 7 of `handoffActivations` in `tools/game-tests/catalog.cjs:295-306` with `tests/scenarios/camp-inspection.cjs`. Key 8 of `handoff.json` has the 11 rows. `catalog.test.cjs:282-375` pins the counts of all keys and changes in the same plan.

## Shared Patterns

### One candidate, one publication
**Source:** `core/session/SessionRevisions.cs:26-46`
**Apply to:** every core change
Rules take immutable input and return a new or the same object. Only the session assigns the publication. A rule that finds nothing to do returns its input instance.

### Order without chance
**Source:** `RunProjectiles` 205-208, `RunCombat.PickTarget`, `RoleDuty.GuardPost`
**Apply to:** targets, waves, slots, member selection
Sort by the rule first and by ordinal ID last. Compare text with `StringComparer.Ordinal`.

### Exact numbers
**Source:** `JsonFields.Subunits`, `RunCampTerritory.InReach`
**Apply to:** all core rules
Positions are subunits (1,000 for one unit) in `long` or `decimal`. Time is whole milliseconds. Use `checked` for sums. `double` appears only in an aim and in client drawing.

### Errors
**Source:** `RunCamp.Require`, `JsonFields.Require`, `FoundationCampProtocol.Require`
**Apply to:** snapshot, configuration, wire
`InvalidDataException` with a stable code. Inside a step it ends the run, so a normal game situation must never throw. A refused command is a status and not an exception.

### Main thread
**Source:** `_gateway.RequireThread()` in all of `F/hud/` and `F/camp/tabs/`
**Apply to:** every method in `F/campaign/surfaces/` and `RootCampaign` that touches a node

### Views from state and time
**Source:** death pose in `RigMotion` 26-36, `CampAudioLedger`
**Apply to:** destruction clip, burst, stain, outcome card
Draw from `Elapsed` minus the event time. A late guest then sees the right picture.

## No Analog Found

Use the research and its appendices for these: [core](08-RESEARCH-CORE.md), [client](08-RESEARCH-CLIENT.md), [tests](08-RESEARCH-TESTS.md).

| File or part | Role | Data Flow | Reason and nearest help |
| --- | --- | --- | --- |
| Release queue | service | batch | Nothing schedules exact spawn times. `RunCampClock.Segments` helps with the edges |
| Actor profile | utility | transform | One global value for everybody today |
| Explored spans | service | transform | Nothing merges ranges |
| Column chunks `Hostiles`, `Bodies` | utility | streaming | All rows are objects today. Only the parts can be reused |
| Sky, sun, moon and light | component | transform | The sky is one opaque rectangle |
| Map, minimap and marker model | component | transform | `game/inspection/camp/CampMapView.cs` and `game/inspection/world/WorldMapScene.cs` belong to the inspection hub. Take ideas, not references |
| Victory card, defeat screen | component | request-response | No passive layer above the panels exists |
| Host-only Continue | controller | request-response | All gameplay calls are run actions with a living survivor |
| Host audit file | utility | file-I/O | Observations have one file for each peer |
| Prohibition target with subjects | test | transform | No test selects its subject from outside |

Belongings (section 8), crowd turns and the outcome rules have only a partial analog.

## Notes on the Research

The line references that were checked match the code. Three points to know:

1. `FoundationDiagnostics.Observe` has 23 parameters; the research says 22.
2. `RunCampPayment.Charge` 76-77 rebuilds the candidate. The research does not name this place for the campaign member.
3. `CampWireTests.cs:109-113` pins the protocol numbers as text, so piece 08 changes this test too.

## Metadata

**Analog search scope:** `core/`, `game/foundation/`, `tests/verification/`, `tests/scenarios/`, `tools/game-tests/`, `tools/asset-pipeline/`
**Reading depth:** the cited ranges, not every file in full
**Not run:** no build and no test
**Pattern extraction date:** 2026-12-22
