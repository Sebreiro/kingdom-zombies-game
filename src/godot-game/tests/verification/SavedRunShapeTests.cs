using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Pins the names of all members below <c>run</c> in a save. A member that comes, goes or gets another name makes
/// every older save unreadable, because the reader is strict. The kept saves of released games guard this too, but the
/// first of them exists only after the first release.
/// </summary>
[Trait("Tier", "1")]
public sealed class SavedRunShapeTests
{
    /// <summary>
    /// Every member that a save of this format has. A change here needs a new format and a conversion step, see
    /// section 4 of <c>docs/architecture/saves.md</c>. Nobody may only correct the list.
    /// </summary>
    [Fact]
    public void Run_OfToday_HasTheseMembers()
    {
        string.Join(separator: '\n', values: Shape()).ShouldBe(expected: Members.ReplaceLineEndings(
                replacementText: "\n").Replace(oldValue: "\n  ", newValue: " ", comparisonType:
                StringComparison.Ordinal), customMessage: "a changed member needs a new format and a conversion step");
    }

    /// <summary>The list comes from the types. The text of a real run has no member outside of it.</summary>
    [Fact]
    public void Run_OfAFight_HasNoOtherMember()
    {
        HashSet<string> known = [.. Shape().SelectMany(selector: line => line.Split(separator: ": ") is [{ } path,
                { } names] ? names.Split(separator: ' ').Select(selector: name => path + "." + name) : [])];
        using var run = JsonDocument.Parse(utf8Json: SavedRunTests.Fight().CaptureRunSnapshot());
        string[] found = [.. Names(element: run.RootElement, path: "run").Distinct(comparer: StringComparer.Ordinal)];
        found.Length.ShouldBeGreaterThan(expected: 200);
        found.Except(second: known, comparer: StringComparer.Ordinal).ShouldBeEmpty();
    }

