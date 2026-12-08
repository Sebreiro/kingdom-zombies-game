using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Camp.Actions;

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

    /// <summary>
    /// Buys the next tier of a completed structure with the visible price (D-12): the paid Upgrade order captures the
    /// target tier's price and work, and the Defense keeps its old tier, benefits and actual health until the sites
    /// tick completes the order at full destination health; every block charges nothing.
    /// </summary>
    private static RunCamp.Prepared Upgrade(FoundationSession.RunPublication current, RunPopulation.Survivor actor,
            JsonElement request)
    {
        BuildData terms = Parse<BuildData>(request: request);
        if (!RunCamp.ValidId(id: terms.Site))
        {
            return new RunCamp.Prepared(status: RunCamp.Status.InvalidAction, candidate: null);
        }

        if (RunCampSites.Find(state: current.Camp.Sites, id: terms.Site) is not { } structure)
        {
            return new RunCamp.Prepared(status: RunCamp.Status.NotEligible, candidate: null);
        }

        RunCamp.Status status = UpgradeBlock(root: current, actor: actor, structure: structure);
        if (status != RunCamp.Status.Accepted)
        {
            return new RunCamp.Prepared(status: status, candidate: null);
        }

        int target = structure.CompletedTier + 1;
        RunCampDefinitions.StructureTier tier = RunCampSites.TierOf(definitions: current.Definitions,
                kind: structure.Kind, tier: target);
        if (terms.Price != tier.Price)
        {
            return new RunCamp.Prepared(status: RunCamp.Status.StaleQuote, candidate: null);
        }

        var order = new RunCampSites.Order(kind: RunCampSites.OrderKind.Upgrade, targetTier: target, paid: tier.Price,
                workTotal: tier.WorkerMilliseconds / 1000, workDone: 0, contributors: [],
                acceptedAt: current.ElapsedMilliseconds);
        return Purchase(current: current, actor: actor, sites: RunCampSites.WithStructure(state: current.Camp.Sites,
                structure: structure.WithOrder(order: order)), world: null, structureId: structure.Id,
                price: tier.Price);
    }

    /// <summary>
    /// Checks an upgrade in the handler's order, shared with the eligibility rows: reach first, then one order per
    /// structure, a missing Defense, a destroyed structure, an unfinished or untiered structure, and the next tier's
    /// rule (HighestTier above tier 3, TierRequired below the completed main tier; a pending order unlocks nothing).
    /// </summary>
    private static RunCamp.Status UpgradeBlock(FoundationSession.RunPublication root, RunPopulation.Survivor actor,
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

        if (RunCampSites.DefenseOf(world: root.World, id: structure.Id) is not { } defense)
        {
            return RunCamp.Status.NotEligible;
        }

        if (!defense.Living)
        {
            return RunCamp.Status.Destroyed;
        }

        return !defense.Completed || structure.CompletedTier < 1 ? RunCamp.Status.NotEligible
                : RunCampSites.TierRequirement(root: root, kind: structure.Kind, tier: structure.CompletedTier + 1);
    }

    /// <summary>
    /// Buys a repair to full health with the visible flat fee of the completed tier (D-12): the paid Repair order, its
    /// event and the payment commit in one candidate. The fee never depends on missing health, and workers restore
    /// the health later in the tick; every block charges nothing.
    /// </summary>
    private static RunCamp.Prepared Repair(FoundationSession.RunPublication current, RunPopulation.Survivor actor,
            JsonElement request)
    {
        BuildData terms = Parse<BuildData>(request: request);
        if (!RunCamp.ValidId(id: terms.Site))
        {
            return new RunCamp.Prepared(status: RunCamp.Status.InvalidAction, candidate: null);
        }

        if (RunCampSites.Find(state: current.Camp.Sites, id: terms.Site) is not { } structure)
        {
            return new RunCamp.Prepared(status: RunCamp.Status.NotEligible, candidate: null);
        }

        RunCamp.Status status = RepairBlock(root: current, actor: actor, structure: structure);
        if (status != RunCamp.Status.Accepted)
        {
            return new RunCamp.Prepared(status: status, candidate: null);
        }

        int fee = RunCampSites.TierOf(definitions: current.Definitions, kind: structure.Kind,
                tier: structure.CompletedTier).RepairFee;
        if (terms.Price != fee)
        {
            return new RunCamp.Prepared(status: RunCamp.Status.StaleQuote, candidate: null);
        }

        var order = new RunCampSites.Order(kind: RunCampSites.OrderKind.Repair, targetTier: structure.CompletedTier,
                paid: fee, workTotal: null, workDone: 0, contributors: [], acceptedAt: current.ElapsedMilliseconds);
        return Purchase(current: current, actor: actor, sites: RunCampSites.WithStructure(state: current.Camp.Sites,
                structure: structure.WithOrder(order: order)), world: null, structureId: structure.Id, price: fee);
    }

    /// <summary>
    /// Checks a repair in the handler's order, shared with the eligibility rows: reach first, then one order per
    /// structure (repair and upgrade never run together), a missing Defense, a destroyed structure (never repaired,
    /// the main building included), an unfinished or untiered structure without a maximum, and full health.
    /// </summary>
    private static RunCamp.Status RepairBlock(FoundationSession.RunPublication root, RunPopulation.Survivor actor,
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

        if (RunCampSites.DefenseOf(world: root.World, id: structure.Id) is not { } defense)
        {
            return RunCamp.Status.NotEligible;
        }

        if (!defense.Living)
        {
            return RunCamp.Status.Destroyed;
        }

        if (!defense.Completed || structure.CompletedTier < 1 || defense.Maximum is not { } maximum)
        {
            return RunCamp.Status.NotEligible;
        }

        return defense.Health >= maximum ? RunCamp.Status.FullHealth : RunCamp.Status.Accepted;
    }

    /// <summary>
    /// Commits a purchase that holds an accepted order: the new sites section and the OrderAccepted event join the
    /// current camp, with an optional world change, and the payment charges the configured price last.
    /// </summary>
    private static RunCamp.Prepared Purchase(FoundationSession.RunPublication current, RunPopulation.Survivor actor,
            RunCampSites.State sites, RunWorld? world, string structureId, int price)
    {
        RunCamp camp = current.Camp.WithSites(sites: sites).WithEvent(kind: RunCamp.EventKind.OrderAccepted,
                at: current.ElapsedMilliseconds, subject: structureId);
        return RunCampPayment.Charge(current: current, payer: actor, price: price,
                prepared: new RunCamp.Prepared(status: RunCamp.Status.Accepted,
                        candidate: new RunCamp.Candidate(camp: camp, world: world)));
    }

    /// <summary>
    /// Buys the rebuild of a destroyed wall or tower at its last completed tier with the visible price (D-12): a
    /// living frame at the unfinished fraction of that tier's maximum replaces the dead row, and the paid Rebuild
    /// order, its event and the payment commit in one candidate; every block charges nothing.
    /// </summary>
    private static RunCamp.Prepared Rebuild(FoundationSession.RunPublication current, RunPopulation.Survivor actor,
            JsonElement request)
    {
        BuildData terms = Parse<BuildData>(request: request);
        if (!RunCamp.ValidId(id: terms.Site))
        {
            return new RunCamp.Prepared(status: RunCamp.Status.InvalidAction, candidate: null);
        }

        if (RunCampSites.Find(state: current.Camp.Sites, id: terms.Site) is not { } structure)
        {
            return new RunCamp.Prepared(status: RunCamp.Status.NotEligible, candidate: null);
        }

        RunCamp.Status status = RebuildBlock(root: current, actor: actor, structure: structure);
        if (status != RunCamp.Status.Accepted)
        {
            return new RunCamp.Prepared(status: status, candidate: null);
        }

        int last = structure.LastCompletedTier;
        RunCampDefinitions.StructureTier tier = RunCampSites.TierOf(definitions: current.Definitions,
                kind: structure.Kind, tier: last);
        if (tier.RebuildPrice is not { } price || tier.RebuildWorkerMilliseconds is not { } work)
        {
            return new RunCamp.Prepared(status: RunCamp.Status.NotEligible, candidate: null);
        }

        if (terms.Price != price)
        {
            return new RunCamp.Prepared(status: RunCamp.Status.StaleQuote, candidate: null);
        }

        (RunWorld world, RunCampSites.State sites) = RunCampSites.StartFrame(world: current.World,
                state: current.Camp.Sites, structure: structure, definitions: current.Definitions,
                kind: RunCampSites.OrderKind.Rebuild, tier: last, paid: price, workTotal: work / 1000,
                now: current.ElapsedMilliseconds);
        return Purchase(current: current, actor: actor, sites: sites, world: world, structureId: structure.Id,
                price: price);
    }

    /// <summary>
    /// Checks a rebuild in the handler's order, shared with the eligibility rows: reach first, then one order per
    /// site, the main building (never rebuilt), an unbuilt site, a living structure, no completed tier to restore, the
    /// completed-main prerequisite of the last completed tier and the clearing and portal unlocks of the site.
    /// </summary>
    private static RunCamp.Status RebuildBlock(FoundationSession.RunPublication root, RunPopulation.Survivor actor,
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

        if (structure.Kind == RunCampSites.SiteKind.Main
                || RunCampSites.DefenseOf(world: root.World, id: structure.Id) is not { Living: false }
                || structure.CompletedTier > 0 || structure.LastCompletedTier < 1)
        {
            return RunCamp.Status.NotEligible;
        }

        RunCamp.Status tier = RunCampSites.TierRequirement(root: root, kind: structure.Kind,
                tier: structure.LastCompletedTier);
        return tier != RunCamp.Status.Accepted ? tier : RunCampSites.Access(root: root, structure: structure);
    }

    /// <summary>
    /// Lists one camp-build row per wall or tower structure without a Defense row, in ordinal ID order, with the
    /// configured tier-1 price and the handler's status (the actor's carried money last), followed by the upgrade,
    /// repair and rebuild rows.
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
            .. UpgradeRows(root: root, actor: actor), .. RepairRows(root: root, actor: actor),
            .. RebuildRows(root: root, actor: actor),
        ];
    }

    /// <summary>
    /// Lists one camp-rebuild row per destroyed wall or tower with a last completed tier, in ordinal ID order, with
    /// the configured rebuild price of that tier and the handler's status (carried money last).
    /// </summary>
    private static ImmutableArray<Eligibility> RebuildRows(FoundationSession.RunPublication root,
            RunPopulation.Survivor actor)
    {
        return [.. root.Camp.Sites.Structures
                .Where(predicate: structure => structure.Kind is RunCampSites.SiteKind.Wall
                        or RunCampSites.SiteKind.Tower && structure.LastCompletedTier >= 1
                        && RunCampSites.DefenseOf(world: root.World, id: structure.Id) is { Living: false })
                .OrderBy(keySelector: structure => structure.Id, comparer: StringComparer.Ordinal)
                .Select(selector: structure =>
                {
                    int? price = RunCampSites.TierOf(definitions: root.Definitions, kind: structure.Kind,
                            tier: structure.LastCompletedTier).RebuildPrice;
                    RunCamp.Status status = RebuildBlock(root: root, actor: actor, structure: structure);
                    return new Eligibility(kind: "camp-rebuild", targetId: structure.Id, price: price,
                            status: Funded(root: root, actor: actor, status: status, price: price));
                })];
    }

    /// <summary>
    /// Lists one camp-upgrade row per structure whose Defense is living and completed with a completed tier, in
    /// ordinal ID order, with the next tier's configured price (null at the highest tier) and the handler's status.
    /// </summary>
    private static ImmutableArray<Eligibility> UpgradeRows(FoundationSession.RunPublication root,
            RunPopulation.Survivor actor)
    {
        return [.. Serviced(root: root).Select(selector: structure =>
        {
            int? price = structure.CompletedTier >= RunCampSites.HighestTier ? null : RunCampSites.TierOf(
                    definitions: root.Definitions, kind: structure.Kind, tier: structure.CompletedTier + 1).Price;
            RunCamp.Status status = UpgradeBlock(root: root, actor: actor, structure: structure);
            return new Eligibility(kind: "camp-upgrade", targetId: structure.Id, price: price,
                    status: Funded(root: root, actor: actor, status: status, price: price));
        })];
    }

    /// <summary>
    /// Lists one camp-repair row per structure whose Defense is living and completed with a completed tier, in
    /// ordinal ID order, with the configured fee of that tier and the handler's status (carried money last).
    /// </summary>
    private static ImmutableArray<Eligibility> RepairRows(FoundationSession.RunPublication root,
            RunPopulation.Survivor actor)
    {
        return [.. Serviced(root: root).Select(selector: structure =>
        {
            int fee = RunCampSites.TierOf(definitions: root.Definitions, kind: structure.Kind,
                    tier: structure.CompletedTier).RepairFee;
            RunCamp.Status status = RepairBlock(root: root, actor: actor, structure: structure);
            return new Eligibility(kind: "camp-repair", targetId: structure.Id, price: fee,
                    status: Funded(root: root, actor: actor, status: status, price: fee));
        })];
    }

    /// <summary>Lists the structures with a living, completed Defense at tier 1 or above in ordinal ID order.</summary>
    private static IEnumerable<RunCampSites.Structure> Serviced(FoundationSession.RunPublication root)
    {
        return root.Camp.Sites.Structures
                .Where(predicate: structure => structure.CompletedTier >= 1
                        && RunCampSites.DefenseOf(world: root.World, id: structure.Id) is { } defense
                        && defense.Living && defense.Completed)
                .OrderBy(keySelector: structure => structure.Id, comparer: StringComparer.Ordinal);
    }

    /// <summary>Checks the actor's carried money for an accepted row with a price; other statuses stay.</summary>
    private static RunCamp.Status Funded(FoundationSession.RunPublication root, RunPopulation.Survivor actor,
            RunCamp.Status status, int? price)
    {
        return status == RunCamp.Status.Accepted && price is { } value ? RunCampPayment.Funds(
                inventory: root.Inventory, definitions: root.Definitions, survivorId: actor.Id, price: value) : status;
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
