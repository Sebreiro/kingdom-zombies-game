using System.Linq;
using KingdomZombies.Foundation;
using KingdomZombies.Foundation.Controls;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves which requests the held keys, the attack button and the pointer cause.</summary>
[Trait("Tier", "1")]
public sealed class WorldInputPolicyTests
{
    /// <summary>The survivor looks to the pointer's side; the dead zone keeps the last side.</summary>
    [Fact]
    public void Motion_Pointer_DecidesTheLook()
    {
        var motion = new FoundationMotionInput { PointerSeen = true };
        Next(motion: motion, direction: 0, offset: null).ShouldBe(expected: (0, false, 0));
        Next(motion: motion, direction: 1, offset: 149.9).ShouldBe(expected: (1, false, 0));
        Next(motion: motion, direction: 1, offset: -150).ShouldBe(expected: (1, false, -1));
        Next(motion: motion, direction: 1, offset: 149.9).ShouldBeNull();
        Next(motion: motion, direction: 1, offset: null).ShouldBeNull();
        Next(motion: motion, direction: 1, offset: 5000).ShouldBe(expected: (1, false, 1));
        Next(motion: motion, direction: 0, offset: 5000).ShouldBe(expected: (0, false, 1));
        motion.Reset();
        Next(motion: motion, direction: 0, offset: null).ShouldBe(expected: (0, false, 0));
    }

    /// <summary>A game that never saw a pointer event leaves the look to the direction of travel.</summary>
    [Fact]
    public void Motion_WithoutPointer_LooksWhereItGoes()
    {
        var motion = new FoundationMotionInput();
        Next(motion: motion, direction: 1, offset: -5000).ShouldBe(expected: (1, false, 0));
        Next(motion: motion, direction: 1, offset: -5000, sprint: true).ShouldBe(expected: (1, true, 1));
        motion.PointerSeen = true;
        motion.Reset();
        Next(motion: motion, direction: 1, offset: -5000).ShouldBe(expected: (1, false, -1));
    }

    /// <summary>A run looks where it goes, but a strike or a draw keeps the look at the pointer.</summary>
    [Fact]
    public void Motion_Run_TurnsAwayFromThePointerUnlessFighting()
    {
        var motion = new FoundationMotionInput { PointerSeen = true };
        Next(motion: motion, direction: 1, offset: -5000, sprint: true).ShouldBe(expected: (1, true, 1));
        Next(motion: motion, direction: 1, offset: -5000, sprint: true, fighting: true)
                .ShouldBe(expected: (1, true, -1));
        Next(motion: motion, direction: 1, offset: -5000, sprint: true).ShouldBe(expected: (1, true, 1));
        Next(motion: motion, direction: 0, offset: -5000, sprint: true).ShouldBe(expected: (0, true, -1));
        Next(motion: motion, direction: 1, offset: -5000).ShouldBe(expected: (1, false, -1));
    }

    /// <summary>
    /// A strike close to the survivor turns it on the host, so the look takes the same side and the pointer decides
    /// again right after. Without the repeat the survivor kept walking backward with the pointer far in front of it.
    /// </summary>
    [Fact]
    public void Motion_StrikeInTheDeadZone_KeepsTheLookWithTheHost()
    {
        var motion = new FoundationMotionInput { PointerSeen = true };
        Next(motion: motion, direction: 1, offset: 5000).ShouldBe(expected: (1, false, 1));
        motion.Follow(offset: -100);
        Next(motion: motion, direction: 1, offset: -100).ShouldBe(expected: (1, false, -1));
        Next(motion: motion, direction: 1, offset: -100).ShouldBeNull();
        Next(motion: motion, direction: 1, offset: 5000).ShouldBe(expected: (1, false, 1));
        motion.Follow(offset: 5000);
        Next(motion: motion, direction: 1, offset: 5000).ShouldBeNull(customMessage: "too far for a doubt");
        motion.Follow(offset: 999);
        Next(motion: motion, direction: 1, offset: 999)
                .ShouldBe(expected: (1, false, 1), customMessage: "a newer place on the host may have turned it");
    }

