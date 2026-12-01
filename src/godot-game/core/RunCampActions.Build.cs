using System;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;

namespace KingdomZombies.Core;

/// <summary>Holds the construction, upgrade, repair and rebuild camp handlers.</summary>
internal static partial class RunCampActions
{
    /// <summary>
    /// Buys a tier-1 frame at an unbuilt wall or tower site with the visible price (D-12): the frame, the paid
    /// Construction order, its event and the payment commit in one candidate, and every block charges nothing. No
    /// action kind cancels or refunds the order (BUILD-03).
    /// </summary>
    private static RunCamp.Prepared Build(FoundationSession.RunPublication current, RunPopulation.Survivor actor,
            JsonElement request)
    {
        BuildData terms = Parse<BuildData>(request: request);
        if (!RunCamp.ValidId(id: terms.Site))
        {
            return new RunCamp.Prepared(status: RunCamp.Status.InvalidAction, candidate: null);
        }

        RunCampSites.Structure? structure = RunCampSites.Find(state: current.Camp.Sites, id: terms.Site);
        if (structure is not { Kind: RunCampSites.SiteKind.Wall or RunCampSites.SiteKind.Tower })
        {
            return new RunCamp.Prepared(status: RunCamp.Status.NotEligible, candidate: null);
        }

        RunCamp.Status status = BuildBlock(root: current, actor: actor, structure: structure);
        RunCampDefinitions.StructureTier tier = RunCampSites.TierOf(definitions: current.Definitions,
                kind: structure.Kind, tier: 1);
        if (status == RunCamp.Status.Accepted && terms.Price != tier.Price)
        {
            status = RunCamp.Status.StaleQuote;
        }

        if (status != RunCamp.Status.Accepted)
        {
            return new RunCamp.Prepared(status: status, candidate: null);
        }

        (RunWorld world, RunCampSites.State sites) = RunCampSites.StartFrame(world: current.World,
                state: current.Camp.Sites, structure: structure, definitions: current.Definitions,
                kind: RunCampSites.OrderKind.Construction, tier: 1, paid: tier.Price,
                workTotal: tier.WorkerMilliseconds / 1000, now: current.ElapsedMilliseconds);
        RunCamp camp = current.Camp.WithSites(sites: sites).WithEvent(kind: RunCamp.EventKind.OrderAccepted,
                at: current.ElapsedMilliseconds, subject: structure.Id);
        return RunCampPayment.Charge(current: current, payer: actor, price: tier.Price,
                prepared: new RunCamp.Prepared(status: RunCamp.Status.Accepted,
                        candidate: new RunCamp.Candidate(camp: camp, world: world)));
    }

    /// <summary>
    /// Checks a new frame in the handler's order, shared with the eligibility rows: reach first (so the camp view
    /// drops out-of-reach rows), then one order per site, a destroyed row, any living row, the completed-main tier
    /// prerequisite and the clearing and portal unlocks.
    /// </summary>
    private static RunCamp.Status BuildBlock(FoundationSession.RunPublication root, RunPopulation.Survivor actor,
            RunCampSites.Structure structure)
    {
        if (!RunCampSites.InReach(world: root.World, definitions: root.Definitions, survivor: actor,
                structure: structure))
        {
            return RunCamp.Status.OutOfReach;
        }

        if (structure.Order is not null)
        {
            return RunCamp.Status.OrderInProgress;
        }

        if (RunCampSites.DefenseOf(world: root.World, id: structure.Id) is { } defense)
        {
            return defense.Living ? RunCamp.Status.NotEligible : RunCamp.Status.Destroyed;
        }

        RunCamp.Status tier = RunCampSites.TierRequirement(root: root, kind: structure.Kind, tier: 1);
        return tier != RunCamp.Status.Accepted ? tier : RunCampSites.Access(root: root, structure: structure);
    }

    /// <summary>Pays for and orders the next tier; the structure care plan implements it.</summary>
    private static RunCamp.Prepared Upgrade(FoundationSession.RunPublication current, RunPopulation.Survivor actor,
            JsonElement request)
    {
        return NotImplemented(current: current, actor: actor, request: request);
    }

    /// <summary>Pays for and orders a repair to full health; the structure care plan implements it.</summary>
    private static RunCamp.Prepared Repair(FoundationSession.RunPublication current, RunPopulation.Survivor actor,
            JsonElement request)
    {
        return NotImplemented(current: current, actor: actor, request: request);
    }

    /// <summary>Pays for and orders a destroyed structure's rebuild; the structure care plan implements it.</summary>
    private static RunCamp.Prepared Rebuild(FoundationSession.RunPublication current, RunPopulation.Survivor actor,
            JsonElement request)
    {
        return NotImplemented(current: current, actor: actor, request: request);
    }

    /// <summary>
    /// Lists one camp-build row per wall or tower structure without a Defense row, in ordinal ID order, with the
    /// configured tier-1 price and the handler's status (the actor's carried money last), followed by the upgrade,
    /// repair and rebuild stubs.
    /// </summary>
    private static ImmutableArray<Eligibility> BuildEligibility(FoundationSession.RunPublication root,
            RunPopulation.Survivor actor)
    {
        return
        [
            .. root.Camp.Sites.Structures
                    .Where(predicate: structure => structure.Kind is RunCampSites.SiteKind.Wall
                            or RunCampSites.SiteKind.Tower
                            && RunCampSites.DefenseOf(world: root.World, id: structure.Id) is null)
                    .OrderBy(keySelector: structure => structure.Id, comparer: StringComparer.Ordinal)
                    .Select(selector: structure => BuildRow(root: root, actor: actor, structure: structure)),
            Unavailable(kind: "camp-upgrade"), Unavailable(kind: "camp-repair"), Unavailable(kind: "camp-rebuild"),
        ];
    }

    private static Eligibility BuildRow(FoundationSession.RunPublication root, RunPopulation.Survivor actor,
            RunCampSites.Structure structure)
    {
        int price = RunCampSites.TierOf(definitions: root.Definitions, kind: structure.Kind, tier: 1).Price;
        RunCamp.Status status = BuildBlock(root: root, actor: actor, structure: structure);
        if (status == RunCamp.Status.Accepted)
        {
            status = RunCampPayment.Funds(inventory: root.Inventory, definitions: root.Definitions,
                    survivorId: actor.Id, price: price);
        }

        return new Eligibility(kind: "camp-build", targetId: structure.Id, price: price, status: status);
    }

    /// <summary>The camp-build wire request: the site ID and the visible tier-1 price.</summary>
    private sealed class BuildData
    {
        public required string Site { get; init; }
        public required int Price { get; init; }
    }
}
