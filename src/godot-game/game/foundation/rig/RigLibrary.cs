using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Physics;
using KingdomZombies.Inspection;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Rig;

/// <summary>
/// The generated rig scenes of the humanoid bodies, loaded once and shared by every actor that wears them, and the
/// texture of a flying arrow. The rigs are drawn smaller than their sheets, so the sheets need mipmaps: when a
/// project copy was imported without the tracked import settings, the library builds them itself. Loaded scenes and
/// textures belong to the engine's resource cache and are shared with every other holder (the inventory figure
/// among them), so the library only drops them; it disposes just the copies it built.
/// </summary>
internal sealed class RigLibrary : IDisposable
{
    public void Dispose()
    {
        _gateway.RequireThread();
        _scenes.Clear();
        foreach (ImageTexture? sheet in _sheets.Values)
        {
            sheet?.Dispose();
        }

        _sheets.Clear();
        _arrowCopy?.Dispose();
        _arrowCopy = null;
        _arrow = null;
    }

    internal RigLibrary(MainThreadGateway gateway)
    {
        _gateway = gateway;
    }

    internal Texture2D Arrow
    {
        get
        {
            _gateway.RequireThread();
            if (_arrow is null)
            {
                Texture2D loaded = HubResources.Keep(resource: ResourceLoader.Load<Texture2D>(
                        path: "res://" + RigBodies.ArrowPath))
                        ?? throw new InvalidDataException(message: "RIG_ARROW_MISSING");
                _arrowCopy = Smooth(sheet: loaded);
                _arrow = _arrowCopy ?? loaded;
            }

            return _arrow;
        }
    }

    /// <summary>Gets how many bodies are loaded.</summary>
    internal int Loaded => _scenes.Count;

    /// <summary>
    /// Loads every body. The load of one stops the game for up to 0.1 s, so all of them load while a run is prepared
    /// and not when the first zombie of a kind comes near.
    /// </summary>
    internal void LoadAll()
    {
        _gateway.RequireThread();
        foreach (string body in RigBodies.All)
        {
            _ = Facts(body: body);
        }
    }

    /// <summary>
    /// Gets the numbers of a body without an actor: its offset is 0. They are read once.
    /// </summary>
    internal RigFacts Facts(string body)
    {
        _gateway.RequireThread();
        if (!_facts.TryGetValue(key: body, value: out RigFacts? facts))
        {
            Node2D rig = Instantiate(body: body);
            facts = Read(rig: rig);
            _shapes.Add(key: body, value: Shape(rig: rig));
            _outlines.Add(key: body, value: RigOutlines.Read(rig: rig, gateway: _gateway));
            rig.Free();
            _facts.Add(key: body, value: facts);
        }

        return facts;
    }

    /// <summary>Gets the measures with which a dead body falls.</summary>
    internal RagdollShape Shape(string body)
    {
        _ = Facts(body: body);
        return _shapes[body];
    }

    /// <summary>Gets the outlines of what a body can hold in its hands or carry on its back, by layer.</summary>
    internal IReadOnlyDictionary<string, ImmutableArray<(double x, double y)>> Outlines(string body)
    {
        _ = Facts(body: body);
        return _outlines[body];
    }

    /// <summary>
    /// Gets a pose in which a body lies whose fall nobody saw. The offset chooses it; the worn spots are those of the
    /// pack on its back.
    /// </summary>
    internal RagdollPose Resting(string body, double offset, string? pack, ImmutableArray<GroundContact> worn)
    {
        return _resting.Of(body: body, shape: Shape(body: body), offset: offset, pack: pack, worn: worn);
    }

    internal Node2D Instantiate(string body)
    {
        _gateway.RequireThread();
        if (!_scenes.TryGetValue(key: body, value: out PackedScene? scene))
        {
            string path = RigBodies.ScenePath(body: body);
            scene = HubResources.Keep(resource: ResourceLoader.Load<PackedScene>(path: "res://" + path))
                    ?? throw new InvalidDataException(message: "RIG_SCENE_MISSING " + path);
            _scenes.Add(key: body, value: scene);
        }

        Node2D rig = scene.Instantiate<Node2D>();
        rig.Name = "Rig";
        Polygon2D[] layers = [.. rig.GetNode<Node2D>(path: "Art").GetChildren().OfType<Polygon2D>()];
        if (!_sheets.TryGetValue(key: body, value: out ImageTexture? sheet))
        {
            sheet = layers.Length > 0 ? Smooth(sheet: layers[0].Texture) : null;
            _sheets.Add(key: body, value: sheet);
        }

        if (sheet is not null)
        {
            foreach (Polygon2D layer in layers)
            {
                layer.Texture = sheet;
            }
        }

        return rig;
    }

