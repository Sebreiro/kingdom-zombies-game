using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Hud;
using static KingdomZombies.Foundation.Camp.Cues.CampCueReadback;
using static KingdomZombies.Foundation.Camp.Cues.CampCueStyle;
using Rect = KingdomZombies.Foundation.Inventory.InventoryModelRect;

namespace KingdomZombies.Foundation.Camp.Cues;

/// <summary>
/// Owns the engine-free view rules of the camp world presenters (B-12, D-15 to D-18, UA-7): the produced-art choice
/// for every camp row and the world cues, which are work bars, waiting markers and once-per-event interruption cues
/// placed above their anchors inside the clamp box. Nothing here enters the host root, the protocol or the
/// snapshot; the Godot presenters only draw what <see cref="Build"/> and <see cref="CampArtCatalog"/> return.
/// </summary>
internal sealed class FoundationCampCueState
{
    internal const long WorkRangeSubunits = 20_000;
    internal const long CueMilliseconds = 2000;
    internal const int HandledLimit = 4096;
    internal const int ShownLimit = 64;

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
    /// survivor is in the camera view, stacked in ordinal (Kind, Subject) order over each other and over every frame
    /// in <paramref name="names"/>, the names of the players, and clamped into <see cref="CampCueStyle.Box"/>. Each
    /// interruption is handled once per session, keyed by (Id, Kind, At).
    /// </summary>
    internal ImmutableArray<CampCue> Build(FoundationCampCopy copy, JsonElement? world, string? local,
            double worldOffsetX, double viewportWidth, string sessionId, CampArtCatalog art,
            ImmutableArray<Rect> names)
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
        var scene = new Scene(origin: CampCueReadback.Decimal(row: root, name: "OriginX"),
                ground: CampCueReadback.Decimal(row: root, name: "Ground"), offset: worldOffsetX,
                width: viewportWidth);
        ImmutableArray<CampCueSite> sites = Sites(world: root);
        ImmutableArray<Event> events = Events(world: root, elapsed: elapsed);
        Unique(world: root, name: "Wildlife");
        Unique(world: root, name: "Guards");
        Dictionary<string, (decimal X, decimal Y)> actors = Actors(world: root);
        List<CampCue> cues = [];
        if (local is not null && actors.TryGetValue(key: local, value: out (decimal X, decimal Y) me))
        {
            foreach (CampCueSite site in sites)
            {
                if (SiteCue(copy: copy, site: site, localX: me.X, scene: scene, art: art) is { } cue)
                {
                    cues.Add(item: cue);
                }
            }
        }

