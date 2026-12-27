using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Foundation.Physics;
using Shouldly;
using Xunit;
using static KingdomZombies.Verification.Tests.RagdollSamples;

namespace KingdomZombies.Verification.Tests;

/// <summary>Verifies how the bodies of the dead fall and come to rest.</summary>
[Trait("Tier", "1")]
public sealed class RagdollTests
{
    /// <summary>
    /// Every body stops after a few seconds, however it died. It lies on the ground, neither in it nor above it, and
    /// it does not sit or stand.
    /// </summary>
    [Theory]
    [InlineData("ch01")]
    [InlineData("ch02")]
    [InlineData("ch03")]
    [InlineData("ch04")]
    [InlineData("ch05")]
    [InlineData("ch06")]
    [InlineData("ch07")]
    [InlineData("ch08")]
    public void Fall_AnyDeath_LiesOnTheGround(string body)
    {
        RagdollShape shape = Shape(body: body);
        double thick = shape.Spots.Where(predicate: spot => spot.Body is 1 or 2).Max(selector: spot => spot.Radius);
        var heights = new List<double>();
        for (int seed = 0; seed < 40; seed++)
        {
            Ragdoll fall = Death(shape: shape, seed: seed);
            fall.Settle();
            RagdollPose pose = fall.Pose();
            fall.Seconds.ShouldBeInRange(from: 0.5, to: 6, customMessage: "seed " + seed);
            Gap(shape: shape, pose: pose, ground: 0).ShouldBe(expected: 0, tolerance: 0.01,
                    customMessage: "seed " + seed);
            heights.Add(item: -Bones(shape: shape, pose: pose)[2].y - thick);
        }

        heights.Sort();
        heights[20].ShouldBeLessThan(expected: 15, customMessage: "most bodies lie flat on the trunk");
        heights[35].ShouldBeLessThan(expected: 45, customMessage: "few bodies stay slumped");
        heights[^1].ShouldBeLessThan(expected: 80, customMessage: "nobody stands or kneels upright");
    }

    /// <summary>At rest no joint is bent farther than it can be; the limits give a little under the weight.</summary>
    [Fact]
    public void Fall_KeepsTheJointsWithinTheirLimits()
    {
        RagdollShape shape = Shape(body: "ch01");
        for (int seed = 0; seed < 40; seed++)
        {
            Ragdoll fall = Death(shape: shape, seed: seed);
            fall.Settle();
            ImmutableArray<double> turns = fall.Pose().Turns;
            for (int index = 1; index < turns.Length; index++)
            {
                RagdollBone bone = RagdollBone.All[index];
                turns[index].ShouldBeInRange(from: bone.From - 0.2, to: bone.To + 0.2,
                        customMessage: "seed " + seed + " " + bone.Name);
            }
        }
    }

    /// <summary>
    /// The same death looks the same on every machine, whether the frames are short or long, and nothing moves any more
    /// after the end.
    /// </summary>
    [Fact]
    public void Fall_AnyFrameRate_EndsInTheSamePose()
    {
        RagdollShape shape = Shape(body: "ch03");
        Ragdoll smooth = Death(shape: shape, seed: 5);
        Ragdoll rough = Death(shape: shape, seed: 5);
        while (!smooth.Stopped)
        {
            smooth.Advance(seconds: 1 / 144.0);
        }

        while (!rough.Stopped)
        {
            rough.Advance(seconds: 0.21);
        }

        RagdollPose end = smooth.Pose();
        rough.Pose().Turns.ShouldBe(expected: end.Turns);
        smooth.Advance(seconds: 10);
        (smooth.Pose().X, smooth.Pose().Y).ShouldBe(expected: (end.X, end.Y));
        smooth.Pose().Turns.ShouldBe(expected: end.Turns);
    }

    /// <summary>The fall begins in the pose of the living and without a jump of any joint.</summary>
    [Fact]
    public void Fall_BeginsInTheLastPose()
    {
        RagdollShape shape = Shape(body: "ch01");
        double[] turns = [.. RagdollBone.All.Select(selector: bone => bone.Name is "ArmFrontUpper" ? -3.3
                : bone.Name is "ArmFrontLower" ? 0.3 : 0)];
        var fall = new Ragdoll(shape: shape, start: new RagdollPose(x: 3, y: shape.Joints[0].y, turns: [.. turns]),
                push: default, ground: 0);
        RagdollPose start = fall.Pose();
        start.X.ShouldBe(expected: 3, tolerance: 0.001);
        start.Y.ShouldBe(expected: shape.Joints[0].y, tolerance: 0.001);
        start.Turns.Select(selector: (turn, index) => Math.Abs(value: Math.IEEERemainder(x: turn - turns[index],
                y: 2 * Math.PI))).Max().ShouldBeLessThan(expected: 0.001);
        fall.Advance(seconds: 1 / 60.0);
        RagdollPose next = fall.Pose();
        next.Turns.Select(selector: (turn, index) => Math.Abs(value: turn - start.Turns[index])).Max()
                .ShouldBeLessThan(expected: 0.35);
    }

    /// <summary>Someone who dies in a jump falls down to the ground below.</summary>
    [Fact]
    public void Fall_FromAJump_ReachesTheGround()
    {
        RagdollShape shape = Shape(body: "ch02");
        Ragdoll fall = Death(shape: shape, seed: 3, ground: 260);
        fall.Settle();
        Gap(shape: shape, pose: fall.Pose(), ground: 260).ShouldBe(expected: 0, tolerance: 0.01);
    }

