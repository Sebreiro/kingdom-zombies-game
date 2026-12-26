using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Hud;
using static KingdomZombies.Foundation.Camp.Cues.CampCueReadback;
using Rect = KingdomZombies.Foundation.Inventory.InventoryModelRect;

namespace KingdomZombies.Foundation.Camp.Cues;

/// <summary>
/// The produced-art catalog: every packaged part, sprite and component with its atlas rect, the structure tier
/// states and frames, the DT-10 anchors and DT-11 posts, the authored map nodes, the wildlife clips and
/// the work poses. It chooses what each public row draws; its only memory is presentation-only (falling
/// clearings, moving animals, seen arrows). <see cref="CampArtReader"/> reads the documents into its
/// <see cref="CampArtModel"/>, and <see cref="CampArtMemory"/> holds that memory.
/// </summary>
internal sealed class CampArtCatalog
{
    internal const string Defenses = "defenses";
    internal const string MainBuildings = "main-buildings";
    internal const string Environment = "world";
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

    /// <summary>Gets the parsed art tables and the part rules the lookups resolve against.</summary>
    internal required CampArtModel Model { get; init; }

    /// <summary>
    /// Gets or sets the pictures of the barracks, the sawmill and the workshop with the two times of the presentation
    /// block of buildings.json, or null in a catalog that was built without the pack camp-buildings.
    /// </summary>
    internal CampBuildingArt? Buildings { get; set; }

    /// <summary>
    /// Chooses the part a Sites row draws (B-11): a site marker while Unbuilt, the target tier's frame or its
    /// damaged frame below newFrameMaxHealthFraction, the tier part by health fraction with the scaffold during an
    /// Upgrade or Repair, the ruin or defeated part of the reported tier, and the marker for a Destroyed Tier 0. A
    /// wall or tower on the left side is mirrored in every state, so it looks away from the camp like the right one.
    /// A barracks, a sawmill or a workshop draws the part that <see cref="Buildings"/> chooses.
    /// </summary>
    internal CampArtPart? Structure(CampCueSite site)
    {
        double health = site.Health is { } now && site.Maximum is > 0 ? now / site.Maximum.Value : 1;
        bool scaffold = site.State is "Completed" && site.Order is "Upgrade" or "Repair";
        string frame = health < FrameDamagedBelow ? "frame-damaged" : "frame";
        int target = Math.Max(val1: site.OrderTier ?? site.Tier, val2: 1);
        if (site.Kind is "Main")
        {
            return site.State switch
            {
                "Frame" => Model.Tiered(kind: "main", tier: target, state: frame, scaffold: false),
                "Completed" => Model.Tiered(kind: "main", tier: Math.Max(val1: site.Tier, val2: 1),
                        state: Model.Damage(health: health), scaffold: scaffold),
                "Destroyed" when site.Tier >= 1 => Model.Tiered(kind: "main", tier: site.Tier, state: "destroyed",
                        scaffold: false),
                _ => null,
            };
        }

        if (site.Kind is not ("Wall" or "Tower"))
        {
            return Buildings?.Structure(site: site);
        }

        string kind = site.Kind.ToLowerInvariant();
        CampArtPart? part = site.State switch
        {
            "Unbuilt" => Model.Marker(kind: kind),
            "Frame" => Model.Tiered(kind: kind, tier: target, state: frame, scaffold: false),
            "Completed" => Model.Tiered(kind: kind, tier: Math.Max(val1: site.Tier, val2: 1),
                    state: Model.Damage(health: health), scaffold: scaffold),
            _ => site.Tier >= 1 ? Model.Tiered(kind: kind, tier: site.Tier, state: "destroyed", scaffold: false)
                    : Model.Marker(kind: kind),
        };
        return part is null ? null : part with { Mirrored = site.Side is "Left" };
    }

