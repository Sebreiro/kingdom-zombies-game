using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Session;
using Interaction = KingdomZombies.Foundation.Camp.FoundationCampInteraction;
using Lines = KingdomZombies.Foundation.Camp.CampOrderLines;
using Reader = KingdomZombies.Foundation.Camp.CampOrderReader;
using Rect = KingdomZombies.Foundation.Inventory.InventoryModelRect;

namespace KingdomZombies.Foundation.Camp;

/// <summary>
/// Owns the view rules of the camp window's structure-order tab (Main building) and of the site panel (B-12): the
/// public Sites reader, the private camp-scope order rows, the in-reach site list, the request feedback and the exact
/// order terms. <see cref="CampOrderReader"/> reads the rows and <see cref="CampOrderLines"/> words the lines.
/// Nothing here enters the host root, the protocol or the snapshot; the Godot presenters only place what
/// <see cref="Build"/> says.
/// </summary>
internal sealed class FoundationCampSites
{
    internal const int MaximumWorkers = 3;
    internal const int HighestTier = 3;
    internal const long FrameReachSubunits = 3000;
    internal const int PanelWidth = 448;

    /// <summary>Gets the five order kinds in the fixed block order (07-01 ActionKinds order).</summary>
    internal static ImmutableArray<string> OrderKinds { get; } =
            [Lines.BuildKind, Lines.UpgradeKind, Lines.RepairKind, Lines.RebuildKind, Lines.ClearKind];

    /// <summary>Gets every TXT-01 row the Main building tab and the site panel format (D-23).</summary>
    internal static ImmutableArray<string> CopyIds { get; } =
    [
        "camp.site.status", "camp.site.health", "camp.site.frame", "camp.site.archers", "camp.site.attached",
        "camp.site.stash-pages", "camp.site.workers", "camp.site.close", "camp.site.name",
        "camp.structure.main", "camp.structure.wall", "camp.structure.tower", "camp.structure.clearing",
        "camp.structure.barracks", "camp.structure.sawmill", "camp.structure.workshop",
        "camp.side.left", "camp.side.right", "camp.work.heading", "camp.orders.heading", "camp.work.construction",
        "camp.work.upgrade", "camp.work.rebuild", "camp.work.clearing", "camp.work.repair", "camp.work.none",
        "camp.orders.none", "camp.wait.worker", "camp.wait.danger", "camp.wait.night", "camp.wait.route",
        "camp.order.build", "camp.order.upgrade", "camp.order.repair", "camp.order.rebuild", "camp.order.clear",
        "camp.explain.upgrade", "camp.explain.repair", "camp.explain.rebuild", "camp.explain.clearing",
        "camp.explain.rebuild.building", "camp.money.need.stash", "camp.wait.alarm", "camp.wait.hammer",
        "camp.wait.busy",
        "camp.blocked.main-tier", "camp.blocked.trees", "camp.blocked.portal", "camp.blocked.order",
        "camp.blocked.full-health", "camp.blocked.highest-tier", "camp.blocked.destroyed", "camp.money.need",
        "camp.pending.order", "camp.pending.opening", "camp.success.order", "camp.success.tier",
        "camp.success.repair", "camp.error.not-completed", "camp.error.destroyed", "camp.error.unavailable",
        "camp.action.order", "camp.access.site", "camp.hint.site", "camp.hud.close-site-first",
        "structure.main-1.name", "structure.main-2.name", "structure.main-3.name", "structure.wall-1.name",
        "structure.wall-2.name", "structure.wall-3.name", "structure.tower-1.name", "structure.tower-2.name",
        "structure.tower-3.name",
    ];

    /// <summary>Gets the site panel's current-site selector, panel-local (UIC-19).</summary>
    internal static Rect SiteSelector { get; } = new(x: 16, y: 52, width: 416, height: 48);

    /// <summary>Gets the site panel's feedback line, panel-local; it ends at y 512.</summary>
    internal static Rect SiteFeedback { get; } = new(x: 16, y: 464, width: 416, height: 48);

    /// <summary>Gets the Main building tab's Status column, content-local.</summary>
    internal static Rect MainStatus { get; } = new(x: 16, y: 0, width: 584, height: 464);

