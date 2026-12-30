using System.Collections.Generic;
using System.Linq;
using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Rig;

/// <summary>
/// The pose that a rig showed when one action took over from another. The clips change at once, so the bones let go of
/// this pose over a few frames.
/// </summary>
internal sealed class RigPose
{
    internal RigPose(Node2D rig, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        _gateway = gateway;
        _bones = [.. Bones(node: rig.GetNode<Skeleton2D>(path: "Skeleton"))];
        _kept = new (Vector2 Position, float Rotation)[_bones.Length];
    }

    /// <summary>Gets all bones below a node of a rig, each one before its children.</summary>
    internal static IEnumerable<Bone2D> Bones(Node node)
    {
        return node.GetChildren().OfType<Bone2D>().SelectMany(selector: bone => Bones(node: bone).Prepend(
                element: bone));
    }

    /// <summary>Remembers how the bones are now.</summary>
    internal void Keep()
    {
        _gateway.RequireThread();
        for (int index = 0; index < _bones.Length; index++)
        {
            _kept[index] = (_bones[index].Position, _bones[index].Rotation);
        }
    }

    /// <summary>Moves the bones from their new pose back toward the kept one by a share from 0 to 1.</summary>
    internal void Blend(double share)
    {
        _gateway.RequireThread();
        for (int index = 0; index < _bones.Length; index++)
        {
            Bone2D bone = _bones[index];
            (Vector2 position, float rotation) = _kept[index];
            bone.Position = bone.Position.Lerp(to: position, weight: (float)share);
            bone.Rotation = Mathf.LerpAngle(from: bone.Rotation, to: rotation, weight: (float)share);
        }
    }

    private readonly MainThreadGateway _gateway;
    private readonly Bone2D[] _bones;
    private readonly (Vector2 Position, float Rotation)[] _kept;
}
