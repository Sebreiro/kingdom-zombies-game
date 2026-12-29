using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Rig;
using KingdomZombies.Foundation.World;
using KingdomZombies.Proofs;
using Art = KingdomZombies.Foundation.Camp.Cues.CampArtCatalog;
using Scene = KingdomZombies.Foundation.Camp.Cues.CampWorldScene;
using Site = KingdomZombies.Foundation.Camp.Cues.CampCueSite;

namespace KingdomZombies.Foundation.Camp.Cues;

/// <summary>
/// Draws the produced camp world art under the actors (B-11, C-06): structure tiers, frames, scaffolds, ruins and
/// site markers, plant stock, clearing trees and stumps, portals, wildlife, carcasses and archers. Every choice comes
/// from the engine-free <see cref="CampArtCatalog"/> and its layers from <see cref="CampArtLayout"/>; this presenter
/// only reconciles nodes by row ID and places them at 16 px per unit with each layer at its scale.
/// </summary>
internal sealed class FoundationCampWorld : IDisposable
{
    public void Dispose()
    {
        _gateway.RequireThread();
        _groups.Clear();
        _archers.Clear();
        foreach (Node2D node in new[] { _root, _posts })
        {
            node.GetParent()?.RemoveChild(node: node);
            node.QueueFree();
        }
    }

    /// <summary>The node of the archers: the banner of a rally stands before it and after every building.</summary>
    internal const string ArchersNode = "CampArchers";

    internal FoundationCampWorld(Node2D world, MainThreadGateway gateway, FoundationAppearanceAssets assets)
    {
        gateway.RequireThread();
        _world = world;
        _gateway = gateway;
        _assets = assets;
        _root = new Node2D { Name = "CampWorld", ZIndex = 0 };
        world.AddChild(node: _root);
        _posts = new Node2D { Name = ArchersNode, ZIndex = 0 };
        world.AddChild(node: _posts);
        _groups = new CampWorldGroups(root: _root, gateway: gateway);
        _archers = new CampArcherArt(root: _posts, gateway: gateway, assets: assets);
    }

    /// <summary>
    /// Gets <c>{id}:{partKey}</c> for every drawn structure, plant layer count, clearing state, portal state, animal
    /// clip or sprite, carcass sprite and archer body (frames.ndjson evidence). The entry of a carcass ends with the
    /// layer of its sprite.
    /// </summary>
    internal IReadOnlyList<string> Drawn => _drawn.AsReadOnly();

    /// <summary>
    /// Reconciles the camp art of one public world: creates missing nodes, updates present ones and frees absent
    /// ones. The placeholder Building polygon hides while a Main row is drawn. A malformed row or pack hides the camp
    /// layer and records its code instead of throwing into the frame. The guards aim at the characters of the newest
    /// typed frame, which has the zombies too.
    /// </summary>
    internal void Project(JsonElement world, long elapsed, EquipmentProjectionFrame? newest)
    {
        _gateway.RequireThread();
        _drawn.Clear();
        _groups.Begin();
        _archers.Begin();
        try
        {
            Art art = _assets.CampArt();
            var scene = new Scene(origin: world.GetProperty(propertyName: "OriginX").GetDecimal(),
                    ground: world.GetProperty(propertyName: "Ground").GetDecimal(), elapsed: elapsed)
            {
                Works = CampWorksReader.Read(world: world, items: null),
            };
            ImmutableArray<Site> sites = FoundationCampCueState.Sites(world: world);
            foreach (Site site in sites)
            {
                ProjectSite(site: site, art: art, scene: scene);
            }

            ProjectRows(world: world, art: art, scene: scene, sites: sites, newest: newest);
            if (_world.GetNodeOrNull<Node2D>(path: "Building") is { } building)
            {
                building.Visible = !sites.Any(predicate: site => site.Kind is "Main");
            }

            (_root.Visible, _posts.Visible) = (true, true);
        }
        catch (Exception error) when (error is InvalidDataException or KeyNotFoundException
                or InvalidOperationException or FormatException)
        {
            (_root.Visible, _posts.Visible) = (false, false);
            _drawn.Clear();
            _drawn.Add(item: "fault:" + error.Message);
        }

        _groups.Prune();
        _archers.Prune();
    }

