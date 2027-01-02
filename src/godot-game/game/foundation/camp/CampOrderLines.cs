using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Session;
using Reader = KingdomZombies.Foundation.Camp.CampOrderReader;
using Sites = KingdomZombies.Foundation.Camp.FoundationCampSites;

namespace KingdomZombies.Foundation.Camp;

/// <summary>
/// Words the structure-order surfaces: the tier and state lines, the benefits, the paid-work block, one priced block
/// per possible order with its text, explanation and reason, and the empty-state test. It keeps no state and reads the
/// world only through <see cref="CampOrderReader"/>.
/// </summary>
internal static class CampOrderLines
{
    internal const string BuildKind = "camp-build";
    internal const string UpgradeKind = "camp-upgrade";
    internal const string RepairKind = "camp-repair";
    internal const string RebuildKind = "camp-rebuild";
    internal const string ClearKind = "camp-clear";
    internal const string PendingCopy = "camp.pending.order";

    internal static double? Fraction(double? part, double? whole)
    {
        return part is { } value && whole is > 0 ? Math.Clamp(value: value / whole.Value, min: 0, max: 1) : null;
    }

    internal static string Structure(FoundationCampCopy copy, string kind)
    {
        return copy.Text(id: "camp.structure." + kind.ToLowerInvariant());
    }

    internal static string? TierLine(CampOrderContext context)
    {
        CampOrderSite site = context.Site;
        if (CampBuildingLines.Owns(kind: site.Kind) || site.Kind is "Clearing" || site.Tier < 1
                || site.State is not ("Completed" or "Destroyed"))
        {
            return null;
        }

        FoundationCampCopy copy = context.Copy;
        string tierName = copy.Text(id: "structure." + site.Kind.ToLowerInvariant() + "-" + site.Tier + ".name");
        return copy.Format(id: "camp.site.status", arguments: [CampCopyArgument.Label(name: "structure",
                value: Structure(copy: copy, kind: site.Kind)),
            CampCopyArgument.Integer(name: "tier", value: site.Tier),
            CampCopyArgument.Label(name: "tierName", value: tierName)]);
    }

    internal static string? StateLine(CampOrderContext context)
    {
        return context.Site.State switch
        {
            "Frame" => context.Copy.Text(id: "camp.site.frame"),
            "Destroyed" => context.Copy.Text(id: "camp.blocked.destroyed"),
            _ => null,
        };
    }

    internal static ImmutableArray<string> Benefits(CampOrderContext context)
    {
        CampOrderSite site = context.Site;
        FoundationCampCopy copy = context.Copy;
        if (site.State is not "Completed")
        {
            return [];
        }

        var archers = CampCopyArgument.Integer(name: "archers", value: Reader.Collection(
                world: context.World, name: "Guards").Count(predicate: row => Reader.Same(
                        left: Reader.OptionalText(row: row, name: "StructureId"), right: site.Id)));
        if (site.Kind is "Tower")
        {
            return [copy.Format(id: "camp.site.archers", arguments: [archers])];
        }

        if (site.Kind is not "Main")
        {
            return [];
        }

        string pages = copy.Text(id: "camp.site.stash-pages");
        return site.Tier >= Sites.HighestTier ? [pages, copy.Format(id: "camp.site.attached",
                arguments: [archers])] : [pages];
    }

    /// <summary>
    /// Builds the paid-work block (D-15, D-16, D-18): the order line with its bar fraction, the workers line and the
    /// specific waiting reason; a paid repair reads current and maximum health; no order reads camp.work.none only.
    /// </summary>
    internal static CampOrderWork Progress(CampOrderContext context)
    {
        CampOrderSite site = context.Site;
        FoundationCampCopy copy = context.Copy;
        if (site.Order is not { } order)
        {
            return new CampOrderWork(line: copy.Text(id: "camp.work.none"), fraction: null, repair: false,
                    workers: null, waiting: null);
        }

        string workers = copy.Format(id: "camp.site.workers", arguments: [CampCopyArgument.Integer(name: "workers",
                value: site.Workers), CampCopyArgument.Integer(name: "maxWorkers", value: Sites.MaximumWorkers)]);
        string? waiting = CampWaitLines.Line(context: context);
        if (Reader.Same(left: order, right: "Repair"))
        {
            double current = site.Health ?? throw Reader.Fail(code: Reader.RowCode, detail: site.Id);
            double maximum = site.Maximum ?? throw Reader.Fail(code: Reader.RowCode, detail: site.Id);
            string health = copy.Format(id: "camp.work.repair", arguments: [CampCopyArgument.Number(name: "current",
                    value: current), CampCopyArgument.Number(name: "maximum", value: maximum)]);
            return new CampOrderWork(line: health, fraction: Fraction(part: current, whole: maximum), repair: true,
                    workers: workers, waiting: waiting);
        }

        double done = site.WorkDone ?? throw Reader.Fail(code: Reader.RowCode, detail: site.Id);
        double total = site.WorkTotal ?? throw Reader.Fail(code: Reader.RowCode, detail: site.Id);
        CampCopyArgument[] progress = [CampCopyArgument.Number(name: "done", value: done),
            CampCopyArgument.Number(name: "total", value: total)];
        var tier = CampCopyArgument.Integer(name: "tier", value: site.OrderTier ?? 0);
        string line = order switch
        {
            "Construction" => copy.Format(id: "camp.work.construction", arguments: progress),
            "Upgrade" => copy.Format(id: "camp.work.upgrade", arguments: [tier, .. progress]),
            "Rebuild" => copy.Format(id: "camp.work.rebuild", arguments: [tier, .. progress]),
            _ => copy.Format(id: "camp.work.clearing", arguments: progress),
        };
        return new CampOrderWork(line: line, fraction: Fraction(part: done, whole: total), repair: false,
                workers: workers, waiting: waiting);
    }

