using System;
using System.Collections.Generic;
using System.IO;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Camp.Territory;
using KingdomZombies.Core.Campaign;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Session;

/// <summary>
/// Opens <see cref="FoundationSession"/> runs: the composition factories and the first publication of
/// a new run with its authored camp.
/// </summary>
internal static class SessionOpening
{
    internal static FoundationSession CreateFromResources(string sessionId, string playerId, string actorId,
            string secret, Func<string, int, byte[]?> read, bool observeWorld = false, string? fixture = null)
    {
        var documents = RunDocuments.Read(read: read);
        RunWorld world = RunWorld.Foundation;
#if DEBUG
        if (fixture is not null)
        {
            return RunCombatFixture.Create(mode: fixture, sessionId: sessionId, playerId: playerId,
                    actorId: actorId, definitions: documents.Definitions, documents: documents);
        }

        if (observeWorld)
        {
            world = RunWorld.Observed;
        }
#endif
        return Create(documents: documents, sessionId: sessionId, playerId: playerId, actorId: actorId,
                secret: secret, world: world);
    }

    /// <summary>
    /// Opens the ordinary run with its authored camp from the given files. The world is the ordinary one unless named.
    /// </summary>
    internal static FoundationSession Create(RunDocuments documents, string sessionId, string playerId,
            string actorId, string secret, RunWorld? world = null)
    {
        RunDefinitions definitions = documents.Definitions;
        world ??= RunWorld.Foundation;
        var configuredWorld = new RunWorld(origin: world.Origin, groundContactSubunits: world.GroundContactSubunits,
                mainBuilding: world.MainBuilding, ranges: definitions.Ranges, defenses: world.Defenses,
                blockers: world.Blockers, hostiles: world.Hostiles, anchors: world.Anchors);
        return new FoundationSession(sessionId: sessionId, playerId: playerId, actorId: actorId, secret: secret,
                world: configuredWorld, definitions: definitions, authoredCamp: true, documents: documents);
    }

#if DEBUG
    internal static FoundationSession CreateObserved(string sessionId, string playerId, string actorId, string secret)
    {
        return new FoundationSession(sessionId: sessionId, playerId: playerId, actorId: actorId, secret: secret,
                world: RunWorld.Observed);
    }
#endif

    /// <summary>
    /// Builds the first publication. The secret of the campaign and the seeds of the wildlife, of the foraging and of
    /// the succession follow from the secret of the run alone. The saved run holds these four and never the secret of
    /// the run.
    /// </summary>
    internal static RunPublication FirstPublication(string sessionId, string playerId, string actorId, string secret,
            RunWorld world, RunDefinitions? definitions, bool authoredCamp, IEnumerable<string>? destroyedPortals)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(argument: secret);
        ArgumentNullException.ThrowIfNull(argument: world);
        world.Validate();
        definitions ??= RunDefinitions.Default;
        if (definitions.Camp.Sites.LeftEdgeSubunits != -RunWorld.TravelLimitSubunits
                || definitions.Camp.Sites.RightEdgeSubunits != RunWorld.TravelLimitSubunits)
        {
            throw new InvalidDataException(message: "RUN_WORLD_EDGES");
        }

        var population = RunPopulation.Create(definitions: definitions, sessionId: sessionId, playerId: playerId);
        var inventory = RunInventory.Create(definitions: definitions, population: population);
        if (!RunInventoryRules.IsValid(inventory: inventory, definitions: definitions, population: population))
        {
            throw new InvalidDataException(message: "RUN_INVENTORY_INVALID");
        }

        var snapshot = new FoundationSnapshot(sessionId: sessionId, revision: 0, participants:
                [new FoundationParticipantState(bindingId: "local", label: "Player 1", slot: 1, ready: true,
                        actor: new FoundationActorState(sessionId: sessionId, playerId: playerId, actorId: actorId,
                                positionSubunits: RunPopulation.StartingPosition, facing: 1,
                                elapsedMilliseconds: 0))]);
        (world, LootState loot) = RunDeathAndLoot.Reconcile(world: world, inventory: inventory,
                loot: LootState.Empty, now: 0, delay: definitions.LootEmptyDelay);
        (world, RunCamp camp, RunCampaign campaign) = StartCamp(world: world, definitions: definitions,
                secret: secret, authoredCamp: authoredCamp, destroyedPortals: destroyedPortals);
        return new RunPublication(snapshot: snapshot, world: world, elapsedMilliseconds: 0,
                definitions: definitions, population: population, inventory: inventory, combat: CombatState.Empty,
                loot: loot, succession: RunSuccession.Start(secret: secret), camp: camp,
                campaign: campaign);
    }

    private static (RunWorld world, RunCamp camp, RunCampaign campaign) StartCamp(RunWorld world,
            RunDefinitions definitions, string secret, bool authoredCamp, IEnumerable<string>? destroyedPortals)
    {
        string[] destroyed = destroyedPortals is null ? [] : [.. destroyedPortals];
        if (destroyed.Length > 0 && !authoredCamp)
        {
            throw new ArgumentException(message: "RUN_CAMP_DESTROYED_WITHOUT_AUTHORED",
                    paramName: nameof(destroyedPortals));
        }

        var camp = RunCamp.Initial(definitions: definitions, secret: secret);
        if (authoredCamp)
        {
            SiteMap map = definitions.Camp.Sites;
            camp = camp.WithTerritory(territory: RunCampTerritory.Authored(map: map, destroyedPortals: destroyed))
                    .WithSites(sites: RunCampSites.Authored(map: map, buildings: definitions.Camp.Buildings));
            (CampSitesState sites, world) = RunCampSites.SeedMain(state: camp.Sites, world: world,
                    definitions: definitions);
            camp = camp.WithSites(sites: sites);
        }

        RunWorld derived = RunCampTerritory.WithBarriers(world: world, state: camp.Territory,
                map: definitions.Camp.Sites);
        derived.Validate();
        return (derived, camp, authoredCamp ? RunCampaign.Initial(definitions: definitions, territory: camp.Territory,
                secret: secret) : RunCampaign.Empty);
    }
}