    /// <summary>The members of each record. A line that begins with two spaces goes on with the one above it.</summary>
    private const string Members = """
            run: AttackReceipts Camp CampReceipts Campaign Combat Elapsed FoodReceipts Intents Inventory ItemReceipts
              Links Loot Participants Population RespawnReceipts Revision SessionId Succession Version World
            run.AttackReceipts: Generation Id Sequence Status
            run.Camp: Clock Events Guards NextEventSequence People Resources Sites Territory Works
            run.Camp.Clock: Day Night PhaseEndsAt PhaseStartedAt Processed
            run.Camp.Events: At Kind Sequence Subject
            run.Camp.Guards: Attackers Slots
            run.Camp.Guards.Attackers: At StructureId SurvivorId
            run.Camp.Guards.Slots: Id ReadyAt StructureId TargetId
            run.Camp.People: Activities Intents JobChanges NextRecruitOrdinal Reservations
            run.Camp.People.Activities: Cargo DecidedAt Kind Reason Stage SurvivorId TargetId
            run.Camp.People.Intents: Direction SurvivorId
            run.Camp.People.Reservations: ItemId Quantity SurvivorId
            run.Camp.Resources: Animals Harvests PlantDay Plants RuntimeContract WildlifeDay WildlifeDraw
              WildlifeSeed
            run.Camp.Resources.Animals: Day Facing Health Id Species X Zone
            run.Camp.Resources.Harvests: PlantId SurvivorId WorkMilliseconds
            run.Camp.Resources.Plants: Food Id Stock X
            run.Camp.Sites: Structures
            run.Camp.Sites.Structures: CompletedTier Id Kind LastCompletedTier Order Side X
            run.Camp.Sites.Structures.Order: AcceptedAt Contributors Kind Paid TargetTier WorkDone WorkTotal
            run.Camp.Territory: Clearings Portals
            run.Camp.Territory.Clearings: Cleared Id Order Side X
            run.Camp.Territory.Clearings.Order: AcceptedAt Contributors Kind Paid TargetTier WorkDone WorkTotal
            run.Camp.Territory.Portals: Active Id Side X
            run.Camp.Works: Alarm Benches Borrowers ForageDraws ForageSeed QueueMoves Stores Trips
            run.Camp.Works.Alarm: QuietSince RungAt
            run.Camp.Works.Benches: Products Queue SiteId Wood Work
            run.Camp.Works.Benches.Products: ProductId Quantity
            run.Camp.Works.Stores: Id Wood WorkMilliseconds
            run.Camp.Works.Trips: SurvivorId WorkMilliseconds X
            run.CampReceipts: BindingId Generation Kind Sequence Status
            run.Campaign: Explored LastDawnDay LastMark LastNightDay LastOrder LastZombie NextTrigger Orders Outcome
              Portals RuntimeContract Secret Warriors Waves Zombies
            run.Campaign.Explored: From To
            run.Campaign.Orders: Id Members Payer Phase PortalId Side StartedAt
            run.Campaign.Outcome: DefeatAt DefeatDay Dismissed MainDestroyed NoSurvivors VictoryAt VictoryDay
            run.Campaign.Portals: Defenses DestroyedAt Health Id LastDefenseAt
            run.Campaign.Warriors: Side SurvivorId
            run.Campaign.Waves: Id Inputs Kind ReadyAt Released SourceId StartedAt Trigger TriggeredAt
            run.Campaign.Waves.Inputs: Count Quality Stage Weights WindowMs
            run.Campaign.Zombies: DestinationId Direction Id Mode SourceId StopX TargetId WaveId
            run.Combat: Arrows FatalHits Impacts LastArrowId
            run.Combat.Arrows: Aim Damage ExpiresAt Gravity Hostile Id LaunchedAt Position SourceId SourceKind Type
              Velocity
            run.Combat.Arrows.Aim: X Y
            run.Combat.Arrows.Position: X Y
            run.Combat.Arrows.Velocity: X Y
            run.Combat.FatalHits: At Damage HealthAfter HealthBefore Raw SourceId SourceKind TargetId
            run.Combat.Impacts: ArrowId At Damage Hit Kind SourceId SourceKind TargetId Type
            run.Combat.Impacts.Hit: At Damage HealthAfter HealthBefore Raw SourceId SourceKind TargetId
            run.FoodReceipts: BindingId Generation Sequence Status
            run.Intents: BindingId Direction Generation Look Sequence Sprint
            run.Inventory: Items LegacyStash MaximumContainerLevels NextItemId QuickReferences StashGrid
              StashPageCount
            run.Inventory.Items: Condition DefinitionId Id Layout Location Quantity Storage
            run.Inventory.Items.Layout: FitFile FitItem Footprint Icon Legacy MaximumCondition MaximumStack Pack
              Rotatable Slot Storage
            run.Inventory.Items.Layout.Footprint: Height Width
            run.Inventory.Items.Layout.Storage: Height Width
            run.Inventory.Items.Location: Footprint GridId Kind Rotated Slot TargetId X Y
            run.Inventory.Items.Location.Footprint: Height Width
            run.Inventory.Items.Storage: Height Width
            run.Inventory.QuickReferences: ItemId Slot SurvivorId
            run.Inventory.StashGrid: Height Width
            run.ItemReceipts: BindingId Generation Selection SelectionLost Sequence StashEffect Status
            run.ItemReceipts.Selection: Id Kind PageIndex Token
            run.ItemReceipts.StashEffect: ChangedCells MorePages PageNumber
            run.ItemReceipts.StashEffect.ChangedCells: X Y
            run.Links: PlayerId SurvivorId
            run.Loot: Deaths LastTargetId Targets
            run.Loot.Deaths: At Contact CorpseId Lease SurvivorId
            run.Loot.Deaths.Contact: X Y
            run.Loot.Deaths.Lease: BindingId Generation PlayerId Reassigned SessionId Slot SurvivorId
            run.Loot.Targets: Anchor EmptySince Generated
            run.Loot.Targets.Anchor: Contact Id Kind
            run.Loot.Targets.Anchor.Contact: X Y
            run.Participants: ActorId BindingId Elapsed Facing Label PlayerId Position Ready Slot
            run.Population: IssuedBindings LastControlGeneration Leases Survivors
            run.Population.Leases: BindingId Generation PlayerId Reassigned SessionId Slot SurvivorId
            run.Population.Survivors: AttackAvailableAt EatAt Facing Fight FlinchAt FoodAvailableAt Health Height
              Hostile Id InsideId JumpStartedAt LastStaminaSpend LeftStrike MovementAt MovementPose Position ReachAt
              RestStartedAt RightStrike Role SprintBlock SprintFence Stamina StrikeAim StrikeAt StrikeHand Strikes
              StruckId
            run.Population.Survivors.Fight: ActsAt DownAt DownSide LandsAt ShoveAt StaggerUntil
            run.Population.Survivors.LeftStrike: At Heavy Item ReadyAt Turn
            run.Population.Survivors.RightStrike: At Heavy Item ReadyAt Turn
            run.Population.Survivors.SprintFence: Generation Sequence
            run.Population.Survivors.StrikeAim: X Y
            run.RespawnReceipts: BindingId Epoch Sequence Status
            run.Succession: DrawPosition RuntimeContract Seed Waiting
            run.Succession.Waiting: At BindingId Epoch Slot
            run.World: Anchors Blockers Defenses Ground Hostiles MainBuilding Origin Ranges
            run.World.Anchors: Contact Id Kind
            run.World.Anchors.Contact: X Y
            run.World.Blockers: Id Maximum Minimum
            run.World.Blockers.Maximum: X Y
            run.World.Blockers.Minimum: X Y
            run.World.Defenses: Completed Contact Health Id IsWall Living Maximum
            run.World.Defenses.Contact: X Y
            run.World.Hostiles: Contact Id
            run.World.Hostiles.Contact: X Y
            run.World.MainBuilding: X Y
            run.World.Origin: X Y
            run.World.Ranges: DangerUnits LocalUnits RefugeUnits StashUnits
            """;

