using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Session;
using Argument = KingdomZombies.Foundation.Camp.FoundationCampCopy.Argument;
using Interaction = KingdomZombies.Foundation.Camp.FoundationCampInteraction;
using Rect = KingdomZombies.Foundation.Inventory.FoundationInventoryInteraction.Rect;

namespace KingdomZombies.Foundation.Camp;

/// <summary>
/// Owns the view rules of the camp window's structure-order tab (Main building) and of the site panel (B-12): the
/// public Sites, Guards and CampEvents readers, the private camp-scope order rows, the in-reach site list, the status
/// lines, the paid-work block, one priced block per possible order, the request feedback and the exact order terms.
/// Nothing here enters the host root, the protocol or the snapshot; the Godot presenters only place what
/// <see cref="Build"/> says.
/// </summary>
internal sealed class FoundationCampSites
{
    internal const int MaximumWorkers = 3;
    internal const int HighestTier = 3;
    internal const long FrameReachSubunits = 3000;
    internal const int PanelWidth = 448;
    internal const string RowCode = "CAMP_SITE_ROW";
    internal const string ScopeCode = "CAMP_SITE_SCOPE";

    /// <summary>Gets the five order kinds in the fixed block order (07-01 ActionKinds order).</summary>
    internal static ImmutableArray<string> OrderKinds { get; } =
            [BuildKind, UpgradeKind, RepairKind, RebuildKind, ClearKind];

    /// <summary>Gets every TXT-01 row the Main building tab and the site panel format (D-23).</summary>
    internal static ImmutableArray<string> CopyIds { get; } =
    [
        "camp.site.status", "camp.site.health", "camp.site.frame", "camp.site.archers", "camp.site.attached",
        "camp.site.fireside", "camp.site.stash-pages", "camp.site.workers", "camp.site.close", "camp.site.name",
        "camp.structure.main", "camp.structure.wall", "camp.structure.tower", "camp.structure.clearing",
        "camp.side.left", "camp.side.right", "camp.work.heading", "camp.orders.heading", "camp.work.construction",
        "camp.work.upgrade", "camp.work.rebuild", "camp.work.clearing", "camp.work.repair", "camp.work.none",
        "camp.orders.none", "camp.wait.worker", "camp.wait.danger", "camp.wait.night", "camp.wait.route",
        "camp.order.build", "camp.order.upgrade", "camp.order.repair", "camp.order.rebuild", "camp.order.clear",
        "camp.explain.upgrade", "camp.explain.repair", "camp.explain.rebuild", "camp.explain.clearing",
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

    /// <summary>Reads the public Sites rows, failing closed on a wrong type, unknown name or duplicate ID.</summary>
    internal static ImmutableArray<Site> Sites(JsonElement? world)
    {
        var seen = new HashSet<string>(comparer: StringComparer.Ordinal);
        ImmutableArray<Site>.Builder sites = ImmutableArray.CreateBuilder<Site>();
        foreach (JsonElement row in Collection(world: world, name: "Sites"))
        {
            Site site = ReadSite(row: row);
            if (!seen.Add(item: site.Id))
            {
                throw Fail(code: RowCode, detail: site.Id);
            }

            sites.Add(item: site);
        }

        return sites.ToImmutable();
    }

    /// <summary>
    /// Gets the order-kind rows of the camp scope of the epoch, or null when that scope is missing or belongs to
    /// another epoch. A null Price is valid only on 07-20's tier-3 camp-upgrade row (HighestTier).
    /// </summary>
    internal static ImmutableArray<Offer>? Offers(FoundationRunReadback? readback, long epoch)
    {
        if (Scope(readback: readback, epoch: epoch) is not { } view)
        {
            return null;
        }

        var seen = new HashSet<(string, string)>();
        ImmutableArray<Offer>.Builder offers = ImmutableArray.CreateBuilder<Offer>();
        foreach (JsonElement row in view.Rows)
        {
            string kind = Text(row: row, name: "Kind");
            if (!OrderKinds.Contains(item: kind, equalityComparer: StringComparer.Ordinal))
            {
                continue;
            }

            JsonElement target = Field(row: row, name: "TargetId");
            JsonElement price = Field(row: row, name: "Price");
            string status = Text(row: row, name: "Status");
            bool highest = Same(left: kind, right: UpgradeKind) && Same(left: status, right: "HighestTier");
            if (target.ValueKind is not JsonValueKind.String || target.GetString() is not { Length: > 0 } id
                    || price.ValueKind is JsonValueKind.Null && !highest || !seen.Add(item: (kind, id)))
            {
                throw Fail(code: RowCode, detail: kind);
            }

            offers.Add(item: new Offer(kind: kind, targetId: id, status: status,
                    price: price.ValueKind is JsonValueKind.Null ? null : Price(value: price)));
        }

        return offers.ToImmutable();
    }

    /// <summary>
    /// Gets the sites the local survivor can open, nearest first by |X - actor X|, then ordinal ID, or null without
    /// the camp scope of the epoch. A Wall, Tower or uncleared Clearing is in reach when an order row targets it
    /// (07-05: OutOfReach rows never travel). A Wall or Tower frame, which has no purchase row, is in reach within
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
        (decimal X, decimal Y)? actor = Actor(world: world, survivor: survivor);
        long? ground = actor is null ? null : Ground(world: world);
        bool ahead = Scope(readback: readback, epoch: epoch) is { } scope && scope.Revision > readback.Roster.Revision;
        return [.. Sites(world: world).Where(predicate: site => Openable(site: site, targets: targets)
                || (ahead && Same(left: site.Id, right: open) && site is { Kind: "Clearing", Order: not null }
                        && site.State is not "Completed")
                || (site.State is "Frame" || Same(left: site.Id, right: open))
                        && Near(site: site, actor: actor, ground: ground))
                .OrderBy(keySelector: site => actor is { } at ? Math.Abs(value: site.X - at.X) : 0m)
                .ThenBy(keySelector: site => site.Id, comparer: StringComparer.Ordinal)
                .Select(selector: site => site.Id)];
    }

