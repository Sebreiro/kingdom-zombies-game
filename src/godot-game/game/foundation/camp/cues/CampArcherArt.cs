using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.World;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Camp.Cues;

/// <summary>
/// The camp archers' characters under the camp world root, one per guard slot, reconciled once per frame like the
/// survivors: at most one new archer is built in a frame (beside the survivors' own limit), and an archer whose row is
/// gone is freed. Main thread only.
/// </summary>
internal sealed class CampArcherArt
{
    internal CampArcherArt(Node2D root, MainThreadGateway gateway, FoundationAppearanceAssets assets)
    {
        gateway.RequireThread();
        _root = root;
        _gateway = gateway;
        _assets = assets;
    }

    /// <summary>Starts a frame: no archer is shown yet.</summary>
    internal void Begin()
    {
        _gateway.RequireThread();
        _present.Clear();
        _built = false;
    }

    /// <summary>
    /// Shows the archer of a post at its place on the screen; false while its character still waits to be built.
    /// </summary>
    internal bool Show(string name, CampGuardPost post, decimal ground, (double X, double Y)? target, bool released,
            long elapsed, Vector2 at)
    {
        _gateway.RequireThread();
        _ = _present.Add(item: name);
        if (!_poses.TryGetValue(key: name, value: out CampArcher? pose))
        {
            pose = new CampArcher();
            _poses.Add(key: name, value: pose);
        }

        EquipmentProjectionSubject subject = pose.Subject(post: post, ground: ground, target: target,
                released: released, elapsed: elapsed);
        if (!_art.TryGetValue(key: name, value: out FoundationActorArt? art))
        {
            if (_built)
            {
                return false;
            }

            _built = true;
            var node = new Node2D { Name = name };
            _root.AddChild(node: node);
            art = new FoundationActorArt(root: node, gateway: _gateway, assets: _assets, body: subject.Body);
            _art.Add(key: name, value: art);
        }

        art.Apply(subject: subject, elapsed: elapsed, at: at, cursor: null, layer: CampWorldLayer.Ground);
        return true;
    }

    /// <summary>Frees every archer no row showed this frame.</summary>
    internal void Prune()
    {
        _gateway.RequireThread();
        foreach (string name in _poses.Keys.Where(predicate: name => !_present.Contains(item: name)).ToArray())
        {
            _ = _poses.Remove(key: name);
            if (_art.Remove(key: name, value: out FoundationActorArt? art))
            {
                art.Dispose();
            }
        }
    }

    /// <summary>Frees every archer.</summary>
    internal void Clear()
    {
        _gateway.RequireThread();
        Begin();
        Prune();
    }

    private readonly Node2D _root;
    private readonly MainThreadGateway _gateway;
    private readonly FoundationAppearanceAssets _assets;
    private readonly Dictionary<string, CampArcher> _poses = new(comparer: StringComparer.Ordinal);
    private readonly Dictionary<string, FoundationActorArt> _art = new(comparer: StringComparer.Ordinal);
    private readonly HashSet<string> _present = new(comparer: StringComparer.Ordinal);
    private bool _built;
}
