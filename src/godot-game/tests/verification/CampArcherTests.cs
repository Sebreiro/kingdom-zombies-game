using System.Linq;
using KingdomZombies.Foundation.Camp.Cues;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Rig;
using KingdomZombies.Foundation.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Verifies that a camp archer is shown as a survivor with a bow: its outfit, its aim and the release of its shot.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampArcherTests
{
    /// <summary>An archer wears the coat, cap, trousers and boots on the survivor body and holds a bow.</summary>
    [Fact]
    public void Archer_WearsCoatAndCapWithABow()
    {
        EquipmentProjectionSubject subject = Subject(archer: new CampArcher(), target: null, released: false,
                elapsed: 0);
        (subject.Body, subject.Hostile, subject.Crowned).ShouldBe(expected: (RigBodies.Survivor, false, false));
        subject.Layers.Select(selector: layer => (layer.Slot, layer.Item)).ShouldBe(expected:
                [("headwear", "IT-14"), ("torso", "IT-13"), ("legs", "IT-12"), ("boots", "IT-17"), ("left", "IT-07")]);
        subject.At.ShouldBe(expected: (-21_000, 1000 + 5250));
    }

    /// <summary>Without a target the archer stands idle and looks the way its post faces.</summary>
    [Fact]
    public void Archer_WithoutTarget_StandsIdle()
    {
        RigFrame frame = Frame(motion: Motion(), subject: Subject(archer: new CampArcher(), target: null,
                released: false, elapsed: 0), elapsed: 0);
        (frame.BowStage, frame.Facing, frame.LeftArrow, frame.UpperMix).ShouldBe(
                expected: (RigNames.BowInactive, -1, false, 0));
    }

    /// <summary>
    /// The archer turns to its target and draws; a release looses the string, nocks the next arrow in the second half
    /// of the firing interval and ends drawn again.
    /// </summary>
    [Fact]
    public void Archer_WithTarget_AimsReleasesAndNocks()
    {
        var archer = new CampArcher();
        RigMotion motion = Motion();
        RigFrame Show(long elapsed, bool released)
        {
            return Frame(motion: motion, subject: Subject(archer: archer, target: (-11_000, 1000), released: released,
                    elapsed: elapsed), elapsed: elapsed);
        }

        _ = Show(elapsed: 0, released: false);
        RigFrame aimed = Show(elapsed: 400, released: false);
        (aimed.BowStage, aimed.Facing, aimed.LeftArrow, aimed.BowDraw).ShouldBe(
                expected: (RigNames.BowAim, 1, true, 1));
        aimed.ActSeek.ShouldBeLessThan(expected: 0.5, customMessage: "a target below the post is aimed at downwards");
        Show(elapsed: 1000, released: true).BowStage.ShouldBe(expected: RigNames.BowRecovery);
        RigFrame loosed = Show(elapsed: 1500, released: false);
        (loosed.LeftArrow, loosed.BowDraw).ShouldBe(expected: (false, 0));
        Show(elapsed: 2100, released: false).LeftArrow.ShouldBeTrue();
        RigFrame ready = Show(elapsed: 2400, released: false);
        (ready.BowStage, ready.BowDraw).ShouldBe(expected: (RigNames.BowAim, 1));
    }

    /// <summary>An archer whose target fell keeps its aim until the shot ends, then stands idle.</summary>
    [Fact]
    public void Archer_TargetFallsDuringTheShot_FinishesIt()
    {
        var archer = new CampArcher();
        (double x, double y) sight = ArrowPath.Sight(release: (-21_000, 7850), target: (-11_000, 1000));
        Subject(archer: archer, target: (-11_000, 1000), released: true, elapsed: 1000).Aim
                .ShouldBe(expected: sight);
        EquipmentProjectionSubject during = Subject(archer: archer, target: null, released: false, elapsed: 1200);
        (during.Aim, during.StrikeAt, during.StrikeUntil).ShouldBe(expected: (sight, 1000, 2400));
        EquipmentProjectionSubject after = Subject(archer: archer, target: null, released: false, elapsed: 2400);
        (after.Aim, after.StrikeAt).ShouldBe(expected: (null, null));
    }

    /// <summary>A release seen without any known target is not shown, so an archer never strikes in melee.</summary>
    [Fact]
    public void Archer_ReleaseWithoutATarget_IsNotAStrike()
    {
        EquipmentProjectionSubject subject = Subject(archer: new CampArcher(), target: null, released: true,
                elapsed: 5);
        (subject.Aim, subject.StrikeAt, subject.StrikeUntil).ShouldBe(expected: (null, null, null));
    }

    /// <summary>A clock that goes back forgets the release, so the shot is not shown a second time.</summary>
    [Fact]
    public void Archer_ClockGoesBack_ForgetsTheRelease()
    {
        var archer = new CampArcher();
        _ = Subject(archer: archer, target: (-11_000, 1000), released: true, elapsed: 1000);
        _ = Subject(archer: archer, target: (-11_000, 1000), released: false, elapsed: 500);
        Subject(archer: archer, target: (-11_000, 1000), released: false, elapsed: 1100).StrikeAt.ShouldBeNull();
    }

    private static EquipmentProjectionSubject Subject(CampArcher archer, (double X, double Y)? target, bool released,
            long elapsed)
    {
        var post = new CampGuardPost(slot: "left.tower.1.guard-0", x: -21_000, height: 84, facing: -1,
                intervalMilliseconds: 1400);
        return archer.Subject(post: post, ground: 1000, target: target, released: released, elapsed: elapsed);
    }

    private static RigMotion Motion()
    {
        return new RigMotion(walkStride: 1.5, jogStride: 2, runStride: 3, offset: 0, collapseMilliseconds: 500);
    }

    private static RigFrame Frame(RigMotion motion, EquipmentProjectionSubject subject, long elapsed)
    {
        return motion.Advance(subject: subject, elapsed: elapsed, cursor: null, work: null);
    }
}