    /// <summary>
    /// Gets the row's drawn art height in world pixels: a structure's tallest drawn layer at its
    /// <see cref="CampArtScale"/> factor (<see cref="CampArtLayout.Layers"/>, so a composed main building measures its
    /// hall); a clearing measures its tallest authored tree node × AuthoredArtScale, or once cleared its stump at the
    /// stump factor.
    /// </summary>
    internal int TopPixels(CampCueSite site)
    {
        if (site.Kind is "Clearing")
        {
            if (site.State is "Completed")
            {
                int stump = Rects.TryGetValue(key: (Environment, "stump"), value: out Rect rect) ? rect.Height : 0;
                return (int)Math.Round(value: stump * CampArtScale.Pixels(factor: CampArtScale.Of(pack: Environment,
                        key: "stump")), mode: MidpointRounding.AwayFromZero);
            }

            int trees = Clearings.TryGetValue(key: site.Id, value: out CampMapClearing? clearing) ? clearing.Top : 0;
            return trees * FoundationSpectator.AuthoredArtScale;
        }

        return Structure(site: site) is { } part ? (int)Math.Round(value: CampArtLayout.Layers(model: Model,
                part: part).Max(selector: layer => layer.Height), mode: MidpointRounding.AwayFromZero) : 0;
    }

    /// <summary>Gets a pack's atlas rect for a key, or null.</summary>
    internal Rect? Region(string pack, string key)
    {
        return Rects.TryGetValue(key: (pack, key), value: out Rect rect) ? rect : null;
    }

    /// <summary>Gets a pack's atlas resource path (a res:// path), or null when the pack was not parsed.</summary>
    internal string? Atlas(string pack)
    {
        return Atlases.GetValueOrDefault(key: pack);
    }

    /// <summary>Gets an authored map node: its environment part, map-pixel position, z and rotation.</summary>
    internal CampMapNode? MapNode(string id)
    {
        return Nodes.GetValueOrDefault(key: id);
    }

    /// <summary>Gets a clearing's work extent in subunits (map.json extent, default 6 u).</summary>
    internal long ClearingExtent(string? id)
    {
        return id is not null && Clearings.TryGetValue(key: id, value: out CampMapClearing? clearing)
                ? clearing.Extent : 6000;
    }

    /// <summary>
    /// Gets the host's work reach of a structure in subunits (RunCampSites.ReachSubunits): the inventory.json
    /// mainBuildingUnits stash range for the main building, a wall's or tower's map.json interactionRadius, a
    /// building site's buildings.json interactionRadius, and the local range (inventory.json npcUnits) for a
    /// structure that no parsed document authors. A catalog that was parsed without inventory.json has no value for
    /// the first and the last case and throws CAMP_CUE_ART, so a wrong pose cannot hide a missing document.
    /// </summary>
    internal long StructureReach(string? id, bool main)
    {
        if (!main && id is not null && StructureReaches.TryGetValue(key: id, value: out long reach))
        {
            return reach;
        }

        return (main ? Model.MainReach : Model.LocalReach) ?? throw Fail(code: ArtCode, detail: "inventory");
    }

