using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Physics;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Rig;

/// <summary>
/// The bones of a dead body. They leave the animation in the pose in which it was, and from then on the physics moves
/// them. What the physics does not know, such as the shoulder that an animation has pulled forward, goes back to its
/// place in a moment.
/// </summary>
internal sealed class RigRagdoll
{
    internal RigRagdoll(Node2D rig, MainThreadGateway gateway, RagdollShape shape)
    {
        gateway.RequireThread();
        _gateway = gateway;
        _shape = shape;
        Bone2D[] all = [.. Bones(node: rig.GetNode<Skeleton2D>(path: "Skeleton"))];
        _bones = [.. RagdollBone.All.Select(selector: bone => all.First(predicate: node =>
                StringComparer.Ordinal.Equals(x: node.Name.ToString(), y: bone.Name)))];
        _others = [.. all.Except(second: _bones)];
    }

    /// <summary>Gets whether the body lies still for good.</summary>
    internal bool Stopped => _body?.Stopped ?? true;

    /// <summary>Gets how the body lies.</summary>
    internal RagdollPose Pose { get; private set; } = new(x: 0, y: 0, turns: []);

    /// <summary>
    /// Lets the body fall out of its pose, which can also be one in which it lay. The worn spots are those of a pack
    /// on its back.
    /// </summary>
    internal void Fall(FallPush push, double ground, ImmutableArray<GroundContact> worn)
    {
        _gateway.RequireThread();
        Keep();
        _body = new Ragdoll(shape: _shape, start: new RagdollPose(x: _bones[0].Position.X, y: _bones[0].Position.Y,
                turns: [.. _bones.Select(selector: bone => (double)bone.Rotation)]), push: push, ground: ground,
                worn: worn);
        Pose = _body.Pose();
    }

    /// <summary>Lays the body down at once.</summary>
    internal void Lie(RagdollPose pose)
    {
        _gateway.RequireThread();
        Keep();
        _body = null;
        Pose = pose;
        Show(back: 1);
    }

    /// <summary>Lets a fall that nobody sees end at once.</summary>
    internal void Settle()
    {
        _gateway.RequireThread();
        if (_body is not null)
        {
            _body.Settle();
            Pose = _body.Pose();
            Show(back: 1);
        }
    }

    internal void Advance(double seconds)
    {
        _gateway.RequireThread();
        if (_body is null || _body.Stopped)
        {
            return;
        }

        _body.Advance(seconds: seconds);
        Pose = _body.Pose();
        Show(back: _body.Stopped ? 1 : Math.Min(val1: 1, val2: _body.Seconds / BackSeconds));
    }

    /// <summary>The time in which the joints go back to their places.</summary>
    private const double BackSeconds = 0.25;

    private readonly MainThreadGateway _gateway;
    private readonly RagdollShape _shape;
    private readonly Bone2D[] _bones;
    private readonly Bone2D[] _others;
    private Vector2[] _from = [];
    private (Vector2 Position, float Rotation)[] _turned = [];
    private Ragdoll? _body;

    private static IEnumerable<Bone2D> Bones(Node node)
    {
        return node.GetChildren().OfType<Bone2D>().SelectMany(selector: bone => Bones(node: bone).Prepend(
                element: bone));
    }

    /// <summary>Remembers where the joints are now, from where they go back to their places.</summary>
    private void Keep()
    {
        _gateway.RequireThread();
        _from = [.. _bones.Select(selector: bone => bone.Position)];
        _turned = [.. _others.Select(selector: bone => (bone.Position, bone.Rotation))];
    }

    /// <summary>Gives the pose to the bones. The share says how far the joints are back in their places.</summary>
    private void Show(double back)
    {
        for (int index = 0; index < _bones.Length; index++)
        {
            Bone2D bone = _bones[index];
            bone.Rotation = (float)Pose.Turns[index];
            bone.Position = index == 0 ? new Vector2(x: (float)Pose.X, y: (float)Pose.Y)
                    : _from[index].Lerp(to: bone.Rest.Origin, weight: (float)back);
        }

        for (int index = 0; index < _others.Length; index++)
        {
            Bone2D bone = _others[index];
            bone.Position = _turned[index].Position.Lerp(to: bone.Rest.Origin, weight: (float)back);
            bone.Rotation = Mathf.LerpAngle(from: _turned[index].Rotation, to: 0, weight: (float)back);
        }
    }
}
