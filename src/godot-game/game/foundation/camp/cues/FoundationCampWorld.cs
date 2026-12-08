using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.World;
using KingdomZombies.Proofs;
using Art = KingdomZombies.Foundation.Camp.Cues.FoundationCampCueState.Art;
using Site = KingdomZombies.Foundation.Camp.Cues.FoundationCampCueState.Site;

namespace KingdomZombies.Foundation.Camp.Cues;

/// <summary>
/// Draws the produced camp world art under the actors (B-11, C-06): structure tiers, frames, scaffolds, ruins and
/// site markers, plant stock, clearing trees and stumps, portals, wildlife, carcasses and archers. Every choice comes
/// from the engine-free <see cref="FoundationCampCueState.Art"/>; this presenter only reconciles nodes by row ID and
/// places them at 16 px per unit with the authored art at AuthoredArtScale.
/// </summary>
internal sealed class FoundationCampWorld : IDisposable
{
    public void Dispose()
    {
        _gateway.RequireThread();
        _groups.Clear();
        _keys.Clear();
        _root.GetParent()?.RemoveChild(node: _root);
        _root.QueueFree();
    }

    internal FoundationCampWorld(Node2D world, MainThreadGateway gateway, FoundationAppearanceAssets assets)
    {
        gateway.RequireThread();
        _world = world;
        _gateway = gateway;
        _assets = assets;
        _root = new Node2D { Name = "CampWorld", ZIndex = 0 };
        world.AddChild(node: _root);
    }

    /// <summary>
    /// Gets <c>{id}:{partKey}</c> for every drawn structure, plant layer count, clearing state, portal state, animal
    /// clip or sprite, carcass sprite and guard frame (frames.ndjson evidence).
    /// </summary>
    internal IReadOnlyList<string> Drawn => _drawn.AsReadOnly();

    /// <summary>
    /// Reconciles the camp art of one public world: creates missing nodes, updates present ones and frees absent
    /// ones. The placeholder Building polygon hides while a Main row is drawn. A malformed row or pack hides the camp
    /// layer and records its code instead of throwing into the frame.
    /// </summary>
    internal void Project(JsonElement world, long elapsed)
    {
        _gateway.RequireThread();
        _drawn.Clear();
        _present.Clear();
        try
        {
            Art art = _assets.CampArt();
            var scene = new Scene(origin: world.GetProperty(propertyName: "OriginX").GetDecimal(),
                    ground: world.GetProperty(propertyName: "Ground").GetDecimal(), elapsed: elapsed);
            ImmutableArray<Site> sites = FoundationCampCueState.Sites(world: world);
            foreach (Site site in sites)
            {
                ProjectSite(site: site, art: art, scene: scene);
            }

            ProjectRows(world: world, art: art, scene: scene, sites: sites);
            if (_world.GetNodeOrNull<Node2D>(path: "Building") is { } building)
            {
                building.Visible = !sites.Any(predicate: site => site.Kind is "Main");
            }

            _root.Visible = true;
        }
        catch (Exception error) when (error is InvalidDataException or KeyNotFoundException
                or InvalidOperationException or FormatException)
        {
            _root.Visible = false;
            _drawn.Clear();
            _drawn.Add(item: "fault:" + error.Message);
        }

        Prune();
    }

    private readonly Node2D _world;
    private readonly Node2D _root;
    private readonly MainThreadGateway _gateway;
    private readonly FoundationAppearanceAssets _assets;
    private readonly Dictionary<string, Node2D> _groups = new(comparer: StringComparer.Ordinal);
    private readonly Dictionary<string, string> _keys = new(comparer: StringComparer.Ordinal);
    private readonly Dictionary<string, long> _falls = new(comparer: StringComparer.Ordinal);
    private readonly Dictionary<string, long> _releases = new(comparer: StringComparer.Ordinal);
    private readonly HashSet<string> _present = new(comparer: StringComparer.Ordinal);
    private readonly List<string> _drawn = [];

    private static string NodeName(string prefix, string id)
    {
        return prefix + "_" + id.Replace(oldChar: '.', newChar: '_');
    }