    /// <summary>Gets a plant's interaction radius in subunits (map.json, default 3 u).</summary>
    internal long PlantReach(string? id)
    {
        return id is not null && Plants.TryGetValue(key: id, value: out (int Layers, int Capacity, long Reach)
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

        if (!Plants.TryGetValue(key: id, value: out (int Layers, int Capacity, long Reach) plant))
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
        ImmutableArray<CampArtTree> trees = Clearings.TryGetValue(key: site.Id, value: out CampMapClearing? clearing)
                ? clearing.Trees : [];
        (bool stump, bool mark, double rotation, double seconds) = States.TryGetValue(key: state,
                value: out (bool, bool, double, double) row) ? row : (false, false, 0d, 0d);
        return new CampClearingArt(state: state, trees: trees, stump: stump, mark: mark, rotation: rotation,
                seconds: seconds);
    }

    /// <summary>Gets a tree's falling rotation and seconds; it falls away from its neighbour.</summary>
    internal (double Rotation, double Seconds) Fall(CampArtTree tree)
    {
        (bool _, bool _, double rotation, double seconds) = States[tree.FallsLeft ? "falling-left"
                : "falling-right"];
        return (rotation, seconds);
    }

    /// <summary>
    /// Remembers each clearing's last observed state in this instance only: true exactly when an ordered,
    /// uncleared clearing is now seen Completed. A first observation is never falling.
    /// </summary>
    internal bool Falling(CampCueSite site)
    {
        return _memory.Falling(site: site);
    }

    /// <summary>
    /// Gets a Portals row's art: a standing portal shows its authored back and front nodes, one with a time of
    /// destruction the final frame of its destroying clip. The ruin stands on the ground in the middle of its
    /// portal, where the clip ended. Its packed place is no use here: it counts from the middle of the whole clip,
    /// whose beam is many times wider than the ruin. It lies behind everything else on the ground.
    /// </summary>
    internal CampPortalArt Portal(JsonElement row)
    {
        string id = Text(row: row, name: "Id");
        JsonValueKind destroyed = Field(row: row, name: "DestroyedAt").ValueKind;
        if (destroyed is JsonValueKind.Null)
        {
            return new CampPortalArt(nodes: [.. new[] { id + ".0", id + ".1" }.Where(predicate: node =>
                    Nodes.ContainsKey(key: node))], ruin: null);
        }

        if (destroyed is not JsonValueKind.Number)
        {
            throw Fail(code: RowCode, detail: "DestroyedAt");
        }

        return new CampPortalArt(nodes: [], ruin: PortalRuin is { } ruin && Region(pack: Common, key: ruin) is { } size
                ? new CampArtSprite(id: ruin, offsetX: -size.Width / 2.0,
                        offsetY: PortalStage.PictureMargin - size.Height, flip: false, clip: null)
                {
                    Z = PortalStage.RuinLayer,
                } : null);
    }

    /// <summary>
    /// Gets a Wildlife row's sprite: the living rabbit or deer sprite, or the bunny_walk or deer_run frame for the
    /// elapsed time while the animal's X changed within the last half second; Facing -1 flips it. The sprite carries
    /// its species factor (<see cref="CampArtScale.Species"/>).
    /// </summary>
    internal CampArtSprite Animal(JsonElement row, long elapsed)
    {
        string id = Text(row: row, name: "Id");
        string species = Text(row: row, name: "Species");
        decimal x = CampCueReadback.Decimal(row: row, name: "X");
        long facing = Whole(row: row, name: "Facing");
        if (!Living.TryGetValue(key: species, value: out string? living) || facing is not (-1 or 1))
        {
            throw Fail(code: RowCode, detail: species);
        }

        if (!Animals.TryGetValue(key: id, value: out (decimal X, long? Moved) last) || last.X != x)
        {
            last = (x, Animals.ContainsKey(key: id) ? elapsed : null);
            Animals[id] = last;
            CampArtMemory.Bound(memory: Animals);
        }

        bool moving = last.Moved is { } moved && elapsed - moved is >= 0 and < 500;
        if (!moving || !Clips.TryGetValue(key: species, value: out CampWildlifeClip? clip))
        {
            return Model.CommonSprite(id: living, flip: facing < 0, clip: null) with
            {
                Factor = CampArtScale.Species(species: species),
            };
        }

        double at = elapsed / 1000.0 % clip.Seconds;
        string frame = clip.Frames.Last(predicate: item => item.Time <= at).Sprite;
        return Model.CommonSprite(id: frame, flip: facing < 0, clip: clip.Name) with
        {
            Factor = CampArtScale.Species(species: species),
        };
    }

    /// <summary>
    /// Gets the carcass sprite of a Loot pile ID <c>carcass.{zone}.d{day}.{species}.{n}</c> (07-12): the species
    /// endpoint at its species factor. Another ID gives null; an unknown species throws CAMP_CUE_ROW.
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
        return Endpoints.TryGetValue(key: species, value: out string? endpoint)
                ? Model.CommonSprite(id: endpoint, flip: false, clip: null) with
                {
                    Factor = CampArtScale.Species(species: species),
                }
                : throw Fail(code: RowCode, detail: lootId);
    }

    /// <summary>
    /// Gets a Guards row's post (C-06): a tower slot stands at the tower art origin plus its DT-11 socket × 2, a main
    /// attachment at the main X minus or plus 11 000 subunits on a watch platform of the attackProfileTier tower,
    /// at that tower's first socket height above its anchor (Core's GuardGeometry.MainMounts release basis). The
    /// left watch platform and a left tower are mirrored, so their idle archers look the mirrored way
    /// (<see cref="CampArtModel.IdleFacing"/>).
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
            string platform = "tower-" + Model.MainPlatformTier.ToString(provider: CultureInfo.InvariantCulture);
            if (!Anchors.TryGetValue(key: platform, value: out (int X, int Y) foot)
                    || Model.Tiered(kind: "tower", tier: Model.MainPlatformTier, state: "intact", scaffold: false)
                    is not { } stand)
            {
                throw Fail(code: RowCode, detail: slot);
            }

