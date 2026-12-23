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
        _cast.Clear();
        _arrows.Clear();
        _root.GetParent().RemoveChild(node: _root);
        _root.QueueFree();
        _stuck.Dispose();
        _camp.Dispose();
        _assets.Dispose();
    }

    internal FoundationAppearance(Node2D world, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        _gateway = gateway;
        _assets = new FoundationAppearanceAssets(gateway: gateway);
        _stuck = new FoundationStuckArrows(world: world, gateway: gateway);
        _root = new Node2D { Name = "RunAppearance", ZIndex = ActorsZ };
        world.AddChild(node: _root);
        _cast = new AppearanceCast<FoundationActorArt>(create: Create, fall: (art, corpse) =>
                art.Rename(name: FoundationActorNode.Name(actorId: corpse.Id)));
        _camp = new FoundationCampWorld(world: world, gateway: gateway, assets: _assets);
    }

    internal EquipmentProjectionFrame? Frame => _cursor.Current;

    /// <summary>Gets the state that shows, which on a guest is a little older than the newest one.</summary>
    internal EquipmentProjectionFrame? Drawn => _timeline.Drawn;

    /// <summary>Gets the audible moments of the motion in the last projection, for the character sounds.</summary>
    internal RigBeats Beats { get; } = new();

    /// <summary>Gets how many figures exist, move, lie still and wait for reuse, for the frame record.</summary>
    internal CrowdReport Crowd { get; } = new();

    /// <summary>Gets the camp produced-art catalog once camp rows were projected, otherwise null.</summary>
    internal CampArtCatalog? Art => _campSeen ? _assets.CampArt() : null;

    /// <summary>Gets the drawn camp art (<c>{id}:{partKey}</c>) once camp rows were projected, or null.</summary>
    internal IReadOnlyList<string>? CampArt => _campSeen ? _camp.Drawn : null;

    /// <summary>
    /// Applies current state. The local character has its figure from the first call on; the others follow one per
    /// call, which leaves a network poll between them.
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
                _camp.Project(world: world, elapsed: world.GetProperty(propertyName: "Elapsed").GetInt64());
                Works(world: world);
            }
        }

        if (_cursor.Current is not { } newest)
        {
            return;
        }

        EquipmentProjectionFrame frame = _timeline.Next(newest: newest, now: Time.GetTicksUsec() / 1000.0,
                direct: _authority.Direct);
        _cast.Follow(frame: frame, own: local);
        foreach (EquipmentProjectionSubject subject in frame.Actors.Concat(second: frame.Corpses))
        {
            Show(subject: subject, frame: frame, cursor: StringComparer.Ordinal.Equals(x: subject.Id, y: local)
                    ? aim : null);
        }

        ProjectArrows(frame: frame);
        _stuck.Project(frame: frame, world: readback.World);
    }

    /// <summary>The layer of the characters in <c>content/world/map.json</c>.</summary>
    private const int ActorsZ = 5;

    /// <summary>The layer of arrows in flight: in front of the characters and of the world.</summary>
    private const int ArrowsZ = 46;

    /// <summary>
    /// What a survivor adds to that layer. A survivor stands in front of the rocks of a portal, while a zombie
    /// comes out from behind them.
    /// </summary>
    private const int SurvivorZ = 2;

    private readonly Node2D _root;
    private readonly MainThreadGateway _gateway;
    private readonly FoundationAppearanceAssets _assets;
    private readonly ActorNodeAppearanceCursor _cursor = new();
    private readonly AppearanceCast<FoundationActorArt> _cast;
    private readonly Dictionary<long, Sprite2D> _arrows = [];
    private readonly Dictionary<string, string> _works = new(comparer: StringComparer.Ordinal);
    private readonly FoundationCampWorld _camp;
    private readonly AppearanceTimeline _timeline = new();
    private readonly FoundationStuckArrows _stuck;
    private ImmutableDictionary<string, (double x, double y)> _prey = [];
    private bool _campSeen;
    private readonly AppearanceAuthority _authority = new();

    private FoundationActorArt Create(EquipmentProjectionSubject subject)
    {
        _gateway.RequireThread();
        var node = new Node2D { Name = FoundationActorNode.Name(actorId: subject.Id) };
        _root.AddChild(node: node);
        return new FoundationActorArt(root: node, gateway: _gateway, assets: _assets, body: subject.Body);
    }

    /// <summary>Chooses each actor's work-special action (AN-11 to AN-13); malformed rows pose none.</summary>
    private void Works(JsonElement world)
    {
        try
        {
            CampArtCatalog art = _assets.CampArt();
            foreach (JsonElement actor in world.GetProperty(propertyName: "Actors").EnumerateArray())
            {
                string id = actor.GetProperty(propertyName: "Id").GetString() ?? "";
                if (FoundationCampCueState.WorkAction(world: world, survivorId: id, art: art) is { } action)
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

    /// <summary>Shows a character or a body; the cursor is the live pointer of the local one.</summary>
    private void Show(EquipmentProjectionSubject subject, EquipmentProjectionFrame frame,
            (double x, double y)? cursor)
    {
        _gateway.RequireThread();
        if (_cast.Find(subject: subject) is not { } art)
        {
            return;
        }

        art.Apply(subject: subject, elapsed: frame.Elapsed, at: Point(frame: frame, position: subject.At),
                cursor: cursor, work: _works.GetValueOrDefault(key: subject.Id),
                target: ArcherSight.For(archer: subject, frame: frame, prey: _prey),
                layer: subject.Hostile ? 0 : SurvivorZ);
        foreach (RigBeat beat in art.Beats)
        {
            Beats.Add(actor: subject, beat: beat);
        }
    }

    private void ProjectArrows(EquipmentProjectionFrame frame)
    {
        _gateway.RequireThread();
        foreach (EquipmentProjectionArrow arrow in frame.Arrows)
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

            node.Position = Point(frame: frame, position: arrow.At);
            node.Rotation = (float)Math.Atan2(y: -arrow.Velocity.y, x: arrow.Velocity.x);
        }

        foreach (long id in _arrows.Keys.Where(predicate: id => !frame.Arrows.Any(predicate: arrow =>
                arrow.Id == id)).ToArray())
        {
            Sprite2D node = _arrows[id];
            _root.RemoveChild(node: node);
            node.QueueFree();
            _ = _arrows.Remove(key: id);
        }
    }

    private Vector2 Point(EquipmentProjectionFrame frame, (double x, double y) position)
    {
        _gateway.RequireThread();
        return new Vector2(x: (float)((position.x - frame.Origin) * 16 / 1000),
                y: 540 - (float)((position.y - frame.Ground) * 16 / 1000));
    }
}
