#if DEBUG
using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Combat;

/// <summary>
/// The full camp of the camp-jobs fixture mode, for the job list of the People tab: the main building and the
/// barracks stand on their last level, and the sawmill and the workshop stand on level 1. The camp has
/// <see cref="People"/> people on as many places. <see cref="_jobs"/> gives some of them a job, and each of these
/// has the tool of the job in a hand, taken from the start stash. The jobs of the two buildings are full. The first
/// survivors keep no job, because players and their guests take them. Everything goes in with one publication, and
/// the normal rules run from there.
/// </summary>
internal static class CampJobsFixture
{
    internal const string Mode = "camp-jobs";

    /// <summary>The people of the camp, the same number as its places.</summary>
    internal const int People = 40;

    /// <summary>Fills a fresh authored camp. False when the content of the game no longer allows this camp.</summary>
    internal static bool Fill(FoundationSession session)
    {
        return session.UnderInventoryAuthority(action: root => root is not null && Fill(session: session, root: root));
    }

    /// <summary>
    /// Fills the camp of a fixture up to this number of people with the next recruits. Each one wears the clothes of
    /// the start and has no job, and the stash loses nothing. Null when the content of the game does not allow it.
    /// </summary>
    internal static (RunPopulation population, RunInventory inventory, CampPeopleState people)? Join(
            RunPublication root, int count)
    {
        RunPopulation population = root.Population;
        RunInventory inventory = root.Inventory;
        CampPeopleState people = root.Camp.People;
        while (population.Ordinary().Length < count)
        {
            (string id, people) = RunCampPeople.NextRecruit(state: people);
            if (population.Admit(survivor: Newcomer(definitions: root.Definitions, id: id)) is not { } admitted
                    || Dress(inventory: inventory, definitions: root.Definitions, population: admitted, id: id)
                            is not { } dressed)
            {
                return null;
            }

            (population, inventory) = (admitted, dressed);
        }

        return (population, inventory, people);
    }

    /// <summary>Puts a finished building, wall or tower with full health on its site.</summary>
    internal static (RunCamp camp, RunWorld world) Stand(RunCamp camp, RunWorld world, RunDefinitions definitions,
            CampStructure site, int tier)
    {
        decimal health = RunCampSites.TierOf(definitions: definitions, kind: site.Kind, tier: tier).MaximumHealth;
        WorldPoint contact = RunCampSites.DefenseOf(world: world, id: site.Id)?.Contact
                ?? new WorldPoint(x: site.X, y: world.Origin.Y + world.GroundContactSubunits);
        var body = new WorldDefense(id: site.Id, contact: contact, completed: true, living: true,
                isWall: site.Kind == SiteKind.Wall, health: health, maximum: health);
        var building = new CampStructure(id: site.Id, kind: site.Kind, side: site.Side, x: site.X,
                completedTier: tier, lastCompletedTier: tier, order: null);
        return (camp.WithSites(sites: RunCampSites.WithStructure(state: camp.Sites, structure: building)),
                world.WithDefenses(defenses: world.Defenses.RemoveAll(match: row => StringComparer.Ordinal.Equals(
                        x: row.Id, y: site.Id)).Add(item: body)));
    }

    // The first survivor with a job: the survivors before it are for the local player and three guests.
    private const int FirstWorker = 5;

    private static readonly ImmutableArray<(string role, int count)> _jobs =
    [
        ("lumberjack", 2), ("workshop-master", 1), ("worker", 4), ("gatherer", 6),
    ];

    private static bool Fill(FoundationSession session, RunPublication root)
    {
        RunCamp camp = root.Camp;
        RunWorld world = root.World;
        foreach (CampStructure site in camp.Sites.Structures)
        {
            if (Tier(definitions: root.Definitions, kind: site.Kind) is { } tier)
            {
                (camp, world) = Stand(camp: camp, world: world, definitions: root.Definitions, site: site, tier: tier);
            }
        }

        return Join(root: root, count: People) is { } full && Employ(population: full.population,
                inventory: full.inventory, definitions: root.Definitions) is { } crew
                && RunInventoryRules.IsValid(inventory: crew.inventory, definitions: root.Definitions,
                        population: crew.population)
                && session.Revisions.TryPublish(participants: root.Snapshot.Participants, world: world,
                        population: crew.population, inventory: crew.inventory,
                        camp: camp.WithPeople(people: full.people));
    }

    /// <summary>Gets the level of a building in this camp, or null for a site that stays unbuilt.</summary>
    private static int? Tier(RunDefinitions definitions, SiteKind kind)
    {
        return kind switch
        {
            SiteKind.Main or SiteKind.Barracks => CampBuildingSites.HighestTier(definitions: definitions, kind: kind),
            SiteKind.Sawmill or SiteKind.Workshop => 1,
            _ => null,
        };
    }

    private static RunSurvivor Newcomer(RunDefinitions definitions, string id)
    {
        return new RunSurvivor(id: id, positionSubunits: RunPopulation.StartingPosition, facing: 1,
                health: definitions.MaximumHealth, stamina: definitions.MaximumStamina, role: definitions.InitialRole);
    }

    private static RunInventory? Dress(RunInventory inventory, RunDefinitions definitions, RunPopulation population,
            string id)
    {
        RunInventory? dressed = inventory;
        foreach (string item in definitions.StartingOutfit)
        {
            dressed = dressed is null || definitions.Items[item].Slot is not { } slot ? null
                    : RunStash.EquipNew(inventory: dressed, definitions: definitions, population: population,
                            survivorId: id, slot: slot, definitionId: item);
        }

        return dressed;
    }

    /// <summary>
    /// Gives the jobs in the order of the people, and each holder the items of its job from the stash. Null when a
    /// job does not exist or the stash has no such item.
    /// </summary>
    private static (RunPopulation population, RunInventory inventory)? Employ(RunPopulation population,
            RunInventory inventory, RunDefinitions definitions)
    {
        int ordinal = FirstWorker;
        foreach (string job in _jobs.SelectMany(selector: row => Enumerable.Repeat(element: row.role,
                count: row.count)))
        {
            string id = RunPopulation.SurvivorId(ordinal: ordinal++);
            RunSurvivor person = population.Survivors.Single(predicate: row => StringComparer.Ordinal.Equals(
                    x: row.Id, y: id));
            population = population.Replace(previous: person, current: person with { Role = job });
            if (!definitions.Camp.Jobs.TryGetRole(id: job, role: out JobRole? role)
                    || role.RequiredItems.Aggregate(seed: (RunInventory?)inventory, func: (current, item) =>
                            current is null ? null : Take(inventory: current, survivorId: id, item: item))
                            is not { } equipped)
            {
                return null;
            }

            inventory = equipped;
        }

        return (population, inventory);
    }

    /// <summary>Moves the first such item of the stash into the free hand of the survivor.</summary>
    private static RunInventory? Take(RunInventory inventory, string survivorId, string item)
    {
        string? hand = RunCombatRefill.Hands.FirstOrDefault(predicate: slot => inventory.Equipped(
                survivorId: survivorId, slot: slot) is null);
        InventoryItem? tool = inventory.Items.Where(predicate: row => row.Location is StashCell
                && StringComparer.Ordinal.Equals(x: row.DefinitionId, y: item))
                .OrderBy(keySelector: row => row.Id).FirstOrDefault();
        return hand is null || tool is null ? null : RunItemTransfer.Move(inventory: inventory,
                expected: inventory.PathTo(itemId: tool.Id), destination: new Equipment(survivorId: survivorId,
                        slot: hand));
    }
}
#endif