    /// <summary>Gets the Main building tab's Orders column, content-local.</summary>
    internal static Rect MainOrders { get; } = new(x: 616, y: 0, width: 600, height: 464);

    /// <summary>Gets the Orders column's empty-state body at the first block's position, column-local.</summary>
    internal static Rect MainEmpty { get; } = new(x: 0, y: 44, width: 600, height: 48);

    /// <summary>Gets the Orders column's feedback line, column-local.</summary>
    internal static Rect MainFeedback { get; } = new(x: 0, y: 416, width: 600, height: 48);

    /// <summary>Gets the bell button in the Status column, below the four benefit lines, column-local.</summary>
    internal static Rect MainBell { get; } = new(x: 0, y: 216, width: 584, height: 48);

    /// <summary>Gets the state line of the bell, two lines high; it ends above the paid work, column-local.</summary>
    internal static Rect MainBellState { get; } = new(x: 0, y: 268, width: 584, height: 44);

    /// <summary>
    /// Gets or sets the building facts that word the levels of the three buildings. The presenter sets them once; null
    /// gives the lines without them.
    /// </summary>
    internal CampBuildingFacts? Facts { get; set; }

    /// <summary>
    /// Gets or sets the function that gives the fact lines of an item id, the damage first, for the products of the
    /// workshop. The presenter sets it once; null gives the products without facts.
    /// </summary>
    internal Func<string, ImmutableArray<string>>? ItemLines { get; set; }

    /// <summary>Reads the public Sites rows, failing closed on a wrong type, unknown name or duplicate ID.</summary>
    internal static ImmutableArray<CampOrderSite> Sites(JsonElement? world)
    {
        var seen = new HashSet<string>(comparer: StringComparer.Ordinal);
        ImmutableArray<CampOrderSite>.Builder sites = ImmutableArray.CreateBuilder<CampOrderSite>();
        foreach (JsonElement row in Reader.Collection(world: world, name: "Sites"))
        {
            CampOrderSite site = Reader.ReadSite(row: row);
            if (!seen.Add(item: site.Id))
            {
                throw Reader.Fail(code: Reader.RowCode, detail: site.Id);
            }

            sites.Add(item: site);
        }

        return sites.ToImmutable();
    }

    /// <summary>Gets the camp scope of the epoch, or null when it is missing or belongs to another epoch.</summary>
    internal static FoundationRunView? Scope(FoundationRunReadback? readback, long epoch)
    {
        return epoch > 0 && readback is not null && readback.Views.TryGetValue(key: Interaction.CampScope,
                value: out FoundationRunView? view) && view.Epoch == epoch
                && view.Header.ValueKind is JsonValueKind.Object ? view : null;
    }

    /// <summary>
    /// Gets the order-kind rows of the camp scope of the epoch, or null when that scope is missing or belongs to
    /// another epoch. A null Price is valid only on 07-20's tier-3 camp-upgrade row (HighestTier).
    /// </summary>
    internal static ImmutableArray<CampOrderOffer>? Offers(FoundationRunReadback? readback, long epoch)
    {
        if (Scope(readback: readback, epoch: epoch) is not { } view)
        {
            return null;
        }

        var seen = new HashSet<(string, string)>();
        ImmutableArray<CampOrderOffer>.Builder offers = ImmutableArray.CreateBuilder<CampOrderOffer>();
        foreach (JsonElement row in view.Rows)
        {
            string kind = Reader.Text(row: row, name: "Kind");
            if (!OrderKinds.Contains(item: kind, equalityComparer: StringComparer.Ordinal))
            {
                continue;
            }

            JsonElement target = Reader.Field(row: row, name: "TargetId");
            JsonElement price = Reader.Field(row: row, name: "Price");
            string status = Reader.Text(row: row, name: "Status");
            bool highest = Reader.Same(left: kind, right: Lines.UpgradeKind)
                    && Reader.Same(left: status, right: "HighestTier");
            if (target.ValueKind is not JsonValueKind.String || target.GetString() is not { Length: > 0 } id
                    || price.ValueKind is JsonValueKind.Null && !highest || !seen.Add(item: (kind, id)))
            {
                throw Reader.Fail(code: Reader.RowCode, detail: kind);
            }

            offers.Add(item: new CampOrderOffer(kind: kind, targetId: id, status: status,
                    price: price.ValueKind is JsonValueKind.Null ? null : Reader.Price(value: price)));
        }

        return offers.ToImmutable();
    }

