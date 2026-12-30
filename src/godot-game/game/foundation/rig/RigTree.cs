using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Rig;

/// <summary>
/// The animation tree of one rig. It takes the values of a rig frame and moves on by its time. Only what changed since
/// the last frame reaches the engine, so the layers that a calm character does not use cost a comparison each.
/// </summary>
internal sealed class RigTree
{
    internal RigTree(Node2D rig, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        _gateway = gateway;
        _tree = rig.GetNode<AnimationTree>(path: "Tree");
        _pose = new RigPose(rig: rig, gateway: gateway);
        _tree.Active = true;
        _tree.Advance(delta: 0);
    }

    /// <summary>
    /// Stands like the tree of a new rig. The step that ends a fade still shows the old pose, so an empty one follows.
    /// </summary>
    internal void Reset()
    {
        _gateway.RequireThread();
        _tree.Set(property: _locoRequest, value: RigNames.Idle);
        for (int index = 0; index < _blends.Length; index++)
        {
            _shown[index] = 0;
            _tree.Set(property: _blends[index], value: 0f);
        }

        _tree.Advance(delta: FadeSeconds);
        _tree.Advance(delta: 0);
        (_loco, _fidget, _act, _full, _switch) = (null, null, null, null, 0);
    }

    /// <summary>Poses the bones for a frame.</summary>
    internal void Show(RigFrame frame)
    {
        _gateway.RequireThread();
        if (frame.Switch != _switch)
        {
            _switch = frame.Switch;
            _pose.Keep();
        }

        Request(node: _locoRequest, input: frame.Loco, current: ref _loco);
        Request(node: _fidgetRequest, input: frame.Fidget, current: ref _fidget);
        _tree.Set(property: _seeks[frame.Loco], value: (float)frame.LocoSeek);
        Act(frame: frame);
        ReadOnlySpan<double> blends = [frame.IdleBlend, frame.GaitBlend, frame.UpperMix, frame.FullMix, frame.BowDraw,
            frame.BowDraw, frame.BowDraw, frame.BowDraw, frame.Lean, frame.Tired, frame.Flinch, frame.Limp,
            frame.PressLeft, frame.PressRight, frame.Hurt, frame.WindUp, frame.HitHead, frame.HitFold, frame.HitTurn,
            frame.HitBack];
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
        if (frame.Kept > 0)
        {
            _pose.Blend(share: frame.Kept);
        }
    }

    /// <summary>A step longer than any fade of the tree.</summary>
    private const double FadeSeconds = 0.3;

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
        "parameters/Lean/add_amount", "parameters/Tired/add_amount", "parameters/Flinch/add_amount",
        "parameters/Limp/blend_amount", "parameters/PressLeft/blend_amount", "parameters/PressRight/blend_amount",
        "parameters/Hurt/add_amount", "parameters/Windup/add_amount", "parameters/HitHead/add_amount",
        "parameters/HitFold/add_amount", "parameters/HitTurn/add_amount", "parameters/HitBack/add_amount"];

    private readonly MainThreadGateway _gateway;
    private readonly AnimationTree _tree;
    private readonly RigPose _pose;
    private readonly float[] _shown = [.. Enumerable.Repeat(element: float.NaN, count: _blends.Length)];
    private string? _loco;
    private string? _fidget;
    private string? _act;
    private string? _full;
    private int _switch;

    /// <summary>
    /// Positions the action on the upper body and on the whole body. The two inputs share most clips: carrying exists
    /// only for the upper body, and gathering, foraging, a kick, a fall and a rise only for the whole one.
    /// </summary>
    private void Act(RigFrame frame)
    {
        if (frame.Act is not { } act)
        {
            return;
        }

        if (frame is { UpperMix: > 0, Whole: false })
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
