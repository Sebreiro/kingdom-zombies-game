using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Physics;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Rig;

/// <summary>
/// One rig instance in the world: the skeleton, its skinned layers and its animation tree. It shows the worn and
/// held layers the equipment names and applies a rig frame to the tree, which it advances by the game clock. A rig
/// outside the view keeps its last pose and is not animated, so only the characters on screen cost time; every clip
/// is positioned by the game clock, so the rig shows the right pose in the frame it comes back into view. The body of
/// a dead actor leaves the tree, and the physics moves its bones until it lies still.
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
        _library = library;
        _layers = new RigLayers(rig: _rig, gateway: gateway, outlines: library.Outlines(body: body));
        _tree.Active = true;
        _tree.Advance(delta: 0);
        Body = body;
    }

    internal string Body { get; }

    /// <summary>Gets how the body and its things lie, as soon as nothing of them moves any more.</summary>
    internal RigRest? Rest { get; private set; }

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
        _tree.Set(property: _locoRequest, value: RigNames.Idle);
        for (int index = 0; index < _blends.Length; index++)
        {
            _shown[index] = 0;
            _tree.Set(property: _blends[index], value: 0f);
        }

        _tree.Advance(delta: FadeSeconds);
        _tree.Advance(delta: 0);
        (_loco, _fidget, _act, _full) = (null, null, null, null);
    }

    internal void Wear(ImmutableArray<EquipmentProjectionLayer> layers, bool crowned)
    {
        _gateway.RequireThread();
        _layers.Wear(layers: layers, crowned: crowned);
    }

    /// <summary>
    /// Lets the body of the actor fall out of the pose that shows now, with all that it wears. A late one lies there
    /// at once.
    /// </summary>
    internal void Fall(RigFall fall)
    {
        _gateway.RequireThread();
        _fall = fall with { Pack = _layers.Pack };
        _ragdoll = new RigRagdoll(rig: _rig, gateway: _gateway, shape: _library.Shape(body: Body));
        if (fall.Rest is { } rest)
        {
            _ragdoll.Lie(pose: rest.Pose);
            bool moved = !StringComparer.Ordinal.Equals(x: rest.Pack, y: _fall.Pack);
            if (moved)
            {
                _ragdoll.Fall(push: default, ground: fall.Ground, worn: Pack());
                _ragdoll.Settle();
            }

            _layers.Cloth.Resume(cloth: rest.Cloak, moved: moved);
        }
        else if (fall.Late)
        {
            RagdollPose pose = _library.Resting(body: Body, offset: fall.Offset, pack: _fall.Pack,
                    worn: Pack());
            _ragdoll.Lie(pose: pose with { Y = pose.Y + fall.Ground });
        }
        else
        {
            _ragdoll.Fall(push: fall.Push, ground: fall.Ground, worn: Pack());
        }
    }

    /// <summary>
    /// Shows a frame. The place of the feet in pixels of the world layer and the time of the world in milliseconds move
    /// the cloth of a cloak.
    /// </summary>
    internal void Show(RigFrame frame, Vector2 at, long elapsed)
    {
        _gateway.RequireThread();
        float side = frame.Facing * (float)frame.Width * WorldScale;
        if (!_side.Equals(obj: side))
        {
            _side = side;
            _rig.Scale = new Vector2(x: side, y: WorldScale);
        }

        if (_ragdoll is not null)
        {
            Lie(ragdoll: _ragdoll, frame: frame);
            _layers.Cloth.Show(frame: frame, at: at, elapsed: elapsed, ground: _fall.Ground, lies: _ragdoll.Stopped);
            return;
        }

        float screen = _rig.GetGlobalTransformWithCanvas().Origin.X;
        if (screen < -ViewMargin || screen > _rig.GetViewportRect().Size.X + ViewMargin)
        {
            return;
        }

        Request(node: _locoRequest, input: frame.Loco, current: ref _loco);
        Request(node: _fidgetRequest, input: frame.Fidget, current: ref _fidget);
        _tree.Set(property: _seeks[frame.Loco], value: (float)frame.LocoSeek);
        Act(frame: frame);
        ReadOnlySpan<double> blends = [frame.IdleBlend, frame.GaitBlend, frame.UpperMix, frame.FullMix, frame.BowDraw,
            frame.BowDraw, frame.BowDraw, frame.BowDraw, frame.Lean, frame.Tired, frame.Flinch,
            frame.GuardLeft, frame.GuardRight];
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
        Look(side: (float)frame.Head);
        _layers.Show(frame: frame);
        _layers.Cloth.Show(frame: frame, at: at, elapsed: elapsed);
    }

    private const float WorldScale = RigNames.WorldScale;
    private const float ViewMargin = 240;

    /// <summary>The index of the chest in <see cref="RagdollBone.All"/>.</summary>
    private const int Chest = 2;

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
        "parameters/GuardLeft/blend_amount", "parameters/GuardRight/blend_amount"];

    private readonly MainThreadGateway _gateway;
    private readonly Node2D _rig;
    private readonly AnimationTree _tree;
    private readonly Node2D _head;
    private readonly RigLibrary _library;
    private readonly RigLayers _layers;
    private readonly float[] _shown = [.. Enumerable.Repeat(element: float.NaN, count: _blends.Length)];

    /// <summary>The shown horizontal scale. Setting it again would reach every layer below for nothing.</summary>
    private float _side = WorldScale;
    private float _headSide = 1;
    private RigFall _fall = new();
    private RigRagdoll? _ragdoll;
    private string? _loco;
    private string? _fidget;
    private string? _act;
    private string? _full;

    /// <summary>
    /// Moves a body on and lets its things fall, in view or not: it costs little and is soon over. What somebody puts
    /// into the hands of a body that lies still only falls down, without the push of the death. A body whose pack is
    /// taken falls once more, because it may have lain on it, and so does one that gets a pack.
    /// </summary>
    private void Lie(RigRagdoll ragdoll, RigFrame frame)
    {
        _gateway.RequireThread();
        Look(side: 1);
        _layers.Show(frame: frame);
        if (!StringComparer.Ordinal.Equals(x: _layers.Pack, y: _fall.Pack))
        {
            _fall = _fall with { Pack = _layers.Pack };
            ragdoll.Fall(push: default, ground: _fall.Ground, worn: Pack());
        }

        ragdoll.Advance(seconds: frame.Delta);
        _layers.Drop(fall: _fall, seconds: frame.Delta);
        if (!ragdoll.Stopped || !_layers.Stopped)
        {
            Rest = null;
        }
        else if (Rest is null || (Rest.Left, Rest.Right) != _layers.Places
                || !ReferenceEquals(objA: Rest.Cloak, objB: _layers.Cloth.Sheet))
        {
            _fall = _fall with { Push = default };
            Rest = new RigRest
            {
                Pose = ragdoll.Pose,
                Pack = _fall.Pack,
                Cloak = _layers.Cloth.Sheet,
                Left = _layers.Places.left,
                Right = _layers.Places.right,
            };
        }
    }

    private void Look(float side)
    {
        if (!_headSide.Equals(obj: side))
        {
            _headSide = side;
            _head.Scale = new Vector2(x: side, y: 1);
        }
    }

    /// <summary>Gets the corners of a worn pack as spots of the chest, which carries it.</summary>
    private ImmutableArray<GroundContact> Pack()
    {
        ImmutableArray<(double x, double y)> joints = _library.Shape(body: Body).Joints;
        (double x, double y) chest = (joints[0].x + joints[1].x + joints[2].x, joints[0].y + joints[1].y + joints[2].y);
        return [.. _layers.PackCorners().Select(selector: corner => new GroundContact(body: Chest,
                x: corner.x - chest.x, y: corner.y - chest.y, radius: 0))];
    }

    /// <summary>
    /// Positions the action on the upper body and on the whole body. The two inputs share most clips: carrying exists
    /// only for the upper body, gathering and foraging only for the whole one.
    /// </summary>
    private void Act(RigFrame frame)
    {
        if (frame.Act is not { } act)
        {
            return;
        }

        if (frame.UpperMix > 0 && act is not (RigNames.Gather or RigNames.Forage))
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
