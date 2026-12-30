using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Foundation.Camp.Cues;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Cloth.Drawing;
using KingdomZombies.Foundation.Fight.Drawing;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Rig;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.World;

/// <summary>Owns native nodes for the latest complete public appearance frame.</summary>
internal sealed class FoundationAppearance : IDisposable
{
    public void Dispose()
    {
        _gateway.RequireThread();
        _crowd.Dispose();
        _arrows.Clear();
        _root.GetParent().RemoveChild(node: _root);
        _root.QueueFree();
        _stuck.Dispose();
        _cloth.Dispose();
        _ground.Dispose();
        _camp.Dispose();
        _assets.Dispose();
    }

    internal FoundationAppearance(Node2D world, MainThreadGateway gateway, FightEffects fight)
    {
        gateway.RequireThread();
        _gateway = gateway;
        _timeline = new AppearanceTimeline(drawn: fight.Pause.Drawn);
        _assets = new FoundationAppearanceAssets(gateway: gateway);
        _assets.Rigs.LoadAll();
        _stuck = new FoundationStuckArrows(world: world, gateway: gateway);
        _ground = new FoundationGroundItems(world: world, gateway: gateway, rigs: _assets.Rigs);
        _root = new Node2D { Name = "RunAppearance", ZIndex = ActorsZ };
        world.AddChild(node: _root);
        _crowd = new FoundationAppearanceCrowd(root: _root, gateway: gateway, assets: _assets, beats: Beats,
                fight: fight);
        _camp = new FoundationCampWorld(world: world, gateway: gateway, assets: _assets);
        _cloth = new FoundationCampCloth(world: world, gateway: gateway);
    }

    internal EquipmentProjectionFrame? Frame => _cursor.Current;

    /// <summary>Gets the state that shows, which on a guest is a little older than the newest one.</summary>
    internal EquipmentProjectionFrame? Drawn => _timeline.Drawn;

    /// <summary>Gets the audible moments of the motion in the last projection, for the character sounds.</summary>
    internal RigBeats Beats { get; } = new();

    /// <summary>Gets how many figures exist, move, lie still and wait for reuse, for the frame record.</summary>
    internal CrowdReport Crowd => _crowd.Report;

    /// <summary>Gets the camp produced-art catalog once camp rows were projected, otherwise null.</summary>
    internal CampArtCatalog? Art => _campSeen ? _assets.CampArt() : null;

    /// <summary>Gets the drawn camp art (<c>{id}:{partKey}</c>) once camp rows were projected, or null.</summary>
    internal IReadOnlyList<string>? CampArt => _campSeen ? _camp.Drawn : null;

    /// <summary>
    /// Applies current state. The local character is the first to get its figure, in the first call that has it near
    /// the camera; the others near the camera follow over the next calls, which leaves a network poll between them.
    /// </summary>
    internal void Project(FoundationRunReadback readback, string? local, (double x, double y)? aim)
    {
        _gateway.RequireThread();
        Beats.Begin();
        if (readback.World is { } world)
        {
            _ = _cursor.Install(revision: readback.Roster.Revision, world: world);
            _authority.Judge(world: world, local: local);
            _works.Clear();
            _prey = ArcherSight.Prey(world: world);
            if (world.TryGetProperty(propertyName: "Sites", value: out JsonElement sites)
                    && sites.ValueKind is JsonValueKind.Array)
            {
                _campSeen = true;
                _camp.Project(world: world, elapsed: world.GetProperty(propertyName: "Elapsed").GetInt64(),
                        newest: _cursor.Current);
                Works(world: world);
            }
        }

        if (_cursor.Current is not { } newest)
        {
            return;
        }

        EquipmentProjectionFrame frame = _timeline.Next(newest: newest, now: Time.GetTicksUsec() / 1000.0,
                direct: _authority.Direct);
        _crowd.Project(frame: frame, own: local, aim: aim, works: _works, prey: _prey);
        ProjectArrows(frame: frame);
        _stuck.Project(frame: frame, world: readback.World);
        if (_campSeen && readback.World is { } camp)
        {
            _cloth.Project(world: camp, art: _assets.CampArt, frame: frame);
        }
        _ground.Project(frame: frame, world: readback.World, revision: readback.Roster.Revision,
                camera: _crowd.Camera(frame: frame));
    }

