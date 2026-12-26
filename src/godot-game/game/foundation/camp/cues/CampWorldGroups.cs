using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Camp.Cues;

/// <summary>
/// The camp world presenter's named node groups under its root, reconciled once per frame: a group is redrawn only
/// when its drawn key changes, and every group no row touched in a frame is freed. Main thread only.
/// </summary>
internal sealed class CampWorldGroups
{
    internal CampWorldGroups(Node2D root, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        _root = root;
        _gateway = gateway;
    }

    /// <summary>Starts a frame: no group is touched yet.</summary>
    internal void Begin()
    {
        _gateway.RequireThread();
        _present.Clear();
    }

    /// <summary>
    /// Gets the named group, created when missing; when its drawn key changed its sprites are cleared and the group
    /// is returned for redrawing, otherwise null. Every group touched this frame is kept by <see cref="Prune"/>.
    /// </summary>
    internal Node2D? Group(string name, string key)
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

    /// <summary>Moves a named group, when it exists, to a position and a layer under the root.</summary>
    internal void Place(string name, Vector2 position, int layer = CampWorldLayer.Structures)
    {
        _gateway.RequireThread();
        if (_groups.TryGetValue(key: name, value: out Node2D? group))
        {
            group.Position = position;
            group.ZIndex = layer;
        }
    }

    /// <summary>Frees every group no row drew this frame.</summary>
    internal void Prune()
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

    /// <summary>Forgets every group; the root that owns their nodes is freed by the presenter.</summary>
    internal void Clear()
    {
        _gateway.RequireThread();
        _groups.Clear();
        _keys.Clear();
        _present.Clear();
    }

    private readonly Node2D _root;
    private readonly MainThreadGateway _gateway;
    private readonly Dictionary<string, Node2D> _groups = new(comparer: StringComparer.Ordinal);
    private readonly Dictionary<string, string> _keys = new(comparer: StringComparer.Ordinal);
    private readonly HashSet<string> _present = new(comparer: StringComparer.Ordinal);
}