    /// <summary>Gives a line for each record of a save: its place and its members by name.</summary>
    private static List<string> Shape()
    {
        var lines = new List<string>();
        Add(type: typeof(RunSnapshotDocument), path: "run", lines: lines);
        return lines;
    }

    private static void Add(Type type, string path, List<string> lines)
    {
        PropertyInfo[] members = [.. type.GetProperties(bindingAttr: BindingFlags.Instance | BindingFlags.Public)
                .OrderBy(keySelector: member => member.Name, comparer: StringComparer.Ordinal)];
        lines.Add(item: path + ": " + string.Join(separator: ' ', values: members.Select(
                selector: member => member.Name)));
        foreach (PropertyInfo member in members)
        {
            Type plain = Nullable.GetUnderlyingType(nullableType: member.PropertyType) ?? member.PropertyType;
            plain = plain.IsArray ? plain.GetElementType().ShouldNotBeNull() : plain.IsGenericType
                    && plain.GetGenericTypeDefinition() == typeof(ImmutableArray<>) ? plain.GetGenericArguments()[0]
                    : plain;
            if (plain.IsEnum || plain.IsPrimitive || plain == typeof(string) || plain == typeof(decimal))
            {
                continue;
            }

            plain.Assembly.ShouldBe(expected: typeof(RunSnapshotDocument).Assembly, customMessage: path + "."
                    + member.Name);
            Add(type: plain, path: path + "." + member.Name, lines: lines);
        }
    }

    private static IEnumerable<string> Names(JsonElement element, string path)
    {
        return element.ValueKind switch
        {
            JsonValueKind.Object => element.EnumerateObject().SelectMany(selector: member => Names(
                    element: member.Value, path: path + "." + member.Name).Prepend(element: path + "."
                            + member.Name)),
            JsonValueKind.Array => element.EnumerateArray().SelectMany(selector: row => Names(element: row,
                    path: path)),
            _ => [],
        };
    }
}
