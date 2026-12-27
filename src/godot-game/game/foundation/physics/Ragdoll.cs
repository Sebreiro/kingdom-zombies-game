using System;
using System.Collections.Immutable;
using System.Linq;

namespace KingdomZombies.Foundation.Physics;

/// <summary>
/// A body that falls without a will: it starts in a pose with a push and ends in the pose in which it comes to rest.
/// </summary>
internal sealed class Ragdoll
{
    /// <summary>
    /// The ground is a height in the space of the rig: 0 for someone who stood on it, more for someone in a jump. More
    /// spots can be given for what the body wears.
    /// </summary>
    internal Ragdoll(RagdollShape shape, RagdollPose start, FallPush push, double ground,
            ImmutableArray<GroundContact> worn = default)
    {
        _shape = shape;
        _ground = ground;
        _spots = [.. shape.Spots.Concat(second: worn.IsDefault ? [] : worn)];
        int count = RagdollBone.All.Length;
        ImmutableArray<RigidBody>.Builder bodies = ImmutableArray.CreateBuilder<RigidBody>(initialCapacity: count);
        ImmutableArray<RigidJoint>.Builder joints = ImmutableArray.CreateBuilder<RigidJoint>(
                initialCapacity: count - 1);
        for (int index = 0; index < count; index++)
        {
            RagdollBone bone = RagdollBone.All[index];
            RigidBody? parent = bone.Parent < 0 ? null : bodies[bone.Parent];
            (double x, double y) hang = parent is null ? (start.X, start.Y)
                    : parent.At(x: OnParent(index: index).x, y: OnParent(index: index).y);
            double angle = parent is null ? start.Turns[index]
                    : parent.Angle + bone.Nearest(bend: start.Turns[index]);
            (double x, double y) centre = shape.Centres[index];
            (double sin, double cos) = Math.SinCos(x: angle);
            var body = new RigidBody(mass: bone.Weight, inertia: shape.Inertia(index: index),
                    x: hang.x + (centre.x * cos) - (centre.y * sin), y: hang.y + (centre.x * sin) + (centre.y * cos),
                    angle: angle);
            (double x, double y) speed = push.At(x: body.X - start.X, y: body.Y - ground);
            body.Launch(speedX: speed.x, speedY: speed.y, spin: push.Tip);
            bodies.Add(item: body);
            if (parent is not null)
            {
                joints.Add(item: new RigidJoint
                {
                    Parent = bone.Parent,
                    Child = index,
                    OnParent = OnParent(index: index),
                    OnChild = (-centre.x, -centre.y),
                    Least = bone.From,
                    Most = bone.To,
                    Hold = bone.Hold,
                    Stretch = bone.Stretch,
                    Prone = bone.Prone,
                    Follows = bone.Follows,
                });
            }
        }

        _fall = new FallingBodies(bodies: bodies.MoveToImmutable(), joints: joints.MoveToImmutable(),
                contacts: [.. _spots.Select(selector: spot => spot with
                {
                    X = spot.X - shape.Centres[spot.Body].x,
                    Y = spot.Y - shape.Centres[spot.Body].y,
                    Grip = RagdollBone.All[spot.Body].Grip,
                    Slips = RagdollBone.All[spot.Body].Grip < 1,
                })], rules: FallRules.Flesh, ground: ground);
    }

    /// <summary>Gets whether the body lies still for good.</summary>
    internal bool Stopped => _fall.Stopped;

    /// <summary>Gets the seconds since the start.</summary>
    internal double Seconds => _fall.Seconds;

    /// <summary>
    /// Gets how the body lies now. The joints of the physics give a little, but the figure is drawn with stiff ones, so
    /// the pose is lifted until its lowest spot is as high as that of the physics.
    /// </summary>
    internal RagdollPose Pose()
    {
        (double x, double y) hips = _fall.Bodies[0].At(x: -_shape.Centres[0].x, y: -_shape.Centres[0].y);
        return new RagdollPose(x: hips.x, y: _ground - _fall.Gap() - Lowest(), turns: [.. RagdollBone.All.Select(
                selector: (bone, index) => _fall.Bodies[index].Angle
                        - (bone.Parent < 0 ? 0 : _fall.Bodies[bone.Parent].Angle))]);
    }

    internal void Advance(double seconds)
    {
        _fall.Advance(seconds: seconds);
    }

    internal void Settle()
    {
        _fall.Settle();
    }

    private readonly RagdollShape _shape;
    private readonly FallingBodies _fall;
    private readonly double _ground;
    private readonly ImmutableArray<GroundContact> _spots;

    /// <summary>Gets where a bone hangs, from the centre of the weight of the bone that carries it.</summary>
    private (double x, double y) OnParent(int index)
    {
        int parent = RagdollBone.All[index].Parent;
        return (_shape.Joints[index].x - _shape.Centres[parent].x, _shape.Joints[index].y - _shape.Centres[parent].y);
    }

    /// <summary>Gets how far the lowest spot of the figure is below its hips when all its joints are stiff.</summary>
    private double Lowest()
    {
        double[] heights = new double[RagdollBone.All.Length];
        for (int index = 1; index < heights.Length; index++)
        {
            int parent = RagdollBone.All[index].Parent;
            heights[index] = heights[parent] + Below(bone: parent, x: _shape.Joints[index].x,
                    y: _shape.Joints[index].y);
        }

        return _spots.Max(selector: spot => heights[spot.Body] + Below(bone: spot.Body, x: spot.X, y: spot.Y)
                + spot.Radius);
    }

    /// <summary>Gets how far a point of a bone is below the joint of the bone.</summary>
    private double Below(int bone, double x, double y)
    {
        (double sin, double cos) = Math.SinCos(x: _fall.Bodies[bone].Angle);
        return (x * sin) + (y * cos);
    }
}
