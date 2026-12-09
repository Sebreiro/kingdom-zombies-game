using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Hud;
using static KingdomZombies.Foundation.Camp.Cues.CampCueReadback;
using Rect = KingdomZombies.Foundation.Inventory.FoundationInventoryInteraction.Rect;

namespace KingdomZombies.Foundation.Camp.Cues;

/// <summary>
/// The produced-art catalog: every packaged part, sprite and component with its atlas rect, the structure tier
/// states and frames, the DT-10 anchors and DT-11 posts, the authored map nodes, the wildlife and guard clips and
/// the work poses. It chooses what each public row draws; its only memory is presentation-only (falling
/// clearings, moving animals, seen arrows).
/// </summary>
internal sealed class CampArtCatalog
{
    internal const string Defenses = "defenses";
    internal const string MainBuildings = "main-buildings";
    internal const string Environment = "world";
    internal const string Guards = "guards";
    internal const string Work = "work-special";
    internal const string Common = "common";
    internal const long ReachSubunits = 3000;
    internal const long ReleaseSubunits = 2000;
    internal const string ArtCode = "CAMP_CUE_ART";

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
    internal static CampArtCatalog Parse(ReadOnlySpan<byte> defenses, ReadOnlySpan<byte> mainBuildings = default,
            ReadOnlySpan<byte> world = default, ReadOnlySpan<byte> map = default,
            ReadOnlySpan<byte> corpses = default, ReadOnlySpan<byte> common = default,
            ReadOnlySpan<byte> guards = default, ReadOnlySpan<byte> portals = default,
            ReadOnlySpan<byte> assemblies = default, ReadOnlySpan<byte> work = default,
            ReadOnlySpan<byte> structures = default, ReadOnlySpan<byte> towers = default,
            ReadOnlySpan<byte> inventory = default)
    {
        var art = new CampArtCatalog();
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
    internal CampArtPart? Structure(CampCueSite site)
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
    internal int TopPixels(CampCueSite site)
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
    internal CampMapNode? MapNode(string id)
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
    internal CampClearingArt Clearing(CampCueSite site)
    {
        string state = site.State is "Completed" ? "cleared-stump" : site.Order is null ? "intact"
                : site.Workers > 0 ? "chopping" : "marked-paid";
        ImmutableArray<CampArtTree> trees = _clearings.TryGetValue(key: site.Id, value: out ClearingRow? clearing)
                ? clearing.Trees : [];
        (bool stump, bool mark, double rotation, double seconds) = _states.TryGetValue(key: state,
                value: out (bool, bool, double, double) row) ? row : (false, false, 0d, 0d);
        return new CampClearingArt(state: state, trees: trees, stump: stump, mark: mark, rotation: rotation,
                seconds: seconds);
    }

    /// <summary>Gets a tree's falling rotation and seconds (falling-left for trees left of the centre).</summary>
    internal (double Rotation, double Seconds) Fall(CampArtTree tree)
    {
        (bool _, bool _, double rotation, double seconds) = _states[tree.Offset < 0 ? "falling-left"
                : "falling-right"];
        return (rotation, seconds);
    }

    /// <summary>
    /// Remembers each clearing's last observed state in this instance only: true exactly when an ordered,
    /// uncleared clearing is now seen Completed. A first observation is never falling.
    /// </summary>
    internal bool Falling(CampCueSite site)
    {
        bool ordered = _ordered.TryGetValue(key: site.Id, value: out bool before) && before;
        _ordered[site.Id] = site.State is not "Completed" && site.Order is not null;
        return ordered && site.State is "Completed";
    }

    /// <summary>
    /// Gets a Portals row's art: an Active portal shows its authored back and front nodes, an inactive one the
    /// final frame of its destroying clip.
    /// </summary>
    internal CampPortalArt Portal(JsonElement row)
    {
        string id = Text(row: row, name: "Id");
        if (Field(row: row, name: "Active").ValueKind is JsonValueKind.True)
        {
            return new CampPortalArt(nodes: [.. new[] { id + ".0", id + ".1" }.Where(predicate: node =>
                    _nodes.ContainsKey(key: node))], ruin: null);
        }

        if (Field(row: row, name: "Active").ValueKind is not JsonValueKind.False)
        {
            throw Fail(code: RowCode, detail: "Active");
        }

        return new CampPortalArt(nodes: [], ruin: _portalRuin is { } ruin ? CommonSprite(id: ruin, flip: false,
                clip: null) : null);
    }

    /// <summary>
    /// Gets a Wildlife row's sprite: the living rabbit or deer sprite, or the bunny_walk or deer_run frame for the
    /// elapsed time while the animal's X changed within the last half second; Facing -1 flips it.
    /// </summary>
    internal CampArtSprite Animal(JsonElement row, long elapsed)
    {
        string id = Text(row: row, name: "Id");
        string species = Text(row: row, name: "Species");
        decimal x = CampCueReadback.Decimal(row: row, name: "X");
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
    internal CampArtSprite? Carcass(string lootId)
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
    internal CampGuardPost Post(JsonElement guard, ImmutableArray<CampCueSite> sites)
    {
        string slot = Text(row: guard, name: "Id");
        string structure = Text(row: guard, name: "StructureId");
        CampCueSite site = sites.FirstOrDefault(predicate: row => StringComparer.Ordinal.Equals(x: row.Id,
                y: structure)) ?? throw Fail(code: RowCode, detail: slot);
        if (site.Kind is "Main")
        {
            bool left = slot.EndsWith(value: "guard-left", comparisonType: StringComparison.Ordinal);
            (int X, int Y) post = _attachments.GetValueOrDefault(key: left ? "guard-left" : "guard-right");
            int height = (MainHeight - post.Y) * FoundationSpectator.AuthoredArtScale;
            return new CampGuardPost(slot: slot, x: site.X + (left ? -11_000 : 11_000), height: height,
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

        return new CampGuardPost(slot: slot, x: site.X + ((at.X - anchor.X) * SubunitsPerArtPixel),
                height: (anchor.Y - at.Y) * FoundationSpectator.AuthoredArtScale, facing: at.Facing);
    }

    /// <summary>
    /// Starts a release once per new Arrows ID first seen within 2 000 subunits (horizontal) of the post; known
    /// IDs and farther arrows start none. The seen set is bounded by <see cref="FoundationCampCueState.HandledLimit"/>.
    /// </summary>
    internal bool Released(CampGuardPost post, IEnumerable<(long Id, decimal X)> arrows)
    {
        bool released = false;
        foreach ((long id, decimal x) in arrows)
        {
            if (!_arrows.Add(item: (post.Slot, id)))
            {
                continue;
            }

            _arrowOrder.Enqueue(item: (post.Slot, id));
            while (_arrowOrder.Count > FoundationCampCueState.HandledLimit)
            {
                _ = _arrows.Remove(item: _arrowOrder.Dequeue());
            }

            released |= Math.Abs(value: x - post.X) <= ReleaseSubunits;
        }

        return released;
    }

    /// <summary>Gets the guard frame at a release age: body, arms and its anchor (guards.json frames).</summary>
    internal CampGuardFrame Guard(double seconds)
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
    private readonly Dictionary<string, CampMapNode> _nodes = new(comparer: StringComparer.Ordinal);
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
    private ImmutableArray<CampGuardFrame> _guardFrames = [];
    private string? _portalRuinClip;
    private string? _portalRuin;
    private double _intactAbove;
    private double _lightAbove;
    private double _frameDamagedBelow;
    private long _mainReach = ReachSubunits;

    private CampArtCatalog()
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
            if (!_nodes.TryAdd(key: id, value: new CampMapNode(part: ArtText(parent: node, name: "part"), x: x, y: y,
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
        ImmutableArray<CampArtTree>.Builder trees = ImmutableArray.CreateBuilder<CampArtTree>();
        int index = 0;
        int top = 0;
        foreach (JsonElement tree in ArtField(parent: row, name: "trees").EnumerateArray())
        {
            string suffix = "." + index.ToString(provider: CultureInfo.InvariantCulture);
            string trunk = id + ".trunk" + suffix;
            string leaves = id + ".leaves" + suffix;
            JsonElement offset = ArtField(parent: tree, name: "offset");
            trees.Add(item: new CampArtTree(trunk: trunk, leaves: leaves,
                    offset: offset.ValueKind is JsonValueKind.Array && offset.GetArrayLength() == 2
                            && offset[0].TryGetDouble(value: out double dx) ? dx
                            : throw Fail(code: ArtCode, detail: trunk)));
            foreach (string node in new[] { trunk, leaves })
            {
                top = _nodes.TryGetValue(key: node, value: out CampMapNode? found) ? Math.Max(val1: top, val2: -found.Y)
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
                new CampGuardFrame(time: ArtNumber(parent: frame, name: "time"),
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
        foreach (CampGuardFrame frame in _guardFrames)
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

        foreach (CampMapNode node in _nodes.Values)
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

    private CampArtPart Marker(string kind)
    {
        string key = "site-" + kind;
        Rect rect = _rects[(Defenses, key)];
        return new CampArtPart(pack: Defenses, key: key, anchorX: rect.Width / 2, anchorY: rect.Height,
                scaffold: false);
    }

    /// <summary>
    /// Gets a tier's state part: walls and towers anchor on their DT-10 collision rect bottom-centre, the main
    /// building and site markers on their bottom-centre.
    /// </summary>
    private CampArtPart? Tiered(string kind, int tier, string state, bool scaffold)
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
        return new CampArtPart(pack: pack, key: key, anchorX: x, anchorY: y, scaffold: scaffold);
    }

    private CampArtSprite CommonSprite(string id, bool flip, string? clip)
    {
        (double x, double y) = _registrations.GetValueOrDefault(key: id);
        return new CampArtSprite(id: id, offsetX: x, offsetY: y, flip: flip, clip: clip);
    }

    private static void Bound<T>(Dictionary<string, T> memory)
    {
        if (memory.Count > FoundationCampCueState.HandledLimit)
        {
            memory.Clear();
        }
    }

    /// <summary>A clearing's work extent, trees and tallest node top in map pixels.</summary>
    private sealed record ClearingRow
    {
        internal ClearingRow(long extent, ImmutableArray<CampArtTree> trees, int top)
        {
            Extent = extent;
            Trees = trees;
            Top = top;
        }

        internal long Extent { get; }
        internal ImmutableArray<CampArtTree> Trees { get; }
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