    /// <summary>Draws the plants, portals, wildlife, carcass piles and archers of one world.</summary>
    private void ProjectRows(JsonElement world, Art art, Scene scene, ImmutableArray<Site> sites)
    {
        _gateway.RequireThread();
        foreach (JsonElement row in Rows(world: world, name: "Plants"))
        {
            ProjectPlant(row: row, art: art, scene: scene);
        }

        foreach (JsonElement row in Rows(world: world, name: "Portals"))
        {
            ProjectPortal(row: row, art: art, scene: scene);
        }

        foreach (JsonElement row in Rows(world: world, name: "Wildlife"))
        {
            ProjectAnimal(row: row, art: art, scene: scene);
        }

        foreach (JsonElement row in Rows(world: world, name: "Loot"))
        {
            ProjectCarcass(row: row, art: art, scene: scene);
        }

        ImmutableArray<(long Id, decimal X)> arrows = [.. Rows(world: world, name: "Arrows").Select(selector: row =>
                (row.GetProperty(propertyName: "Id").GetInt64(), row.GetProperty(propertyName: "X").GetDecimal()))];
        var actors = new Dictionary<string, decimal>(comparer: StringComparer.Ordinal);
        foreach (JsonElement row in Rows(world: world, name: "Actors"))
        {
            _ = actors.TryAdd(key: row.GetProperty(propertyName: "Id").GetString() ?? "",
                    value: row.GetProperty(propertyName: "X").GetDecimal());
        }

        foreach (JsonElement row in Rows(world: world, name: "Guards"))
        {
            ProjectGuard(row: row, art: art, scene: scene, sites: sites, arrows: arrows, actors: actors);
        }
    }

    /// <summary>Draws a structure's produced part at its DT-10 anchor, its scaffold overlay, or a clearing.</summary>
    private void ProjectSite(Site site, Art art, Scene scene)
    {
        _gateway.RequireThread();
        if (site.Kind is "Clearing")
        {
            ProjectClearing(site: site, art: art, scene: scene);
            return;
        }

        if (art.Structure(site: site) is not { } part)
        {
            return;
        }

        float x = scene.Local(x: site.X);
        int scale = FoundationSpectator.AuthoredArtScale;
        if (Group(name: NodeName(prefix: "Site", id: site.Id), key: part.Pack + "/" + part.Key) is { } group)
        {
            _ = Sprite(parent: group, texture: _assets.Part(pack: part.Pack, key: part.Key), position: new Vector2(
                    x: -part.AnchorX * scale, y: -part.AnchorY * scale), facing: 1);
        }

        Place(name: NodeName(prefix: "Site", id: site.Id), position: new Vector2(x: x, y: Scene.Ground));
        _drawn.Add(item: site.Id + ":" + part.Key);
        if (!part.Scaffold)
        {
            return;
        }

        AtlasTexture scaffold = _assets.Part(pack: Art.MainBuildings, key: "scaffold");
        if (Group(name: NodeName(prefix: "Scaffold", id: site.Id), key: "scaffold") is { } overlay)
        {
            _ = Sprite(parent: overlay, texture: scaffold, position: new Vector2(
                    x: -scaffold.Region.Size.X * scale / 2, y: -scaffold.Region.Size.Y * scale), facing: 1);
        }

        Place(name: NodeName(prefix: "Scaffold", id: site.Id), position: new Vector2(x: x, y: Scene.Ground));
    }

    /// <summary>
    /// Draws a clearing's authored trees (with tree-mark while ordered), the falling rotation once when this
    /// presenter sees it turn Completed, and then its stumps.
    /// </summary>
    private void ProjectClearing(Site site, Art art, Scene scene)
    {
        _gateway.RequireThread();
        Art.ClearingArt view = art.Clearing(site: site);
        if (art.Falling(site: site))
        {
            _falls[site.Id] = scene.Elapsed;
        }

        double age = _falls.TryGetValue(key: site.Id, value: out long start) ? (scene.Elapsed - start) / 1000.0 : -1;
        bool falling = view.Stump && age >= 0 && view.Trees.Length > 0
                && age < art.Fall(tree: view.Trees[0]).Seconds;
        string name = NodeName(prefix: "Clearing", id: site.Id);
        string key = falling ? "falling:" + age.ToString(provider: CultureInfo.InvariantCulture) : view.State;
        if (Group(name: name, key: key) is { } group)
        {
            foreach (Art.Tree tree in view.Trees)
            {
                DrawTree(group: group, art: art, tree: tree, stump: view.Stump && !falling, mark: view.Mark,
                        angle: falling ? art.Fall(tree: tree).Rotation * Math.Min(val1: 1, val2: age
                                / art.Fall(tree: tree).Seconds) : 0);
            }
        }

        Place(name: name, position: new Vector2(x: scene.Local(x: 0), y: Scene.Ground));
        _drawn.Add(item: site.Id + ":" + (falling ? "falling" : view.State));
    }