    /// <summary>Gets the clip in which the figure of a character falls, for the thud of its fall.</summary>
    internal string? FallClip(EquipmentProjectionSubject subject)
    {
        _gateway.RequireThread();
        return _crowd.FallClip(subject: subject);
    }

    /// <summary>The layer of the characters in <c>content/world/map.json</c>.</summary>
    private const int ActorsZ = 5;

    /// <summary>The layer of arrows in flight: in front of the characters and of the world.</summary>
    private const int ArrowsZ = 46;

    private readonly Node2D _root;
    private readonly MainThreadGateway _gateway;
    private readonly FoundationAppearanceAssets _assets;
    private readonly ActorNodeAppearanceCursor _cursor = new();
    private readonly FoundationAppearanceCrowd _crowd;
    private readonly Dictionary<long, Sprite2D> _arrows = [];
    private readonly Dictionary<string, string> _works = new(comparer: StringComparer.Ordinal);
    private readonly FoundationCampWorld _camp;
    private readonly FoundationCampCloth _cloth;
    private readonly AppearanceTimeline _timeline;
    private readonly FoundationStuckArrows _stuck;
    private readonly FoundationGroundItems _ground;
    private ImmutableDictionary<string, (double x, double y)> _prey = [];
    private bool _campSeen;
    private readonly AppearanceAuthority _authority = new();

    /// <summary>Chooses each actor's work-special action (AN-11 to AN-13); malformed rows pose none.</summary>
    private void Works(JsonElement world)
    {
        try
        {
            CampArtCatalog art = _assets.CampArt();
            var rows = new CampWorkRows(world: world);
            foreach (JsonElement actor in world.GetProperty(propertyName: "Actors").EnumerateArray())
            {
                string id = actor.GetProperty(propertyName: "Id").GetString() ?? "";
                if (FoundationCampCueState.WorkAction(rows: rows, survivorId: id, art: art) is { } action)
                {
                    _works[id] = action;
                }
            }
        }
        catch (Exception error) when (error is InvalidDataException or KeyNotFoundException
                or InvalidOperationException)
        {
            _works.Clear();
        }
    }

    private void ProjectArrows(EquipmentProjectionFrame frame)
    {
        _gateway.RequireThread();
        EquipmentProjectionArrow[] arrows = [.. frame.Arrows.Where(predicate: arrow => arrow.Type is not "Spit")];
        foreach (EquipmentProjectionArrow arrow in arrows)
        {
            if (!_arrows.TryGetValue(key: arrow.Id, value: out Sprite2D? node))
            {
                node = new Sprite2D
                {
                    Name = "Arrow_" + arrow.Id.ToString(provider: CultureInfo.InvariantCulture),
                    Texture = _assets.Rigs.Arrow,
                    TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
                    Scale = new Vector2(x: 0.125f, y: 0.125f),
                    ZIndex = ArrowsZ - ActorsZ,
                };
                _root.AddChild(node: node);
                _arrows.Add(key: arrow.Id, value: node);
            }

            node.Position = FoundationAppearanceCrowd.Point(frame: frame, position: arrow.At, gateway: _gateway);
            node.Rotation = (float)Math.Atan2(y: -arrow.Velocity.y, x: arrow.Velocity.x);
        }

        var flying = arrows.Select(selector: arrow => arrow.Id).ToHashSet();
        foreach (long id in _arrows.Keys.Where(predicate: id => !flying.Contains(item: id)).ToArray())
        {
            Sprite2D node = _arrows[id];
            _root.RemoveChild(node: node);
            node.QueueFree();
            _ = _arrows.Remove(key: id);
        }
    }
}
