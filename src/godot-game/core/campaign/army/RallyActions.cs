using System;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Actions;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;

namespace KingdomZombies.Core.Campaign.Army;

/// <summary>Holds the two actions of a rally: sending a paid squad and calling it back.</summary>
internal static class RallyActions
{
    /// <summary>
    /// Sends the squad of a rally for the visible price and target. The members, their order and the payment commit in
    /// one publication, and every refusal charges nothing.
    /// </summary>
    internal static PreparedCampAction Assault(RunPublication current, RunSurvivor actor, JsonElement request)
    {
        AssaultData terms = RunCampActions.Parse<AssaultData>(request: request);
        if (!RunCamp.ValidId(id: terms.Rally) || terms.Target is { } named && !RunCamp.ValidId(id: named)
                || RallyOffer.SideOf(id: terms.Rally) is not { } side)
        {
            return Refused(status: CampActionStatus.InvalidAction);
        }

        if (current.Campaign.IsEmpty)
        {
            return Refused(status: CampActionStatus.NotEligible);
        }

        if (!Reaches(root: current, actor: actor, side: side)
                || RallyOffer.For(root: current, side: side) is not { } offer)
        {
            return Refused(status: CampActionStatus.OutOfReach);
        }

        CampActionStatus status = offer.Status;
        if (offer.Order is null && (terms.Price != offer.Price || !StringComparer.Ordinal.Equals(x: terms.Target,
                y: offer.Next)))
        {
            status = CampActionStatus.StaleQuote;
        }
        else if (status == CampActionStatus.Accepted && current.Campaign.LastOrder >= CampaignChecks.MaximumIssued)
        {
            status = CampActionStatus.Unavailable;
        }

        return status != CampActionStatus.Accepted || offer.Next is not { } target ? Refused(status: status)
                : RunCampPayment.Charge(current: current, payer: actor, price: offer.Price,
                        prepared: new PreparedCampAction(status: status, candidate: Send(current: current,
                                actor: actor, offer: offer, target: target)));
    }

    /// <summary>
    /// Calls the squad of a rally back for free, also one that another player paid. The request names the order that
    /// the player saw. A squad on its way home, no squad or another order answers SquadReturning, so a late recall
    /// never reaches a newer squad. The duty of the members turns them around in the next step.
    /// </summary>
    internal static PreparedCampAction Recall(RunPublication current, RunSurvivor actor, JsonElement request)
    {
        RecallData terms = RunCampActions.Parse<RecallData>(request: request);
        if (!RunCamp.ValidId(id: terms.Rally) || !RunCamp.ValidId(id: terms.Order)
                || RallyOffer.SideOf(id: terms.Rally) is not { } side)
        {
            return Refused(status: CampActionStatus.InvalidAction);
        }

        if (current.Campaign.IsEmpty)
        {
            return Refused(status: CampActionStatus.NotEligible);
        }

        if (!Reaches(root: current, actor: actor, side: side))
        {
            return Refused(status: CampActionStatus.OutOfReach);
        }

        return current.Campaign.Orders.Any(predicate: order => order.Side == side
                && order.Phase == AssaultPhase.Outbound && StringComparer.Ordinal.Equals(x: order.Id, y: terms.Order))
                ? new PreparedCampAction(status: CampActionStatus.Accepted, candidate: new CampCandidate(
                        camp: current.Camp, campaign: AssaultProgress.Return(campaign: current.Campaign,
                                orderId: terms.Order)))
                : Refused(status: CampActionStatus.SquadReturning);
    }

    /// <summary>
    /// Lists a send and a recall row for each rally in reach of the player, also when they are blocked. The target of
    /// both rows is the ID of the rally. A rally out of reach has no row.
    /// </summary>
    internal static ImmutableArray<CampActionEligibility> Eligibility(RunPublication root, RunSurvivor actor)
    {
        if (root.Campaign.IsEmpty)
        {
            return [];
        }

        return [.. ImmutableArray.Create(item1: SiteSide.Left, item2: SiteSide.Right)
                .Where(predicate: side => Reaches(root: root, actor: actor, side: side))
                .Select(selector: side => RallyOffer.For(root: root, side: side)).OfType<RallyOffer>()
                .SelectMany(selector: offer => new[]
                {
                    new CampActionEligibility(kind: "camp-assault", targetId: offer.Id, price: offer.Price,
                            status: CampBuildActions.Funded(root: root, actor: actor, status: offer.Status,
                                    price: offer.Price)),
                    new CampActionEligibility(kind: "camp-recall", targetId: offer.Id, price: 0,
                            status: offer.State == RallyState.Out ? CampActionStatus.Accepted
                                    : CampActionStatus.SquadReturning),
                })];
    }

    private static PreparedCampAction Refused(CampActionStatus status)
    {
        return new PreparedCampAction(status: status, candidate: null);
    }

    /// <summary>Is true when a player stands within the interaction range of a rally, the border included.</summary>
    private static bool Reaches(RunPublication root, RunSurvivor actor, SiteSide side)
    {
        return Math.Abs(value: RunCampSafety.ContactX(world: root.World, survivor: actor)
                - RallyOffer.PlaceOf(root: root, side: side)) <= root.Definitions.Campaign.Assault.InteractionRange;
    }

    /// <summary>
    /// Builds the new order and gives each member its new activity. A member drops its old work and reservations, and
    /// keeps the items it carries.
    /// </summary>
    private static CampCandidate Send(RunPublication current, RunSurvivor actor, RallyOffer offer, string target)
    {
        CampPeopleState people = current.Camp.People;
        foreach (string member in offer.Squad)
        {
            CampActivity? activity = people.ActivityOf(survivorId: member);
            people = people.Release(survivorId: member).WithIntent(survivorId: member, direction: 0)
                    .WithActivity(activity: AssaultProgress.Record(survivorId: member, activity: activity,
                            kind: CampActivityKind.Assaulting, targetId: target));
        }

        RunCampaign campaign = current.Campaign;
        long number = campaign.LastOrder + 1;
        var order = new AssaultOrder
        {
            Id = "assault." + (offer.Side == SiteSide.Left ? "left." : "right.") + number.ToString(
                    provider: CultureInfo.InvariantCulture),
            Side = offer.Side,
            PortalId = target,
            Phase = AssaultPhase.Outbound,
            Members = offer.Squad,
            Payer = actor.Id,
            StartedAt = current.ElapsedMilliseconds,
        };
        return new CampCandidate(camp: current.Camp.WithPeople(people: people), campaign: campaign
                .WithOrders(orders: [.. campaign.Orders.Add(item: order).OrderBy(keySelector: row => row.Id,
                        comparer: StringComparer.Ordinal)])
                .WithIssued(nextTrigger: campaign.NextTrigger, lastZombie: campaign.LastZombie, lastOrder: number));
    }

    /// <summary>The send request: the rally, the visible price and the visible target, null without one.</summary>
    private sealed class AssaultData
    {
        public required string Rally { get; init; }
        public required int Price { get; init; }
        public required string? Target { get; init; }
    }

    /// <summary>The recall request: the rally and the visible order.</summary>
    private sealed class RecallData
    {
        public required string Rally { get; init; }
        public required string Order { get; init; }
    }
}