    /// <summary>Draws one clearing tree rotated about its base, or its stump, and the mark.</summary>
    private void DrawTree(Node2D group, Art art, Art.Tree tree, bool stump, bool mark, double angle)
    {
        _gateway.RequireThread();
        int scale = FoundationSpectator.AuthoredArtScale;
        Art.Node trunk = art.MapNode(id: tree.Trunk) ?? throw new InvalidDataException(message: "CAMP_CUE_ART "
                + tree.Trunk);
        AtlasTexture trunkTexture = _assets.Part(pack: Art.Environment, key: trunk.Part);
        var pivot = new Vector2(x: (trunk.X * scale) + (trunkTexture.Region.Size.X * scale / 2), y: 0);
        if (stump)
        {
            AtlasTexture texture = _assets.Part(pack: Art.Environment, key: "stump");
            _ = Sprite(parent: group, texture: texture, position: new Vector2(x: pivot.X - (texture.Region.Size.X
                    * scale / 2), y: -texture.Region.Size.Y * scale), facing: 1);
            return;
        }

        foreach (string id in new[] { tree.Trunk, tree.Leaves })
        {
            Art.Node node = art.MapNode(id: id) ?? throw new InvalidDataException(message: "CAMP_CUE_ART " + id);
            var at = new Vector2(x: node.X * scale, y: node.Y * scale);
            Sprite2D sprite = Sprite(parent: group, texture: _assets.Part(pack: Art.Environment, key: node.Part),
                    position: pivot + (at - pivot).Rotated(angle: (float)angle), facing: 1);
            sprite.Rotation = (float)(node.Rotation + angle);
            sprite.ZIndex = node.Z;
        }

        if (mark)
        {
            AtlasTexture texture = _assets.Part(pack: Art.Environment, key: "tree-mark");
            _ = Sprite(parent: group, texture: texture, position: new Vector2(x: pivot.X - texture.Region.Size.X,
                    y: -48 * scale), facing: 1);
        }
    }

    /// <summary>Draws a plant's base and its visible stock layers from the authored map nodes.</summary>
    private void ProjectPlant(JsonElement row, Art art, Scene scene)
    {
        _gateway.RequireThread();
        string id = row.GetProperty(propertyName: "Id").GetString() ?? "";
        ImmutableArray<string> nodes = art.Plant(row: row);
        string name = NodeName(prefix: "Plant", id: id);
        if (Group(name: name, key: string.Join(separator: "|", values: nodes)) is { } group)
        {
            DrawNodes(group: group, art: art, nodes: nodes);
        }

        Place(name: name, position: new Vector2(x: scene.Local(x: 0), y: Scene.Ground));
        _drawn.Add(item: id + ":stock-" + Math.Max(val1: 0, val2: nodes.Length - 1).ToString(
                provider: CultureInfo.InvariantCulture));
    }

    /// <summary>Draws an Active portal's authored back and front, or the final frame of its destroying clip.</summary>
    private void ProjectPortal(JsonElement row, Art art, Scene scene)
    {
        _gateway.RequireThread();
        string id = row.GetProperty(propertyName: "Id").GetString() ?? "";
        Art.PortalArt portal = art.Portal(row: row);
        string name = NodeName(prefix: "Portal", id: id);
        if (portal.Ruin is { } ruin)
        {
            if (Group(name: name, key: ruin.Id) is { } group)
            {
                DrawCommon(group: group, sprite: ruin);
            }

            Place(name: name, position: new Vector2(x: scene.Local(x: row.GetProperty(propertyName: "X")
                    .GetDecimal()), y: Scene.Ground));
            _drawn.Add(item: id + ":" + ruin.Id);
            return;
        }

        if (Group(name: name, key: "active") is { } active)
        {
            DrawNodes(group: active, art: art, nodes: portal.Nodes);
        }

        Place(name: name, position: new Vector2(x: scene.Local(x: 0), y: Scene.Ground));
        _drawn.Add(item: id + ":active");
    }