    private readonly Node2D _world;
    private readonly Node2D _root;
    private readonly Node2D _posts;
    private readonly MainThreadGateway _gateway;
    private readonly FoundationAppearanceAssets _assets;
    private readonly CampWorldGroups _groups;
    private readonly CampArcherArt _archers;
    private readonly CampSawStrokes _strokes = new();
    private readonly Dictionary<string, long> _falls = new(comparer: StringComparer.Ordinal);
    private readonly List<string> _drawn = [];

    private static string NodeName(string prefix, string id)
    {
        return prefix + "_" + id.Replace(oldChar: '.', newChar: '_');
    }

    /// <summary>Draws the plants, portals, wildlife, carcass piles and archers of one world.</summary>
    private void ProjectRows(JsonElement world, Art art, Scene scene, ImmutableArray<Site> sites,
            EquipmentProjectionFrame? newest)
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

        ImmutableArray<(long Id, decimal X, decimal Height)> arrows = [.. Rows(world: world, name: "Arrows")
                .Select(selector: row => (row.GetProperty(propertyName: "Id").GetInt64(),
                        row.GetProperty(propertyName: "X").GetDecimal(),
                        row.GetProperty(propertyName: "Y").GetDecimal() - scene.GroundY))];
        Dictionary<string, (double X, double Y)> actors = (newest?.Actors ?? []).ToDictionary(
                keySelector: actor => actor.Id, elementSelector: actor => actor.At, comparer: StringComparer.Ordinal);