    /// <summary>
    /// A strike to the back out of a run: the run does not send its own look again, which would turn the survivor away
    /// from the target for a moment, and the look follows the strike as soon as it shows.
    /// </summary>
    [Fact]
    public void Motion_StrikeOutOfARun_WaitsUntilTheStrikeShows()
    {
        var motion = new FoundationMotionInput { PointerSeen = true };
        Next(motion: motion, direction: 1, offset: 900, sprint: true).ShouldBe(expected: (1, true, 1));
        motion.Follow(offset: -900);
        Next(motion: motion, direction: 1, offset: -900, sprint: true).ShouldBeNull();
        Next(motion: motion, direction: 1, offset: -900, sprint: true, fighting: true)
                .ShouldBe(expected: (1, true, -1));
        Next(motion: motion, direction: 1, offset: -900, sprint: true, fighting: true).ShouldBeNull();
        Next(motion: motion, direction: 1, offset: 900, sprint: true).ShouldBe(expected: (1, true, 1));
        motion.Follow(offset: 900);
        Next(motion: motion, direction: 1, offset: 900, sprint: true).ShouldBeNull();
        Next(motion: motion, direction: 1, offset: 900, sprint: true, fighting: true)
                .ShouldBe(expected: (1, true, 1), customMessage: "the host may have seen the aim on the other side");
    }

    /// <summary>
    /// A held melee button fights from the press to the release, also between two strikes, so a run does not turn the
    /// survivor away from the target after each strike. A refused strike never begins, and then the button fights no
    /// longer: an exhausted survivor runs away although the player still holds it.
    /// </summary>
    [Fact]
    public void Attack_MeleeHeld_FightsWhileItStrikes()
    {
        var attack = new FoundationHandInput(right: false);
        EquipmentProjectionSubject ready = Subject(left: "Empty");
        EquipmentProjectionSubject striking = Subject(left: "Empty", strike: (100, 800));
        attack.Fighting(now: 0).ShouldBeFalse();
        attack.Press(aim: (100, 200), actor: ready, now: 100);
        attack.Fighting(now: 599).ShouldBeTrue(customMessage: "the strike may still show");
        attack.Hold(held: true, aim: (100, 200), actor: striking, elapsed: 150, now: 150, own: (100, 800));
        attack.Fighting(now: 5000).ShouldBeTrue(customMessage: "the strike began, the next one follows");
        attack.Hold(held: true, aim: (100, 200), actor: ready, elapsed: 800, now: 800, own: (100, 800))
                .ShouldBe(expected: ("attack", "left", (100, 200)));
        attack.Fighting(now: 1299).ShouldBeTrue();
        attack.Hold(held: true, aim: (100, 200), actor: ready, elapsed: 1300, now: 1300, own: (100, 800))
                .ShouldBeNull();
        attack.Fighting(now: 1300).ShouldBeFalse(customMessage: "refused");
        attack.Press(aim: (100, 200), actor: ready, now: 2000);
        attack.Hold(held: false, aim: (100, 200), actor: ready, elapsed: 2016, now: 2016);
        attack.Fighting(now: 2016).ShouldBeFalse(customMessage: "released");
        attack.Press(aim: (100, 200), actor: Subject(left: "IT-07"), now: 3000);
        attack.Fighting(now: 9000).ShouldBeTrue(customMessage: "a drawn bow");
        attack.Cancel();
        attack.Fighting(now: 9000).ShouldBeFalse();
    }

    /// <summary>A strike in a game that never saw a pointer event asks for no look.</summary>
    [Fact]
    public void Motion_StrikeWithoutPointer_AsksForNoLook()
    {
        var motion = new FoundationMotionInput();
        Next(motion: motion, direction: 1, offset: null).ShouldBe(expected: (1, false, 0));
        motion.Follow(offset: -5000);
        Next(motion: motion, direction: 1, offset: null).ShouldBeNull();
    }

    /// <summary>A jump is always sent, also when nothing else changed.</summary>
    [Fact]
    public void Motion_Jump_IsSentEachTime()
    {
        var motion = new FoundationMotionInput { PointerSeen = true };
        Next(motion: motion, direction: 1, offset: 900).ShouldBe(expected: (1, false, 1));
        motion.Next(held: (1, false, true), offset: 900, fighting: false).ShouldBe(expected: (1, false, 1));
        motion.Next(held: (1, false, true), offset: 900, fighting: false).ShouldBe(expected: (1, false, 1));
        Next(motion: motion, direction: 1, offset: 900).ShouldBeNull();
    }

