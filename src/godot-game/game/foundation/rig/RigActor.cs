using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Rig;

/// <summary>
/// One rig instance in the world: the skeleton, its skinned layers and its animation tree. It shows the worn and
/// held layers the equipment names and applies a rig frame to the tree, which it advances by the game clock. A rig
/// outside the view keeps its last pose and is not animated, so only the characters on screen cost time; every clip
/// is positioned by the game clock, so the rig shows the right pose in the frame it comes back into view.
/// </summary>
internal sealed class RigActor : IDisposable
{
    public void Dispose()
    {
        _gateway.RequireThread();
        _rig.GetParent()?.RemoveChild(node: _rig);
        _rig.QueueFree();
    }

    internal RigActor(Node2D root, MainThreadGateway gateway, RigLibrary library, string body)
    {
        gateway.RequireThread();
        _gateway = gateway;
        _rig = library.Instantiate(body: body);
        _rig.Scale = new Vector2(x: WorldScale, y: WorldScale);
        root.AddChild(node: _rig);
        _tree = _rig.GetNode<AnimationTree>(path: "Tree");
        _head = _rig.GetNode<Node2D>(path: "Skeleton/Hips/Spine/Chest/Neck/Head");
        _layers = new RigLayers(rig: _rig, gateway: gateway);
        _tree.Active = true;
        _tree.Advance(delta: 0);
        Body = body;
    }

    internal string Body { get; }

    /// <summary>Takes the rig off its actor and out of the world, so that it can wait for another one.</summary>
    internal void Leave()
    {
        _gateway.RequireThread();
        _rig.Visible = false;
        _rig.GetParent().RemoveChild(node: _rig);
    }

    /// <summary>
    /// Gives a rig that has waited to another actor. Nothing of the last one stays: it wears nothing, and its tree
    /// stands like that of a new rig. The step that ends a fade still shows the old pose, so an empty one follows.
    /// </summary>
    internal void Enter(Node2D root)
    {
        _gateway.RequireThread();
        root.AddChild(node: _rig);
        _rig.Visible = true;
        _layers.Wear(layers: [], crowned: false);
        _layers.Show(frame: new RigFrame());
        _head.Scale = Vector2.One;
        _headSide = 1;
        _rested = 0;
        _tree.Set(property: _locoRequest, value: RigNames.Idle);
        for (int index = 0; index < _blends.Length; index++)
        {
            _shown[index] = 0;
            _tree.Set(property: _blends[index], value: 0f);
        }

        _tree.Advance(delta: RestSeconds);
        _tree.Advance(delta: 0);
        (_loco, _fidget, _act, _full) = (null, null, null, null);
    }

    /// <summary>Reads the numbers the motion needs from the rig; the offset is the actor's own.</summary>
    internal RigFacts Facts(double offset, double collapseMilliseconds)
    {
        _gateway.RequireThread();
        float[] pack = _rig.GetMeta(name: "bag_front").AsFloat32Array();
        return new RigFacts
        {
            Walk = Cycle(gait: "walk"),
            Jog = Cycle(gait: "jog"),
            Run = Cycle(gait: "run"),
            Back = Cycle(gait: "back"),
            Punch = Number(key: "contact_punch"),
            Thrust = Number(key: "contact_thrust"),
            Swing = Number(key: "contact_swing"),
            Second = Number(key: "contact_second"),
            PackFront = pack[0],
            PackBack = pack[1],
            Offset = offset,
            CollapseMilliseconds = collapseMilliseconds,
        };
    }

    internal void Wear(ImmutableArray<EquipmentProjectionLayer> layers, bool crowned)
    {
        _gateway.RequireThread();
        _layers.Wear(layers: layers, crowned: crowned);
    }

    internal void Show(RigFrame frame)
    {
        _gateway.RequireThread();
        float side = frame.Facing * (float)frame.Width * WorldScale;
        if (!_side.Equals(obj: side))
        {
            _side = side;
            _rig.Scale = new Vector2(x: side, y: WorldScale);
        }

        float screen = _rig.GetGlobalTransformWithCanvas().Origin.X;
        if (screen < -ViewMargin || screen > _rig.GetViewportRect().Size.X + ViewMargin)
        {
            return;
        }

        if (frame.Rests && _rested > RestSeconds)
        {
            _layers.Show(frame: frame);
            return;
        }

        _rested = frame.Rests ? _rested + frame.Delta : 0;
        Request(node: _locoRequest, input: frame.Loco, current: ref _loco);
        Request(node: _fidgetRequest, input: frame.Fidget, current: ref _fidget);
        _tree.Set(property: _seeks[frame.Loco], value: (float)frame.LocoSeek);
        Act(frame: frame);
        ReadOnlySpan<double> blends = [frame.IdleBlend, frame.GaitBlend, frame.UpperMix, frame.FullMix, frame.BowDraw,
            frame.BowDraw, frame.BowDraw, frame.BowDraw, frame.Lean, frame.Tired, frame.Flinch];
        for (int index = 0; index < blends.Length; index++)
        {
            float value = (float)blends[index];
            if (!_shown[index].Equals(obj: value))
            {
                _shown[index] = value;
                _tree.Set(property: _blends[index], value: value);
            }
        }

        _tree.Advance(delta: frame.Delta);
        float head = (float)frame.Head;
        if (!_headSide.Equals(obj: head))
        {
            _headSide = head;
            _head.Scale = new Vector2(x: head, y: 1);
        }

        _layers.Show(frame: frame);
    }