    /// <summary>Gets whether the site is a cleared clearing (State Completed), which has nothing left to buy.</summary>
    internal static bool Cleared(JsonElement? world, string site)
    {
        return Sites(world: world).Any(predicate: row => Same(left: row.Id, right: site)
                && Same(left: row.Kind, right: "Clearing") && Same(left: row.State, right: "Completed"));
    }

    /// <summary>Gets the ID of the main building's Sites row, or null without one (Phase 6 fixture worlds).</summary>
    internal static string? MainId(JsonElement? world)
    {
        return Sites(world: world).FirstOrDefault(predicate: row => Same(left: row.Kind, right: "Main"))?.Id;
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

        float closeLeft = frameWidth - Interaction.Gap - closeWidth;
        return (closeLeft, closeLeft - Interaction.Gap);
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
    internal static Interaction.Terms? Order(View view, string kind)
    {
        if (view.Orders.FirstOrDefault(predicate: block => Same(left: block.Kind, right: kind))
                is not { Enabled: true, Price: { } price })
        {
            return null;
        }

        return new Interaction.Terms(kind: kind, request: JsonSerializer.SerializeToElement(value: new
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
    /// shown carried money throws CAMP_SITE_SCOPE or CAMP_SITE_ROW (UIC-09).
    /// </summary>
    internal View Build(FoundationCampCopy copy, FoundationRunReadback readback, long epoch, string survivor,
            long generation, string site, Interaction.Outcome? result, Interaction.Submission? inFlight, long now)
    {
        JsonElement world = readback.World ?? throw Fail(code: ScopeCode, detail: "World");
        Site row = Sites(world: world).FirstOrDefault(predicate: item => Same(left: item.Id, right: site))
                ?? throw Fail(code: RowCode, detail: site);
        FoundationRunView scope = Scope(readback: readback, epoch: epoch)
                ?? throw Fail(code: ScopeCode, detail: Interaction.CampScope);
        ImmutableArray<Offer> offers = Offers(readback: readback, epoch: epoch) ?? [];
        _watermark ??= FoundationCampRoster.LastEvent(world: world);
        if (row.Order is { } order)
        {
            _orders[row.Id] = order;
        }

        var context = new Context(copy: copy, readback: readback, world: world, site: row, survivor: survivor,
                generation: generation, inFlight: inFlight);
        ImmutableArray<Block> blocks = Blocks(context: context, offers: offers);
        bool empty = Empty(site: row, blocks: blocks);
        (string? feedback, string? feedbackId) = Feedback(context: context, result: result, now: now);
        return new View
        {
            Site = row.Id,
            Kind = row.Kind,
            Title = FoundationCampRoster.SiteLabel(copy: copy, world: world, siteId: row.Id),
            TierLine = TierLine(context: context),
            StateLine = StateLine(context: context),
            HealthLine = row.Health is { } health && row.Maximum is { } maximum ? copy.Format(id: "camp.site.health",
                    arguments: [Argument.Number(name: "current", value: health),
                        Argument.Number(name: "maximum", value: maximum)]) : null,
            HealthFraction = Fraction(part: row.Health, whole: row.Maximum),
            Benefits = Benefits(context: context, scope: scope),
            Work = Progress(context: context),
            Orders = empty ? [] : blocks,
            Empty = empty ? copy.Text(id: "camp.orders.none") : null,
            Feedback = feedback,
            FeedbackId = feedbackId,
        };
    }

    private const string BuildKind = "camp-build";
    private const string UpgradeKind = "camp-upgrade";
    private const string RepairKind = "camp-repair";
    private const string RebuildKind = "camp-rebuild";
    private const string ClearKind = "camp-clear";
    private const string PendingCopy = "camp.pending.order";

    private readonly Dictionary<string, string> _orders = new(comparer: StringComparer.Ordinal);
    private readonly Dictionary<long, long> _seen = [];
    private long? _watermark;
    private long _dismissed;
    private long _latest;

    private static InvalidDataException Fail(string code, string detail)
    {
        return new InvalidDataException(message: code + " " + detail);
    }

    private static bool Same(string? left, string? right)
    {
        return StringComparer.Ordinal.Equals(x: left, y: right);
    }

    private static FoundationRunView? Scope(FoundationRunReadback? readback, long epoch)
    {
        return epoch > 0 && readback is not null && readback.Views.TryGetValue(key: Interaction.CampScope,
                value: out FoundationRunView? view) && view.Epoch == epoch
                && view.Header.ValueKind is JsonValueKind.Object ? view : null;
    }

    private static ImmutableArray<JsonElement> Collection(JsonElement? world, string name)
    {
        if (world is not { ValueKind: JsonValueKind.Object } root
                || !root.TryGetProperty(propertyName: name, value: out JsonElement rows))
        {
            return [];
        }

        return rows.ValueKind is JsonValueKind.Array ? [.. rows.EnumerateArray()] : throw Fail(code: RowCode,
                detail: name);
    }

    private static JsonElement Field(JsonElement row, string name)
    {
        return row.ValueKind is JsonValueKind.Object && row.TryGetProperty(propertyName: name,
                value: out JsonElement value) ? value : throw Fail(code: RowCode, detail: name);
    }

    private static string Text(JsonElement row, string name)
    {
        return OptionalText(row: row, name: name) ?? throw Fail(code: RowCode, detail: name);
    }

    private static string? OptionalText(JsonElement row, string name)
    {
        JsonElement value = Field(row: row, name: name);
        return value.ValueKind switch
        {
            JsonValueKind.Null => null,
            JsonValueKind.String when value.GetString() is { Length: > 0 } text => text,
            _ => throw Fail(code: RowCode, detail: name),
        };
    }

    private static string? Name(JsonElement row, string name, ImmutableArray<string> vocabulary, bool optional)
    {
        string? value = optional ? OptionalText(row: row, name: name) : Text(row: row, name: name);
        return value is null || vocabulary.Contains(item: value, equalityComparer: StringComparer.Ordinal) ? value
                : throw Fail(code: RowCode, detail: name);
    }

    private static long Whole(JsonElement value)
    {
        return value.ValueKind is JsonValueKind.Number && value.TryGetInt64(value: out long number) ? number
                : throw Fail(code: RowCode, detail: value.GetRawText());
    }

    private static long? OptionalWhole(JsonElement row, string name)
    {
        JsonElement value = Field(row: row, name: name);
        return value.ValueKind is JsonValueKind.Null ? null : Whole(value: value);
    }

    private static double? Number(JsonElement row, string name)
    {
        JsonElement value = Field(row: row, name: name);
        if (value.ValueKind is JsonValueKind.Null)
        {
            return null;
        }

        return value.ValueKind is JsonValueKind.Number && value.TryGetDouble(value: out double number)
                && double.IsFinite(d: number) && number >= 0 ? number : throw Fail(code: RowCode, detail: name);
    }

    private static int Price(JsonElement value)
    {
        long price = Whole(value: value);
        return price is >= 0 and <= int.MaxValue ? (int)price : throw Fail(code: RowCode, detail: "Price");
    }

    private static Site ReadSite(JsonElement row)
    {
        long tier = Whole(value: Field(row: row, name: "Tier"));
        long workers = Whole(value: Field(row: row, name: "Workers"));
        long? orderTier = OptionalWhole(row: row, name: "OrderTier");
        if (tier is < 0 or > HighestTier || workers is < 0 or > int.MaxValue || orderTier is < 0 or > HighestTier)
        {
            throw Fail(code: RowCode, detail: "Tier");
        }

        var site = new Site(id: Text(row: row, name: "Id"),
                kind: Name(row: row, name: "Kind", vocabulary: FoundationCampProtocol.SiteKinds, optional: false)
                        ?? "",
                side: Name(row: row, name: "Side", vocabulary: FoundationCampProtocol.Sides, optional: false) ?? "",
                x: Whole(value: Field(row: row, name: "X")), tier: (int)tier,
                state: Name(row: row, name: "State", vocabulary: FoundationCampProtocol.SiteStates, optional: false)
                        ?? "",
                health: Number(row: row, name: "Health"), maximum: Number(row: row, name: "Maximum"),
                order: Name(row: row, name: "Order", vocabulary: FoundationCampProtocol.OrderKinds, optional: true),
                orderTier: (int?)orderTier, workDone: Number(row: row, name: "WorkDone"),
                workTotal: Number(row: row, name: "WorkTotal"), workers: (int)workers,
                waiting: Name(row: row, name: "Waiting", vocabulary: FoundationCampProtocol.WaitingReasons,
                        optional: true));
        return Check(site: site);
    }

    /// <summary>
    /// Applies the range rules a view relies on (T-07-118): health and maximum travel together with a positive
    /// maximum, a work total is positive and never below the work done, an upgrade or rebuild names its target tier,
    /// and a Destroyed row names its last completed tier, which the rebuild button needs (07-20).
    /// </summary>
    private static Site Check(Site site)
    {
        bool health = (site.Health is null) == (site.Maximum is null) && site.Maximum is null or > 0;
        bool work = site.WorkTotal is null or > 0 && (site.WorkDone is not { } done || site.WorkTotal is not { } total
                || done <= total);
        bool tier = site.Order is not ("Upgrade" or "Rebuild") || site.OrderTier is >= 1;
        return health && work && tier && (site.State is not "Destroyed" || site.Tier >= 1) ? site
                : throw Fail(code: RowCode, detail: site.Id);
    }

    private static (decimal X, decimal Y)? Actor(JsonElement? world, string? survivor)
    {
        if (survivor is null)
        {
            return null;
        }

        JsonElement? row = Collection(world: world, name: "Actors").Cast<JsonElement?>().FirstOrDefault(
                predicate: item => item is { } actor && Same(left: OptionalText(row: actor, name: "Id"),
                        right: survivor));
        return row is { } found ? (Decimal(value: Field(row: found, name: "X")),
                Decimal(value: Field(row: found, name: "Y"))) : null;
    }

    private static decimal Decimal(JsonElement value)
    {
        return value.ValueKind is JsonValueKind.Number && value.TryGetDecimal(value: out decimal number) ? number
                : throw Fail(code: RowCode, detail: value.GetRawText());
    }

    private static long? Ground(JsonElement? world)
    {
        return world is { ValueKind: JsonValueKind.Object } root
                && root.TryGetProperty(propertyName: "Ground", value: out JsonElement ground)
                ? Whole(value: ground) : null;
    }

    private static bool Openable(Site site, HashSet<string> targets)
    {
        bool kind = site.Kind is "Wall" or "Tower" || site.Kind is "Clearing" && site.State is not "Completed";
        return kind && targets.Contains(item: site.Id);
    }

    /// <summary>Gets whether a Wall or Tower lies within <see cref="FrameReachSubunits"/> of the actor.</summary>
    private static bool Near(Site site, (decimal X, decimal Y)? actor, long? ground)
    {
        if (site.Kind is not ("Wall" or "Tower") || actor is not { } at || ground is not { } floor)
        {
            return false;
        }

        decimal dx = at.X - site.X;
        decimal dy = at.Y - floor;
        return (dx * dx) + (dy * dy) <= (decimal)FrameReachSubunits * FrameReachSubunits;
    }

    private static double? Fraction(double? part, double? whole)
    {
        return part is { } value && whole is > 0 ? Math.Clamp(value: value / whole.Value, min: 0, max: 1) : null;
    }

    private static string Structure(FoundationCampCopy copy, string kind)
    {
        return copy.Text(id: "camp.structure." + kind.ToLowerInvariant());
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

    private static string? TierLine(Context context)
    {
        Site site = context.Site;
        if (site.Kind is "Clearing" || site.Tier < 1 || site.State is not ("Completed" or "Destroyed"))
        {
            return null;
        }

        FoundationCampCopy copy = context.Copy;
        string tierName = copy.Text(id: "structure." + site.Kind.ToLowerInvariant() + "-" + site.Tier + ".name");
        return copy.Format(id: "camp.site.status", arguments: [Argument.Label(name: "structure",
                value: Structure(copy: copy, kind: site.Kind)), Argument.Integer(name: "tier", value: site.Tier),
            Argument.Label(name: "tierName", value: tierName)]);
    }

    private static string? StateLine(Context context)
    {
        return context.Site.State switch
        {
            "Frame" => context.Copy.Text(id: "camp.site.frame"),
            "Destroyed" => context.Copy.Text(id: "camp.blocked.destroyed"),
            _ => null,
        };
    }

    private static ImmutableArray<string> Benefits(Context context, FoundationRunView scope)
    {
        Site site = context.Site;
        FoundationCampCopy copy = context.Copy;
        if (site.State is not "Completed")
        {
            return [];
        }

        if (site.Kind is "Tower")
        {
            int archers = Collection(world: context.World, name: "Guards").Count(predicate: row =>
                    Same(left: OptionalText(row: row, name: "StructureId"), right: site.Id));
            return [copy.Format(id: "camp.site.archers", arguments: [Argument.Integer(name: "archers",
                    value: archers)])];
        }

        if (site.Kind is not "Main")
        {
            return [];
        }

        string fireside = copy.Format(id: "camp.site.fireside", arguments: [Argument.Integer(name: "places",
                value: Count(header: scope.Header, name: "FiresideLimit"))]);
        string pages = copy.Text(id: "camp.site.stash-pages");
        return site.Tier >= HighestTier ? [fireside, pages, copy.Text(id: "camp.site.attached")] : [fireside, pages];
    }

    private static long Count(JsonElement header, string name)
    {
        return header.TryGetProperty(propertyName: name, value: out JsonElement value)
                && value.ValueKind is JsonValueKind.Number && value.TryGetInt64(value: out long count) && count >= 0
                ? count : throw Fail(code: ScopeCode, detail: name);
    }

    /// <summary>
    /// Builds the paid-work block (D-15, D-16, D-18): the order line with its bar fraction, the workers line and the
    /// specific waiting reason; a paid repair reads current and maximum health; no order reads camp.work.none only.
    /// </summary>
    private static Work Progress(Context context)
    {
        Site site = context.Site;
        FoundationCampCopy copy = context.Copy;
        if (site.Order is not { } order)
        {
            return new Work(line: copy.Text(id: "camp.work.none"), fraction: null, repair: false, workers: null,
                    waiting: null);
        }

        string workers = copy.Format(id: "camp.site.workers", arguments: [Argument.Integer(name: "workers",
                value: site.Workers), Argument.Integer(name: "maxWorkers", value: MaximumWorkers)]);
        string? waiting = site.Waiting is { } reason ? copy.Text(id: "camp.wait." + reason.ToLowerInvariant())
                : null;
        if (Same(left: order, right: "Repair"))
        {
            double current = site.Health ?? throw Fail(code: RowCode, detail: site.Id);
            double maximum = site.Maximum ?? throw Fail(code: RowCode, detail: site.Id);
            string health = copy.Format(id: "camp.work.repair", arguments: [Argument.Number(name: "current",
                    value: current), Argument.Number(name: "maximum", value: maximum)]);
            return new Work(line: health, fraction: Fraction(part: current, whole: maximum), repair: true,
                    workers: workers, waiting: waiting);
        }

        double done = site.WorkDone ?? throw Fail(code: RowCode, detail: site.Id);
        double total = site.WorkTotal ?? throw Fail(code: RowCode, detail: site.Id);
        Argument[] progress = [Argument.Number(name: "done", value: done), Argument.Number(name: "total",
                value: total)];
        var tier = Argument.Integer(name: "tier", value: site.OrderTier ?? 0);
        string line = order switch
        {
            "Construction" => copy.Format(id: "camp.work.construction", arguments: progress),
            "Upgrade" => copy.Format(id: "camp.work.upgrade", arguments: [tier, .. progress]),
            "Rebuild" => copy.Format(id: "camp.work.rebuild", arguments: [tier, .. progress]),
            _ => copy.Format(id: "camp.work.clearing", arguments: progress),
        };
        return new Work(line: line, fraction: Fraction(part: done, whole: total), repair: false, workers: workers,
                waiting: waiting);
    }

    /// <summary>
    /// Builds one block per order row targeting the site, in the fixed kind order. NotEligible rows and the row of the
    /// active order's kind are not shown, so no new fee appears during the order (UIC-15). The main building never
    /// takes a build or clear row.
    /// </summary>
    private static ImmutableArray<Block> Blocks(Context context, ImmutableArray<Offer> offers)
    {
        Site site = context.Site;
        string? active = ActiveKind(order: site.Order);
        ImmutableArray<Block>.Builder blocks = ImmutableArray.CreateBuilder<Block>();
        foreach (string kind in OrderKinds)
        {
            Offer? offer = offers.FirstOrDefault(predicate: item => Same(left: item.Kind, right: kind)
                    && Same(left: item.TargetId, right: site.Id));
            if (offer is null || Same(left: offer.Status, right: "NotEligible") || Same(left: kind, right: active))
            {
                continue;
            }

            if (site.Kind is "Main" && kind is BuildKind or ClearKind)
            {
                throw Fail(code: RowCode, detail: kind);
            }

            blocks.Add(item: Pending(context: context, block: Priced(context: context, offer: offer)));
        }

        return blocks.ToImmutable();
    }

    private static Block Priced(Context context, Offer offer)
    {
        FoundationCampCopy copy = context.Copy;
        if (offer.Price is not { } price)
        {
            return new Block(kind: offer.Kind, text: copy.Text(id: "camp.blocked.highest-tier"), enabled: false,
                    note: null, price: null, status: offer.Status);
        }

        bool accepted = Same(left: offer.Status, right: "Accepted");
        return new Block(kind: offer.Kind, text: OrderText(context: context, kind: offer.Kind, price: price),
                enabled: accepted, note: accepted ? Explain(context: context, kind: offer.Kind)
                        : Reason(context: context, kind: offer.Kind, status: offer.Status, price: price),
                price: price, status: offer.Status);
    }

    private static Block Pending(Context context, Block block)
    {
        if (context.InFlight is not { } sent)
        {
            return block;
        }

        bool pressed = Same(left: sent.Terms.Kind, right: block.Kind)
                && Same(left: sent.Terms.Subject, right: context.Site.Id);
        return block with { Enabled = false, Text = pressed ? context.Copy.Text(id: PendingCopy) : block.Text };
    }

    private static string OrderText(Context context, string kind, int price)
    {
        FoundationCampCopy copy = context.Copy;
        int tier = context.Site.Tier;
        var cost = Argument.Integer(name: "price", value: price);
        return kind switch
        {
            BuildKind => copy.Format(id: "camp.order.build", arguments: [Argument.Label(name: "structure",
                    value: Structure(copy: copy, kind: context.Site.Kind)), cost]),
            UpgradeKind => copy.Format(id: "camp.order.upgrade", arguments: [Argument.Integer(name: "tier",
                    value: tier + 1), cost]),
            RepairKind => copy.Format(id: "camp.order.repair", arguments: [Argument.Integer(name: "fee",
                    value: price)]),
            RebuildKind => copy.Format(id: "camp.order.rebuild", arguments: [Argument.Integer(name: "tier",
                    value: tier), cost]),
            _ => copy.Format(id: "camp.order.clear", arguments: [cost]),
        };
    }

    private static string? Explain(Context context, string kind)
    {
        FoundationCampCopy copy = context.Copy;
        int tier = context.Site.Tier;
        return kind switch
        {
            UpgradeKind => copy.Format(id: "camp.explain.upgrade", arguments: [Argument.Integer(name: "old",
                    value: tier)]),
            RepairKind => copy.Text(id: "camp.explain.repair"),
            RebuildKind => copy.Format(id: "camp.explain.rebuild", arguments: [Argument.Integer(name: "tier",
                    value: tier)]),
            ClearKind => copy.Text(id: "camp.explain.clearing"),
            _ => null,
        };
    }

    /// <summary>
    /// Gives the specific reason of a blocked row or a rejected order: carried money, the main-tier prerequisite
    /// with the order's target tier, trees, portal, order in progress, full health, destroyed or highest tier; any
    /// other status reads camp.error.unavailable.
    /// </summary>
    private static string Reason(Context context, string kind, string status, int price)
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
            "InsufficientMoney" => copy.Format(id: "camp.money.need", arguments: [Argument.Integer(name: "price",
                    value: price), Argument.Integer(name: "money", value: Money(context: context))]),
            "TierRequired" => copy.Format(id: "camp.blocked.main-tier", arguments: [Argument.Integer(name: "tier",
                    value: target)]),
            "TreesBlock" => copy.Text(id: "camp.blocked.trees"),
            "PortalBlocks" => copy.Text(id: "camp.blocked.portal"),
            "OrderInProgress" => copy.Text(id: "camp.blocked.order"),
            "FullHealth" => copy.Text(id: "camp.blocked.full-health"),
            "Destroyed" => copy.Text(id: "camp.blocked.destroyed"),
            "HighestTier" => copy.Text(id: "camp.blocked.highest-tier"),
            _ => copy.Text(id: "camp.error.unavailable"),
        };
    }

    private static long Money(Context context)
    {
        return context.Readback.Views.TryGetValue(key: "status", value: out FoundationRunView? status)
                && FoundationHudState.Read(view: status, survivor: context.Survivor, generation: context.Generation)
                        is { } hud ? hud.Money : throw Fail(code: ScopeCode, detail: "Money");
    }

    /// <summary>
    /// Gets whether the creator's empty-state sentence is true (UIC-03): no active order, a Completed structure at the
    /// highest tier and full health, and every remaining block is FullHealth or HighestTier.
    /// </summary>
    private static bool Empty(Site site, ImmutableArray<Block> blocks)
    {
        return site.Order is null && site.State is "Completed" && site.Tier == HighestTier
                && site.Health is { } health && site.Maximum is { } maximum && health >= maximum
                && blocks.All(predicate: block => block.Status is "FullHealth" or "HighestTier");
    }

    /// <summary>
    /// Gets the feedback line in priority order: the pending label while this site's request is in flight, then the
    /// request result (success for 2 s, a rejection until the next interaction), then the camp event feedback.
    /// </summary>
    private (string? Text, string? Id) Feedback(Context context, Interaction.Outcome? result, long now)
    {
        FoundationCampCopy copy = context.Copy;
        string site = context.Site.Id;
        if (context.InFlight is { } sent && Same(left: sent.Terms.Subject, right: site))
        {
            return (copy.Text(id: PendingCopy), PendingCopy);
        }

        if (result is not { } outcome || !Same(left: outcome.Submission.Terms.Subject, right: site)
                || outcome.Accepted && now >= outcome.At + Interaction.NoticeMilliseconds)
        {
            return Notice(context: context, now: now);
        }

        if (outcome.Accepted)
        {
            return (copy.Text(id: "camp.success.order"), "camp.success.order");
        }

        Interaction.Terms terms = outcome.Submission.Terms;
        string reason = Same(left: outcome.Status, right: "OutOfReach") ? copy.Format(id: "camp.access.site",
                arguments: [Argument.Label(name: "site", value: FoundationCampRoster.SiteLabel(copy: copy,
                        world: context.World, siteId: site))])
                : Reason(context: context, kind: terms.Kind, status: outcome.Status, price: (int)terms.Price);
        return (copy.Format(id: "camp.error.not-completed", arguments: [Argument.Label(name: "action",
                value: copy.Text(id: "camp.action.order")), Argument.Label(name: "reason",
                        value: reason.EndsWith(value: '.') ? reason[..^1] : reason)]), "camp.error.not-completed");
    }

    /// <summary>
    /// Gets the camp event feedback of the site (UIC-06): the newest OrderCompleted or OrderEnded event above the
    /// watermark taken at opening and not dismissed. A completion reads camp.success.repair after an observed repair,
    /// otherwise camp.success.tier, for 2 s from first sight; an ended order reads camp.error.destroyed until
    /// <see cref="Dismiss"/>.
    /// </summary>
    private (string? Text, string? Id) Notice(Context context, long now)
    {
        long watermark = _watermark ?? 0;
        Event? shown = null;
        foreach (Event item in Events(world: context.World))
        {
            if (item.Id <= watermark || !Same(left: item.Subject, right: context.Site.Id)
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

        return (copy.Format(id: "camp.success.tier", arguments: [Argument.Label(name: "structure",
                value: Structure(copy: copy, kind: context.Site.Kind)), Argument.Integer(name: "tier",
                        value: context.Site.Tier)]), "camp.success.tier");
    }

    private static ImmutableArray<Event> Events(JsonElement world)
    {
        return [.. Collection(world: world, name: "CampEvents").Select(selector: row => new Event(
                id: Whole(value: Field(row: row, name: "Id")), kind: Text(row: row, name: "Kind"),
                subject: OptionalText(row: row, name: "Subject")))];
    }

    /// <summary>Holds one public Sites row with the wire enum names as strings.</summary>
    internal sealed record Site
    {
        internal Site(string id, string kind, string side, long x, int tier, string state, double? health,
                double? maximum, string? order, int? orderTier, double? workDone, double? workTotal, int workers,
                string? waiting)
        {
            Id = id;
            Kind = kind;
            Side = side;
            X = x;
            Tier = tier;
            State = state;
            Health = health;
            Maximum = maximum;
            Order = order;
            OrderTier = orderTier;
            WorkDone = workDone;
            WorkTotal = workTotal;
            Workers = workers;
            Waiting = waiting;
        }

        internal string Id { get; init; }
        internal string Kind { get; init; }
        internal string Side { get; init; }
        internal long X { get; init; }
        internal int Tier { get; init; }
        internal string State { get; init; }
        internal double? Health { get; init; }
        internal double? Maximum { get; init; }
        internal string? Order { get; init; }
        internal int? OrderTier { get; init; }
        internal double? WorkDone { get; init; }
        internal double? WorkTotal { get; init; }
        internal int Workers { get; init; }
        internal string? Waiting { get; init; }
    }

    /// <summary>Holds one private order row: kind, target, price (null only at the highest tier) and status.</summary>
    internal sealed record Offer
    {
        internal Offer(string kind, string targetId, int? price, string status)
        {
            Kind = kind;
            TargetId = targetId;
            Price = price;
            Status = status;
        }

        internal string Kind { get; init; }
        internal string TargetId { get; init; }
        internal int? Price { get; init; }
        internal string Status { get; init; }
    }

    /// <summary>Holds the paid-work block: the order line, its bar fraction, workers and the waiting reason.</summary>
    internal sealed record Work
    {
        internal Work(string line, double? fraction, bool repair, string? workers, string? waiting)
        {
            Line = line;
            Fraction = fraction;
            Repair = repair;
            Workers = workers;
            Waiting = waiting;
        }

        internal string Line { get; init; }
        internal double? Fraction { get; init; }
        internal bool Repair { get; init; }
        internal string? Workers { get; init; }
        internal string? Waiting { get; init; }
    }

    /// <summary>Holds one priced block: button text, enabled flag, explanation or reason, price and status.</summary>
    internal sealed record Block
    {
        internal Block(string kind, string text, bool enabled, string? note, int? price, string status)
        {
            Kind = kind;
            Text = text;
            Enabled = enabled;
            Note = note;
            Price = price;
            Status = status;
        }

        internal string Kind { get; init; }
        internal string Text { get; init; }
        internal bool Enabled { get; init; }
        internal string? Note { get; init; }
        internal int? Price { get; init; }
        internal string Status { get; init; }
    }

    /// <summary>Holds everything one structure-order surface shows for one site.</summary>
    internal sealed record View
    {
        internal required string Site { get; init; }
        internal required string Kind { get; init; }
        internal required string Title { get; init; }
        internal required string? TierLine { get; init; }
        internal required string? StateLine { get; init; }
        internal required string? HealthLine { get; init; }
        internal required double? HealthFraction { get; init; }
        internal required ImmutableArray<string> Benefits { get; init; }
        internal required Work Work { get; init; }
        internal required ImmutableArray<Block> Orders { get; init; }
        internal required string? Empty { get; init; }
        internal required string? Feedback { get; init; }
        internal required string? FeedbackId { get; init; }
    }

    /// <summary>Holds one public CampEvents row.</summary>
    private sealed record Event
    {
        internal Event(long id, string kind, string? subject)
        {
            Id = id;
            Kind = kind;
            Subject = subject;
        }

        internal long Id { get; init; }
        internal string Kind { get; init; }
        internal string? Subject { get; init; }
    }

    /// <summary>Holds the inputs shared by the line builders of one view.</summary>
    private sealed class Context
    {
        internal Context(FoundationCampCopy copy, FoundationRunReadback readback, JsonElement world, Site site,
                string survivor, long generation, Interaction.Submission? inFlight)
        {
            Copy = copy;
            Readback = readback;
            World = world;
            Site = site;
            Survivor = survivor;
            Generation = generation;
            InFlight = inFlight;
        }

        internal FoundationCampCopy Copy { get; }
        internal FoundationRunReadback Readback { get; }
        internal JsonElement World { get; }
        internal Site Site { get; }
        internal string Survivor { get; }
        internal long Generation { get; }
        internal Interaction.Submission? InFlight { get; }
    }
}