        cues.AddRange(collection: Interrupts(copy: copy, events: events, actors: actors, scene: scene,
                elapsed: elapsed));
        return Arrange(cues: cues, names: names);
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
    internal static ImmutableArray<CampCueSite> Sites(JsonElement world)
    {
        var seen = new HashSet<string>(comparer: StringComparer.Ordinal);
        ImmutableArray<CampCueSite>.Builder sites = ImmutableArray.CreateBuilder<CampCueSite>();
        foreach (JsonElement row in Rows(world: world, name: "Sites"))
        {
            CampCueSite site = ReadSite(row: row);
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
    /// reach of the target structure (<see cref="CampArtCatalog.StructureReach"/>: 4 u of the main building, a wall's
    /// or tower's DT-09 radius), Chop within the clearing's extent, Gather within its plant's radius, Carry while
    /// hauling or delivering. Forage outside the camp for a forager: it searches the ground there where it stands,
    /// and the rig shows the clip only while it stands; the pack of the work-special actions has no row for it. Out
    /// of reach, other activities and a survivor controlled by a player give null.
    /// </summary>
    internal static string? WorkAction(CampWorkRows rows, string survivorId, CampArtCatalog art)
    {
        if (rows.Person(id: survivorId) is not { } row
                || Field(row: row, name: "ControllerSlot").ValueKind is not JsonValueKind.Null
                || rows.Actor(id: survivorId) is not { } actor)
        {
            return null;
        }

        string activity = Text(row: row, name: "Activity");
        string? target = OptionalText(row: row, name: "TargetId");
        return activity switch
        {
            "Hauling" or "Delivering" => "Carry",
            "Building" when Near(x: actor.X, target: rows.Site(id: target)?.X,
                    reach: StructureReach(rows: rows, id: target, art: art)) => "Build",
            "Repairing" when Near(x: actor.X, target: rows.Site(id: target)?.X,
                    reach: StructureReach(rows: rows, id: target, art: art)) => "Repair",
            "Clearing" when Near(x: actor.X, target: rows.Site(id: target)?.X,
                    reach: art.ClearingExtent(id: target)) => "Chop",
            "Gathering" when Near(x: actor.X, target: PlantX(world: rows.World, id: target),
                    reach: art.PlantReach(id: target)) => "Gather",
            "Foraging" when Outside(world: rows.World, x: actor.X) => "Forage",
            _ => null,
        };
    }

    private readonly HashSet<(long Id, string Kind, long At)> _handled = [];
    private readonly Queue<(long Id, string Kind, long At)> _order = new();
    private readonly HashSet<(long Id, string Kind, long At)> _eligible = [];
    private readonly HashSet<(long Id, string Kind, long At)> _started = [];
    private readonly List<string> _shown = [];
    private string? _session;

    private static CampCue? SiteCue(FoundationCampCopy copy, CampCueSite site, decimal localX, Scene scene,
            CampArtCatalog art)
    {
        if (site.Order is null || Math.Abs(value: localX - site.X) > WorkRangeSubunits)
        {
            return null;
        }

        double x = scene.ScreenX(x: site.X);
        int top = WorldCamera.GroundScreenPixels - (int)Math.Round(value: art.TopPixels(site: site) * WorldCamera.Zoom,
                mode: MidpointRounding.AwayFromZero);
        if (site.Workers == 0)
        {
            return new CampCue(key: Key(kind: CampCueKind.Waiting, subject: site.Id), kind: CampCueKind.Waiting,
                    subject: site.Id, copyId: "camp.cue.waiting", label: copy.Text(id: "camp.cue.waiting"),
                    glyph: WaitingGlyph, fraction: null, fill: null, emphasis: false,
                    frame: Above(x: x, top: top, size: MarkerSize), eventId: null);
        }

        (string copyId, string fill, double fraction) = Progress(site: site);
        return new CampCue(key: Key(kind: CampCueKind.Work, subject: site.Id), kind: CampCueKind.Work, subject: site.Id,
                copyId: copyId, label: copy.Text(id: copyId), glyph: null, fraction: fraction, fill: fill,
                emphasis: false, frame: Above(x: x, top: top, size: BarSize), eventId: null);
    }

    /// <summary>Gets the label row, fill and fraction of a work bar (UA-13): repairs fill with health.</summary>
    private static (string CopyId, string Fill, double Fraction) Progress(CampCueSite site)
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

    private static string Key(CampCueKind kind, string subject)
    {
        return kind.ToString() + ":" + subject;
    }

    /// <summary>
    /// Centres a frame on the anchor X with its bottom <see cref="CampCueStyle.GapPixels"/> above the anchor top.
    /// </summary>
    private static Rect Above(double x, double top, (int Width, int Height) size)
    {
        return new Rect(x: (int)Math.Round(value: x - (size.Width / 2.0), mode: MidpointRounding.AwayFromZero),
                y: (int)Math.Round(value: top, mode: MidpointRounding.AwayFromZero) - GapPixels - size.Height,
                width: size.Width, height: size.Height);
    }

    /// <summary>
    /// Moves every cue sideways into <see cref="CampCueStyle.Box"/>, because cues that stand apart can meet at its
    /// edge. Then it stacks overlapping cues upward by their height plus <see cref="CampCueStyle.StackGapPixels"/> in
    /// ordinal (Kind, Subject) order, also over the names of the players, and clamps their height into the box. The
    /// frame of a new barracks, sawmill or workshop is lower than the name of a player in front of it, so its sign
    /// would hide that name. Of people who are interrupted close together, only the first one gets a label: a crowd
    /// that flees would else build a tower of equal signs up to the top of the box.
    /// </summary>
    private static ImmutableArray<CampCue> Arrange(List<CampCue> cues, ImmutableArray<Rect> names)
    {
        List<CampCue> placed = [];
        List<Rect> taken = [.. names];
        List<(CampCue Cue, Rect Frame)> labels = [];
        IEnumerable<CampCue> inside = cues.Select(selector: cue => cue with
        {
            Frame = cue.Frame with { X = Clamp(frame: cue.Frame).X },
        });
        foreach (CampCue cue in inside.OrderBy(keySelector: item => item.Kind).ThenBy(
                keySelector: item => item.Subject, comparer: StringComparer.Ordinal))
        {
            int near = labels.FindIndex(match: label => Together(one: label.Cue, other: cue));
            if (near >= 0)
            {
                placed.Add(item: cue with { Frame = labels[near].Frame, Shared = true });
                continue;
            }

            Rect frame = cue.Frame;
            bool moved = true;
            while (moved)
            {
                moved = false;
                foreach (Rect other in taken.Where(predicate: other => other.Intersects(other: frame)))
                {
                    frame = frame with { Y = other.Y - StackGapPixels - frame.Height };
                    moved = true;
                }
            }

            placed.Add(item: cue with { Frame = frame });
            taken.Add(item: frame);
            labels.Add(item: (cue, frame));
        }

        return [.. placed.Select(selector: cue => cue with { Frame = Clamp(frame: cue.Frame) })];
    }

    /// <summary>Is true for two interruptions of one kind whose labels would cover each other.</summary>
    private static bool Together(CampCue one, CampCue other)
    {
        return one.Kind is CampCueKind.Danger or CampCueKind.Nightfall && one.Kind == other.Kind
                && one.Frame.Intersects(other: other.Frame);
    }

    private static Rect Clamp(Rect frame)
    {
        return frame with
        {
            X = Math.Clamp(value: frame.X, min: Box.X, max: Box.X + Box.Width - frame.Width),
            Y = Math.Clamp(value: frame.Y, min: Box.Y, max: Box.Y + Box.Height - frame.Height),
        };
    }

    private static bool Near(decimal x, decimal? target, long reach)
    {
        return target is { } at && Math.Abs(value: x - at) <= reach;
    }

    private static long StructureReach(CampWorkRows rows, string? id, CampArtCatalog art)
    {
        return art.StructureReach(id: id, main: rows.Site(id: id)?.Kind is "Main");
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
    private List<CampCue> Interrupts(FoundationCampCopy copy, ImmutableArray<Event> events,
            Dictionary<string, (decimal X, decimal Y)> actors, Scene scene, long elapsed)
    {
        var cues = new Dictionary<string, CampCue>(comparer: StringComparer.Ordinal);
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

            CampCue cue = Interrupt(copy: copy, item: item, x: x, y: scene.ScreenY(y: actor.Y));
            cues[cue.Key] = cue;
        }

        return [.. cues.Values];
    }

    private static CampCue Interrupt(FoundationCampCopy copy, Event item, double x, double y)
    {
        bool danger = item.Kind is "InterruptedDanger";
        CampCueKind kind = danger ? CampCueKind.Danger : CampCueKind.Nightfall;
        string copyId = danger ? "camp.cue.danger" : "camp.cue.nightfall";
        return new CampCue(key: Key(kind: kind, subject: item.Subject), kind: kind, subject: item.Subject,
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
            return Offset + ((double)(x - Origin) * FoundationSpectator.PixelsPerUnit / 1000
                    * WorldCamera.Zoom);
        }

        internal double ScreenY(decimal y)
        {
            return WorldCamera.GroundScreenPixels - ((double)(y - Ground) * FoundationSpectator.PixelsPerUnit / 1000
                    * WorldCamera.Zoom);
        }
    }
}