    /// <summary>
    /// The blow throws someone in a jump as fast as someone who stands: how high the feet are gives it no more force.
    /// </summary>
    [Fact]
    public void Fall_StruckInAJump_IsThrownAsFastAsFromTheGround()
    {
        RagdollShape shape = Shape(body: "ch01");
        double[] ways = [.. new double[] { 0, 192 }.Select(selector: ground =>
        {
            var fall = new Ragdoll(shape: shape, start: new RagdollPose(x: 0, y: shape.Joints[0].y,
                    turns: [.. RagdollBone.All.Select(selector: _ => 0.0)]),
                    push: new FallPush { Forward = 0, Down = 0, Tip = 2.2 }, ground: ground);
            fall.Advance(seconds: 0.05);
            return fall.Pose().X;
        })];
        ways[0].ShouldBeGreaterThan(expected: 5);
        ways[1].ShouldBe(expected: ways[0], tolerance: 4);
    }

    /// <summary>The push decides the side to which a body falls.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void Fall_PushedOver_FallsAwayFromTheBlow(int side)
    {
        RagdollShape shape = Shape(body: "ch01");
        var fall = new Ragdoll(shape: shape, start: new RagdollPose(x: 0, y: shape.Joints[0].y,
                turns: [.. RagdollBone.All.Select(selector: _ => 0.0)]),
                push: new FallPush { Forward = 0, Down = 0, Tip = 2.2 * side }, ground: 0);
        fall.Settle();
        (double x, double y, double angle)[] bones = Bones(shape: shape, pose: fall.Pose());
        ((bones[4].x - bones[0].x) * side).ShouldBeGreaterThan(expected: 40);
    }

    /// <summary>A pack on the back is not pressed into the ground: the body lies on it.</summary>
    [Fact]
    public void Fall_WithAPack_LiesOnThePack()
    {
        RagdollShape shape = Shape(body: "ch01");
        ImmutableArray<GroundContact> pack =
        [
            new(body: 2, x: -44, y: -40, radius: 0), new(body: 2, x: -44, y: 30, radius: 0),
        ];
        var fall = new Ragdoll(shape: shape, start: new RagdollPose(x: 0, y: shape.Joints[0].y,
                turns: [.. RagdollBone.All.Select(selector: _ => 0.0)]),
                push: new FallPush { Forward = 0, Down = 0, Tip = -2.2 }, ground: 0, worn: pack);
        fall.Settle();
        (double x, double y, double angle) = Bones(shape: shape, pose: fall.Pose())[2];
        pack.Max(selector: spot => y + (spot.X * Math.Sin(a: angle)) + (spot.Y * Math.Cos(d: angle)))
                .ShouldBeLessThan(expected: 0.01);
        double.IsFinite(d: x).ShouldBeTrue();
    }

    /// <summary>
    /// A body whose pack somebody takes was lying on it and sinks to the ground. The poses of bodies that nobody saw
    /// fall leave room for the pack.
    /// </summary>
    [Fact]
    public void Fall_WhenThePackIsTaken_SinksToTheGround()
    {
        RagdollShape shape = Shape(body: "ch01");
        ImmutableArray<GroundContact> pack =
        [
            new(body: 2, x: -44, y: -40, radius: 0), new(body: 2, x: -44, y: 30, radius: 0),
        ];
        var worn = new RagdollShape(joints: shape.Joints, spots: [.. shape.Spots, .. pack]);
        var poses = new RestingPoses();
        var before = new List<double>();
        var after = new List<double>();
        for (int kind = 0; kind < RestingPoses.Kinds; kind++)
        {
            RagdollPose on = poses.Of(body: "CH-01", shape: shape, offset: (kind + 0.5) / 997, pack: "IT-24",
                    worn: pack);
            Gap(shape: worn, pose: on, ground: 0).ShouldBe(expected: 0, tolerance: 0.01);
            var fall = new Ragdoll(shape: shape, start: on, push: default, ground: 0);
            fall.Settle();
            before.Add(item: -Bones(shape: shape, pose: on)[2].y);
            after.Add(item: -Bones(shape: shape, pose: fall.Pose())[2].y);
        }

        double thick = shape.Spots.Where(predicate: spot => spot.Body is 1 or 2).Max(selector: spot => spot.Radius);
        before.Count(predicate: height => height > thick + 15).ShouldBeGreaterThan(expected: 3,
                customMessage: "some bodies lie on the pack");
        after.ShouldAllBe(elementPredicate: height => height < thick + 15);

        poses.Of(body: "CH-01", shape: shape, offset: 0.37).ShouldNotBeSameAs(expected: poses.Of(body: "CH-01",
                shape: shape, offset: 0.37, pack: "IT-24", worn: pack));
    }

    /// <summary>
    /// A body whose fall nobody saw lies there at once in one of a few poses, always in the same one for the same
    /// character.
    /// </summary>
    [Fact]
    public void RestingPoses_LieOnTheGroundAndDiffer()
    {
        RagdollShape shape = Shape(body: "ch01");
        var poses = new RestingPoses();
        RagdollPose[] many = [.. Enumerable.Range(start: 0, count: 100).Select(selector: index => poses.Of(
                body: "CH-01", shape: shape, offset: index / 100.0))];
        many.ShouldAllBe(elementPredicate: pose => Math.Abs(value: Gap(shape: shape, pose: pose,
                ground: 0)) < 0.01);
        many.Distinct().Count().ShouldBeInRange(from: 6, to: RestingPoses.Kinds);
        poses.Of(body: "CH-01", shape: shape, offset: 0.37).ShouldBeSameAs(expected: many[37]);
        new RestingPoses().Of(body: "CH-01", shape: shape, offset: 0.37).Turns.ShouldBe(expected: many[37].Turns);
    }
}