    /// <summary>Draws a living animal's sprite or its moving clip frame, flipped by Facing.</summary>
    private void ProjectAnimal(JsonElement row, Art art, Scene scene)
    {
        _gateway.RequireThread();
        string id = row.GetProperty(propertyName: "Id").GetString() ?? "";
        Art.Sprite sprite = art.Animal(row: row, elapsed: scene.Elapsed);
        string name = NodeName(prefix: "Animal", id: id);
        if (Group(name: name, key: sprite.Id + (sprite.Flip ? "|flip" : "")) is { } group)
        {
            DrawCommon(group: group, sprite: sprite);
        }

        Place(name: name, position: new Vector2(x: scene.Local(x: row.GetProperty(propertyName: "X").GetDecimal()),
                y: Scene.Ground));
        _drawn.Add(item: id + ":" + (sprite.Clip ?? sprite.Id));
    }

    /// <summary>Draws a carcass pile's species endpoint sprite until the pile row disappears.</summary>
    private void ProjectCarcass(JsonElement row, Art art, Scene scene)
    {
        _gateway.RequireThread();
        string id = row.GetProperty(propertyName: "Id").GetString() ?? "";
        if (row.GetProperty(propertyName: "Kind").GetString() is not "Pile"
                || art.Carcass(lootId: id) is not { } sprite)
        {
            return;
        }

        string name = NodeName(prefix: "Carcass", id: id);
        if (Group(name: name, key: sprite.Id) is { } group)
        {
            DrawCommon(group: group, sprite: sprite);
        }

        Place(name: name, position: new Vector2(x: scene.Local(x: row.GetProperty(propertyName: "X").GetDecimal()),
                y: scene.Height(y: row.GetProperty(propertyName: "Y").GetDecimal())));
        _drawn.Add(item: id + ":" + sprite.Id);
    }

    /// <summary>
    /// Draws a guards.json archer at its post, facing its target actor when one resolves, playing the release frames
    /// once when a new arrow first appears near the post and otherwise holding frame 0.
    /// </summary>
    private void ProjectGuard(JsonElement row, Art art, Scene scene, ImmutableArray<Site> sites,
            ImmutableArray<(long Id, decimal X)> arrows, Dictionary<string, decimal> actors)
    {
        _gateway.RequireThread();
        Art.GuardPost post = art.Post(guard: row, sites: sites);
        if (art.Released(post: post, arrows: arrows))
        {
            _releases[post.Slot] = scene.Elapsed;
        }

        double age = _releases.TryGetValue(key: post.Slot, value: out long start) ? (scene.Elapsed - start) / 1000.0
                : double.MaxValue;
        Art.GuardFrame frame = art.Guard(seconds: age < art.GuardSeconds ? age : 0);
        string? target = row.GetProperty(propertyName: "TargetId").GetString();
        int facing = target is not null && actors.TryGetValue(key: target, value: out decimal at)
                ? (at < post.X ? -1 : 1) : post.Facing;
        string name = NodeName(prefix: "Guard", id: post.Slot);
        int scale = FoundationSpectator.AuthoredArtScale;
        if (Group(name: name, key: frame.Body + "|" + facing.ToString(provider: CultureInfo.InvariantCulture)) is
                { } group)
        {
            foreach (string part in new[] { frame.Body, frame.Arms })
            {
                _ = Sprite(parent: group, texture: _assets.Part(pack: Art.Guards, key: part), position: new Vector2(
                        x: -facing * frame.Anchor.X * scale, y: -frame.Anchor.Y * scale), facing: facing);
            }
        }

        Place(name: name, position: new Vector2(x: scene.Local(x: post.X), y: Scene.Ground - post.Height));
        _drawn.Add(item: post.Slot + ":" + frame.Body);
    }

