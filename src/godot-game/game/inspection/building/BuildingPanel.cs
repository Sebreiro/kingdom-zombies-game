using System;
using System.Collections.Generic;
using System.Text.Json;
using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Inspection.Building;

/// <summary>Builds the selector row and the art surface that both building scenes share.</summary>
internal sealed class BuildingPanel
{
    internal BuildingPanel(MainThreadGateway gateway, Node2D root, BuildingState state, Action<int> selectSample)
    {
        _gateway = gateway;
        _root = root;
        _state = state;
        _selectSample = selectSample;
    }

    internal void AddSelector(Node parent, string name, IEnumerable<string> labels)
    {
        _gateway.RequireThread();
        var selector = new OptionButton { Name = name, CustomMinimumSize = new Vector2(x: 0, y: 48) };
        foreach (string label in labels)
        {
            selector.AddItem(label: label);
        }

        parent.AddChild(node: selector);
    }

    internal void AddSurface()
    {
        _gateway.RequireThread();
        var scroll = new ScrollContainer
        {
            Name = "ArtScroll",
            Position = new Vector2(x: 0, y: 124),
            Size = new Vector2(x: 740, y: 300),
            ClipContents = true,
            FollowFocus = true
        };
        _root.AddChild(node: scroll);
        var content = new Control { Name = "Content", CustomMinimumSize = new Vector2(x: 280, y: 160) };
        scroll.AddChild(node: content);
        var art = new Node2D { Name = "Art", Position = new Vector2(x: 50, y: 20) };
        content.AddChild(node: art);
    }

    internal void TierSelected(long index)
    {
        _gateway.RequireThread();
        if (_state.Defense)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(value: index, other: 0);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(value: index, other: 5);
            _state.DefenseTower = index >= 3;
            _state.CompletedTier = (int)index % 3 + 1;
            _selectSample(obj: _state.Sample);
            return;
        }

        if (index is < 0 or > 2)
        {
            throw new ArgumentOutOfRangeException(paramName: nameof(index));
        }

        _state.CompletedTier = (int)index + 1;
        _selectSample(obj: _state.Sample);
    }

    internal void SampleSelected(long index)
    {
        _gateway.RequireThread();
        _selectSample(obj: checked((int)index));
    }

    internal void ZoomSelected(long index)
    {
        _gateway.RequireThread();
        if (index is < 0 or > 3)
        {
            throw new ArgumentOutOfRangeException(paramName: nameof(index));
        }

        int zoom = 1 << (int)index;
        _root.GetNode<Node2D>(path: "ArtScroll/Content/Art").Scale = new Vector2(x: zoom, y: zoom);
        _root.GetNode<Node2D>(path: "ArtScroll/Content/Art").Position = new Vector2(x: 50 * zoom, y: 20 * zoom);
        _root.GetNode<Control>(path: "ArtScroll/Content").CustomMinimumSize = new Vector2(x: 280 * zoom, y: 160 * zoom);
    }

    internal void LightSelected(long index)
    {
        _gateway.RequireThread();
        if (index is < 0 or > 1)
        {
            throw new ArgumentOutOfRangeException(paramName: nameof(index));
        }

        _root.GetNode<Node2D>(path: "ArtScroll/Content/Art").Modulate = index == 0 ? Colors.White
                : new Color(r: 0.55f, g: 0.65f, b: 0.82f);
    }

    internal Vector2 Position(JsonElement value)
    {
        _gateway.RequireThread();
        JsonElement position = value.GetProperty(propertyName: "position");
        return new Vector2(x: position[0].GetInt32(), y: position[1].GetInt32());
    }

    private readonly MainThreadGateway _gateway;
    private readonly Node2D _root;
    private readonly BuildingState _state;
    private readonly Action<int> _selectSample;
}