    /// <summary>Makes a copy of a sheet that is drawn smaller than it is; none when it needs no copy.</summary>
    internal static ImageTexture? Smooth(Texture2D sheet)
    {
        using Image image = sheet.GetImage();
        if (image.HasMipmaps() || image.IsCompressed() || image.GenerateMipmaps() is not Error.Ok)
        {
            return null;
        }

        return ImageTexture.CreateFromImage(image: image);
    }

    private readonly MainThreadGateway _gateway;
    private readonly Dictionary<string, PackedScene> _scenes = new(comparer: StringComparer.Ordinal);
    private readonly Dictionary<string, ImageTexture?> _sheets = new(comparer: StringComparer.Ordinal);
    private readonly Dictionary<string, RigFacts> _facts = new(comparer: StringComparer.Ordinal);
    private readonly Dictionary<string, RagdollShape> _shapes = new(comparer: StringComparer.Ordinal);
    private readonly Dictionary<string, Dictionary<string, ImmutableArray<(double x, double y)>>> _outlines =
            new(comparer: StringComparer.Ordinal);
    private readonly RestingPoses _resting = new();
    private Texture2D? _arrow;
    private ImageTexture? _arrowCopy;

    private static RigFacts Read(Node2D rig)
    {
        float[] pack = rig.GetMeta(name: "bag_front").AsFloat32Array();
        float[] held = rig.GetMeta(name: "windup_heavy").AsFloat32Array();
        return new RigFacts
        {
            Walk = Cycle(rig: rig, gait: "walk"),
            Jog = Cycle(rig: rig, gait: "jog"),
            Run = Cycle(rig: rig, gait: "run"),
            Back = Cycle(rig: rig, gait: "back"),
            Punch = Number(rig: rig, key: "contact_punch"),
            Thrust = Number(rig: rig, key: "contact_thrust"),
            Swing = Number(rig: rig, key: "contact_swing"),
            DrawnPunch = Number(rig: rig, key: "windup_punch"),
            DrawnThrust = Number(rig: rig, key: "windup_thrust"),
            DrawnSwing = Number(rig: rig, key: "windup_swing"),
            Held = (held[0], held[1]),
            Heavy = Number(rig: rig, key: "contact_heavy"),
            Chamber = Number(rig: rig, key: "windup_kick"),
            Kick = Number(rig: rig, key: "contact_kick"),
            Second = Number(rig: rig, key: "contact_second"),
            PackFront = pack[0],
            PackBack = pack[1],
            Digs = [.. rig.GetMeta(name: "contact_forage").AsFloat32Array()],
            Offset = 0,
        };
    }

    private static RagdollShape Shape(Node2D rig)
    {
        ImmutableArray<(double x, double y)>.Builder joints = ImmutableArray.CreateBuilder<(double x, double y)>();
        ImmutableArray<GroundContact>.Builder spots = ImmutableArray.CreateBuilder<GroundContact>();
        var bones = new List<Node>();
        for (int index = 0; index < RagdollBone.All.Length; index++)
        {
            RagdollBone bone = RagdollBone.All[index];
            Node parent = bone.Parent < 0 ? rig.GetNode(path: "Skeleton") : bones[bone.Parent];
            Bone2D node = parent.GetNode<Bone2D>(path: bone.Name);
            bones.Add(item: node);
            joints.Add(item: (node.Rest.Origin.X, node.Rest.Origin.Y));
            string flesh = "flesh_" + bone.Name;
            float[] values = rig.HasMeta(name: flesh) ? rig.GetMeta(name: flesh).AsFloat32Array() : [];
            foreach (float[] spot in values.Chunk(size: 3))
            {
                spots.Add(item: new GroundContact(body: index, x: spot[0], y: spot[1], radius: spot[2]));
            }
        }

        return new RagdollShape(joints: joints.ToImmutable(), spots: spots.ToImmutable());
    }

    private static RigCycle Cycle(Node2D rig, string gait)
    {
        float[] steps = rig.GetMeta(name: "steps_" + gait).AsFloat32Array();
        return new RigCycle(stride: Number(rig: rig, key: "stride_" + gait) / RigNames.RigPixelsPerUnit,
                near: steps[0], far: steps[2]);
    }

    private static double Number(Node2D rig, string key)
    {
        return rig.GetMeta(name: key).AsDouble();
    }
}