            return new CampGuardPost(slot: slot, x: site.X + (left ? -11_000 : 11_000),
                    height: (foot.Y - Model.MainPlatformSocketY) * FoundationSpectator.AuthoredArtScale,
                    facing: left ? -1 : 1,
                    intervalMilliseconds: Interval(tier: Model.MainPlatformTier, slot: slot))
            {
                Platform = stand with { Mirrored = left },
            };
        }

        string socket = slot.StartsWith(value: structure + ".", comparisonType: StringComparison.Ordinal)
                ? slot[(structure.Length + 1)..] : throw Fail(code: RowCode, detail: slot);
        string tier = site.Kind.ToLowerInvariant() + "-" + Math.Max(val1: site.Tier, val2: 1).ToString(
                provider: CultureInfo.InvariantCulture);
        if (!Sockets.TryGetValue(key: (tier, socket), value: out (int X, int Y, int Facing) at)
                || !Anchors.TryGetValue(key: tier, value: out (int X, int Y) anchor))
        {
            throw Fail(code: RowCode, detail: slot);
        }

        return new CampGuardPost(slot: slot, x: site.X + ((at.X - anchor.X) * SubunitsPerArtPixel),
                height: (anchor.Y - at.Y) * FoundationSpectator.AuthoredArtScale,
                facing: Model.IdleFacing(structure: tier, socket: at, anchorX: anchor.X, mirrored: site.Side is "Left"),
                intervalMilliseconds: Interval(tier: Math.Max(val1: site.Tier, val2: 1), slot: slot));
    }

    /// <summary>
    /// Starts a release once per new Arrows ID first seen within 2 000 subunits of the post's release point, both
    /// across and in height above the ground, so a shot from below the post starts none; known IDs start none. The
    /// seen set is bounded by <see cref="FoundationCampCueState.HandledLimit"/>.
    /// </summary>
    internal bool Released(CampGuardPost post, IEnumerable<(long Id, decimal X, decimal Height)> arrows)
    {
        return _memory.Released(post: post, arrows: arrows);
    }

    /// <summary>
    /// Gets the work-special sample of an action at an age: the pose, the tool angle and the tool component
    /// (hammer, or the axe frame of the sample), or null for an unknown action.
    /// </summary>
    internal (string Pose, double Angle, string? Tool)? WorkPose(string action, double seconds)
    {
        return Model.WorkPose(action: action, seconds: seconds);
    }

    /// <summary>Gets a work-special component's pivot in art pixels.</summary>
    internal (int X, int Y) Pivot(string component)
    {
        return Pivots.GetValueOrDefault(key: component);
    }

    private const decimal SubunitsPerArtPixel = 1000m * FoundationSpectator.AuthoredArtScale
            / FoundationSpectator.PixelsPerUnit;

    private readonly CampArtMemory _memory = new();

    private Dictionary<(string Pack, string Key), Rect> Rects => Model.Rects;
    private Dictionary<string, string> Atlases => Model.Atlases;
    private Dictionary<string, (int X, int Y)> Anchors => Model.Anchors;
    private Dictionary<(string Structure, string Socket), (int X, int Y, int Facing)> Sockets => Model.Sockets;
    private Dictionary<string, CampMapNode> Nodes => Model.Nodes;
    private Dictionary<string, (int Layers, int Capacity, long Reach)> Plants => Model.Plants;
    private Dictionary<string, CampMapClearing> Clearings => Model.Clearings;
    private Dictionary<string, long> StructureReaches => Model.StructureReaches;
    private Dictionary<string, (bool Stump, bool Mark, double Rotation, double Seconds)> States => Model.States;
    private Dictionary<string, string> Living => Model.Living;
    private Dictionary<string, string> Endpoints => Model.Endpoints;
    private Dictionary<string, CampWildlifeClip> Clips => Model.Clips;
    private Dictionary<string, (int X, int Y)> Pivots => Model.Pivots;
    private string? PortalRuin => Model.PortalRuin;
    private double FrameDamagedBelow => Model.FrameDamagedBelow;
    private Dictionary<string, (decimal X, long? Moved)> Animals => _memory.Animals;

    private long Interval(int tier, string slot)
    {
        return Model.GuardIntervals.TryGetValue(key: tier, value: out long interval) ? interval
                : throw Fail(code: RowCode, detail: slot);
    }
}
