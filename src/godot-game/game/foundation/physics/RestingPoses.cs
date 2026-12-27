using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Foundation.Rig;

namespace KingdomZombies.Foundation.Physics;

/// <summary>
/// The poses of bodies whose fall nobody saw: they lay there when the player joined or came near. Each kind of body
/// has a few of them, made once by letting it fall from standing.
/// </summary>
internal sealed class RestingPoses
{
    /// <summary>How many poses a kind of body has.</summary>
    internal const int Kinds = 12;

    /// <summary>
    /// Gets a pose of a body. The offset, from 0 to below 1, chooses it. A pack on its back has its own poses, because
    /// the body lies on it; the worn spots are those of that pack.
    /// </summary>
    internal RagdollPose Of(string body, RagdollShape shape, double offset, string? pack = null,
            ImmutableArray<GroundContact> worn = default)
    {
        int kind = (int)(offset * 997) % Kinds;
        if (!_poses.TryGetValue(key: (body, pack, kind), value: out RagdollPose? pose))
        {
            pose = Fall(shape: shape, kind: kind, worn: worn);
            _poses.Add(key: (body, pack, kind), value: pose);
        }

        return pose;
    }

    private readonly Dictionary<(string Body, string? Pack, int Kind), RagdollPose> _poses = [];

    private static RagdollPose Fall(RagdollShape shape, int kind, ImmutableArray<GroundContact> worn)
    {
        double[] turns = [.. RagdollBone.All.Select(selector: (bone, index) => bone.Parent < 0 ? 0
                : Math.Clamp(value: (RigChance.Of(moment: index, offset: 0, kind: kind) - 0.5) * 0.7, min: bone.From,
                        max: bone.To))];
        double tip = 1.4 + RigChance.Of(moment: 20, offset: 0, kind: kind);
        var body = new Ragdoll(shape: shape, start: new RagdollPose(x: 0, y: shape.Joints[0].y, turns: [.. turns]),
                push: new FallPush { Forward = 0, Down = 0, Tip = kind % 2 == 0 ? tip : -tip }, ground: 0,
                worn: worn);
        body.Settle();
        return body.Pose();
    }
}