    /// <summary>
    /// Gets the sites the local survivor can open, nearest first by |X - actor X|, then ordinal ID, or null without
    /// the camp scope of the epoch. A Wall, Tower or uncleared Clearing is in reach when an order row targets it
    /// (07-05: OutOfReach rows never travel). A Barracks, Sawmill or Workshop counts like a Wall or Tower here and in
    /// every rule below. A Wall or Tower frame, which has no purchase row, is in reach within
    /// <see cref="FrameReachSubunits"/> of (site X, Ground), inclusive, like the host's InReach; this display-only
    /// rule lets the panel open on a frame's paid progress (D-15). The main building's reach is AtMainBuilding.
    /// The <paramref name="open"/> site of the panel also stays in reach while it is a Wall or Tower within that
    /// radius, whatever its public state (07-27 finding 4): a guest installs its private camp scope and its public
    /// world separately, so around a frame's start or end one can lack the row or the Frame state the other implies.
    /// A consistent readback gives the same list, since a Wall or Tower in reach has a row unless it is a frame.
    /// The open ordered Clearing that the public world still shows uncleared also stays in reach while the camp scope
    /// is newer than the public world (07-27 finding 4 note): its completion removes the row before the world shows
    /// it cleared, and the panel then closes silently on the cleared world instead of with access lost.
    /// </summary>
    internal static ImmutableArray<string>? InReach(FoundationRunReadback? readback, long epoch, string? survivor,
            string? open = null)
    {
        if (readback is null || Offers(readback: readback, epoch: epoch) is not { } offers)
        {
            return null;
        }

        var targets = offers.Select(selector: offer => offer.TargetId).ToHashSet(comparer: StringComparer.Ordinal);
        JsonElement? world = readback.World;
        (decimal X, decimal Y)? actor = Reader.Actor(world: world, survivor: survivor);
        long? ground = actor is null ? null : Reader.Ground(world: world);
        bool ahead = Scope(readback: readback, epoch: epoch) is { } scope && scope.Revision > readback.Roster.Revision;
        return [.. Sites(world: world).Where(predicate: site => Reader.Openable(site: site, targets: targets)
                || (ahead && Reader.Same(left: site.Id, right: open) && site is { Kind: "Clearing", Order: not null }
                        && site.State is not "Completed")
                || (site.State is "Frame" || Reader.Same(left: site.Id, right: open))
                        && Near(site: site, actor: actor, ground: ground))
                .OrderBy(keySelector: site => actor is { } at ? Math.Abs(value: site.X - at.X) : 0m)
                .ThenBy(keySelector: site => site.Id, comparer: StringComparer.Ordinal)
                .Select(selector: site => site.Id)];
    }

    /// <summary>
    /// Gets whether a Wall, Tower or camp building lies within <see cref="FrameReachSubunits"/> of the actor. Only
    /// distances inside the reach are squared, so no place of the host overflows.
    /// </summary>
    internal static bool Near(CampOrderSite site, (decimal X, decimal Y)? actor, long? ground)
    {
        if (site.Kind is not ("Wall" or "Tower") && !CampBuildingLines.Owns(kind: site.Kind)
                || actor is not { } at || ground is not { } floor)
        {
            return false;
        }

        decimal dx = at.X - site.X;
        decimal dy = at.Y - floor;
        return Math.Abs(value: dx) <= FrameReachSubunits && Math.Abs(value: dy) <= FrameReachSubunits
                && (dx * dx) + (dy * dy) <= (decimal)FrameReachSubunits * FrameReachSubunits;
    }