    private const float WorldScale = 0.125f;
    private const float ViewMargin = 240;

    /// <summary>
    /// How long a fallen body in view is still animated: longer than any fade of the tree. Then it keeps its pose.
    /// </summary>
    private const double RestSeconds = 0.3;

    private static readonly StringName _locoRequest = "parameters/Loco/transition_request";
    private static readonly StringName _fidgetRequest = "parameters/Fidget/transition_request";
    private static readonly StringName _actRequest = "parameters/Act/transition_request";
    private static readonly StringName _fullRequest = "parameters/Full/transition_request";
    private static readonly StringName _actSeek = "parameters/ActSeek/seek_request";
    private static readonly StringName _fullSeek = "parameters/FullSeek/seek_request";

    /// <summary>
    /// The seek input of every locomotion state. Only the state that shows is positioned; one that fades out plays on
    /// for the time of the fade.
    /// </summary>
    private static readonly Dictionary<string, StringName> _seeks = new(comparer: StringComparer.Ordinal)
    {
        [RigNames.Idle] = "parameters/IdleSeek/seek_request",
        [RigNames.Move] = "parameters/GaitSeek/seek_request",
        [RigNames.Air] = "parameters/JumpSeek/seek_request",
        [RigNames.Back] = "parameters/BackSeek/seek_request",
        [RigNames.Land] = "parameters/LandSeek/seek_request",
        [RigNames.Skid] = "parameters/SkidSeek/seek_request",
        [RigNames.Turn] = "parameters/TurnSeek/seek_request",
        [RigNames.Fidget] = "parameters/FidgetSeek/seek_request",
    };

    private static readonly StringName[] _blends = ["parameters/Idle/blend_position",
        "parameters/Gait/blend_position", "parameters/UpperMix/blend_amount", "parameters/FullMix/blend_amount",
        "parameters/BowFront/blend_position", "parameters/BowBack/blend_position",
        "parameters/FullBowFront/blend_position", "parameters/FullBowBack/blend_position",
        "parameters/Lean/add_amount", "parameters/Tired/add_amount", "parameters/Flinch/add_amount"];

    private readonly MainThreadGateway _gateway;
    private readonly Node2D _rig;
    private readonly AnimationTree _tree;
    private readonly Node2D _head;
    private readonly RigLayers _layers;
    private readonly float[] _shown = [.. Enumerable.Repeat(element: float.NaN, count: _blends.Length)];

    /// <summary>The shown horizontal scale. Setting it again would reach every layer below for nothing.</summary>
    private float _side = WorldScale;
    private float _headSide = 1;
    private double _rested;
    private string? _loco;
    private string? _fidget;
    private string? _act;
    private string? _full;

    /// <summary>
    /// Positions the action on the upper body and on the whole body. The two inputs share most clips: carrying exists
    /// only for the upper body, gathering and dying only for the whole one.
    /// </summary>
    private void Act(RigFrame frame)
    {
        if (frame.Act is not { } act)
        {
            return;
        }

        if (frame.UpperMix > 0 && act is not (RigNames.Gather or RigNames.Death))
        {
            Request(node: _actRequest, input: act, current: ref _act);
            _tree.Set(property: _actSeek, value: (float)frame.ActSeek);
        }

        if (frame.FullMix > 0 && act is not RigNames.Carry)
        {
            Request(node: _fullRequest, input: act, current: ref _full);
            _tree.Set(property: _fullSeek, value: (float)frame.ActSeek);
        }
    }

    private RigCycle Cycle(string gait)
    {
        float[] steps = _rig.GetMeta(name: "steps_" + gait).AsFloat32Array();
        return new RigCycle(stride: Number(key: "stride_" + gait) / RigNames.RigPixelsPerUnit, near: steps[0],
                far: steps[2]);
    }

    private double Number(string key)
    {
        return _rig.GetMeta(name: key).AsDouble();
    }

    private void Request(StringName node, string? input, ref string? current)
    {
        if (input is null || StringComparer.Ordinal.Equals(x: input, y: current))
        {
            return;
        }

        _tree.Set(property: node, value: input);
        current = input;
    }
}
