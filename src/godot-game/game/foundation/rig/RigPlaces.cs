using System;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Fight;
using KingdomZombies.Foundation.Physics;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Rig;

/// <summary>
/// Where the parts of a drawn body and the things in its hands are now. The layers are skinned, so their own places do
/// not move with the pose: everything here follows the bones. All places are global.
/// </summary>
internal sealed class RigPlaces
{
    internal RigPlaces(Node2D rig, MainThreadGateway gateway, RagdollShape shape, RigLayers layers)
    {
        gateway.RequireThread();
        _gateway = gateway;
        _shape = shape;
        _layers = layers;
        Bone2D[] all = [.. RigPose.Bones(node: rig.GetNode<Skeleton2D>(path: "Skeleton"))];
        _bones = [.. RagdollBone.All.Select(selector: bone => all.First(predicate: node =>
                StringComparer.Ordinal.Equals(x: node.Name.ToString(), y: bone.Name)))];
    }

    /// <summary>Gets the middle of a part of the body and its radius in pixels of the rig.</summary>
    internal (Vector2 middle, float radius) Part(FightPlace place)
    {
        _gateway.RequireThread();
        (int bone, bool upper) = place switch
        {
            FightPlace.Head => (Head, false),
            FightPlace.Shoulder => (Chest, true),
            FightPlace.Belly => (Spine, false),
            FightPlace.Hips => (Hips, false),
            _ => (Chest, false),
        };
        GroundContact[] spots = [.. _shape.Spots.Where(predicate: spot => spot.Body == bone)];
        GroundContact flesh = spots.Length == 0 ? new GroundContact(body: bone, x: 0, y: 0, radius: 0)
                : upper ? spots[^1] : spots[0];
        return (_bones[bone].GlobalTransform * new Vector2(x: (float)flesh.X, y: (float)flesh.Y), (float)flesh.Radius);
    }

    /// <summary>
    /// Gets the line of a blow: from the hand to the far end of what it holds, or to the knuckles of a fist.
    /// </summary>
    internal (Vector2 hand, Vector2 tip) Blow(bool right, bool armed)
    {
        _gateway.RequireThread();
        Bone2D hand = _bones[right ? HandFront : HandBack];
        Transform2D rest = hand.GetSkeletonRest();
        Vector2 tip = armed && _layers.Weapon(right: right) is { } weapon ? hand.GlobalTransform * (rest.AffineInverse()
                * weapon.Polygon.MaxBy(keySelector: corner => corner.DistanceSquaredTo(to: rest.Origin)))
                : hand.GlobalTransform * new Vector2(x: 0, y: Knuckles);
        return (hand.GlobalPosition, tip);
    }

    /// <summary>Gets the place of a hand in the space of the picture of its weapon.</summary>
    internal Vector2 Grip(bool right)
    {
        _gateway.RequireThread();
        return _bones[right ? HandFront : HandBack].GetSkeletonRest().Origin;
    }

    /// <summary>Gets the place of a shoulder in the space of the picture of its arm.</summary>
    internal Vector2 Shoulder(bool right)
    {
        _gateway.RequireThread();
        return _bones[right ? ArmFront : ArmBack].GetSkeletonRest().Origin;
    }

    /// <summary>The indexes of the bones in <see cref="RagdollBone.All"/>.</summary>
    private const int Hips = 0;
    private const int Spine = 1;
    private const int Chest = 2;
    private const int Head = 4;
    private const int ArmFront = 5;
    private const int HandFront = 7;
    private const int ArmBack = 8;
    private const int HandBack = 10;

    /// <summary>How far the knuckles are from the wrist, in pixels of the rig.</summary>
    private const float Knuckles = 14;

    private readonly MainThreadGateway _gateway;
    private readonly RagdollShape _shape;
    private readonly RigLayers _layers;
    private readonly Bone2D[] _bones;
}
