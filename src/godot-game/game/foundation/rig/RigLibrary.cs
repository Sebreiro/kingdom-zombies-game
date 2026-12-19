using System;
using System.Collections.Generic;
using System.IO;
using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Rig;

/// <summary>
/// The generated rig scenes of the humanoid bodies, loaded once and shared by every actor that wears them, and the
/// texture of a flying arrow.
/// </summary>
internal sealed class RigLibrary : IDisposable
{
    public void Dispose()
    {
        _gateway.RequireThread();
        foreach (PackedScene scene in _scenes.Values)
        {
            scene.Dispose();
        }

        _scenes.Clear();
        _arrow?.Dispose();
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
            return _arrow ??= ResourceLoader.Load<Texture2D>(path: "res://" + RigBodies.ArrowPath)
                    ?? throw new InvalidDataException(message: "RIG_ARROW_MISSING");
        }
    }

    internal Node2D Instantiate(string body)
    {
        _gateway.RequireThread();
        if (!_scenes.TryGetValue(key: body, value: out PackedScene? scene))
        {
            string path = RigBodies.ScenePath(body: body);
            scene = ResourceLoader.Load<PackedScene>(path: "res://" + path)
                    ?? throw new InvalidDataException(message: "RIG_SCENE_MISSING " + path);
            _scenes.Add(key: body, value: scene);
        }

        Node2D rig = scene.Instantiate<Node2D>();
        rig.Name = "Rig";
        return rig;
    }

    private readonly MainThreadGateway _gateway;
    private readonly Dictionary<string, PackedScene> _scenes = new(comparer: StringComparer.Ordinal);
    private Texture2D? _arrow;
}
