using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using static KingdomZombies.Foundation.Camp.Cues.CampArtCatalog;
using static KingdomZombies.Foundation.Camp.Cues.CampCueReadback;
using Rect = KingdomZombies.Foundation.Inventory.InventoryModelRect;

namespace KingdomZombies.Foundation.Camp.Cues;

/// <summary>The parsed camp art tables, and the part, sprite and work-pose rules that resolve against them.</summary>
internal sealed class CampArtModel
{
    internal Dictionary<(string Pack, string Key), Rect> Rects { get; } = [];
    internal Dictionary<string, string> Atlases { get; } = new(comparer: StringComparer.Ordinal);
    internal Dictionary<(string Kind, int Tier), Dictionary<string, string>> Tiers { get; } = [];
    internal Dictionary<string, (int X, int Y)> Anchors { get; } = new(comparer: StringComparer.Ordinal);

    /// <summary>Gets the empty rows below the wood of a wall or tower picture that does not reach its edge.</summary>
    internal Dictionary<string, int> EmptyRows { get; } = new(comparer: StringComparer.Ordinal);

    internal Dictionary<(string Structure, string Socket), (int X, int Y, int Facing)> Sockets { get; } = [];
    internal Dictionary<string, CampMapNode> Nodes { get; } = new(comparer: StringComparer.Ordinal);
    internal Dictionary<string, (int Layers, int Capacity, long Reach)> Plants { get; } =
            new(comparer: StringComparer.Ordinal);
    internal Dictionary<string, CampMapClearing> Clearings { get; } = new(comparer: StringComparer.Ordinal);
    internal Dictionary<string, long> StructureReaches { get; } = new(comparer: StringComparer.Ordinal);
    internal Dictionary<string, (bool Stump, bool Mark, double Rotation, double Seconds)> States { get; } =
            new(comparer: StringComparer.Ordinal);
    internal Dictionary<string, string> Living { get; } = new(comparer: StringComparer.Ordinal);
    internal Dictionary<string, string> Endpoints { get; } = new(comparer: StringComparer.Ordinal);
    internal Dictionary<string, CampWildlifeClip> Clips { get; } = new(comparer: StringComparer.Ordinal);
    internal Dictionary<string, (double X, double Y)> Registrations { get; } =
            new(comparer: StringComparer.Ordinal);
    internal Dictionary<string, CampWorkClip> WorkClips { get; } = new(comparer: StringComparer.Ordinal);
    internal Dictionary<string, (int X, int Y)> Pivots { get; } = new(comparer: StringComparer.Ordinal);

    /// <summary>Gets each composed main-building state's layers by its baked key (CampArtLayout.AddMain).</summary>
    internal Dictionary<string, ImmutableArray<CampArtLayer>> Compositions { get; } =
            new(comparer: StringComparer.Ordinal);

    /// <summary>Gets each tower tier's firing interval in milliseconds (towers.json profiles).</summary>
    internal Dictionary<int, long> GuardIntervals { get; } = [];

    internal string? PortalRuin { get; set; }
    internal double IntactAbove { get; set; }
    internal double LightAbove { get; set; }
    internal double FrameDamagedBelow { get; set; }

    /// <summary>
    /// Gets or sets the work reach of the main building in subunits (inventory.json mainBuildingUnits). It is null
    /// in a model that was parsed without inventory.json.
    /// </summary>
    internal long? MainReach { get; set; }

    /// <summary>
    /// Gets or sets the host's local range in subunits (inventory.json npcUnits): the work reach of a structure
    /// that no document authors. It is null in a model that was parsed without inventory.json.
    /// </summary>
    internal long? LocalReach { get; set; }

    /// <summary>Gets the tower tier whose platform each main-building archer stands on (attackProfileTier).</summary>
    internal int MainPlatformTier { get; set; }

    /// <summary>Gets the art-pixel y of that tower tier's first guard socket (towers.json resources.sockets).</summary>
    internal int MainPlatformSocketY { get; set; }