    /// <summary>A bow draws on the press, follows the pointer at most every 100 ms and shoots on the release.</summary>
    [Fact]
    public void Attack_Bow_DrawsAimsAndShoots()
    {
        var attack = new FoundationHandInput(right: false);
        EquipmentProjectionSubject bow = Subject(left: "IT-07");
        attack.Drawing.ShouldBeFalse();
        attack.Press(aim: (100, 200), actor: bow, now: 1000).ShouldBe(expected: ("draw", null, (100, 200)));
        attack.Drawing.ShouldBeTrue();
        attack.Hold(held: true, aim: (900, 200), actor: bow, elapsed: 0, now: 1099).ShouldBeNull();
        attack.Hold(held: true, aim: (900, 200), actor: bow, elapsed: 0, now: 1100)
                .ShouldBe(expected: ("draw", null, (900, 200)));
        attack.Hold(held: true, aim: (999, 101), actor: bow, elapsed: 0, now: 1300).ShouldBeNull();
        attack.Hold(held: true, aim: (999, 100), actor: bow, elapsed: 0, now: 1300)
                .ShouldBe(expected: ("draw", null, (999, 100)));
        attack.Hold(held: true, aim: null, actor: bow, elapsed: 0, now: 1500).ShouldBeNull();
        attack.Hold(held: false, aim: (950, 100), actor: bow, elapsed: 0, now: 1501)
                .ShouldBe(expected: ("attack", "left", (950, 100)));
        attack.Drawing.ShouldBeFalse();
        attack.Hold(held: false, aim: (950, 100), actor: bow, elapsed: 0, now: 1502).ShouldBeNull();
        attack.Cancel().ShouldBeNull();
    }

    /// <summary>
    /// A release while the last shot recovers waits for the end of that interval, still following the aim.
    /// </summary>
    [Fact]
    public void Attack_BowReleasedTooEarly_ShootsWhenReady()
    {
        var attack = new FoundationHandInput(right: false);
        EquipmentProjectionSubject recovering = Subject(left: "IT-07", strike: (1000, 2200));
        attack.Press(aim: (100, 200), actor: recovering, now: 0).ShouldNotBeNull().kind
                .ShouldBe(expected: "draw");
        attack.Hold(held: false, aim: (100, 200), actor: recovering, elapsed: 2199, now: 500).ShouldBeNull();
        attack.Hold(held: false, aim: (500, 200), actor: recovering, elapsed: 2199, now: 501)
                .ShouldBe(expected: ("draw", null, (500, 200)));
        attack.Hold(held: false, aim: (500, 200), actor: recovering, elapsed: 2200, now: 502)
                .ShouldBe(expected: ("attack", "left", (500, 200)));
    }

    /// <summary>
    /// A key whose release another window got does not stay held or blocked, whichever key it is; one that is still
    /// down stays blocked, and the attack button is left alone.
    /// </summary>
    [Fact]
    public void Input_ReleaseInAnotherWindow_LetsGoOfEveryKey()
    {
        const int Still = 68;
        int[] keys = [4194320, 4194322, 4194306, 4194305, 65, Still, 81];
        var input = new FoundationInput();
        input.Mouse(pressed: true);
        foreach (int key in keys)
        {
            input.Set(key: key, pressed: true);
        }

        input.Release(down: key => key == Still);
        keys.Where(predicate: key => input.Held(key: key)).ShouldBe(expected: [Still]);
        input.Held(action: ControlAction.RightHand).ShouldBeTrue();
        foreach (int key in keys)
        {
            input.Set(key: key, pressed: true);
        }

        input.Clear();
        input.Release(down: key => key == Still);
        foreach (int key in keys)
        {
            input.Set(key: key, pressed: true);
            input.FreshPress.ShouldBe(expected: key != Still);
        }
    }

    /// <summary>The button counts as held from a fresh press in the world until a release or a lost input.</summary>
    [Fact]
    public void Input_MouseHeld_EndsWithTheWorldInput()
    {
        var input = new FoundationInput();
        input.Mouse(pressed: true);
        input.Held(action: ControlAction.RightHand).ShouldBeTrue();
        input.Mouse(pressed: false);
        input.Held(action: ControlAction.RightHand).ShouldBeFalse();
        input.Mouse(pressed: true);
        input.SetContext(gameplay: false);
        input.SetContext(gameplay: true);
        input.Held(action: ControlAction.RightHand).ShouldBeFalse();
        input.Mouse(pressed: true);
        input.Held(action: ControlAction.RightHand).ShouldBeFalse();
        input.Mouse(pressed: false);
        input.Mouse(pressed: true);
        input.Held(action: ControlAction.RightHand).ShouldBeTrue();
    }

