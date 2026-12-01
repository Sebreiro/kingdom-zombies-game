using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using Rect = KingdomZombies.Foundation.FoundationInventoryInteraction.Rect;

namespace KingdomZombies.Foundation;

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

    /// <summary>
    /// Builds the visible world cues of one public world: a work bar or waiting marker for each ordered site within
    /// 20 u of the local survivor, stacked in ordinal (Kind, Subject) order and clamped into <see cref="Box"/>.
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

        var scene = new Scene(origin: Decimal(row: root, name: "OriginX"), offset: worldOffsetX);
        List<Cue> cues = [];
        if (LocalX(world: root, local: local) is { } localX)
        {
            foreach (Site site in Sites(world: root))
            {
                if (SiteCue(copy: copy, site: site, localX: localX, scene: scene, art: art) is { } cue)
                {
                    cues.Add(item: cue);
                }
            }
        }

        return Arrange(cues: cues);
    }

    /// <summary>Forgets the session.</summary>
    internal void Reset()
    {
        _session = null;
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

    private static (string CopyId, string Fill, double Fraction) Progress(Site site)
    {
        string copyId = site.Order switch
        {
            "Construction" => "camp.cue.building",
            _ => throw Fail(code: RowCode, detail: site.Id),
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
    private static Rect Above(double x, int top, (int Width, int Height) size)
    {
        return new Rect(x: (int)Math.Round(value: x - (size.Width / 2.0), mode: MidpointRounding.AwayFromZero),
                y: top - GapPixels - size.Height, width: size.Width, height: size.Height);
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

    private static decimal? LocalX(JsonElement world, string? local)
    {
        if (local is null)
        {
            return null;
        }

        foreach (JsonElement row in Rows(world: world, name: "Actors"))
        {
            if (StringComparer.Ordinal.Equals(x: Text(row: row, name: "Id"), y: local))
            {
                return Decimal(row: row, name: "X");
            }
        }

        return null;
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
        JsonElement value = Field(row: row, name: name);
        return value.ValueKind is JsonValueKind.String && value.GetString() is { Length: > 0 } text ? text
                : throw Fail(code: RowCode, detail: name);
    }

    private static string? Name(JsonElement row, string name, ImmutableArray<string> vocabulary,
            bool optional = false)
    {
        JsonElement value = Field(row: row, name: name);
        if (optional && value.ValueKind is JsonValueKind.Null)
        {
            return null;
        }

        string text = Text(row: row, name: name);
        return vocabulary.Contains(item: text, equalityComparer: StringComparer.Ordinal) ? text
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

    /// <summary>The screen projection of one world: its origin and the world node's screen offset.</summary>
    private sealed record Scene
    {
        internal Scene(decimal origin, double offset)
        {
            Origin = origin;
            Offset = offset;
        }

        internal decimal Origin { get; }
        internal double Offset { get; }

        internal double ScreenX(decimal x)
        {
            return Offset + ((double)(x - Origin) * FoundationSpectator.PixelsPerUnit / 1000);
        }
    }

    /// <summary>
    /// The produced-art catalog: every packaged part key with its atlas rect, the tier states, frames and damaged
    /// frames of walls, towers and the main building, and the health visibility thresholds; it chooses the part
    /// each public row draws.
    /// </summary>
    internal sealed class Art
    {
        internal const string Defenses = "defenses";

        /// <summary>Parses the packaged art documents strictly; a duplicate key, a rect outside its atlas or a missing
        /// state throws CAMP_CUE_ART.</summary>
        internal static Art Parse(ReadOnlySpan<byte> defenses)
        {
            var art = new Art();
            using JsonDocument document = Open(bytes: defenses);
            JsonElement root = document.RootElement;
            art.ReadParts(pack: Defenses, root: root);
            foreach (JsonElement tier in ArtField(parent: root, name: "tiers").EnumerateArray())
            {
                string kind = ArtText(parent: tier, name: "kind");
                int level = (int)ArtWhole(parent: tier, name: "tier", minimum: 1, maximum: 3);
                JsonElement states = ArtField(parent: tier, name: "states");
                art.Add(kind: kind, tier: level, states: new Dictionary<string, string>(
                        comparer: StringComparer.Ordinal)
                {
                    ["intact"] = ArtText(parent: states, name: "intact"),
                    ["damage-light"] = ArtText(parent: states, name: "damage-light"),
                    ["damage-heavy"] = ArtText(parent: states, name: "damage-heavy"),
                    ["destroyed"] = ArtText(parent: states, name: "destroyed"),
                    ["frame"] = ArtText(parent: tier, name: "frame"),
                    ["frame-damaged"] = ArtText(parent: tier, name: "damagedFrame"),
                });
            }

            JsonElement visibility = ArtField(parent: root, name: "visibility");
            art._intactAbove = ArtFraction(parent: visibility, name: "intactAbove");
            art._lightAbove = ArtFraction(parent: visibility, name: "lightDamageAbove");
            art._frameDamagedBelow = ArtFraction(parent: visibility, name: "newFrameMaxHealthFraction");
            art.Require(pack: Defenses, key: "site-wall");
            art.Require(pack: Defenses, key: "site-tower");
            return art;
        }

        /// <summary>Chooses the part a Sites row draws, or null when the row draws no structure art.</summary>
        internal Part? Structure(Site site)
        {
            if (site.Kind is not ("Wall" or "Tower"))
            {
                return null;
            }

            string kind = site.Kind.ToLowerInvariant();
            double health = site.Health is { } now && site.Maximum is > 0 ? now / site.Maximum.Value : 1;
            return site.State switch
            {
                "Unbuilt" => Marker(kind: kind),
                "Frame" => Defense(kind: kind, tier: Math.Max(val1: site.OrderTier ?? 1, val2: 1),
                        state: health < _frameDamagedBelow ? "frame-damaged" : "frame", scaffold: false),
                "Completed" => Defense(kind: kind, tier: Math.Max(val1: site.Tier, val2: 1),
                        state: Damage(health: health), scaffold: site.Order is "Upgrade" or "Repair"),
                _ => site.Tier >= 1 ? Defense(kind: kind, tier: site.Tier, state: "destroyed", scaffold: false)
                        : Marker(kind: kind),
            };
        }

        /// <summary>Gets the row part's drawn height in screen pixels (part height × AuthoredArtScale).</summary>
        internal int TopPixels(Site site)
        {
            return Structure(site: site) is { } part ? _rects[(part.Pack, part.Key)].Height
                    * FoundationSpectator.AuthoredArtScale : 0;
        }

        private readonly Dictionary<(string Pack, string Key), Rect> _rects = [];
        private readonly Dictionary<(string Kind, int Tier), Dictionary<string, string>> _tiers = [];
        private double _intactAbove;
        private double _lightAbove;
        private double _frameDamagedBelow;

        private Art()
        {
        }

        private static JsonDocument Open(ReadOnlySpan<byte> bytes)
        {
            if (bytes.Length is 0 or > 2_097_152)
            {
                throw Fail(code: ArtCode, detail: "size");
            }

            try
            {
                return JsonDocument.Parse(utf8Json: bytes.ToArray(), options: new JsonDocumentOptions
                {
                    AllowDuplicateProperties = false,
                });
            }
            catch (JsonException error)
            {
                throw new InvalidDataException(message: ArtCode + " " + error.Message, innerException: error);
            }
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

        private static long ArtWhole(JsonElement parent, string name, long minimum, long maximum)
        {
            JsonElement value = ArtField(parent: parent, name: name);
            return value.ValueKind is JsonValueKind.Number && value.TryGetInt64(value: out long number)
                    && number >= minimum && number <= maximum ? number : throw Fail(code: ArtCode, detail: name);
        }

        private static double ArtFraction(JsonElement parent, string name)
        {
            JsonElement value = ArtField(parent: parent, name: name);
            return value.ValueKind is JsonValueKind.Number && value.TryGetDouble(value: out double number)
                    && number is >= 0 and <= 1 ? number : throw Fail(code: ArtCode, detail: name);
        }

        private static Rect ArtRect(JsonElement value, string key)
        {
            if (value.ValueKind is not JsonValueKind.Array || value.GetArrayLength() != 4
                    || value.EnumerateArray().Any(predicate: item => !item.TryGetInt32(value: out _)))
            {
                throw Fail(code: ArtCode, detail: key);
            }

            return new Rect(x: value[0].GetInt32(), y: value[1].GetInt32(), width: value[2].GetInt32(),
                    height: value[3].GetInt32());
        }

        /// <summary>Records every part of a pack with its atlas rect, inside the pack's declared atlas size.</summary>
        private void ReadParts(string pack, JsonElement root)
        {
            JsonElement size = ArtField(parent: ArtField(parent: root, name: "atlas"), name: "size");
            if (size.ValueKind is not JsonValueKind.Array || size.GetArrayLength() != 2
                    || !size[0].TryGetInt32(value: out int width) || !size[1].TryGetInt32(value: out int height))
            {
                throw Fail(code: ArtCode, detail: pack);
            }

            foreach (JsonElement part in ArtField(parent: root, name: "parts").EnumerateArray())
            {
                string key = ArtText(parent: part, name: "key");
                Rect rect = ArtRect(value: ArtField(parent: part, name: "atlasRect"), key: key);
                if (rect.X < 0 || rect.Y < 0 || rect.Width <= 0 || rect.Height <= 0 || rect.X > width - rect.Width
                        || rect.Y > height - rect.Height || !_rects.TryAdd(key: (pack, key), value: rect))
                {
                    throw Fail(code: ArtCode, detail: key);
                }
            }
        }

        private void Add(string kind, int tier, Dictionary<string, string> states)
        {
            foreach (string key in states.Values)
            {
                Require(pack: Defenses, key: key);
            }

            if (!_tiers.TryAdd(key: (kind, tier), value: states))
            {
                throw Fail(code: ArtCode, detail: kind + "-" + tier.ToString(provider: CultureInfo.InvariantCulture));
            }
        }

        private void Require(string pack, string key)
        {
            if (!_rects.ContainsKey(key: (pack, key)))
            {
                throw Fail(code: ArtCode, detail: key);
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

        private Part Defense(string kind, int tier, string state, bool scaffold)
        {
            string key = _tiers.TryGetValue(key: (kind, tier), value: out Dictionary<string, string>? states)
                    ? states[state] : throw Fail(code: RowCode, detail: kind);
            Rect rect = _rects[(Defenses, key)];
            return new Part(pack: Defenses, key: key, anchorX: rect.Width / 2, anchorY: rect.Height,
                    scaffold: scaffold);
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
    }
}
