using System;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Camp.Territory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using static KingdomZombies.Core.Camp.Actions.CampBuildActions;
using static KingdomZombies.Core.Camp.Actions.RunCampActions;

namespace KingdomZombies.Core.Camp.Actions;

/// <summary>Holds the tree clearing camp handler.</summary>
internal static class CampClearActions
{
    /// <summary>
    /// Buys a tree clearing with the visible price (D-12): the paid Clearing order with the captured terms, its event
    /// and the payment commit in one candidate, and every block charges nothing. No action kind cancels or refunds the
    /// order (AC-29), and clearing mints no item.
    /// </summary>
    internal static PreparedCampAction Clear(FoundationSession.RunPublication current, RunPopulation.Survivor actor,
            JsonElement request)
    {
        ClearData terms = Parse<ClearData>(request: request);
        if (!RunCamp.ValidId(id: terms.Site))
        {
            return new PreparedCampAction(status: CampActionStatus.InvalidAction, candidate: null);
        }

        if (RunCampTerritory.Find(state: current.Camp.Territory, id: terms.Site) is not { } clearing
                || RunCampTerritory.Definition(definitions: current.Definitions, id: clearing.Id) is not { } site)
        {
            return new PreparedCampAction(status: CampActionStatus.NotEligible, candidate: null);
        }

        CampActionStatus status = ClearBlock(root: current, actor: actor, clearing: clearing, site: site);
        ClearingPrice price = RunCampTerritory.Terms(definitions: current.Definitions, site: site);
        if (status == CampActionStatus.Accepted && terms.Price != price.Price)
        {
            status = CampActionStatus.StaleQuote;
        }

        if (status != CampActionStatus.Accepted)
        {
            return new PreparedCampAction(status: status, candidate: null);
        }

        var order = new SiteOrder(kind: SiteOrderKind.Clearing, targetTier: site.Ordinal,
                paid: price.Price, workTotal: price.WorkerMilliseconds / 1000, workDone: 0, contributors: [],
                acceptedAt: current.ElapsedMilliseconds);
        RunCamp camp = current.Camp.WithTerritory(territory: RunCampTerritory.WithClearing(
                state: current.Camp.Territory, clearing: clearing.WithOrder(order: order)))
                .WithEvent(kind: CampEventKind.OrderAccepted, at: current.ElapsedMilliseconds,
                        subject: clearing.Id);
        return RunCampPayment.Charge(current: current, payer: actor, price: price.Price,
                prepared: new PreparedCampAction(status: CampActionStatus.Accepted,
                        candidate: new CampCandidate(camp: camp)));
    }

    /// <summary>
    /// Lists one camp-clear row per uncleared territory clearing with a DT-09 definition, in ordinal ID order, with
    /// the configured price of its ordinal and the handler's status (the actor's carried money last); a cleared
    /// clearing has no row.
    /// </summary>
    internal static ImmutableArray<CampActionEligibility> ClearEligibility(FoundationSession.RunPublication root,
            RunPopulation.Survivor actor)
    {
        ImmutableArray<CampActionEligibility>.Builder rows = ImmutableArray.CreateBuilder<CampActionEligibility>();
        foreach (TerritoryClearing clearing in root.Camp.Territory.Clearings
                .Where(predicate: clearing => !clearing.Cleared)
                .OrderBy(keySelector: clearing => clearing.Id, comparer: StringComparer.Ordinal))
        {
            if (RunCampTerritory.Definition(definitions: root.Definitions, id: clearing.Id) is not { } site)
            {
                continue;
            }

            int price = RunCampTerritory.Terms(definitions: root.Definitions, site: site).Price;
            CampActionStatus status = ClearBlock(root: root, actor: actor, clearing: clearing, site: site);
            rows.Add(item: new CampActionEligibility(kind: "camp-clear", targetId: clearing.Id, price: price,
                    status: Funded(root: root, actor: actor, status: status, price: price)));
        }

        return rows.ToImmutable();
    }

    /// <summary>
    /// Checks a clearing purchase in the handler's order, shared with the eligibility rows: reach within the clearing
    /// extent first (so the camp view drops out-of-reach rows), then one order per clearing, a cleared clearing, and a
    /// route from the main building that passes an active portal face (workers could never reach the trees). The site
    /// unlocks stay with <see cref="RunCampSites.Access"/>.
    /// </summary>
    private static CampActionStatus ClearBlock(FoundationSession.RunPublication root, RunPopulation.Survivor actor,
            TerritoryClearing clearing, MapClearing site)
    {
        if (!RunCampTerritory.InReach(world: root.World, clearing: clearing,
                reachSubunits: RunCampTerritory.ReachSubunits(site: site), survivor: actor))
        {
            return CampActionStatus.OutOfReach;
        }

        if (clearing.Order is not null)
        {
            return CampActionStatus.OrderInProgress;
        }

        if (clearing.Cleared)
        {
            return CampActionStatus.NotEligible;
        }

        return RunCampTerritory.Passable(world: root.World, fromX: root.World.MainBuilding.X, toX: clearing.X)
                ? CampActionStatus.Accepted : CampActionStatus.PortalBlocks;
    }

    /// <summary>The camp-clear wire request: the clearing ID and the visible clearing price.</summary>
    private sealed class ClearData
    {
        public required string Site { get; init; }
        public required int Price { get; init; }
    }
}
