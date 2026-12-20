using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Inspection.Rig;

/// <summary>
/// One rig shown in the hub. It poses the skeleton from a clip at an exact time, with the animation tree switched
/// off, and shows the worn and held layers that match the given slots and items. The rig node carries the shown
/// clip, time and layers as metadata. Nothing here follows the wall clock, so the same calls give the same picture.
/// </summary>
internal sealed class RigFigure
{
    internal RigFigure(Node parent, MainThreadGateway gateway, RigScenes scenes, string body)
    {
        gateway.RequireThread();
        _gateway = gateway;
        _rig = scenes.Instantiate(body: body);
        Node2D art = _rig.GetNodeOrNull<Node2D>(path: "Art")
                ?? throw new InvalidDataException(message: "RIG_ART " + body);
        _clips = _rig.GetNodeOrNull<AnimationPlayer>(path: "Clips")
                ?? throw new InvalidDataException(message: "RIG_CLIPS " + body);
        if (_rig.GetNodeOrNull<AnimationTree>(path: "Tree") is { } tree)
        {
            tree.Active = false;
        }

        _clips.Active = true;
        _clips.CallbackModeProcess = AnimationMixer.AnimationCallbackModeProcess.Manual;
        foreach (Polygon2D layer in art.GetChildren().OfType<Polygon2D>().Where(predicate: layer =>
                layer.HasMeta(name: "slot") && layer.HasMeta(name: "item")))
        {
            _layers.Add(item: (layer.GetMeta(name: "slot").AsString(), layer.GetMeta(name: "item").AsString(),
                    layer));
        }

        parent.AddChild(node: _rig);
        Pose(clip: Rest, seconds: 0);
        Wear(worn: []);
    }

    internal Node2D Node => _rig;

    internal string Shown => string.Join(separator: ",", values: _layers.Where(predicate: layer =>
            layer.Layer.Visible).Select(selector: layer => layer.Layer.Name.ToString()));

    internal static HashSet<(string Slot, string Item)> Worn(JsonElement equipment)
    {
        var worn = new HashSet<(string Slot, string Item)>();
        foreach (JsonProperty entry in equipment.EnumerateObject())
        {
            worn.Add(item: entry.Name is "crown" ? ("crown", "crown") : (entry.Name, entry.Value.GetString() ?? ""));
        }

        return worn;
    }

    internal string[] Clips()
    {
        _gateway.RequireThread();
        return [.. _clips.GetAnimationList().Where(predicate: clip => clip is not Rest)];
    }

    internal (string Slot, string Item)[] Slots()
    {
        return [.. _layers.Select(selector: layer => (layer.Slot, layer.Item)).Distinct()];
    }

    internal double Length(string clip)
    {
        _gateway.RequireThread();
        return Clip(clip: clip).Length;
    }

    internal void Pose(string clip, double seconds)
    {
        _gateway.RequireThread();
        double length = Clip(clip: clip).Length;
        if (!double.IsFinite(d: seconds) || seconds < 0 || seconds > length)
        {
            throw new InvalidDataException(message: "RIG_CLIP_TIME " + clip);
        }

        foreach ((string name, double time) in new[] { (Rest, 0.0), (clip, seconds) })
        {
            _clips.Play(name: name);
            _clips.Pause();
            _clips.Seek(seconds: time, update: true);
        }

        _rig.SetMeta(name: "clip", value: clip);
        _rig.SetMeta(name: "time", value: seconds);
    }

    internal void Wear(IReadOnlyCollection<(string Slot, string Item)> worn)
    {
        _gateway.RequireThread();
        foreach ((string slot, string item, Polygon2D layer) in _layers)
        {
            layer.Visible = worn.Contains(value: (slot, item));
        }

        _rig.SetMeta(name: "layers", value: Shown);
    }

    internal void Freeze()
    {
        _gateway.RequireThread();
        if (_frozen)
        {
            return;
        }

        _frozen = true;
        Node[] retired = [.. _layers.Where(predicate: layer => !layer.Layer.Visible).Select(selector: layer =>
                (Node)layer.Layer).Concat(second: _rig.GetChildren().Where(predicate: child =>
                        child is AnimationMixer))];
        _layers.RemoveAll(match: layer => !layer.Layer.Visible);
        foreach (Node node in retired)
        {
            node.GetParent().RemoveChild(node: node);
            node.QueueFree();
        }
    }

    internal void Close()
    {
        _gateway.RequireThread();
        _frozen = true;
        _layers.Clear();
        _rig.GetParent()?.RemoveChild(node: _rig);
        _rig.QueueFree();
    }

    private const string Rest = "RESET";

    private readonly MainThreadGateway _gateway;
    private readonly Node2D _rig;
    private readonly AnimationPlayer _clips;
    private readonly List<(string Slot, string Item, Polygon2D Layer)> _layers = [];
    private bool _frozen;

    private Animation Clip(string clip)
    {
        if (_frozen || !_clips.HasAnimation(name: clip))
        {
            throw new InvalidDataException(message: "RIG_CLIP " + clip);
        }

        return _clips.GetAnimation(name: clip);
    }
}