    /// <summary>
    /// Builds one block per order row targeting the site, in the fixed kind order. NotEligible rows and the row of the
    /// active order's kind are not shown, so no new fee appears during the order (UIC-15). The main building never
    /// takes a build or clear row.
    /// </summary>
    internal static ImmutableArray<CampOrderBlock> Blocks(CampOrderContext context,
            ImmutableArray<CampOrderOffer> offers)
    {
        CampOrderSite site = context.Site;
        string? active = ActiveKind(order: site.Order);
        ImmutableArray<CampOrderBlock>.Builder blocks = ImmutableArray.CreateBuilder<CampOrderBlock>();
        foreach (string kind in Sites.OrderKinds)
        {
            CampOrderOffer? offer = offers.FirstOrDefault(predicate: item => Reader.Same(left: item.Kind, right: kind)
                    && Reader.Same(left: item.TargetId, right: site.Id));
            if (offer is null || Reader.Same(left: offer.Status, right: "NotEligible")
                    || Reader.Same(left: kind, right: active))
            {
                continue;
            }

            if (site.Kind is "Main" && kind is BuildKind or ClearKind)
            {
                throw Reader.Fail(code: Reader.RowCode, detail: kind);
            }

            blocks.Add(item: Pending(context: context, block: Priced(context: context, offer: offer)));
        }

        return blocks.ToImmutable();
    }

    /// <summary>
    /// Gives the specific reason of a blocked row or a rejected order: carried money, the main-tier prerequisite
    /// with the order's target tier, trees, portal, order in progress, full health, destroyed or highest tier; any
    /// other status reads camp.error.unavailable.
    /// </summary>
    internal static string Reason(CampOrderContext context, string kind, string status, int price)
    {
        FoundationCampCopy copy = context.Copy;
        int target = kind switch
        {
            UpgradeKind => context.Site.Tier + 1,
            RebuildKind => context.Site.Tier,
            _ => 1,
        };
        return status switch
        {
            "InsufficientMoney" => copy.Format(id: "camp.money.need", arguments: [
                CampCopyArgument.Integer(name: "price", value: price),
                CampCopyArgument.Integer(name: "money", value: Money(context: context))]),
            "TierRequired" => copy.Format(id: "camp.blocked.main-tier",
                    arguments: [CampCopyArgument.Integer(name: "tier", value: target)]),
            "TreesBlock" => copy.Text(id: "camp.blocked.trees"),
            "PortalBlocks" => copy.Text(id: "camp.blocked.portal"),
            "OrderInProgress" => copy.Text(id: "camp.blocked.order"),
            "FullHealth" => copy.Text(id: "camp.blocked.full-health"),
            "Destroyed" => copy.Text(id: "camp.blocked.destroyed"),
            "HighestTier" => copy.Text(id: "camp.blocked.highest-tier"),
            _ => copy.Text(id: "camp.error.unavailable"),
        };
    }

    /// <summary>
    /// Gets whether the creator's empty-state sentence is true (UIC-03): no active order, a Completed structure at the
    /// highest tier and full health, and every remaining block is FullHealth or HighestTier. The highest tier is
    /// tier 3, or the tier for which the host sends a HighestTier row: the workshop has one tier.
    /// </summary>
    internal static bool Empty(CampOrderSite site, ImmutableArray<CampOrderBlock> blocks)
    {
        return site.Order is null && site.State is "Completed"
                && (site.Tier == Sites.HighestTier || blocks.Any(predicate: block => block.Status is "HighestTier"))
                && site.Health is { } health && site.Maximum is { } maximum && health >= maximum
                && blocks.All(predicate: block => block.Status is "FullHealth" or "HighestTier");
    }