        foreach (JsonElement row in Rows(world: world, name: "Guards"))
        {
            ProjectGuard(row: row, art: art, scene: scene, sites: sites, arrows: arrows, actors: actors);
        }
    }

    /// <summary>
    /// Draws a structure's produced part as its <see cref="CampArtLayout"/> layers about its DT-10 anchor (a composed
    /// main building draws its hall, crates, fire and chest; a left wall or tower is mirrored), the moving saw of a
    /// working sawmill over it, its scaffold overlay, or a clearing. All of a site is one group on the layer of its
    /// kind (<see cref="CampWorldLayer"/>), so a saw or a scaffold that comes later is not in front of an animal.
    /// </summary>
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

        CampArtPart? saw = _strokes.Picture(site: site, buildings: art.Buildings, scene: scene);
        string name = NodeName(prefix: "Site", id: site.Id);
        string key = part.Pack + "/" + part.Key + (saw is null ? "" : "+" + saw.Key)
                + (part.Scaffold ? "+scaffold" : "");
        if (_groups.Group(name: name, key: key) is { } group)
        {
            DrawLayers(group: group, art: art, part: part);
            if (saw is not null)
            {
                DrawLayers(group: group, art: art, part: saw);
            }

            if (part.Scaffold)
            {
                DrawScaffold(group: group);
            }
        }

        _groups.Place(name: name, position: new Vector2(x: scene.Local(x: site.X), y: Scene.Ground),
                layer: CampWorldLayer.Of(kind: site.Kind));
        _drawn.Add(item: site.Id + ":" + part.Key);
        if (saw is not null)
        {
            _drawn.Add(item: site.Id + ":" + saw.Key);
        }
    }

    /// <summary>Draws the scaffold of an upgrade or a repair about the middle of the site.</summary>
    private void DrawScaffold(Node2D group)
    {
        _gateway.RequireThread();
        int scale = FoundationSpectator.AuthoredArtScale;
        AtlasTexture scaffold = _assets.Part(pack: Art.MainBuildings, key: "scaffold");
        _ = Sprite(parent: group, texture: scaffold, position: new Vector2(x: -scaffold.Region.Size.X * scale / 2,
                y: -scaffold.Region.Size.Y * scale), facing: 1, scale: scale);
    }

    /// <summary>
    /// Draws a clearing's authored trees (with tree-mark while ordered), the falling rotation once when this
    /// presenter sees it turn Completed, and then its stumps.
    /// </summary>
    private void ProjectClearing(Site site, Art art, Scene scene)
    {
        _gateway.RequireThread();
        CampClearingArt view = art.Clearing(site: site);
        if (art.Falling(site: site))
        {
            _falls[site.Id] = scene.Elapsed;
        }

        double age = _falls.TryGetValue(key: site.Id, value: out long start) ? (scene.Elapsed - start) / 1000.0 : -1;
        bool falling = view.Stump && age >= 0 && view.Trees.Length > 0
                && age < art.Fall(tree: view.Trees[0]).Seconds;
        string name = NodeName(prefix: "Clearing", id: site.Id);
        string key = falling ? "falling:" + age.ToString(provider: CultureInfo.InvariantCulture) : view.State;
        if (_groups.Group(name: name, key: key) is { } group)
        {
            foreach (CampArtTree tree in view.Trees)
            {
                DrawTree(group: group, art: art, tree: tree, stump: view.Stump && !falling, mark: view.Mark,
                        angle: falling ? art.Fall(tree: tree).Rotation * Math.Min(val1: 1, val2: age
                                / art.Fall(tree: tree).Seconds) : 0);
            }
        }

        _groups.Place(name: name, position: new Vector2(x: scene.Local(x: 0), y: Scene.Ground));
        _drawn.Add(item: site.Id + ":" + (falling ? "falling" : view.State));
    }

    /// <summary>
    /// Draws one clearing tree rotated about the foot of its trunk, or the stump of its kind at its factor, and the
    /// mark on the trunk. The tree and the stump go down by <see cref="CampArtLayout.TreeMargin"/>, so they stand on
    /// the ground.
    /// </summary>
    private void DrawTree(Node2D group, Art art, CampArtTree tree, bool stump, bool mark, double angle)
    {
        _gateway.RequireThread();
        int scale = FoundationSpectator.AuthoredArtScale;
        CampMapNode trunk = art.MapNode(id: tree.Trunk) ?? throw new InvalidDataException(message: "CAMP_CUE_ART "
                + tree.Trunk);
        var pivot = new Vector2(x: (float)((trunk.X + CampArtLayout.TrunkMiddle(part: trunk.Part)) * scale), y: 0);
        if (stump)
        {
            string key = CampArtLayout.Stump(trunk: trunk.Part);
            AtlasTexture texture = _assets.Part(pack: Art.Environment, key: key);
            float size = (float)CampArtScale.Pixels(factor: CampArtScale.Of(pack: Art.Environment, key: key));
            Sprite(parent: group, texture: texture, position: new Vector2(x: pivot.X
                    - (float)(CampArtLayout.TrunkMiddle(part: key) * size), y: (CampArtLayout.TreeMargin
                            - texture.Region.Size.Y) * size), facing: 1, scale: size).ZIndex = CampWorldLayer.Stumps;
            return;
        }

        foreach (string id in new[] { tree.Trunk, tree.Leaves })
        {
            CampMapNode node = art.MapNode(id: id) ?? throw new InvalidDataException(message: "CAMP_CUE_ART " + id);
            var at = new Vector2(x: node.X * scale, y: (node.Y + CampArtLayout.TreeMargin) * scale);
            Sprite2D sprite = Sprite(parent: group, texture: _assets.Part(pack: Art.Environment, key: node.Part),
                    position: pivot + (at - pivot).Rotated(angle: (float)angle), facing: 1, scale: scale);
            sprite.Rotation = (float)(node.Rotation + angle);
            sprite.ZIndex = node.Z;
        }

        if (mark)
        {
            AtlasTexture texture = _assets.Part(pack: Art.Environment, key: "tree-mark");
            _ = Sprite(parent: group, texture: texture, position: new Vector2(x: pivot.X
                    - (texture.Region.Size.X * scale / 2), y: -48 * scale), facing: 1, scale: scale);
        }
    }

    /// <summary>Draws a plant's base and its visible stock layers from the authored map nodes.</summary>
    private void ProjectPlant(JsonElement row, Art art, Scene scene)
    {
        _gateway.RequireThread();
        string id = row.GetProperty(propertyName: "Id").GetString() ?? "";
        ImmutableArray<string> nodes = art.Plant(row: row);
        string name = NodeName(prefix: "Plant", id: id);
        if (_groups.Group(name: name, key: string.Join(separator: "|", values: nodes)) is { } group)
        {
            DrawNodes(group: group, art: art, nodes: nodes);
        }

        _groups.Place(name: name, position: new Vector2(x: scene.Local(x: 0), y: Scene.Ground));
        _drawn.Add(item: id + ":stock-" + Math.Max(val1: 0, val2: nodes.Length - 1).ToString(
                provider: CultureInfo.InvariantCulture));
    }

    /// <summary>
    /// Draws a standing portal's authored back and front, or the final frame of its destroying clip. While that clip
    /// plays, the campaign view draws the portal alone.
    /// </summary>
    private void ProjectPortal(JsonElement row, Art art, Scene scene)
    {
        _gateway.RequireThread();
        if (PortalStage.Of(health: row.GetProperty(propertyName: "Health").GetDecimal(),
                maximum: row.GetProperty(propertyName: "Maximum").GetDecimal(),
                destroyedAt: row.GetProperty(propertyName: "DestroyedAt") is { ValueKind: JsonValueKind.Number } time
                        ? time.GetInt64() : null, elapsed: scene.Elapsed) is { Stage: "Destroying" })
        {
            return;
        }

        string id = row.GetProperty(propertyName: "Id").GetString() ?? "";
        CampPortalArt portal = art.Portal(row: row);
        string name = NodeName(prefix: "Portal", id: id);
        if (portal.Ruin is { } ruin)
        {
            if (_groups.Group(name: name, key: ruin.Id) is { } group)
            {
                DrawCommon(group: group, sprite: ruin);
            }

            _groups.Place(name: name, position: new Vector2(x: scene.Local(x: row.GetProperty(propertyName: "X")
                    .GetDecimal()), y: Scene.Ground));
            _drawn.Add(item: id + ":" + ruin.Id);
            return;
        }

        if (_groups.Group(name: name, key: "active") is { } active)
        {
            DrawNodes(group: active, art: art, nodes: portal.Nodes);
        }

        _groups.Place(name: name, position: new Vector2(x: scene.Local(x: 0), y: Scene.Ground));
        _drawn.Add(item: id + ":active");
    }

    /// <summary>Draws a living animal's sprite or its moving clip frame, flipped by Facing.</summary>
    private void ProjectAnimal(JsonElement row, Art art, Scene scene)
    {
        _gateway.RequireThread();
        string id = row.GetProperty(propertyName: "Id").GetString() ?? "";
        CampArtSprite sprite = art.Animal(row: row, elapsed: scene.Elapsed);
        string name = NodeName(prefix: "Animal", id: id);
        if (_groups.Group(name: name, key: sprite.Id + (sprite.Flip ? "|flip" : "")) is { } group)
        {
            DrawCommon(group: group, sprite: sprite);
        }

        _groups.Place(name: name, position: new Vector2(x: scene.Local(x: row.GetProperty(propertyName: "X")
                .GetDecimal()), y: Scene.Ground));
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
        if (_groups.Group(name: name, key: sprite.Id) is { } group)
        {
            DrawCommon(group: group, sprite: sprite);
        }

        _groups.Place(name: name, position: new Vector2(x: scene.Local(x: row.GetProperty(propertyName: "X")
                .GetDecimal()), y: scene.Height(y: row.GetProperty(propertyName: "Y").GetDecimal())));
        _drawn.Add(item: id + ":" + sprite.Id + ":layer-" + _root.GetNode<Node2D>(path: name).GetChild<Sprite2D>(idx: 0)
                .ZIndex.ToString(provider: CultureInfo.InvariantCulture));
    }

    /// <summary>
    /// Draws an archer at its post as a survivor with a bow (<see cref="CampArcher"/>): it aims at its target
    /// actor when one resolves, and a new arrow first seen near the post plays the release. A main-building archer
    /// stands on its watch platform (the left one mirrored), drawn at the post as the camp root's first child: behind
    /// every other camp sprite of its layer.
    /// </summary>
    private void ProjectGuard(JsonElement row, Art art, Scene scene, ImmutableArray<Site> sites,
            ImmutableArray<(long Id, decimal X, decimal Height)> arrows,
            Dictionary<string, (double X, double Y)> actors)
    {
        _gateway.RequireThread();
        CampGuardPost post = art.Post(guard: row, sites: sites);
        if (post.Platform is { } platform)
        {
            string stand = NodeName(prefix: "Platform", id: post.Slot);
            if (_groups.Group(name: stand, key: platform.Key) is { } under)
            {
                _root.MoveChild(childNode: under, toIndex: 0);
                DrawLayers(group: under, art: art, part: platform);
            }

            _groups.Place(name: stand, position: new Vector2(x: scene.Local(x: post.X), y: Scene.Ground));
        }

        string? target = row.GetProperty(propertyName: "TargetId").GetString();
        (double X, double Y)? aim = target is not null && actors.TryGetValue(key: target,
                value: out (double X, double Y) at) ? at : null;
        if (_archers.Show(name: NodeName(prefix: "Guard", id: post.Slot), post: post, ground: scene.GroundY,
                target: aim, released: art.Released(post: post, arrows: arrows), elapsed: scene.Elapsed,
                at: new Vector2(x: scene.Local(x: post.X), y: Scene.Ground - post.Height)))
        {
            _drawn.Add(item: post.Slot + ":" + RigBodies.Survivor);
        }
    }

    /// <summary>
    /// Draws a part's <see cref="CampArtLayout.Layers"/> into a group. A mirrored layer is flipped inside its drawn
    /// box: the sprite's origin moves to the box's right edge and its art runs leftward from there. A hall has its
    /// dark inside behind it.
    /// </summary>
    private void DrawLayers(Node2D group, Art art, CampArtPart part)
    {
        _gateway.RequireThread();
        foreach (CampArtLayer layer in CampArtLayout.Layers(model: art.Model, part: part))
        {
            double x = layer.Mirrored ? layer.X + layer.Width : layer.X;
            Sprite2D sprite = Sprite(parent: group, texture: _assets.Part(pack: layer.Pack, key: layer.Key),
                    position: new Vector2(x: (float)x, y: (float)layer.Y), facing: layer.Mirrored ? -1 : 1,
                    scale: (float)layer.Scale);
            _assets.AddInside(layer: layer, facade: sprite);
        }
    }

    /// <summary>
    /// Draws authored map nodes as their <see cref="CampArtLayout.Nodes"/> layers (scaled about the base), with their
    /// z and rotation.
    /// </summary>
    private void DrawNodes(Node2D group, Art art, ImmutableArray<string> nodes)
    {
        _gateway.RequireThread();
        foreach (CampArtLayer layer in CampArtLayout.Nodes(model: art.Model, ids: nodes))
        {
            Sprite2D sprite = Sprite(parent: group, texture: _assets.Part(pack: layer.Pack, key: layer.Key),
                    position: new Vector2(x: (float)layer.X, y: (float)layer.Y), facing: 1, scale: (float)layer.Scale);
            sprite.Rotation = (float)layer.Rotation;
            sprite.ZIndex = layer.Z;
        }
    }

    /// <summary>
    /// Draws a common sprite at its species factor and its registration offset from the ground contact (scaled by
    /// the same factor, so its feet stay on the ground), flipped by facing.
    /// </summary>
    private void DrawCommon(Node2D group, CampArtSprite sprite)
    {
        _gateway.RequireThread();
        float scale = (float)CampArtScale.Pixels(factor: sprite.Factor);
        int facing = sprite.Flip ? -1 : 1;
        Sprite2D drawn = Sprite(parent: group, texture: _assets.Common(spriteId: sprite.Id), position: new Vector2(
                x: (float)(facing * sprite.OffsetX * scale), y: (float)(sprite.OffsetY * scale)), facing: facing,
                scale: scale);
        drawn.ZIndex = sprite.Z;
    }

    /// <summary>
    /// Adds a nearest-filtered, top-left sprite at a scale in world pixels per art pixel, mirrored for facing -1.
    /// </summary>
    private Sprite2D Sprite(Node2D parent, AtlasTexture texture, Vector2 position, int facing, float scale)
    {
        _gateway.RequireThread();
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

    private static ImmutableArray<JsonElement> Rows(JsonElement world, string name)
    {
        return world.TryGetProperty(propertyName: name, value: out JsonElement rows)
                && rows.ValueKind is JsonValueKind.Array ? [.. rows.EnumerateArray()] : [];
    }
}
