using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Hud;
using Rect = KingdomZombies.Foundation.Inventory.FoundationInventoryInteraction.Rect;

namespace KingdomZombies.Foundation.Camp.Cues;

/// <summary>
/// Owns the engine-free view rules of the camp world presenters (B-12, D-15 to D-18, UA-7): the produced-art choice
/// for every camp row and the world cues, which are work bars, waiting markers and once-per-event interruption cues
/// placed above their anchors inside the clamp box. Nothing here enters the host root, the protocol or the
/// snapshot; the Godot presenters only draw what <see cref="Build"/> and <see cref="Art"/> return.
/// </summary>
internal sealed class FoundationCampCueState
{
    internal const long WorkRangeSubunits = 20_000;
    internal const long CueMilliseconds = 2000;
    internal const int HandledLimit = 4096;
    internal const int ShownLimit = 64;
    internal const int GapPixels = 8;
    internal const int StackGapPixels = 4;
    internal const int GroundScreenY = 540;
    internal const int ActorTopPixels = 112;
    internal const long ReachSubunits = 3000;
    internal const long ReleaseSubunits = 2000;
    internal const string WaitingGlyph = "o";
    internal const string Backplate = "#18252B";
    internal const string Track = "#35433F";
    internal const string Cream = "#F4F2E8";
    internal const string HealthFill = "#C86C64";
    internal const string Emphasis = "#FFB39E";
    internal const string RowCode = "CAMP_CUE_ROW";
    internal const string ArtCode = "CAMP_CUE_ART";

    /// <summary>Gets the clamp box every cue frame stays inside (UIC-11).</summary>
    internal static Rect Box { get; } = new(x: 24, y: 136, width: 1232, height: 504);

    /// <summary>Gets the work bar backplate size (UA-7).</summary>
    internal static (int Width, int Height) BarSize { get; } = (96, 40);

    /// <summary>Gets the waiting and interruption marker size (UA-7).</summary>
    internal static (int Width, int Height) MarkerSize { get; } = (96, 32);

    /// <summary>Gets the progress track inside a work bar.</summary>
    internal static (int Width, int Height) BarTrack { get; } = (80, 8);

    /// <summary>Gets every TXT-01 row a world cue shows (D-23).</summary>
    internal static ImmutableArray<string> CopyIds { get; } =
    [
        "camp.cue.building", "camp.cue.upgrading", "camp.cue.rebuilding", "camp.cue.clearing", "camp.cue.repair",
        "camp.cue.waiting", "camp.cue.danger", "camp.cue.nightfall",
    ];

    /// <summary>Gets the started one-shot cues as <c>{EventId}:{Kind}:{Subject}</c>, newest 64 kept.</summary>
    internal IReadOnlyList<string> Shown => _shown.AsReadOnly();

    /// <summary>
    /// Builds the visible world cues of one public world: a work bar or waiting marker for each ordered site within
    /// 20 u of the local living survivor, and a 2 s interruption cue for each fresh committed interruption whose
    /// survivor is in the camera view, stacked in ordinal (Kind, Subject) order and clamped into <see cref="Box"/>.
    /// Each interruption is handled once per session, keyed by (Id, Kind, At).
    /// </summary>
    internal ImmutableArray<Cue> Build(FoundationCampCopy copy, JsonElement? world, string? local,
            double worldOffsetX, double viewportWidth, string sessionId, Art art)
    {
        if (!StringComparer.Ordinal.Equals(x: _session, y: sessionId))
        {
            Reset();
            _session = sessionId;
        }

        if (world is not { ValueKind: JsonValueKind.Object } root || viewportWidth <= 0)
        {
            return [];
        }

        long elapsed = Whole(row: root, name: "Elapsed");
        var scene = new Scene(origin: Decimal(row: root, name: "OriginX"), ground: Decimal(row: root, name: "Ground"),
                offset: worldOffsetX, width: viewportWidth);
        ImmutableArray<Site> sites = Sites(world: root);
        ImmutableArray<Event> events = Events(world: root, elapsed: elapsed);
        Unique(world: root, name: "Wildlife");
        Unique(world: root, name: "Guards");
        Dictionary<string, (decimal X, decimal Y)> actors = Actors(world: root);
        List<Cue> cues = [];
        if (local is not null && actors.TryGetValue(key: local, value: out (decimal X, decimal Y) me))
        {
            foreach (Site site in sites)
            {
                if (SiteCue(copy: copy, site: site, localX: me.X, scene: scene, art: art) is { } cue)
                {
                    cues.Add(item: cue);
                }
            }
        }

        cues.AddRange(collection: Interrupts(copy: copy, events: events, actors: actors, scene: scene,
                elapsed: elapsed));
        return Arrange(cues: cues);
    }

    /// <summary>
    /// Is true while a committed event is fresh: first seen less than <see cref="CueMilliseconds"/> after its At. It
    /// is the one freshness window of the visual cue and of the camp sound ledger (O-06; K-22, 07-29 1C1-IN-02).
    /// </summary>
    internal static bool Fresh(long elapsed, long at)
    {
        return elapsed - at < CueMilliseconds;
    }

    /// <summary>Forgets the session, every handled interruption and the started-cue log.</summary>
    internal void Reset()
    {
        _session = null;
        _handled.Clear();
        _order.Clear();
        _eligible.Clear();
        _started.Clear();
        _shown.Clear();
    }