    /// <summary>Draws authored map nodes at their offsets × AuthoredArtScale, with their z and rotation.</summary>
    private void DrawNodes(Node2D group, Art art, ImmutableArray<string> nodes)
    {
        _gateway.RequireThread();
        int scale = FoundationSpectator.AuthoredArtScale;
        foreach (string id in nodes)
        {
            Art.Node node = art.MapNode(id: id) ?? throw new InvalidDataException(message: "CAMP_CUE_ART " + id);
            Sprite2D sprite = Sprite(parent: group, texture: _assets.Part(pack: Art.Environment, key: node.Part),
                    position: new Vector2(x: node.X * scale, y: node.Y * scale), facing: 1);
            sprite.Rotation = (float)node.Rotation;
            sprite.ZIndex = node.Z;
        }
    }

    /// <summary>Draws a common sprite at its registration offset from the ground contact, flipped by facing.</summary>
    private void DrawCommon(Node2D group, Art.Sprite sprite)
    {
        _gateway.RequireThread();
        int scale = FoundationSpectator.AuthoredArtScale;
        int facing = sprite.Flip ? -1 : 1;
        _ = Sprite(parent: group, texture: _assets.Common(spriteId: sprite.Id), position: new Vector2(
                x: (float)(facing * sprite.OffsetX * scale), y: (float)(sprite.OffsetY * scale)), facing: facing);
    }

    /// <summary>
    /// Gets the named group, created when missing; when its drawn key changed its sprites are cleared and the group
    /// is returned for redrawing, otherwise null. Every group touched this frame is kept by <see cref="Prune"/>.
    /// </summary>
    private Node2D? Group(string name, string key)
    {
        _gateway.RequireThread();
        _ = _present.Add(item: name);
        if (!_groups.TryGetValue(key: name, value: out Node2D? group))
        {
            group = new Node2D { Name = name };
            _root.AddChild(node: group);
            _groups.Add(key: name, value: group);
        }
        else if (_keys.TryGetValue(key: name, value: out string? drawn) && StringComparer.Ordinal.Equals(x: drawn,
                y: key))
        {
            return null;
        }

        foreach (Node child in group.GetChildren())
        {
            group.RemoveChild(node: child);
            child.QueueFree();
        }

        _keys[name] = key;
        return group;
    }

    private void Place(string name, Vector2 position)
    {
        _gateway.RequireThread();
        if (_groups.TryGetValue(key: name, value: out Node2D? group))
        {
            group.Position = position;
        }
    }

    /// <summary>Adds a nearest-filtered, top-left sprite at AuthoredArtScale, mirrored for facing -1.</summary>
    private Sprite2D Sprite(Node2D parent, AtlasTexture texture, Vector2 position, int facing)
    {
        _gateway.RequireThread();
        int scale = FoundationSpectator.AuthoredArtScale;
        var sprite = new Sprite2D
        {
            Texture = texture,
            Centered = false,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            Position = position,
            Scale = new Vector2(x: facing * scale, y: scale),
        };
        parent.AddChild(node: sprite);
        return sprite;
    }

    /// <summary>Frees every group no row drew this frame.</summary>
    private void Prune()
    {
        _gateway.RequireThread();
        foreach (string name in _groups.Keys.Where(predicate: name => !_present.Contains(item: name)).ToArray())
        {
            Node2D group = _groups[name];
            _root.RemoveChild(node: group);
            group.QueueFree();
            _ = _groups.Remove(key: name);
            _ = _keys.Remove(key: name);
        }
    }

    private static ImmutableArray<JsonElement> Rows(JsonElement world, string name)
    {
        return world.TryGetProperty(propertyName: name, value: out JsonElement rows)
                && rows.ValueKind is JsonValueKind.Array ? [.. rows.EnumerateArray()] : [];
    }

    /// <summary>One world's projection: its origin, ground and elapsed time, at 16 px per unit.</summary>
    private sealed record Scene
    {
        internal const float Ground = FoundationCampCueState.GroundScreenY;

        internal Scene(decimal origin, decimal ground, long elapsed)
        {
            Origin = origin;
            GroundY = ground;
            Elapsed = elapsed;
        }

        internal decimal Origin { get; }
        internal decimal GroundY { get; }
        internal long Elapsed { get; }

        internal float Local(decimal x)
        {
            return (float)((x - Origin) * FoundationSpectator.PixelsPerUnit / 1000);
        }

        internal float Height(decimal y)
        {
            return Ground - (float)((y - GroundY) * FoundationSpectator.PixelsPerUnit / 1000);
        }
    }
}