    /// <summary>Losing the input or the arrows lets the string down once and never shoots.</summary>
    [Fact]
    public void Attack_BowInterrupted_LetsTheStringDown()
    {
        var attack = new FoundationHandInput(right: false);
        EquipmentProjectionSubject bow = Subject(left: "IT-07");
        _ = attack.Press(aim: (100, 200), actor: bow, now: 0);
        attack.Cancel().ShouldBe(expected: ("draw", null, null));
        attack.Cancel().ShouldBeNull();
        attack.Hold(held: false, aim: (100, 200), actor: bow, elapsed: 0, now: 9).ShouldBeNull();
        foreach (EquipmentProjectionSubject? changed in new[] { Subject(left: "IT-07", arrows: false), null,
            Subject(left: "IT-07", broken: true) })
        {
            _ = attack.Press(aim: (100, 200), actor: bow, now: 0);
            attack.Hold(held: true, aim: (100, 200), actor: changed, elapsed: 0, now: 5)
                    .ShouldBe(expected: ("draw", null, null));
            attack.Drawing.ShouldBeFalse();
        }
    }

    /// <summary>A bow that cannot shoot still asks for the attack, so the host's answer names the reason.</summary>
    [Fact]
    public void Attack_UnusableBow_AsksOnce()
    {
        var attack = new FoundationHandInput(right: false);
        EquipmentProjectionSubject empty = Subject(left: "IT-07", arrows: false);
        attack.Press(aim: (1, 2), actor: empty, now: 0).ShouldBe(expected: ("attack", "left", (1, 2)));
        attack.Hold(held: true, aim: (1, 2), actor: empty, elapsed: 0, now: 900).ShouldBeNull();
        attack.Press(aim: (1, 2), actor: Subject(left: "IT-07", broken: true), now: 0)
                .ShouldBe(expected: ("attack", "left", (1, 2)));
        attack.Press(aim: (1, 2), actor: null, now: 0).ShouldBe(expected: ("attack", "left", (1, 2)));
        attack.Hold(held: true, aim: (1, 2), actor: null, elapsed: 0, now: 900).ShouldBeNull();
    }

    /// <summary>
    /// Without a bow a press strikes, and holding strikes again only after a strike of the hand that the status told,
    /// when the interval of the hand is over.
    /// </summary>
    [Fact]
    public void Attack_MeleeHeld_RepeatsAfterEachStrike()
    {
        var attack = new FoundationHandInput(right: false);
        EquipmentProjectionSubject rest = Subject(left: "IT-03");
        EquipmentProjectionSubject strike = Subject(left: "IT-03", strike: (0, 600));
        attack.Press(aim: (1, 2), actor: rest, now: 0).ShouldBe(expected: ("attack", "left", (1, 2)));
        attack.Hold(held: true, aim: (3, 4), actor: rest, elapsed: 0, now: 1).ShouldBeNull();
        attack.Hold(held: true, aim: (3, 4), actor: strike, elapsed: 100, now: 100, own: (0, 600)).ShouldBeNull();
        attack.Hold(held: true, aim: (3, 4), actor: rest, elapsed: 600, now: 600, own: (0, 600))
                .ShouldBe(expected: ("attack", "left", (3, 4)));
        attack.Hold(held: true, aim: (3, 4), actor: rest, elapsed: 700, now: 700, own: (0, 600)).ShouldBeNull();
        attack.Hold(held: true, aim: (3, 4), actor: strike, elapsed: 800, now: 800, own: (600, 1200))
                .ShouldBeNull();
        attack.Hold(held: false, aim: (3, 4), actor: strike, elapsed: 900, now: 900, own: (600, 1200))
                .ShouldBeNull();
        attack.Hold(held: true, aim: (3, 4), actor: rest, elapsed: 1200, now: 1200, own: (600, 1200))
                .ShouldBeNull();
        attack.Cancel().ShouldBeNull();
    }

    private static (int direction, bool sprint, int look)? Next(FoundationMotionInput motion, int direction,
            double? offset, bool sprint = false, bool fighting = false)
    {
        return motion.Next(held: (direction, sprint, false), offset: offset, fighting: fighting);
    }

    private static EquipmentProjectionSubject Subject(string left, bool arrows = true, bool broken = false,
            (double start, double end)? strike = null)
    {
        return new EquipmentProjectionSubject(id: "survivor-01", body: "CH-01", at: (0, 0), facing: 1,
                layers: [new EquipmentProjectionLayer(slot: "left", item: left, broken: broken)], crowned: false,
                hostile: false, movement: "idle", strikeAt: strike?.start, strikeUntil: strike?.end,
                arrowReady: arrows && left is "IT-07");
    }
}