    private static string? ActiveKind(string? order)
    {
        return order switch
        {
            "Construction" => BuildKind,
            "Upgrade" => UpgradeKind,
            "Repair" => RepairKind,
            "Rebuild" => RebuildKind,
            "Clearing" => ClearKind,
            _ => null,
        };
    }

    /// <summary>
    /// Builds one block from its row. The note of a block that is off for money also says where money comes from: a new
    /// camp has all its money in the stash. The refusal line keeps the short sentence of <see cref="Reason"/>.
    /// </summary>
    private static CampOrderBlock Priced(CampOrderContext context, CampOrderOffer offer)
    {
        FoundationCampCopy copy = context.Copy;
        if (offer.Price is not { } price)
        {
            return new CampOrderBlock(kind: offer.Kind, text: copy.Text(id: "camp.blocked.highest-tier"),
                    enabled: false, note: null, price: null, status: offer.Status);
        }

        bool accepted = Reader.Same(left: offer.Status, right: "Accepted");
        string? note = accepted ? Explain(context: context, kind: offer.Kind)
                : Reader.Same(left: offer.Status, right: "InsufficientMoney")
                        ? copy.Format(id: "camp.money.need.stash", arguments: [
                            CampCopyArgument.Integer(name: "price", value: price),
                            CampCopyArgument.Integer(name: "money", value: Money(context: context))])
                        : Reason(context: context, kind: offer.Kind, status: offer.Status, price: price);
        return new CampOrderBlock(kind: offer.Kind, text: OrderText(context: context, kind: offer.Kind, price: price),
                enabled: accepted, note: note, price: price, status: offer.Status);
    }

    private static CampOrderBlock Pending(CampOrderContext context, CampOrderBlock block)
    {
        if (context.InFlight is not { } sent)
        {
            return block;
        }

        bool pressed = Reader.Same(left: sent.Terms.Kind, right: block.Kind)
                && Reader.Same(left: sent.Terms.Subject, right: context.Site.Id);
        return block with { Enabled = false, Text = pressed ? context.Copy.Text(id: PendingCopy) : block.Text };
    }

    private static string OrderText(CampOrderContext context, string kind, int price)
    {
        FoundationCampCopy copy = context.Copy;
        int tier = context.Site.Tier;
        var cost = CampCopyArgument.Integer(name: "price", value: price);
        return kind switch
        {
            BuildKind => copy.Format(id: "camp.order.build", arguments: [CampCopyArgument.Label(name: "structure",
                    value: Structure(copy: copy, kind: context.Site.Kind)), cost]),
            UpgradeKind => copy.Format(id: "camp.order.upgrade", arguments: [CampCopyArgument.Integer(name: "tier",
                    value: tier + 1), cost]),
            RepairKind => copy.Format(id: "camp.order.repair", arguments: [CampCopyArgument.Integer(name: "fee",
                    value: price)]),
            RebuildKind => copy.Format(id: "camp.order.rebuild", arguments: [CampCopyArgument.Integer(name: "tier",
                    value: tier), cost]),
            _ => copy.Format(id: "camp.order.clear", arguments: [cost]),
        };
    }

    private static string? Explain(CampOrderContext context, string kind)
    {
        FoundationCampCopy copy = context.Copy;
        int tier = context.Site.Tier;
        return kind switch
        {
            UpgradeKind => copy.Format(id: "camp.explain.upgrade", arguments: [CampCopyArgument.Integer(name: "old",
                    value: tier)]),
            RepairKind => copy.Text(id: "camp.explain.repair"),
            RebuildKind => copy.Format(id: CampBuildingLines.Owns(kind: context.Site.Kind)
                    ? "camp.explain.rebuild.building" : "camp.explain.rebuild",
                    arguments: [CampCopyArgument.Integer(name: "tier", value: tier)]),
            ClearKind => copy.Text(id: "camp.explain.clearing"),
            _ => null,
        };
    }

    private static long Money(CampOrderContext context)
    {
        return context.Readback.Views.TryGetValue(key: "status", value: out FoundationRunView? status)
                && FoundationHudState.Read(view: status, survivor: context.Survivor, generation: context.Generation)
                        is { } hud ? hud.Money : throw Reader.Fail(code: Reader.ScopeCode, detail: "Money");
    }
}