    /// <summary>Gets whether the site is a cleared clearing (State Completed), which has nothing left to buy.</summary>
    internal static bool Cleared(JsonElement? world, string site)
    {
        return Sites(world: world).Any(predicate: row => Reader.Same(left: row.Id, right: site)
                && Reader.Same(left: row.Kind, right: "Clearing") && Reader.Same(left: row.State, right: "Completed"));
    }

    /// <summary>Gets the ID of the main building's Sites row, or null without one (Phase 6 fixture worlds).</summary>
    internal static string? MainId(JsonElement? world)
    {
        return Sites(world: world).FirstOrDefault(predicate: row => Reader.Same(left: row.Kind, right: "Main"))?.Id;
    }

    /// <summary>
    /// Gets whether the drawn rows of the site list stay. Other sites or labels need new rows, but while the player
    /// holds a button they wait: a row acts on the release and only if it also got the press (U-63).
    /// </summary>
    internal static bool KeepsChoices(string? drawn, string shown, bool held)
    {
        return drawn is not null && (held || StringComparer.Ordinal.Equals(x: drawn, y: shown));
    }

    /// <summary>
    /// Gets the right-docked site panel frame (UA-4): 448 px wide at the right edge of the delivered workspace frame,
    /// with its top and height, so at 1280x720 it is (808, 112, 448, 528) and ends 8 px above the HUD action row.
    /// </summary>
    internal static Rect SiteFrame(Rect bounds)
    {
        return new Rect(x: bounds.X + bounds.Width - PanelWidth, y: bounds.Y, width: PanelWidth,
                height: bounds.Height);
    }

    /// <summary>
    /// Places Close site right-aligned with an 8 px margin from its measured width, and limits the site title to
    /// 8 px before it (UIC-22).
    /// </summary>
    internal static (float CloseLeft, float TitleLimit) SiteHeader(float frameWidth, float closeWidth)
    {
        if (!float.IsFinite(f: frameWidth) || frameWidth < 0 || !float.IsFinite(f: closeWidth) || closeWidth < 0)
        {
            throw new ArgumentOutOfRangeException(paramName: nameof(closeWidth),
                    message: "CAMP_HEADER_WIDTH: finite, non-negative widths are required.");
        }

        float closeLeft = frameWidth - CampWindowChrome.Gap - closeWidth;
        return (closeLeft, closeLeft - CampWindowChrome.Gap);
    }

    /// <summary>Gets the site panel's scrolling body, below the selector when several sites are in reach.</summary>
    internal static Rect SiteBody(bool selector)
    {
        return selector ? new Rect(x: 16, y: 108, width: 416, height: 348)
                : new Rect(x: 16, y: 52, width: 416, height: 404);
    }

    /// <summary>Gets the top of order block 0 to 2 in the Orders column: from y 44 at a 112 px pitch.</summary>
    internal static int BlockTop(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(value: index);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(value: index, other: 2);
        return 44 + (index * 112);
    }

    /// <summary>
    /// Builds the exact terms of an enabled block: the visible row's kind, `{"Site", "Price"}` with its integer price
    /// (07-17, 07-20, 07-21: the same shape for all five kinds), the site as subject and the block price. A disabled
    /// or absent block gives null (D-12: the visible price is the purchase step).
    /// </summary>
    internal static CampWindowTerms? Order(CampOrderView view, string kind)
    {
        if (view.Orders.FirstOrDefault(predicate: block => Reader.Same(left: block.Kind, right: kind))
                is not { Enabled: true, Price: { } price })
        {
            return null;
        }

        return new CampWindowTerms(kind: kind, request: JsonSerializer.SerializeToElement(value: new
        {
            Site = view.Site,
            Price = price,
        }), subject: view.Site, quantity: 1, price: price);
    }

    /// <summary>Sets the CampEvents watermark of the opened surface, only when none is set yet.</summary>
    internal void Open(long watermark)
    {
        _watermark ??= watermark;
    }

    internal void Reset()
    {
        _watermark = null;
        _dismissed = 0;
        _latest = 0;
        _orders.Clear();
        _seen.Clear();
    }

    /// <summary>Clears the event feedback that waits for an interaction: every interaction calls it first.</summary>
    internal void Dismiss()
    {
        _dismissed = Math.Max(val1: _dismissed, val2: _latest);
    }