    /// <summary>Reads the public Sites rows; a wrong type, name or duplicate fails closed with CAMP_CUE_ROW.</summary>
    internal static ImmutableArray<Site> Sites(JsonElement world)
    {
        var seen = new HashSet<string>(comparer: StringComparer.Ordinal);
        ImmutableArray<Site>.Builder sites = ImmutableArray.CreateBuilder<Site>();
        foreach (JsonElement row in Rows(world: world, name: "Sites"))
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
    /// Chooses the work-special action a survivor poses with (AN-11 to AN-13): Build or Repair within the host's work
    /// reach of the target structure (<see cref="Art.StructureReach"/>: 4 u of the main building, a wall's or tower's
    /// DT-09 radius), Chop within the clearing's extent, Gather within its plant's radius, Carry while hauling or
    /// delivering. Out of reach, other activities and a survivor controlled by a player give null.
    /// </summary>
    internal static string? WorkAction(JsonElement world, string survivorId, Art art)
    {
        JsonElement? person = Rows(world: world, name: "People").Cast<JsonElement?>().FirstOrDefault(
                predicate: row => row is { } item && StringComparer.Ordinal.Equals(x: Text(row: item, name: "Id"),
                        y: survivorId));
        if (person is not { } row || Field(row: row, name: "ControllerSlot").ValueKind is not JsonValueKind.Null
                || !Actors(world: world).TryGetValue(key: survivorId, value: out (decimal X, decimal Y) actor))
        {
            return null;
        }

        string activity = Text(row: row, name: "Activity");
        string? target = OptionalText(row: row, name: "TargetId");
        return activity switch
        {
            "Hauling" or "Delivering" => "Carry",
            "Building" when Near(x: actor.X, target: SiteX(world: world, id: target),
                    reach: StructureReach(world: world, id: target, art: art)) => "Build",
            "Repairing" when Near(x: actor.X, target: SiteX(world: world, id: target),
                    reach: StructureReach(world: world, id: target, art: art)) => "Repair",
            "Clearing" when Near(x: actor.X, target: SiteX(world: world, id: target),
                    reach: art.ClearingExtent(id: target)) => "Chop",
            "Gathering" when Near(x: actor.X, target: PlantX(world: world, id: target),
                    reach: art.PlantReach(id: target)) => "Gather",
            _ => null,
        };
    }

    private readonly HashSet<(long Id, string Kind, long At)> _handled = [];
    private readonly Queue<(long Id, string Kind, long At)> _order = new();
    private readonly HashSet<(long Id, string Kind, long At)> _eligible = [];
    private readonly HashSet<(long Id, string Kind, long At)> _started = [];
    private readonly List<string> _shown = [];
    private string? _session;

    private static Cue? SiteCue(FoundationCampCopy copy, Site site, decimal localX, Scene scene, Art art)
    {
        if (site.Order is null || Math.Abs(value: localX - site.X) > WorkRangeSubunits)
        {
            return null;
        }

        double x = scene.ScreenX(x: site.X);
        int top = GroundScreenY - art.TopPixels(site: site);
        if (site.Workers == 0)
        {
            return new Cue(key: Key(kind: CueKind.Waiting, subject: site.Id), kind: CueKind.Waiting,
                    subject: site.Id, copyId: "camp.cue.waiting", label: copy.Text(id: "camp.cue.waiting"),
                    glyph: WaitingGlyph, fraction: null, fill: null, emphasis: false,
                    frame: Above(x: x, top: top, size: MarkerSize), eventId: null);
        }

        (string copyId, string fill, double fraction) = Progress(site: site);
        return new Cue(key: Key(kind: CueKind.Work, subject: site.Id), kind: CueKind.Work, subject: site.Id,
                copyId: copyId, label: copy.Text(id: copyId), glyph: null, fraction: fraction, fill: fill,
                emphasis: false, frame: Above(x: x, top: top, size: BarSize), eventId: null);
    }

    /// <summary>Gets the label row, fill and fraction of a work bar (UA-13): repairs fill with health.</summary>
    private static (string CopyId, string Fill, double Fraction) Progress(Site site)
    {
        if (site.Order is "Repair")
        {
            return ("camp.cue.repair", HealthFill, Fraction(part: site.Health ?? 0, whole: site.Maximum ?? 0));
        }

        string copyId = site.Order switch
        {
            "Construction" => "camp.cue.building",
            "Upgrade" => "camp.cue.upgrading",
            "Rebuild" => "camp.cue.rebuilding",
            _ => "camp.cue.clearing",
        };
        return (copyId, Cream, Fraction(part: site.WorkDone ?? 0, whole: site.WorkTotal ?? 0));
    }

    private static double Fraction(double part, double whole)
    {
        return whole > 0 ? Math.Clamp(value: part / whole, min: 0, max: 1) : 0;
    }

    private static string Key(CueKind kind, string subject)
    {
        return kind.ToString() + ":" + subject;
    }

    /// <summary>Centres a frame on the anchor X with its bottom <see cref="GapPixels"/> above the anchor top.</summary>
    private static Rect Above(double x, double top, (int Width, int Height) size)
    {
        return new Rect(x: (int)Math.Round(value: x - (size.Width / 2.0), mode: MidpointRounding.AwayFromZero),
                y: (int)Math.Round(value: top, mode: MidpointRounding.AwayFromZero) - GapPixels - size.Height,
                width: size.Width, height: size.Height);
    }

    /// <summary>
    /// Stacks overlapping cues upward by their height plus <see cref="StackGapPixels"/> in ordinal (Kind, Subject)
    /// order, then clamps every frame into <see cref="Box"/>.
    /// </summary>
    private static ImmutableArray<Cue> Arrange(List<Cue> cues)
    {
        List<Cue> placed = [];
        foreach (Cue cue in cues.OrderBy(keySelector: item => item.Kind).ThenBy(keySelector: item => item.Subject,
                comparer: StringComparer.Ordinal))
        {
            Rect frame = cue.Frame;
            bool moved = true;
            while (moved)
            {
                moved = false;
                foreach (Cue other in placed.Where(predicate: other => other.Frame.Intersects(other: frame)))
                {
                    frame = frame with { Y = other.Frame.Y - StackGapPixels - frame.Height };
                    moved = true;
                }
            }

            placed.Add(item: cue with { Frame = frame });
        }

        return [.. placed.Select(selector: cue => cue with { Frame = Clamp(frame: cue.Frame) })];
    }

    private static Rect Clamp(Rect frame)
    {
        return frame with
        {
            X = Math.Clamp(value: frame.X, min: Box.X, max: Box.X + Box.Width - frame.Width),
            Y = Math.Clamp(value: frame.Y, min: Box.Y, max: Box.Y + Box.Height - frame.Height),
        };
    }

    private static Dictionary<string, (decimal X, decimal Y)> Actors(JsonElement world)
    {
        var actors = new Dictionary<string, (decimal X, decimal Y)>(comparer: StringComparer.Ordinal);
        foreach (JsonElement row in Rows(world: world, name: "Actors"))
        {
            _ = actors.TryAdd(key: Text(row: row, name: "Id"), value: (Decimal(row: row, name: "X"),
                    Decimal(row: row, name: "Y")));
        }

        return actors;
    }

    /// <summary>Requires the named rows' IDs to be unique strings (CAMP_CUE_ROW).</summary>
    private static void Unique(JsonElement world, string name)
    {
        var seen = new HashSet<string>(comparer: StringComparer.Ordinal);
        foreach (JsonElement row in Rows(world: world, name: name))
        {
            if (!seen.Add(item: Text(row: row, name: "Id")))
            {
                throw Fail(code: RowCode, detail: name);
            }
        }
    }

    private static bool Near(decimal x, decimal? target, long reach)
    {
        return target is { } at && Math.Abs(value: x - at) <= reach;
    }

    private static decimal? SiteX(JsonElement world, string? id)
    {
        return id is null ? null : Sites(world: world).FirstOrDefault(predicate: site =>
                StringComparer.Ordinal.Equals(x: site.Id, y: id))?.X;
    }

    private static long StructureReach(JsonElement world, string? id, Art art)
    {
        Site? site = id is null ? null : Sites(world: world).FirstOrDefault(predicate: row =>
                StringComparer.Ordinal.Equals(x: row.Id, y: id));
        return art.StructureReach(id: id, main: site?.Kind is "Main");
    }

    private static decimal? PlantX(JsonElement world, string? id)
    {
        foreach (JsonElement row in Rows(world: world, name: "Plants"))
        {
            if (StringComparer.Ordinal.Equals(x: Text(row: row, name: "Id"), y: id))
            {
                return Decimal(row: row, name: "X");
            }
        }

        return null;
    }

    /// <summary>Reads the CampEvents rows: ID, known kind, an At from 0 to Elapsed and a string Subject.</summary>
    private static ImmutableArray<Event> Events(JsonElement world, long elapsed)
    {
        ImmutableArray<Event>.Builder events = ImmutableArray.CreateBuilder<Event>();
        foreach (JsonElement row in Rows(world: world, name: "CampEvents"))
        {
            long at = Whole(row: row, name: "At");
            var item = new Event(id: Whole(row: row, name: "Id"),
                    kind: Name(row: row, name: "Kind", vocabulary: FoundationCampProtocol.EventKinds) ?? "",
                    at: at <= elapsed && at >= 0 ? at : throw Fail(code: RowCode, detail: "At"),
                    subject: Text(row: row, name: "Subject"));
            events.Add(item: item);
        }

        return events.ToImmutable();
    }

    /// <summary>
    /// Handles each interruption event once and shows it while it is fresh and its survivor is in the camera view
    /// (D-17, UA-7). An event first seen <see cref="CueMilliseconds"/> or more after its At is handled without a
    /// cue; the first display of an event is appended to <see cref="Shown"/>.
    /// </summary>
    private List<Cue> Interrupts(FoundationCampCopy copy, ImmutableArray<Event> events,
            Dictionary<string, (decimal X, decimal Y)> actors, Scene scene, long elapsed)
    {
        var cues = new Dictionary<string, Cue>(comparer: StringComparer.Ordinal);
        foreach (Event item in events.Where(predicate: item => item.Kind is "InterruptedDanger"
                or "InterruptedNightfall").OrderBy(keySelector: item => item.Id))
        {
            (long Id, string Kind, long At) key = (item.Id, item.Kind, item.At);
            bool fresh = Fresh(elapsed: elapsed, at: item.At);
            if (Handle(key: key) && fresh)
            {
                _ = _eligible.Add(item: key);
            }

            if (!fresh)
            {
                _ = _eligible.Remove(item: key);
                continue;
            }

            if (!_eligible.Contains(item: key) || !actors.TryGetValue(key: item.Subject,
                    value: out (decimal X, decimal Y) actor))
            {
                continue;
            }

            double x = scene.ScreenX(x: actor.X);
            if (x < 0 || x > scene.Width)
            {
                continue;
            }

            if (_started.Add(item: key))
            {
                Log(entry: item.Id.ToString(provider: CultureInfo.InvariantCulture) + ":" + item.Kind + ":"
                        + item.Subject);
            }

            Cue cue = Interrupt(copy: copy, item: item, x: x, y: scene.ScreenY(y: actor.Y));
            cues[cue.Key] = cue;
        }

        return [.. cues.Values];
    }

    private static Cue Interrupt(FoundationCampCopy copy, Event item, double x, double y)
    {
        bool danger = item.Kind is "InterruptedDanger";
        CueKind kind = danger ? CueKind.Danger : CueKind.Nightfall;
        string copyId = danger ? "camp.cue.danger" : "camp.cue.nightfall";
        return new Cue(key: Key(kind: kind, subject: item.Subject), kind: kind, subject: item.Subject,
                copyId: copyId, label: copy.Text(id: copyId),
                glyph: danger ? FoundationHudState.WarningGlyph : WaitingGlyph, fraction: null, fill: null,
                emphasis: danger, frame: Above(x: x, top: y - ActorTopPixels, size: MarkerSize), eventId: item.Id);
    }

    /// <summary>Records an event key once in the bounded FIFO; an evicted key also leaves the eligible set.</summary>
    private bool Handle((long Id, string Kind, long At) key)
    {
        if (!_handled.Add(item: key))
        {
            return false;
        }

        _order.Enqueue(item: key);
        while (_order.Count > HandledLimit)
        {
            (long Id, string Kind, long At) evicted = _order.Dequeue();
            _ = _handled.Remove(item: evicted);
            _ = _eligible.Remove(item: evicted);
            _ = _started.Remove(item: evicted);
        }

        return true;
    }

    private void Log(string entry)
    {
        _shown.Add(item: entry);
        if (_shown.Count > ShownLimit)
        {
            _shown.RemoveRange(index: 0, count: _shown.Count - ShownLimit);
        }
    }

    private static Site ReadSite(JsonElement row)
    {
        long tier = Whole(row: row, name: "Tier");
        long workers = Whole(row: row, name: "Workers");
        long? orderTier = Field(row: row, name: "OrderTier").ValueKind is JsonValueKind.Null ? null
                : Whole(row: row, name: "OrderTier");
        if (tier is < 0 or > 3 || orderTier is < 0 or > 3 || workers is < 0 or > int.MaxValue)
        {
            throw Fail(code: RowCode, detail: "Tier");
        }

        var site = new Site(id: Text(row: row, name: "Id"),
                kind: Name(row: row, name: "Kind", vocabulary: FoundationCampProtocol.SiteKinds) ?? "",
                x: Whole(row: row, name: "X"), tier: (int)tier,
                state: Name(row: row, name: "State", vocabulary: FoundationCampProtocol.SiteStates) ?? "",
                health: Number(row: row, name: "Health"), maximum: Number(row: row, name: "Maximum"),
                order: Name(row: row, name: "Order", vocabulary: FoundationCampProtocol.OrderKinds, optional: true),
                orderTier: (int?)orderTier, workDone: Number(row: row, name: "WorkDone"),
                workTotal: Number(row: row, name: "WorkTotal"), workers: (int)workers,
                waiting: Name(row: row, name: "Waiting", vocabulary: FoundationCampProtocol.WaitingReasons,
                        optional: true));
        _ = Name(row: row, name: "Side", vocabulary: FoundationCampProtocol.Sides);
        return Check(site: site);
    }

    /// <summary>
    /// Applies the range rules a cue relies on (T-07-123): health travels with a positive maximum, an ordered
    /// site has a positive work total that the work done never exceeds, and a repair has a health reading.
    /// </summary>
    private static Site Check(Site site)
    {
        bool health = (site.Health is null) == (site.Maximum is null) && site.Maximum is null or > 0;
        bool work = site.WorkDone is not { } done || site.WorkTotal is not { } total || done <= total;
        bool order = site.Order is null || (site.Order is "Repair" ? site.Health is not null
                : site.WorkTotal is > 0 && site.WorkDone is not null);
        return health && work && order ? site : throw Fail(code: RowCode, detail: site.Id);
    }

    private static ImmutableArray<JsonElement> Rows(JsonElement world, string name)
    {
        if (world.ValueKind is not JsonValueKind.Object
                || !world.TryGetProperty(propertyName: name, value: out JsonElement rows))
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

    private static string? Name(JsonElement row, string name, ImmutableArray<string> vocabulary,
            bool optional = false)
    {
        string? text = optional ? OptionalText(row: row, name: name) : Text(row: row, name: name);
        return text is null || vocabulary.Contains(item: text, equalityComparer: StringComparer.Ordinal) ? text
                : throw Fail(code: RowCode, detail: name);
    }

    private static long Whole(JsonElement row, string name)
    {
        JsonElement value = Field(row: row, name: name);
        return value.ValueKind is JsonValueKind.Number && value.TryGetInt64(value: out long number) ? number
                : throw Fail(code: RowCode, detail: name);
    }

    private static decimal Decimal(JsonElement row, string name)
    {
        JsonElement value = Field(row: row, name: name);
        return value.ValueKind is JsonValueKind.Number && value.TryGetDecimal(value: out decimal number) ? number
                : throw Fail(code: RowCode, detail: name);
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

    private static InvalidDataException Fail(string code, string detail)
    {
        return new InvalidDataException(message: code + " " + detail);
    }

    /// <summary>The kinds of world cue, in the ordinal stacking order.</summary>
    internal enum CueKind
    {
        Work,
        Waiting,
        Danger,
        Nightfall,
    }

    /// <summary>One world cue: its stable key, kind, subject, copy, glyph, fill, emphasis and clamped frame.</summary>
    internal sealed record Cue
    {
        internal Cue(string key, CueKind kind, string subject, string copyId, string label, string? glyph,
                double? fraction, string? fill, bool emphasis, Rect frame, long? eventId)
        {
            Key = key;
            Kind = kind;
            Subject = subject;
            CopyId = copyId;
            Label = label;
            Glyph = glyph;
            Fraction = fraction;
            Fill = fill;
            Emphasis = emphasis;
            Frame = frame;
            EventId = eventId;
        }

        internal string Key { get; init; }
        internal CueKind Kind { get; init; }
        internal string Subject { get; init; }
        internal string CopyId { get; init; }
        internal string Label { get; init; }
        internal string? Glyph { get; init; }
        internal double? Fraction { get; init; }
        internal string? Fill { get; init; }
        internal bool Emphasis { get; init; }
        internal Rect Frame { get; init; }
        internal long? EventId { get; init; }
    }

    /// <summary>One public Sites row with 07-05's fields (enum names as strings).</summary>
    internal sealed record Site
    {
        internal Site(string id, string kind, long x, int tier, string state, double? health, double? maximum,
                string? order, int? orderTier, double? workDone, double? workTotal, int workers, string? waiting)
        {
            Id = id;
            Kind = kind;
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

    /// <summary>One public CampEvents row.</summary>
    private sealed record Event
    {
        internal Event(long id, string kind, long at, string subject)
        {
            Id = id;
            Kind = kind;
            At = at;
            Subject = subject;
        }

        internal long Id { get; }
        internal string Kind { get; }
        internal long At { get; }
        internal string Subject { get; }
    }

    /// <summary>The screen projection of a world: origin, ground, world node offset and view width.</summary>
    private sealed record Scene
    {
        internal Scene(decimal origin, decimal ground, double offset, double width)
        {
            Origin = origin;
            Ground = ground;
            Offset = offset;
            Width = width;
        }

        internal decimal Origin { get; }
        internal decimal Ground { get; }
        internal double Offset { get; }
        internal double Width { get; }

        internal double ScreenX(decimal x)
        {
            return Offset + ((double)(x - Origin) * FoundationSpectator.PixelsPerUnit / 1000);
        }

        internal double ScreenY(decimal y)
        {
            return GroundScreenY - ((double)(y - Ground) * FoundationSpectator.PixelsPerUnit / 1000);
        }
    }

    /// <summary>
    /// The produced-art catalog: every packaged part, sprite and component with its atlas rect, the structure tier
    /// states and frames, the DT-10 anchors and DT-11 posts, the authored map nodes, the wildlife and guard clips and
    /// the work poses. It chooses what each public row draws; its only memory is presentation-only (falling
    /// clearings, moving animals, seen arrows).
    /// </summary>
    internal sealed class Art
    {
        internal const string Defenses = "defenses";
        internal const string MainBuildings = "main-buildings";
        internal const string Environment = "world";
        internal const string Guards = "guards";
        internal const string Work = "work-special";
        internal const string Common = "common";

        /// <summary>Gets the work-special actions a survivor can pose with (AN-11 to AN-13).</summary>
        internal static ImmutableArray<string> WorkActions { get; } = ["Build", "Repair", "Chop", "Gather", "Carry"];

        /// <summary>Gets the clearingStates entries a clearing row can show.</summary>
        internal static ImmutableArray<string> ClearingStates { get; } =
                ["intact", "marked-paid", "chopping", "cleared-stump", "falling-left", "falling-right"];

        /// <summary>Gets the release clip's length in seconds (guards.json timing.stop).</summary>
        internal double GuardSeconds { get; private set; }

        /// <summary>
        /// Parses the packaged art documents strictly. A duplicate key, a rect outside its declared atlas or a
        /// missing state, part, sprite, clip or component throws CAMP_CUE_ART. Every document but defenses.json is
        /// optional, so a caller may parse only what it draws.
        /// </summary>
        internal static Art Parse(ReadOnlySpan<byte> defenses, ReadOnlySpan<byte> mainBuildings = default,
                ReadOnlySpan<byte> world = default, ReadOnlySpan<byte> map = default,
                ReadOnlySpan<byte> corpses = default, ReadOnlySpan<byte> common = default,
                ReadOnlySpan<byte> guards = default, ReadOnlySpan<byte> portals = default,
                ReadOnlySpan<byte> assemblies = default, ReadOnlySpan<byte> work = default,
                ReadOnlySpan<byte> structures = default, ReadOnlySpan<byte> towers = default,
                ReadOnlySpan<byte> inventory = default)
        {
            var art = new Art();
            Load(bytes: defenses, read: art.ReadDefenses);
            Load(bytes: mainBuildings, read: art.ReadMain);
            Load(bytes: world, read: art.ReadEnvironment);
            Load(bytes: map, read: art.ReadMap);
            Load(bytes: corpses, read: art.ReadCorpses);
            Load(bytes: guards, read: art.ReadGuards);
            Load(bytes: work, read: art.ReadWork);
            Load(bytes: structures, read: art.ReadStructures);
            Load(bytes: towers, read: art.ReadTowers);
            Load(bytes: inventory, read: art.ReadInventory);
            Load(bytes: assemblies, read: art.ReadAssemblies);
            Load(bytes: portals, read: art.ReadPortalClips);
            Load(bytes: common, read: art.ReadCommon);
            art.Validate();
            return art;
        }

        /// <summary>
        /// Chooses the part a Sites row draws (B-11): a site marker while Unbuilt, the target tier's frame or its
        /// damaged frame below newFrameMaxHealthFraction, the tier part by health fraction with the scaffold during an
        /// Upgrade or Repair, the ruin or defeated part of the reported tier, and the marker for a Destroyed Tier 0.
        /// </summary>
        internal Part? Structure(Site site)
        {
            double health = site.Health is { } now && site.Maximum is > 0 ? now / site.Maximum.Value : 1;
            bool scaffold = site.State is "Completed" && site.Order is "Upgrade" or "Repair";
            string frame = health < _frameDamagedBelow ? "frame-damaged" : "frame";
            int target = Math.Max(val1: site.OrderTier ?? site.Tier, val2: 1);
            if (site.Kind is "Main")
            {
                return site.State switch
                {
                    "Frame" => Tiered(kind: "main", tier: target, state: frame, scaffold: false),
                    "Completed" => Tiered(kind: "main", tier: Math.Max(val1: site.Tier, val2: 1),
                            state: Damage(health: health), scaffold: scaffold),
                    "Destroyed" when site.Tier >= 1 => Tiered(kind: "main", tier: site.Tier, state: "destroyed",
                            scaffold: false),
                    _ => null,
                };
            }

            if (site.Kind is not ("Wall" or "Tower"))
            {
                return null;
            }

            string kind = site.Kind.ToLowerInvariant();
            return site.State switch
            {
                "Unbuilt" => Marker(kind: kind),
                "Frame" => Tiered(kind: kind, tier: target, state: frame, scaffold: false),
                "Completed" => Tiered(kind: kind, tier: Math.Max(val1: site.Tier, val2: 1),
                        state: Damage(health: health), scaffold: scaffold),
                _ => site.Tier >= 1 ? Tiered(kind: kind, tier: site.Tier, state: "destroyed", scaffold: false)
                        : Marker(kind: kind),
            };
        }

        /// <summary>
        /// Gets the row's drawn art height in screen pixels (part height × AuthoredArtScale); a clearing measures its
        /// tallest authored tree node, or its stump once cleared.
        /// </summary>
        internal int TopPixels(Site site)
        {
            if (site.Kind is "Clearing")
            {
                int stump = _rects.TryGetValue(key: (Environment, "stump"), value: out Rect rect) ? rect.Height : 0;
                int trees = _clearings.TryGetValue(key: site.Id, value: out ClearingRow? clearing) ? clearing.Top : 0;
                int height = site.State is "Completed" ? stump : trees;
                return height * FoundationSpectator.AuthoredArtScale;
            }

            return Structure(site: site) is { } part ? _rects[(part.Pack, part.Key)].Height
                    * FoundationSpectator.AuthoredArtScale : 0;
        }

        /// <summary>Gets a pack's atlas rect for a key, or null.</summary>
        internal Rect? Region(string pack, string key)
        {
            return _rects.TryGetValue(key: (pack, key), value: out Rect rect) ? rect : null;
        }

        /// <summary>Gets a pack's atlas resource path (a res:// path), or null when the pack was not parsed.</summary>
        internal string? Atlas(string pack)
        {
            return _atlases.GetValueOrDefault(key: pack);
        }

        /// <summary>Gets an authored map node: its environment part, map-pixel position, z and rotation.</summary>
        internal Node? MapNode(string id)
        {
            return _nodes.GetValueOrDefault(key: id);
        }

        /// <summary>Gets a clearing's work extent in subunits (map.json extent, default 6 u).</summary>
        internal long ClearingExtent(string? id)
        {
            return id is not null && _clearings.TryGetValue(key: id, value: out ClearingRow? clearing)
                    ? clearing.Extent : 6000;
        }

        /// <summary>
        /// Gets the host's work reach of a structure in subunits (RunCampSites.ReachSubunits): the inventory.json
        /// mainBuildingUnits stash range for the main building, a wall's or tower's map.json interactionRadius, and
        /// 3 u for a structure the parsed documents do not author.
        /// </summary>
        internal long StructureReach(string? id, bool main)
        {
            if (main)
            {
                return _mainReach;
            }

            return id is not null && _structureReach.TryGetValue(key: id, value: out long reach) ? reach
                    : ReachSubunits;
        }

        /// <summary>Gets a plant's interaction radius in subunits (map.json, default 3 u).</summary>
        internal long PlantReach(string? id)
        {
            return id is not null && _plants.TryGetValue(key: id, value: out (int Layers, int Capacity, long Reach)
                    plant) ? plant.Reach : ReachSubunits;
        }

        /// <summary>
        /// Gets the visible native nodes of a Plants row: its base and stock layer n while n is below
        /// ceil(layers × Stock / capacity). A plant the map does not author draws nothing.
        /// </summary>
        internal ImmutableArray<string> Plant(JsonElement row)
        {
            string id = Text(row: row, name: "Id");
            long stock = Whole(row: row, name: "Stock");
            if (stock < 0)
            {
                throw Fail(code: RowCode, detail: "Stock");
            }

            if (!_plants.TryGetValue(key: id, value: out (int Layers, int Capacity, long Reach) plant))
            {
                return [];
            }

            int visible = (int)Math.Ceiling(a: plant.Layers * Math.Min(val1: stock, val2: plant.Capacity)
                    / (double)plant.Capacity);
            return [id + ".base", .. Enumerable.Range(start: 0, count: visible).Select(selector: index =>
                    id + ".stock." + index.ToString(provider: CultureInfo.InvariantCulture))];
        }

        /// <summary>
        /// Gets a clearing row's state (intact, marked-paid while ordered without workers, chopping with workers,
        /// cleared-stump once Completed) and its authored trees.
        /// </summary>
        internal ClearingArt Clearing(Site site)
        {
            string state = site.State is "Completed" ? "cleared-stump" : site.Order is null ? "intact"
                    : site.Workers > 0 ? "chopping" : "marked-paid";
            ImmutableArray<Tree> trees = _clearings.TryGetValue(key: site.Id, value: out ClearingRow? clearing)
                    ? clearing.Trees : [];
            (bool stump, bool mark, double rotation, double seconds) = _states.TryGetValue(key: state,
                    value: out (bool, bool, double, double) row) ? row : (false, false, 0d, 0d);
            return new ClearingArt(state: state, trees: trees, stump: stump, mark: mark, rotation: rotation,
                    seconds: seconds);
        }

        /// <summary>Gets a tree's falling rotation and seconds (falling-left for trees left of the centre).</summary>
        internal (double Rotation, double Seconds) Fall(Tree tree)
        {
            (bool _, bool _, double rotation, double seconds) = _states[tree.Offset < 0 ? "falling-left"
                    : "falling-right"];
            return (rotation, seconds);
        }

        /// <summary>
        /// Remembers each clearing's last observed state in this instance only: true exactly when an ordered,
        /// uncleared clearing is now seen Completed. A first observation is never falling.
        /// </summary>
        internal bool Falling(Site site)
        {
            bool ordered = _ordered.TryGetValue(key: site.Id, value: out bool before) && before;
            _ordered[site.Id] = site.State is not "Completed" && site.Order is not null;
            return ordered && site.State is "Completed";
        }

        /// <summary>
        /// Gets a Portals row's art: an Active portal shows its authored back and front nodes, an inactive one the
        /// final frame of its destroying clip.
        /// </summary>
        internal PortalArt Portal(JsonElement row)
        {
            string id = Text(row: row, name: "Id");
            if (Field(row: row, name: "Active").ValueKind is JsonValueKind.True)
            {
                return new PortalArt(nodes: [.. new[] { id + ".0", id + ".1" }.Where(predicate: node =>
                        _nodes.ContainsKey(key: node))], ruin: null);
            }

            if (Field(row: row, name: "Active").ValueKind is not JsonValueKind.False)
            {
                throw Fail(code: RowCode, detail: "Active");
            }

            return new PortalArt(nodes: [], ruin: _portalRuin is { } ruin ? CommonSprite(id: ruin, flip: false,
                    clip: null) : null);
        }

        /// <summary>
        /// Gets a Wildlife row's sprite: the living rabbit or deer sprite, or the bunny_walk or deer_run frame for the
        /// elapsed time while the animal's X changed within the last half second; Facing -1 flips it.
        /// </summary>
        internal Sprite Animal(JsonElement row, long elapsed)
        {
            string id = Text(row: row, name: "Id");
            string species = Text(row: row, name: "Species");
            decimal x = Decimal(row: row, name: "X");
            long facing = Whole(row: row, name: "Facing");
            if (!_living.TryGetValue(key: species, value: out string? living) || facing is not (-1 or 1))
            {
                throw Fail(code: RowCode, detail: species);
            }

            if (!_animals.TryGetValue(key: id, value: out (decimal X, long? Moved) last) || last.X != x)
            {
                last = (x, _animals.ContainsKey(key: id) ? elapsed : null);
                _animals[id] = last;
                Bound(memory: _animals);
            }

            bool moving = last.Moved is { } moved && elapsed - moved is >= 0 and < 500;
            if (!moving || !_clips.TryGetValue(key: species, value: out Clip? clip))
            {
                return CommonSprite(id: living, flip: facing < 0, clip: null);
            }

            double at = elapsed / 1000.0 % clip.Seconds;
            string frame = clip.Frames.Last(predicate: item => item.Time <= at).Sprite;
            return CommonSprite(id: frame, flip: facing < 0, clip: clip.Name);
        }

        /// <summary>
        /// Gets the carcass sprite of a Loot pile ID <c>carcass.{zone}.d{day}.{species}.{n}</c> (07-12): the species
        /// endpoint. Another ID gives null; an unknown species throws CAMP_CUE_ROW.
        /// </summary>
        internal Sprite? Carcass(string lootId)
        {
            const string Prefix = "carcass.";
            if (!lootId.StartsWith(value: Prefix, comparisonType: StringComparison.Ordinal))
            {
                return null;
            }

            string[] parts = lootId[Prefix.Length..].Split(separator: '.');
            int day = Array.FindIndex(array: parts, match: part => part.Length > 1 && part[0] == 'd'
                    && part[1..].All(predicate: char.IsAsciiDigit));
            string species = day >= 0 && day + 1 < parts.Length ? parts[day + 1] : "";
            return _endpoints.TryGetValue(key: species, value: out string? endpoint)
                    ? CommonSprite(id: endpoint, flip: false, clip: null) : throw Fail(code: RowCode, detail: lootId);
        }

        /// <summary>
        /// Gets a Guards row's post (C-06): a tower slot stands at the tower art origin plus its DT-11 socket × 2,
        /// a main attachment at the main X minus or plus 11 000 subunits at its authored height.
        /// </summary>
        internal GuardPost Post(JsonElement guard, ImmutableArray<Site> sites)
        {
            string slot = Text(row: guard, name: "Id");
            string structure = Text(row: guard, name: "StructureId");
            Site site = sites.FirstOrDefault(predicate: row => StringComparer.Ordinal.Equals(x: row.Id,
                    y: structure)) ?? throw Fail(code: RowCode, detail: slot);
            if (site.Kind is "Main")
            {
                bool left = slot.EndsWith(value: "guard-left", comparisonType: StringComparison.Ordinal);
                (int X, int Y) post = _attachments.GetValueOrDefault(key: left ? "guard-left" : "guard-right");
                int height = (MainHeight - post.Y) * FoundationSpectator.AuthoredArtScale;
                return new GuardPost(slot: slot, x: site.X + (left ? -11_000 : 11_000), height: height,
                        facing: left ? -1 : 1);
            }

            string socket = slot.StartsWith(value: structure + ".", comparisonType: StringComparison.Ordinal)
                    ? slot[(structure.Length + 1)..] : throw Fail(code: RowCode, detail: slot);
            string tier = site.Kind.ToLowerInvariant() + "-" + Math.Max(val1: site.Tier, val2: 1).ToString(
                    provider: CultureInfo.InvariantCulture);
            if (!_sockets.TryGetValue(key: (tier, socket), value: out (int X, int Y, int Facing) at)
                    || !_anchors.TryGetValue(key: tier, value: out (int X, int Y) anchor))
            {
                throw Fail(code: RowCode, detail: slot);
            }

            return new GuardPost(slot: slot, x: site.X + ((at.X - anchor.X) * SubunitsPerArtPixel),
                    height: (anchor.Y - at.Y) * FoundationSpectator.AuthoredArtScale, facing: at.Facing);
        }

        /// <summary>
        /// Starts a release once per new Arrows ID first seen within 2 000 subunits (horizontal) of the post; known
        /// IDs and farther arrows start none. The seen set is bounded by <see cref="HandledLimit"/>.
        /// </summary>
        internal bool Released(GuardPost post, IEnumerable<(long Id, decimal X)> arrows)
        {
            bool released = false;
            foreach ((long id, decimal x) in arrows)
            {
                if (!_arrows.Add(item: (post.Slot, id)))
                {
                    continue;
                }

                _arrowOrder.Enqueue(item: (post.Slot, id));
                while (_arrowOrder.Count > HandledLimit)
                {
                    _ = _arrows.Remove(item: _arrowOrder.Dequeue());
                }

                released |= Math.Abs(value: x - post.X) <= ReleaseSubunits;
            }

            return released;
        }

        /// <summary>Gets the guard frame at a release age: body, arms and its anchor (guards.json frames).</summary>
        internal GuardFrame Guard(double seconds)
        {
            return _guardFrames.Last(predicate: frame => frame.Time <= Math.Max(val1: 0, val2: seconds));
        }

        /// <summary>
        /// Gets the work-special sample of an action at an age: the pose, the tool angle and the tool component
        /// (hammer, or the axe frame of the sample), or null for an unknown action.
        /// </summary>
        internal (string Pose, double Angle, string? Tool)? WorkPose(string action, double seconds)
        {
            if (!_work.TryGetValue(key: action, value: out WorkClip? clip))
            {
                return null;
            }

            double at = seconds % clip.Seconds;
            double start = 0;
            for (int index = 0; index < clip.Samples.Length; index++)
            {
                (string pose, double duration, double angle) = clip.Samples[index];
                if (at < start + duration || index == clip.Samples.Length - 1)
                {
                    string? tool = clip.Tool is "axe" ? "axe." + (index % 4).ToString(
                            provider: CultureInfo.InvariantCulture) : clip.Tool;
                    return (pose, angle, tool);
                }

                start += duration;
            }

            return null;
        }

        /// <summary>Gets a work-special component's pivot in art pixels.</summary>
        internal (int X, int Y) Pivot(string component)
        {
            return _pivots.GetValueOrDefault(key: component);
        }

        private const decimal SubunitsPerArtPixel = 1000m * FoundationSpectator.AuthoredArtScale
                / FoundationSpectator.PixelsPerUnit;

        private const int MainHeight = 88;

        private readonly Dictionary<(string Pack, string Key), Rect> _rects = [];
        private readonly Dictionary<string, string> _atlases = new(comparer: StringComparer.Ordinal);
        private readonly Dictionary<(string Kind, int Tier), Dictionary<string, string>> _tiers = [];
        private readonly Dictionary<string, (string Frame, string Damaged)> _frames =
                new(comparer: StringComparer.Ordinal);
        private readonly Dictionary<string, (int X, int Y)> _anchors = new(comparer: StringComparer.Ordinal);
        private readonly Dictionary<(string Structure, string Socket), (int X, int Y, int Facing)> _sockets = [];
        private readonly Dictionary<string, (int X, int Y)> _attachments = new(comparer: StringComparer.Ordinal);
        private readonly Dictionary<string, Node> _nodes = new(comparer: StringComparer.Ordinal);
        private readonly Dictionary<string, (int Layers, int Capacity, long Reach)> _plants =
                new(comparer: StringComparer.Ordinal);
        private readonly Dictionary<string, ClearingRow> _clearings = new(comparer: StringComparer.Ordinal);
        private readonly Dictionary<string, long> _structureReach = new(comparer: StringComparer.Ordinal);
        private readonly Dictionary<string, (bool Stump, bool Mark, double Rotation, double Seconds)> _states =
                new(comparer: StringComparer.Ordinal);
        private readonly Dictionary<string, string> _living = new(comparer: StringComparer.Ordinal);
        private readonly Dictionary<string, string> _endpoints = new(comparer: StringComparer.Ordinal);
        private readonly Dictionary<string, Clip> _clips = new(comparer: StringComparer.Ordinal);
        private readonly Dictionary<string, (double X, double Y)> _registrations =
                new(comparer: StringComparer.Ordinal);
        private readonly Dictionary<string, WorkClip> _work = new(comparer: StringComparer.Ordinal);
        private readonly Dictionary<string, (int X, int Y)> _pivots = new(comparer: StringComparer.Ordinal);
        private readonly Dictionary<string, bool> _ordered = new(comparer: StringComparer.Ordinal);
        private readonly Dictionary<string, (decimal X, long? Moved)> _animals = new(comparer: StringComparer.Ordinal);
        private readonly HashSet<(string Slot, long Id)> _arrows = [];
        private readonly Queue<(string Slot, long Id)> _arrowOrder = new();
        private ImmutableArray<GuardFrame> _guardFrames = [];
        private string? _portalRuinClip;
        private string? _portalRuin;
        private double _intactAbove;
        private double _lightAbove;
        private double _frameDamagedBelow;
        private long _mainReach = ReachSubunits;

        private Art()
        {
        }

        private static JsonElement ArtField(JsonElement parent, string name)
        {
            return parent.ValueKind is JsonValueKind.Object && parent.TryGetProperty(propertyName: name,
                    value: out JsonElement value) ? value : throw Fail(code: ArtCode, detail: name);
        }

        private static string ArtText(JsonElement parent, string name)
        {
            JsonElement value = ArtField(parent: parent, name: name);
            return value.ValueKind is JsonValueKind.String && value.GetString() is { Length: > 0 } text ? text
                    : throw Fail(code: ArtCode, detail: name);
        }

        private static double ArtNumber(JsonElement parent, string name)
        {
            JsonElement value = ArtField(parent: parent, name: name);
            return value.ValueKind is JsonValueKind.Number && value.TryGetDouble(value: out double number)
                    && double.IsFinite(d: number) ? number : throw Fail(code: ArtCode, detail: name);
        }

        private static int ArtInteger(JsonElement value, string detail)
        {
            return value.ValueKind is JsonValueKind.Number && value.TryGetInt32(value: out int number) ? number
                    : throw Fail(code: ArtCode, detail: detail);
        }

        private static (int X, int Y) ArtPair(JsonElement value, string detail)
        {
            return value.ValueKind is JsonValueKind.Array && value.GetArrayLength() == 2
                    ? (ArtInteger(value: value[0], detail: detail), ArtInteger(value: value[1], detail: detail))
                    : throw Fail(code: ArtCode, detail: detail);
        }

        private static string AtlasPath(string path)
        {
            const string Source = "src/godot-game/";
            string local = path.StartsWith(value: "res://", comparisonType: StringComparison.Ordinal) ? path[6..]
                    : path.StartsWith(value: Source, comparisonType: StringComparison.Ordinal)
                            ? path[Source.Length..] : path;
            return local.StartsWith(value: "assets/", comparisonType: StringComparison.Ordinal)
                    && local.EndsWith(value: ".png", comparisonType: StringComparison.Ordinal)
                    && !local.Contains(value: "..", comparisonType: StringComparison.Ordinal)
                    ? "res://" + local : throw Fail(code: ArtCode, detail: path);
        }

        private static void Load(ReadOnlySpan<byte> bytes, Reader read)
        {
            if (bytes.IsEmpty)
            {
                return;
            }

            if (bytes.Length > 2_097_152)
            {
                throw Fail(code: ArtCode, detail: "size");
            }

            try
            {
                using var document = JsonDocument.Parse(utf8Json: bytes.ToArray(), options: new JsonDocumentOptions
                {
                    AllowDuplicateProperties = false,
                    MaxDepth = 64,
                });
                read(root: document.RootElement);
            }
            catch (Exception error) when (error is JsonException or InvalidOperationException or KeyNotFoundException
                    or FormatException or IndexOutOfRangeException)
            {
                throw new InvalidDataException(message: ArtCode + " " + error.Message, innerException: error);
            }
        }

        /// <summary>Records every keyed rect of a pack inside the pack's declared atlas.</summary>
        private void ReadRects(string pack, JsonElement root, string rows, string identity)
        {
            JsonElement atlas = ArtField(parent: root, name: "atlas");
            (int width, int height) = atlas.TryGetProperty(propertyName: "size", value: out JsonElement size)
                    ? ArtPair(value: size, detail: pack) : (ArtInteger(value: ArtField(parent: atlas, name: "width"),
                            detail: pack), ArtInteger(value: ArtField(parent: atlas, name: "height"), detail: pack));
            _atlases[pack] = AtlasPath(path: ArtText(parent: atlas, name: "path"));
            foreach (JsonElement part in ArtField(parent: root, name: rows).EnumerateArray())
            {
                if (!part.TryGetProperty(propertyName: "atlasRect", value: out JsonElement value))
                {
                    continue;
                }

                string key = ArtText(parent: part, name: identity);
                if (value.ValueKind is not JsonValueKind.Array || value.GetArrayLength() != 4)
                {
                    throw Fail(code: ArtCode, detail: key);
                }

                var rect = new Rect(x: ArtInteger(value: value[0], detail: key), y: ArtInteger(value: value[1],
                        detail: key), width: ArtInteger(value: value[2], detail: key), height: ArtInteger(
                                value: value[3], detail: key));
                if (rect.X < 0 || rect.Y < 0 || rect.Width <= 0 || rect.Height <= 0 || rect.X > width - rect.Width
                        || rect.Y > height - rect.Height || !_rects.TryAdd(key: (pack, key), value: rect))
                {
                    throw Fail(code: ArtCode, detail: key);
                }
            }
        }

        private void ReadDefenses(JsonElement root)
        {
            ReadRects(pack: Defenses, root: root, rows: "parts", identity: "key");
            foreach (JsonElement tier in ArtField(parent: root, name: "tiers").EnumerateArray())
            {
                JsonElement states = ArtField(parent: tier, name: "states");
                AddTier(kind: ArtText(parent: tier, name: "kind"),
                        tier: ArtInteger(value: ArtField(parent: tier, name: "tier"), detail: "tier"),
                        states: new Dictionary<string, string>(comparer: StringComparer.Ordinal)
                        {
                            ["intact"] = ArtText(parent: states, name: "intact"),
                            ["damage-light"] = ArtText(parent: states, name: "damage-light"),
                            ["damage-heavy"] = ArtText(parent: states, name: "damage-heavy"),
                            ["destroyed"] = ArtText(parent: states, name: "destroyed"),
                            ["frame"] = ArtText(parent: tier, name: "frame"),
                            ["frame-damaged"] = ArtText(parent: tier, name: "damagedFrame"),
                        });
            }

            foreach (JsonElement frame in ArtField(parent: root, name: "frames").EnumerateArray())
            {
                string structure = ArtText(parent: frame, name: "structure");
                _frames[structure] = (ArtText(parent: frame, name: "frame"),
                        ArtText(parent: frame, name: "damagedFrame"));
            }

            JsonElement visibility = ArtField(parent: root, name: "visibility");
            _intactAbove = ArtNumber(parent: visibility, name: "intactAbove");
            _lightAbove = ArtNumber(parent: visibility, name: "lightDamageAbove");
            _frameDamagedBelow = ArtNumber(parent: visibility, name: "newFrameMaxHealthFraction");
        }

        private void ReadMain(JsonElement root)
        {
            ReadRects(pack: MainBuildings, root: root, rows: "parts", identity: "key");
            foreach (JsonElement tier in ArtField(parent: root, name: "tiers").EnumerateArray())
            {
                JsonElement states = ArtField(parent: tier, name: "states");
                int level = ArtInteger(value: ArtField(parent: tier, name: "tier"), detail: "tier");
                string key = "main-" + level.ToString(provider: CultureInfo.InvariantCulture);
                (string frame, string damaged) = _frames.TryGetValue(key: key, value: out (string, string) pair)
                        ? pair : throw Fail(code: ArtCode, detail: key);
                AddTier(kind: "main", tier: level, states: new Dictionary<string, string>(
                        comparer: StringComparer.Ordinal)
                {
                    ["intact"] = ArtText(parent: states, name: "intact"),
                    ["damage-light"] = ArtText(parent: states, name: "damage-light"),
                    ["damage-heavy"] = ArtText(parent: states, name: "damage-heavy"),
                    ["destroyed"] = ArtText(parent: states, name: "defeated"),
                    ["frame"] = frame,
                    ["frame-damaged"] = damaged,
                    ["scaffold"] = ArtText(parent: tier, name: "upgradeOverlay"),
                });
            }
        }

        private void ReadEnvironment(JsonElement root)
        {
            ReadRects(pack: Environment, root: root, rows: "parts", identity: "key");
        }

        private void ReadMap(JsonElement root)
        {
            foreach (JsonElement node in ArtField(parent: ArtField(parent: root, name: "native"), name: "nodes")
                    .EnumerateArray())
            {
                string id = ArtText(parent: node, name: "id");
                (int x, int y) = ArtPair(value: ArtField(parent: node, name: "position"), detail: id);
                if (!_nodes.TryAdd(key: id, value: new Node(part: ArtText(parent: node, name: "part"), x: x, y: y,
                        z: ArtInteger(value: ArtField(parent: node, name: "z"), detail: id),
                        rotation: ArtNumber(parent: node, name: "rotation"))))
                {
                    throw Fail(code: ArtCode, detail: id);
                }
            }

            foreach (JsonElement plant in ArtField(parent: root, name: "plants").EnumerateArray())
            {
                int capacity = ArtInteger(value: ArtField(parent: plant, name: "capacity"), detail: "capacity");
                _plants[ArtText(parent: plant, name: "id")] = (ArtField(parent: plant, name: "stockLayers")
                        .GetArrayLength(), capacity > 0 ? capacity : throw Fail(code: ArtCode, detail: "capacity"),
                        (long)(ArtNumber(parent: plant, name: "interactionRadius") * 1000));
            }

            foreach (JsonElement site in ArtField(parent: root, name: "walls").EnumerateArray()
                    .Concat(second: ArtField(parent: root, name: "towers").EnumerateArray()))
            {
                _structureReach[ArtText(parent: site, name: "id")] = (long)(ArtNumber(parent: site,
                        name: "interactionRadius") * 1000);
            }

            foreach (JsonElement row in ArtField(parent: root, name: "clearings").EnumerateArray())
            {
                AddClearing(row: row);
            }

            foreach (JsonElement state in ArtField(parent: root, name: "clearingStates").EnumerateArray())
            {
                _states[ArtText(parent: state, name: "id")] = (ArtField(parent: state, name: "stump").GetBoolean(),
                        ArtField(parent: state, name: "mark").GetBoolean(), ArtNumber(parent: state, name: "rotation"),
                        ArtNumber(parent: state, name: "duration"));
            }
        }

        /// <summary>Records a clearing's extent, trees (trunk, leaves, offset) and tallest node top.</summary>
        private void AddClearing(JsonElement row)
        {
            string id = ArtText(parent: row, name: "id");
            ImmutableArray<Tree>.Builder trees = ImmutableArray.CreateBuilder<Tree>();
            int index = 0;
            int top = 0;
            foreach (JsonElement tree in ArtField(parent: row, name: "trees").EnumerateArray())
            {
                string suffix = "." + index.ToString(provider: CultureInfo.InvariantCulture);
                string trunk = id + ".trunk" + suffix;
                string leaves = id + ".leaves" + suffix;
                JsonElement offset = ArtField(parent: tree, name: "offset");
                trees.Add(item: new Tree(trunk: trunk, leaves: leaves, offset: offset.ValueKind is JsonValueKind.Array
                        && offset.GetArrayLength() == 2 && offset[0].TryGetDouble(value: out double dx) ? dx
                        : throw Fail(code: ArtCode, detail: trunk)));
                foreach (string node in new[] { trunk, leaves })
                {
                    top = _nodes.TryGetValue(key: node, value: out Node? found) ? Math.Max(val1: top, val2: -found.Y)
                            : throw Fail(code: ArtCode, detail: node);
                }

                index++;
            }

            _clearings[id] = new ClearingRow(extent: (long)(ArtNumber(parent: row, name: "extent") * 1000),
                    trees: trees.ToImmutable(), top: top);
        }

        private void ReadCorpses(JsonElement root)
        {
            foreach (JsonProperty endpoint in ArtField(parent: root, name: "endpoints").EnumerateObject())
            {
                _endpoints[endpoint.Name] = endpoint.Value.GetString() ?? throw Fail(code: ArtCode,
                        detail: endpoint.Name);
            }

            _living["rabbit"] = "common.r.9243";
            _living["deer"] = "common.r.9140";
            foreach (JsonElement clip in ArtField(parent: root, name: "wildlifeClips").EnumerateArray())
            {
                string name = ArtText(parent: clip, name: "name");
                string? species = name switch
                {
                    "bunny_walk" => "rabbit",
                    "deer_run" => "deer",
                    _ => null,
                };
                if (species is not null)
                {
                    _clips[species] = new Clip(name: name, seconds: ArtNumber(parent: clip, name: "stop"),
                            frames: [.. ArtField(parent: clip, name: "layers")[0].GetProperty(propertyName: "keys")
                                    .EnumerateArray().Select(selector: key => (ArtNumber(parent: key, name: "time"),
                                            ArtText(parent: key, name: "sprite")))]);
                }
            }
        }

        private void ReadGuards(JsonElement root)
        {
            ReadRects(pack: Guards, root: root, rows: "parts", identity: "key");
            _guardFrames = [.. ArtField(parent: root, name: "frames").EnumerateArray().Select(selector: frame =>
                    new GuardFrame(time: ArtNumber(parent: frame, name: "time"),
                            body: ArtText(parent: frame, name: "body"), arms: ArtText(parent: frame, name: "arms"),
                            anchor: ArtPair(value: ArtField(parent: frame, name: "anchor"), detail: "anchor")))];
            GuardSeconds = ArtNumber(parent: ArtField(parent: root, name: "timing"), name: "stop");
            if (_guardFrames.IsEmpty || _guardFrames[0].Time != 0)
            {
                throw Fail(code: ArtCode, detail: "frames");
            }
        }

        private void ReadWork(JsonElement root)
        {
            ReadRects(pack: Work, root: root, rows: "components", identity: "key");
            foreach (JsonElement component in ArtField(parent: root, name: "components").EnumerateArray())
            {
                _pivots[ArtText(parent: component, name: "key")] = ArtPair(value: ArtField(parent: component,
                        name: "pivot"), detail: "pivot");
            }

            foreach (JsonElement action in ArtField(parent: root, name: "actions").EnumerateArray())
            {
                string id = ArtText(parent: action, name: "id");
                JsonElement tool = ArtField(parent: action, name: "tool");
                _work[id] = new WorkClip(seconds: ArtNumber(parent: action, name: "duration"),
                        tool: tool.ValueKind is JsonValueKind.String ? tool.GetString() : null,
                        samples: [.. ArtField(parent: action, name: "samples").EnumerateArray().Select(
                                selector: sample => (ArtText(parent: sample, name: "pose"),
                                        ArtNumber(parent: sample, name: "duration"),
                                        ArtNumber(parent: sample, name: "angle")))]);
            }
        }

        private void ReadStructures(JsonElement root)
        {
            foreach (JsonElement tier in ArtField(parent: root, name: "tiers").EnumerateArray())
            {
                JsonElement collision = ArtField(parent: tier, name: "collision");
                if (!collision.TryGetProperty(propertyName: "rect", value: out JsonElement rect))
                {
                    continue;
                }

                string id = ArtText(parent: tier, name: "structureId");
                int x = ArtInteger(value: rect[0], detail: id);
                int y = ArtInteger(value: rect[1], detail: id);
                _anchors[id] = (x + (ArtInteger(value: rect[2], detail: id) / 2),
                        y + ArtInteger(value: rect[3], detail: id));
            }
        }

        private void ReadTowers(JsonElement root)
        {
            foreach (JsonElement tier in ArtField(parent: ArtField(parent: root, name: "resources"), name: "sockets")
                    .EnumerateArray())
            {
                string id = ArtText(parent: tier, name: "structureId");
                foreach (JsonElement socket in ArtField(parent: tier, name: "sockets").EnumerateArray())
                {
                    (int x, int y) = ArtPair(value: ArtField(parent: socket, name: "position"), detail: id);
                    _sockets[(id, ArtText(parent: socket, name: "id"))] = (x, y,
                            ArtInteger(value: ArtField(parent: socket, name: "facing"), detail: id));
                }
            }

            foreach (JsonElement attachment in ArtField(parent: ArtField(parent: root, name: "mainAttachments"),
                    name: "attachments").EnumerateArray())
            {
                _attachments[ArtText(parent: attachment, name: "id")] = ArtPair(value: ArtField(parent: attachment,
                        name: "position"), detail: "attachment");
            }
        }

        private void ReadAssemblies(JsonElement root)
        {
            _portalRuinClip = ArtText(parent: ArtField(parent: root, name: "clips"), name: "destroying");
        }

        /// <summary>Reads the main building's work reach (inventory.json mainBuildingUnits) in subunits.</summary>
        private void ReadInventory(JsonElement root)
        {
            JsonElement ranges = ArtField(parent: root, name: "ranges");
            _mainReach = (long)(ArtNumber(parent: ranges, name: "mainBuildingUnits") * 1000);
        }

        private void ReadPortalClips(JsonElement root)
        {
            _ = ArtField(parent: root, name: "portalClips").EnumerateArray().Single(predicate: clip =>
                    StringComparer.Ordinal.Equals(x: ArtText(parent: clip, name: "name"),
                            y: "portal_permanent_destroy"));
        }

        /// <summary>
        /// Reads the common resources' rects and registrations, and resolves the destroying portal clip's final
        /// sprite from common.json clips.
        /// </summary>
        private void ReadCommon(JsonElement root)
        {
            ReadRects(pack: Common, root: root, rows: "resources", identity: "id");
            foreach (JsonElement resource in ArtField(parent: root, name: "resources").EnumerateArray())
            {
                if (!resource.TryGetProperty(propertyName: "registration", value: out JsonElement registration)
                        || !registration.TryGetProperty(propertyName: "offsetTopLeftExact",
                                value: out JsonElement offset))
                {
                    continue;
                }

                double logical = ArtNumber(parent: ArtField(parent: registration, name: "logicalRect"),
                        name: "height");
                _registrations[ArtText(parent: resource, name: "id")] = (offset[0].GetDouble(),
                        offset[1].GetDouble() - logical);
            }

            if (_portalRuinClip is { } clip)
            {
                JsonElement row = ArtField(parent: root, name: "clips").EnumerateArray().FirstOrDefault(
                        predicate: item => item.TryGetProperty(propertyName: "id", value: out JsonElement id)
                                && StringComparer.Ordinal.Equals(x: id.GetString(), y: clip));
                _portalRuin = row.ValueKind is JsonValueKind.Object ? ArtText(parent: ArtField(parent: row,
                        name: "layers")[0], name: "endpoint") : throw Fail(code: ArtCode, detail: clip);
            }
        }

        /// <summary>Requires every part, sprite, clip and component a rule can return to resolve.</summary>
        private void Validate()
        {
            foreach (((string kind, int _), Dictionary<string, string> states) in _tiers)
            {
                string pack = kind is "main" ? MainBuildings : Defenses;
                foreach ((string state, string key) in states)
                {
                    Require(pack: state.StartsWith(value: "frame", comparisonType: StringComparison.Ordinal)
                            ? Defenses : pack, key: key);
                }
            }

            Require(pack: Defenses, key: "site-wall");
            Require(pack: Defenses, key: "site-tower");
            ValidateEnvironment();
            ValidateSprites();
            foreach (GuardFrame frame in _guardFrames)
            {
                Require(pack: Guards, key: frame.Body);
                Require(pack: Guards, key: frame.Arms);
            }

            foreach (string action in _work.Count > 0 ? WorkActions : [])
            {
                WorkClip clip = _work.GetValueOrDefault(key: action) ?? throw Fail(code: ArtCode, detail: action);
                foreach (int index in Enumerable.Range(start: 0, count: clip.Samples.Length))
                {
                    if (WorkPose(action: action, seconds: clip.Samples.Take(count: index).Sum(selector: sample =>
                            sample.Duration)) is { Tool: { } tool })
                    {
                        Require(pack: Work, key: tool);
                    }
                }
            }
        }

        private void ValidateEnvironment()
        {
            if (_nodes.Count == 0)
            {
                return;
            }

            foreach (Node node in _nodes.Values)
            {
                Require(pack: Environment, key: node.Part);
            }

            Require(pack: Environment, key: "stump");
            Require(pack: Environment, key: "tree-mark");
            foreach (string state in ClearingStates)
            {
                if (!_states.ContainsKey(key: state))
                {
                    throw Fail(code: ArtCode, detail: state);
                }
            }

            foreach ((string id, (int layers, int _, long _)) in _plants)
            {
                Require(node: id + ".base");
                foreach (int index in Enumerable.Range(start: 0, count: layers))
                {
                    Require(node: id + ".stock." + index.ToString(provider: CultureInfo.InvariantCulture));
                }
            }
        }

        private void ValidateSprites()
        {
            if (!_atlases.ContainsKey(key: Common))
            {
                return;
            }

            IEnumerable<string> sprites = _living.Values.Concat(second: _endpoints.Values).Concat(
                    second: _clips.Values.SelectMany(selector: clip => clip.Frames.Select(selector: frame =>
                            frame.Sprite)));
            foreach (string sprite in _portalRuin is { } ruin ? sprites.Append(element: ruin) : sprites)
            {
                Require(pack: Common, key: sprite);
                if (!_registrations.ContainsKey(key: sprite))
                {
                    throw Fail(code: ArtCode, detail: sprite);
                }
            }
        }

        private void Require(string pack, string key)
        {
            if (!_rects.ContainsKey(key: (pack, key)))
            {
                throw Fail(code: ArtCode, detail: key);
            }
        }

        private void Require(string node)
        {
            if (!_nodes.ContainsKey(key: node))
            {
                throw Fail(code: ArtCode, detail: node);
            }
        }

        private void AddTier(string kind, int tier, Dictionary<string, string> states)
        {
            if (tier is < 1 or > 3 || !_tiers.TryAdd(key: (kind, tier), value: states))
            {
                throw Fail(code: ArtCode, detail: kind + "-" + tier.ToString(provider: CultureInfo.InvariantCulture));
            }
        }

        private string Damage(double health)
        {
            return health > _intactAbove ? "intact" : health > _lightAbove ? "damage-light" : "damage-heavy";
        }

        private Part Marker(string kind)
        {
            string key = "site-" + kind;
            Rect rect = _rects[(Defenses, key)];
            return new Part(pack: Defenses, key: key, anchorX: rect.Width / 2, anchorY: rect.Height, scaffold: false);
        }

        /// <summary>
        /// Gets a tier's state part: walls and towers anchor on their DT-10 collision rect bottom-centre, the main
        /// building and site markers on their bottom-centre.
        /// </summary>
        private Part? Tiered(string kind, int tier, string state, bool scaffold)
        {
            if (!_tiers.TryGetValue(key: (kind, tier), value: out Dictionary<string, string>? states)
                    || !states.TryGetValue(key: state, value: out string? key))
            {
                return null;
            }

            string pack = kind is "main" && !state.StartsWith(value: "frame", comparisonType: StringComparison.Ordinal)
                    ? MainBuildings : Defenses;
            Rect rect = _rects[(pack, key)];
            string structure = kind + "-" + tier.ToString(provider: CultureInfo.InvariantCulture);
            (int x, int y) = _anchors.TryGetValue(key: structure, value: out (int X, int Y) anchor) ? anchor
                    : (rect.Width / 2, rect.Height);
            return new Part(pack: pack, key: key, anchorX: x, anchorY: y, scaffold: scaffold);
        }

        private Sprite CommonSprite(string id, bool flip, string? clip)
        {
            (double x, double y) = _registrations.GetValueOrDefault(key: id);
            return new Sprite(id: id, offsetX: x, offsetY: y, flip: flip, clip: clip);
        }

        private static void Bound<T>(Dictionary<string, T> memory)
        {
            if (memory.Count > HandledLimit)
            {
                memory.Clear();
            }
        }

        /// <summary>One chosen produced part: pack, key, art-local ground anchor and the scaffold overlay.</summary>
        internal sealed record Part
        {
            internal Part(string pack, string key, int anchorX, int anchorY, bool scaffold)
            {
                Pack = pack;
                Key = key;
                AnchorX = anchorX;
                AnchorY = anchorY;
                Scaffold = scaffold;
            }

            internal string Pack { get; }
            internal string Key { get; }
            internal int AnchorX { get; }
            internal int AnchorY { get; }
            internal bool Scaffold { get; }
        }

        /// <summary>One common sprite with its registration offset from the ground contact, in art pixels.</summary>
        internal sealed record Sprite
        {
            internal Sprite(string id, double offsetX, double offsetY, bool flip, string? clip)
            {
                Id = id;
                OffsetX = offsetX;
                OffsetY = offsetY;
                Flip = flip;
                Clip = clip;
            }

            internal string Id { get; }
            internal double OffsetX { get; }
            internal double OffsetY { get; }
            internal bool Flip { get; }
            internal string? Clip { get; }
        }

        /// <summary>One authored map node: environment part, map-pixel position, z and rotation.</summary>
        internal sealed record Node
        {
            internal Node(string part, int x, int y, int z, double rotation)
            {
                Part = part;
                X = x;
                Y = y;
                Z = z;
                Rotation = rotation;
            }

            internal string Part { get; }
            internal int X { get; }
            internal int Y { get; }
            internal int Z { get; }
            internal double Rotation { get; }
        }

        /// <summary>One authored clearing tree: its trunk and leaves nodes and its offset from the centre.</summary>
        internal sealed record Tree
        {
            internal Tree(string trunk, string leaves, double offset)
            {
                Trunk = trunk;
                Leaves = leaves;
                Offset = offset;
            }

            internal string Trunk { get; }
            internal string Leaves { get; }
            internal double Offset { get; }
        }

        /// <summary>A clearing row's state, trees, stump and mark flags and its state rotation.</summary>
        internal sealed record ClearingArt
        {
            internal ClearingArt(string state, ImmutableArray<Tree> trees, bool stump, bool mark, double rotation,
                    double seconds)
            {
                State = state;
                Trees = trees;
                Stump = stump;
                Mark = mark;
                Rotation = rotation;
                Seconds = seconds;
            }

            internal string State { get; }
            internal ImmutableArray<Tree> Trees { get; }
            internal bool Stump { get; }
            internal bool Mark { get; }
            internal double Rotation { get; }
            internal double Seconds { get; }
        }

        /// <summary>A portal row's art: its authored nodes while Active, otherwise its ruin sprite.</summary>
        internal sealed record PortalArt
        {
            internal PortalArt(ImmutableArray<string> nodes, Sprite? ruin)
            {
                Nodes = nodes;
                Ruin = ruin;
            }

            internal ImmutableArray<string> Nodes { get; }
            internal Sprite? Ruin { get; }
        }

        /// <summary>A guard post: slot, X in subunits, height above the ground in screen pixels and facing.</summary>
        internal sealed record GuardPost
        {
            internal GuardPost(string slot, decimal x, int height, int facing)
            {
                Slot = slot;
                X = x;
                Height = height;
                Facing = facing;
            }

            internal string Slot { get; }
            internal decimal X { get; }
            internal int Height { get; }
            internal int Facing { get; }
        }

        /// <summary>One guards.json frame: start time, body and arms parts and the frame anchor.</summary>
        internal sealed record GuardFrame
        {
            internal GuardFrame(double time, string body, string arms, (int X, int Y) anchor)
            {
                Time = time;
                Body = body;
                Arms = arms;
                Anchor = anchor;
            }

            internal double Time { get; }
            internal string Body { get; }
            internal string Arms { get; }
            internal (int X, int Y) Anchor { get; }
        }

        /// <summary>A clearing's work extent, trees and tallest node top in map pixels.</summary>
        private sealed record ClearingRow
        {
            internal ClearingRow(long extent, ImmutableArray<Tree> trees, int top)
            {
                Extent = extent;
                Trees = trees;
                Top = top;
            }

            internal long Extent { get; }
            internal ImmutableArray<Tree> Trees { get; }
            internal int Top { get; }
        }

        /// <summary>A wildlife clip: its name, length and sprite keys by time.</summary>
        private sealed record Clip
        {
            internal Clip(string name, double seconds, ImmutableArray<(double Time, string Sprite)> frames)
            {
                Name = name;
                Seconds = seconds;
                Frames = frames;
            }

            internal string Name { get; }
            internal double Seconds { get; }
            internal ImmutableArray<(double Time, string Sprite)> Frames { get; }
        }

        /// <summary>A work-special action: its length, tool and samples.</summary>
        private sealed record WorkClip
        {
            internal WorkClip(double seconds, string? tool,
                    ImmutableArray<(string Pose, double Duration, double Angle)> samples)
            {
                Seconds = seconds;
                Tool = tool;
                Samples = samples;
            }

            internal double Seconds { get; }
            internal string? Tool { get; }
            internal ImmutableArray<(string Pose, double Duration, double Angle)> Samples { get; }
        }

        /// <summary>Reads one parsed art document.</summary>
        private delegate void Reader(JsonElement root);
    }
}