    /// <summary>
    /// Gets the work-special sample of an action at an age: the pose, the tool angle and the tool component
    /// (hammer, or the axe frame of the sample), or null for an unknown action.
    /// </summary>
    internal (string Pose, double Angle, string? Tool)? WorkPose(string action, double seconds)
    {
        if (!WorkClips.TryGetValue(key: action, value: out CampWorkClip? clip))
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

    /// <summary>Requires every part, sprite, clip and component a rule can return to resolve.</summary>
    internal void Validate()
    {
        foreach (((string kind, int _), Dictionary<string, string> states) in Tiers)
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
        foreach (string action in WorkClips.Count > 0 ? WorkActions : [])
        {
            CampWorkClip clip = WorkClips.GetValueOrDefault(key: action) ?? throw Fail(code: ArtCode, detail: action);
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

    internal string Damage(double health)
    {
        return health > IntactAbove ? "intact" : health > LightAbove ? "damage-light" : "damage-heavy";
    }

    /// <summary>
    /// Gets the marker of a wall or tower site. Its picture has empty rows below the stones, so the pack describes
    /// where it stands on the ground.
    /// </summary>
    internal CampArtPart Marker(string kind)
    {
        string key = "site-" + kind;
        (int x, int y) = Anchors[key];
        return new CampArtPart(pack: Defenses, key: key, anchorX: x, anchorY: y, scaffold: false);
    }

    /// <summary>
    /// Gets a tier's state part: walls and towers anchor on their DT-10 collision rect bottom-centre, the main
    /// building on its bottom-centre.
    /// </summary>
    internal CampArtPart? Tiered(string kind, int tier, string state, bool scaffold)
    {
        if (!Tiers.TryGetValue(key: (kind, tier), value: out Dictionary<string, string>? states)
                || !states.TryGetValue(key: state, value: out string? key))
        {
            return null;
        }

        string pack = kind is "main" && !state.StartsWith(value: "frame", comparisonType: StringComparison.Ordinal)
                ? MainBuildings : Defenses;
        Rect rect = Rects[(pack, key)];
        string structure = kind + "-" + tier.ToString(provider: CultureInfo.InvariantCulture);
        (int x, int y) = Anchors.TryGetValue(key: structure, value: out (int X, int Y) anchor) ? anchor
                : (rect.Width / 2, rect.Height);
        return new CampArtPart(pack: pack, key: key, anchorX: x, anchorY: y, scaffold: scaffold);
    }

    /// <summary>
    /// Gets the way a tower archer looks without a target: its socket's authored facing, or on a mirrored (left)
    /// tower the opposite of the facing authored for the socket across the anchor, so the left tower is the right
    /// tower's mirror image. A mirrored socket with none across the anchor looks opposite to its own facing.
    /// </summary>
    internal int IdleFacing(string structure, (int X, int Y, int Facing) socket, int anchorX, bool mirrored)
    {
        if (!mirrored)
        {
            return socket.Facing;
        }

        int across = (2 * anchorX) - socket.X;
        return -Sockets.Where(predicate: other => StringComparer.Ordinal.Equals(x: other.Key.Structure, y: structure)
                && other.Value.X == across).Select(selector: other => other.Value.Facing)
                .DefaultIfEmpty(defaultValue: socket.Facing).First();
    }

    internal CampArtSprite CommonSprite(string id, bool flip, string? clip)
    {
        (double x, double y) = Registrations.GetValueOrDefault(key: id);
        return new CampArtSprite(id: id, offsetX: x, offsetY: y, flip: flip, clip: clip);
    }

    private void ValidateEnvironment()
    {
        if (Nodes.Count == 0)
        {
            return;
        }

        foreach (CampMapNode node in Nodes.Values)
        {
            Require(pack: CampArtCatalog.Environment, key: node.Part);
        }

        Require(pack: CampArtCatalog.Environment, key: "stump");
        Require(pack: CampArtCatalog.Environment, key: "stump-birch");
        Require(pack: CampArtCatalog.Environment, key: "tree-mark");
        foreach (string state in ClearingStates)
        {
            if (!States.ContainsKey(key: state))
            {
                throw Fail(code: ArtCode, detail: state);
            }
        }

        foreach ((string id, (int layers, int _, long _)) in Plants)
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
        if (!Atlases.ContainsKey(key: Common))
        {
            return;
        }

        IEnumerable<string> sprites = Living.Values.Concat(second: Endpoints.Values).Concat(
                second: Clips.Values.SelectMany(selector: clip => clip.Frames.Select(selector: frame =>
                        frame.Sprite)));
        foreach (string sprite in PortalRuin is { } ruin ? sprites.Append(element: ruin) : sprites)
        {
            Require(pack: Common, key: sprite);
            if (!Registrations.ContainsKey(key: sprite))
            {
                throw Fail(code: ArtCode, detail: sprite);
            }
        }
    }

    private void Require(string pack, string key)
    {
        if (!Rects.ContainsKey(key: (pack, key)))
        {
            throw Fail(code: ArtCode, detail: key);
        }
    }

    private void Require(string node)
    {
        if (!Nodes.ContainsKey(key: node))
        {
            throw Fail(code: ArtCode, detail: node);
        }
    }
}