    /// <summary>
    /// Builds one site's view from the latest committed state: title, status lines, health, benefits, the paid-work
    /// block, the priced blocks in the fixed kind order and the feedback line. A missing world, site, camp scope or
    /// shown carried money throws CAMP_SITE_SCOPE or CAMP_SITE_ROW (UIC-09). A kind of building with one tier shows no
    /// block for a next tier. The answer to a press at the bench of the workshop goes before the order feedback.
    /// </summary>
    internal CampOrderView Build(FoundationCampCopy copy, FoundationRunReadback readback, long epoch, string survivor,
            long generation, string site, CampWindowOutcome? result, CampWindowSubmission? inFlight, long now)
    {
        JsonElement world = readback.World ?? throw Reader.Fail(code: Reader.ScopeCode, detail: "World");
        CampOrderSite row = Sites(world: world)
                .FirstOrDefault(predicate: item => Reader.Same(left: item.Id, right: site))
                ?? throw Reader.Fail(code: Reader.RowCode, detail: site);
        _ = Scope(readback: readback, epoch: epoch)
                ?? throw Reader.Fail(code: Reader.ScopeCode, detail: Interaction.CampScope);
        ImmutableArray<CampOrderOffer> offers = Offers(readback: readback, epoch: epoch) ?? [];
        _watermark ??= CampRosterReader.LastEvent(world: world);
        if (row.Order is { } order)
        {
            _orders[row.Id] = order;
        }

        var context = new CampOrderContext(copy: copy, readback: readback, world: world, site: row, survivor: survivor,
                generation: generation, inFlight: inFlight)
        { Works = CampBuildingLines.Works(world: world, facts: Facts) };
        CampBuildingView? building = CampBuildingLines.Build(context: context, facts: Facts);
        ImmutableArray<CampOrderBlock> blocks = Lines.Blocks(context: context, offers: offers);
        bool empty = Lines.Empty(site: row, blocks: blocks);
        ImmutableArray<CampOrderBlock> shown = empty ? [] : Facts?.Top(kind: row.Kind) is 1
                ? blocks.RemoveAll(match: block => block.Status is "HighestTier") : blocks;
        CampBenchView? bench = CampBenchLines.Build(context: context, building: building, facts: Facts,
                rows: CampActionRows.Read(readback: readback, epoch: epoch), result: result, now: now,
                items: ItemLines);
        (string? feedback, string? feedbackId) = bench?.FeedbackId is { } answer ? (bench.Feedback, answer)
                : Feedback(context: context, result: result, now: now);
        return new CampOrderView
        {
            Site = row.Id,
            Kind = row.Kind,
            Title = CampRosterWording.SiteLabel(copy: copy, world: world, siteId: row.Id),
            TierLine = Lines.TierLine(context: context) ?? building?.TierLine,
            StateLine = building?.StateLine ?? Lines.StateLine(context: context),
            HealthLine = row.Health is { } health && row.Maximum is { } maximum ? copy.Format(id: "camp.site.health",
                    arguments: [CampCopyArgument.Number(name: "current", value: health),
                        CampCopyArgument.Number(name: "maximum", value: maximum)]) : null,
            HealthFraction = Lines.Fraction(part: row.Health, whole: row.Maximum),
            Benefits = [.. building?.Benefits ?? [], .. Lines.Benefits(context: context)],
            Work = Lines.Progress(context: context),
            HideWork = row.Order is null && CampBuildingLines.Owns(kind: row.Kind),
            Bench = bench,
            Orders = shown,
            Empty = EmptyLine(copy: copy, site: row, empty: empty, shown: shown),
            Feedback = feedback,
            FeedbackId = feedbackId,
        };
    }

    private readonly Dictionary<string, string> _orders = new(comparer: StringComparer.Ordinal);
    private readonly Dictionary<long, long> _seen = [];
    private long? _watermark;
    private long _dismissed;
    private long _latest;

