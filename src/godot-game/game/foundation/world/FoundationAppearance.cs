using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Foundation.Camp.Cues;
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
        foreach (FoundationActorArt art in _actors.Values.Concat(second: _corpses.Values))
        {
            art.Dispose();
        }

        _actors.Clear();
        _corpses.Clear();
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
        _root = new Node2D { Name = "RunAppearance", ZIndex = 1, Visible = false };
        world.AddChild(node: _root);
        _camp = new FoundationCampWorld(world: world, gateway: gateway, assets: _assets);
    }

    internal EquipmentProjectionFrame? Frame => _cursor.Current;
    internal string? RetiredLocal { get; set; }

    /// <summary>Gets the audible moments of the motion in the last projection, for the character sounds.</summary>
    internal IReadOnlyList<(EquipmentProjectionSubject Actor, RigBeat Beat)> Beats => _beats;

    /// <summary>Gets the camp produced-art catalog once camp rows were projected, otherwise null.</summary>
    internal CampArtCatalog? Art => _campSeen ? _assets.CampArt() : null;

    /// <summary>Gets the drawn camp art (<c>{id}:{partKey}</c>) once camp rows were projected, or null.</summary>
    internal IReadOnlyList<string>? CampArt => _campSeen ? _camp.Drawn : null;

    /// <summary>Applies current state and leaves a network poll between new subject compositions.</summary>
    internal void Project(FoundationRunReadback readback, string? local, (double x, double y)? aim)
    {
        _gateway.RequireThread();
        _beats.Clear();
        if (readback.World is { } world)
        {
            _ = _cursor.Install(revision: readback.Roster.Revision, world: world);
            Judge(world: world, local: local);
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

        EquipmentProjectionFrame frame = _timeline.Next(newest: newest,
                milliseconds: _root.GetProcessDeltaTime() * 1000, direct: _direct);
        HandOver(frame: frame);
        int remaining = 1;
        ProjectActors(art: _actors, expected: frame.Actors, frame: frame, local: local, aim: aim,
                remaining: ref remaining);
        ProjectActors(art: _corpses, expected: frame.Corpses, frame: frame, local: null, aim: null,
                remaining: ref remaining);
        ProjectArrows(frame: frame);
        _stuck.Project(frame: frame, world: readback.World);
        if (!_root.Visible && _actors.Count == frame.Actors.Length && _corpses.Count == frame.Corpses.Length)
        {
            _root.Visible = true;
        }
    }

    private readonly Node2D _root;
    private readonly MainThreadGateway _gateway;
    private readonly FoundationAppearanceAssets _assets;
    private readonly ActorNodeAppearanceCursor _cursor = new();
    private readonly Dictionary<string, FoundationActorArt> _actors = new(comparer: StringComparer.Ordinal);
    private readonly Dictionary<string, FoundationActorArt> _corpses = new(comparer: StringComparer.Ordinal);
    private readonly Dictionary<long, Sprite2D> _arrows = [];
    private readonly Dictionary<string, string> _works = new(comparer: StringComparer.Ordinal);
    private readonly List<(EquipmentProjectionSubject Actor, RigBeat Beat)> _beats = [];
    private readonly FoundationCampWorld _camp;
    private readonly AppearanceTimeline _timeline = new();
    private ImmutableDictionary<string, (double x, double y)> _prey = [];
    private readonly FoundationStuckArrows _stuck;
    private bool _campSeen;
    private bool _direct = true;
    private string? _judged;

    /// <summary>
    /// Finds out once for every survivor of the local player whether this process is the host: the host's own player
    /// is bound as <c>local</c> in the public world, and a guest is not. Only a guest needs the timeline.
    /// </summary>
    private void Judge(JsonElement world, string? local)
    {
        if (local is null || StringComparer.Ordinal.Equals(x: local, y: _judged))
        {
            return;
        }

        foreach (JsonElement actor in world.GetProperty(propertyName: "Actors").EnumerateArray())
        {
            if (StringComparer.Ordinal.Equals(x: actor.GetProperty(propertyName: "Id").GetString(), y: local)
                    && actor.GetProperty(propertyName: "BindingId").GetString() is { } binding)
            {
                _judged = local;
                _direct = binding is "local";
                return;
            }
        }
    }

    /// <summary>Lets a new body go on with the art of the character that just died there.</summary>
    private void HandOver(EquipmentProjectionFrame frame)
    {
        _gateway.RequireThread();
        foreach (EquipmentProjectionSubject corpse in frame.Corpses)
        {
            if (_corpses.ContainsKey(key: corpse.Id))
            {
                continue;
            }

            string? id = _actors.Where(predicate: pair => pair.Value.Becomes(corpse: corpse)
                    && !frame.Actors.Any(predicate: actor => StringComparer.Ordinal.Equals(x: actor.Id, y: pair.Key)))
                    .Select(selector: pair => pair.Key).FirstOrDefault();
            if (id is not null && _actors.Remove(key: id, value: out FoundationActorArt? art))
            {
                art.Rename(name: FoundationActorNode.Name(actorId: corpse.Id));
                _corpses.Add(key: corpse.Id, value: art);
            }
        }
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

    private void ProjectActors(Dictionary<string, FoundationActorArt> art,
            IEnumerable<EquipmentProjectionSubject> expected, EquipmentProjectionFrame frame,
            string? local, (double x, double y)? aim, ref int remaining)
    {
        _gateway.RequireThread();
        var present = new HashSet<string>(comparer: StringComparer.Ordinal);
        foreach (EquipmentProjectionSubject subject in expected)
        {
            if (ReferenceEquals(objA: art, objB: _actors)
                    && StringComparer.Ordinal.Equals(x: subject.Id, y: RetiredLocal))
            {
                continue;
            }

            _ = present.Add(item: subject.Id);
            if (!art.TryGetValue(key: subject.Id, value: out FoundationActorArt? visual))
            {
                if (remaining <= 0)
                {
                    continue;
                }

                remaining--;
                var node = new Node2D { Name = FoundationActorNode.Name(actorId: subject.Id) };
                _root.AddChild(node: node);
                visual = new FoundationActorArt(root: node, gateway: _gateway, assets: _assets,
                        body: subject.Body);
                art.Add(key: subject.Id, value: visual);
            }

            visual.Apply(subject: subject, elapsed: frame.Elapsed, at: Point(frame: frame, position: subject.At),
                    cursor: StringComparer.Ordinal.Equals(x: subject.Id, y: local) ? aim : null,
                    work: _works.GetValueOrDefault(key: subject.Id),
                    target: ArcherSight.For(archer: subject, frame: frame, prey: _prey));
            foreach (RigBeat beat in visual.Beats)
            {
                _beats.Add(item: (subject, beat));
            }
        }

        foreach (string id in art.Keys.Where(predicate: id => !present.Contains(item: id)).ToArray())
        {
            art[id].Dispose();
            _ = art.Remove(key: id);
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
                    ZIndex = 45,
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
