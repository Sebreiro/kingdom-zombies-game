using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using KingdomZombies.Foundation.Physics;

namespace KingdomZombies.Verification.Tests;

/// <summary>The measures of the real bodies and many different ways to die, for the tests of the falls.</summary>
internal static partial class RagdollSamples
{
    /// <summary>Reads how thick a body is and where its bones hang from its scene.</summary>
    internal static RagdollShape Shape(string body)
    {
        string scene = File.ReadAllText(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/assets/characters/rig/" + body + ".tscn"));
        double[][] rests = [.. RagdollBone.All.Select(selector: bone => Numbers(text: RestPattern().Matches(
                input: scene).First(predicate: match => Names(match: match, bone: bone)).Groups["numbers"].Value))];
        return new RagdollShape(joints: [.. rests.Select(selector: rest => (rest[4], rest[5]))],
                spots: [.. FleshPattern().Matches(input: scene).SelectMany(selector: match =>
                {
                    int bone = RagdollBone.All.IndexOf(item: RagdollBone.All.First(predicate: item =>
                            Names(match: match, bone: item)));
                    return Numbers(text: match.Groups["numbers"].Value).Chunk(size: 3).Select(selector: spot =>
                            new GroundContact(body: bone, x: spot[0], y: spot[1], radius: spot[2]));
                })]);
    }

    /// <summary>
    /// Gets a death that belongs to a number: a pose between standing and running, and a push as a blow, an arrow or
    /// weakness gives it.
    /// </summary>
    internal static Ragdoll Death(RagdollShape shape, int seed, double ground = 0)
    {
        var random = new Random(Seed: seed);
        double step = (random.NextDouble() - 0.5) * 2;
        double[] turns = [.. RagdollBone.All.Select(selector: bone => bone.Name switch
        {
            "LegFrontUpper" => (-0.6 * step) - 0.1,
            "LegBackUpper" => (0.6 * step) - 0.1,
            "LegFrontLower" or "LegBackLower" => 0.2 + (random.NextDouble() * 0.7),
            "ArmFrontUpper" => (0.6 * step) - (random.NextDouble() * 1.5),
            "ArmBackUpper" => (-0.6 * step) - (random.NextDouble() * 1.5),
            "ArmFrontLower" or "ArmBackLower" => -0.3 - (random.NextDouble() * 1.4),
            "Hips" or "Spine" or "Chest" => random.NextDouble() * 0.15,
            _ => 0,
        })];
        return new Ragdoll(shape: shape, start: new RagdollPose(x: 0, y: shape.Joints[0].y, turns: [.. turns]),
                push: new FallPush
                {
                    Forward = (random.NextDouble() - 0.5) * 680,
                    Down = (random.NextDouble() - 0.5) * 300,
                    Tip = (1 + (random.NextDouble() * 1.5)) * (random.Next(maxValue: 2) == 0 ? -1 : 1),
                }, ground: ground);
    }

    /// <summary>Gets how far each spot of a pose is above a ground; the least of them touches it.</summary>
    internal static double Gap(RagdollShape shape, RagdollPose pose, double ground)
    {
        (double x, double y, double angle)[] bones = Bones(shape: shape, pose: pose);
        return shape.Spots.Min(selector: spot =>
        {
            (double x, double y, double angle) = bones[spot.Body];
            return ground - (y + (spot.X * Math.Sin(a: angle)) + (spot.Y * Math.Cos(d: angle)) + spot.Radius);
        });
    }

    /// <summary>Gets where the joint of each bone is and how it is turned in all.</summary>
    internal static (double x, double y, double angle)[] Bones(RagdollShape shape, RagdollPose pose)
    {
        var bones = new (double x, double y, double angle)[RagdollBone.All.Length];
        bones[0] = (pose.X, pose.Y, pose.Turns[0]);
        for (int index = 1; index < bones.Length; index++)
        {
            (double x, double y, double angle) = bones[RagdollBone.All[index].Parent];
            (double sin, double cos) = Math.SinCos(x: angle);
            (double jointX, double jointY) = shape.Joints[index];
            bones[index] = (x + (jointX * cos) - (jointY * sin), y + (jointX * sin) + (jointY * cos),
                    angle + pose.Turns[index]);
        }

        return bones;
    }

    private static bool Names(Match match, RagdollBone bone)
    {
        return StringComparer.Ordinal.Equals(x: match.Groups["bone"].Value, y: bone.Name);
    }

    private static double[] Numbers(string text)
    {
        return [.. text.Split(separator: ',').Select(selector: number => double.Parse(s: number,
                provider: CultureInfo.InvariantCulture))];
    }

    [GeneratedRegex(pattern: "\\[node name=\"(?<bone>\\w+)\" type=\"Bone2D\"[^\\[]*?"
            + "rest = Transform2D\\((?<numbers>[^)]*)\\)", options: RegexOptions.ExplicitCapture,
            matchTimeoutMilliseconds: 5000)]
    private static partial Regex RestPattern();

    [GeneratedRegex(pattern: "metadata/flesh_(?<bone>\\w+) = PackedFloat32Array\\((?<numbers>[^)]*)\\)",
            options: RegexOptions.ExplicitCapture, matchTimeoutMilliseconds: 5000)]
    private static partial Regex FleshPattern();
}