    /// <summary>
    /// Gets the line under the Orders heading when no button stands there: the empty-state sentence, or for a site of
    /// any kind that its paid order still runs.
    /// </summary>
    private static string? EmptyLine(FoundationCampCopy copy, CampOrderSite site, bool empty,
            ImmutableArray<CampOrderBlock> shown)
    {
        return empty ? copy.Text(id: "camp.orders.none")
                : site.Order is not null && shown.IsEmpty ? copy.Text(id: "camp.blocked.order") : null;
    }

    /// <summary>
    /// Gets the feedback line in priority order: the pending label while this site's request is in flight, then the
    /// request result (success for 2 s, a rejection until the next interaction), then the camp event feedback.
    /// </summary>
    private (string? Text, string? Id) Feedback(CampOrderContext context, CampWindowOutcome? result, long now)
    {
        FoundationCampCopy copy = context.Copy;
        string site = context.Site.Id;
        if (context.InFlight is { } sent && Reader.Same(left: sent.Terms.Subject, right: site))
        {
            return (copy.Text(id: Lines.PendingCopy), Lines.PendingCopy);
        }

        if (result is not { } outcome || !Reader.Same(left: outcome.Submission.Terms.Subject, right: site)
                || outcome.Accepted && now >= outcome.At + Interaction.NoticeMilliseconds)
        {
            return Notice(context: context, now: now);
        }

        if (outcome.Accepted)
        {
            return (copy.Text(id: "camp.success.order"), "camp.success.order");
        }

        CampWindowTerms terms = outcome.Submission.Terms;
        string reason = Reader.Same(left: outcome.Status, right: "OutOfReach") ? copy.Format(id: "camp.access.site",
                arguments: [CampCopyArgument.Label(name: "site", value: CampRosterWording.SiteLabel(copy: copy,
                        world: context.World, siteId: site))])
                : Lines.Reason(context: context, kind: terms.Kind, status: outcome.Status, price: (int)terms.Price);
        return (copy.Format(id: "camp.error.not-completed", arguments: [CampCopyArgument.Label(name: "action",
                value: copy.Text(id: "camp.action.order")), CampCopyArgument.Label(name: "reason",
                        value: reason.EndsWith(value: '.') ? reason[..^1] : reason)]), "camp.error.not-completed");
    }

    /// <summary>
    /// Gets the camp event feedback of the site (UIC-06): the newest OrderCompleted or OrderEnded event above the
    /// watermark taken at opening and not dismissed. A completion reads camp.success.repair after an observed repair,
    /// otherwise camp.success.tier, for 2 s from first sight; an ended order reads camp.error.destroyed until
    /// <see cref="Dismiss"/>.
    /// </summary>
    private (string? Text, string? Id) Notice(CampOrderContext context, long now)
    {
        long watermark = _watermark ?? 0;
        CampOrderEvent? shown = null;
        foreach (CampOrderEvent item in Reader.Events(world: context.World))
        {
            if (item.Id <= watermark || !Reader.Same(left: item.Subject, right: context.Site.Id)
                    || item.Kind is not ("OrderCompleted" or "OrderEnded"))
            {
                continue;
            }

            _ = _seen.TryAdd(key: item.Id, value: now);
            _latest = Math.Max(val1: _latest, val2: item.Id);
            shown = item.Id > _dismissed && (shown is null || item.Id > shown.Id) ? item : shown;
        }

        FoundationCampCopy copy = context.Copy;
        if (shown is null || shown.Kind is "OrderCompleted" && now >= _seen[shown.Id] + Interaction.NoticeMilliseconds)
        {
            return (null, null);
        }

        if (shown.Kind is "OrderEnded")
        {
            return (copy.Text(id: "camp.error.destroyed"), "camp.error.destroyed");
        }

        if (_orders.TryGetValue(key: context.Site.Id, value: out string? last) && last is "Repair")
        {
            return (copy.Text(id: "camp.success.repair"), "camp.success.repair");
        }

        return (copy.Format(id: "camp.success.tier", arguments: [CampCopyArgument.Label(name: "structure",
                value: Lines.Structure(copy: copy, kind: context.Site.Kind)), CampCopyArgument.Integer(name: "tier",
                        value: context.Site.Tier)]), "camp.success.tier");
    }
}
