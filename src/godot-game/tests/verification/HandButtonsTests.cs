using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves what the buttons of the two hands ask the host for: each hand for itself with what it holds, the repeated
/// strike beside the strikes of the other hand, and the two ways to let the string of a drawn bow down.
/// </summary>
[Trait("Tier", "1")]
public sealed class HandButtonsTests
{
    /// <summary>What a hand holds decides what its button does; the other hand only matters to a bow.</summary>
    [Fact]
    public void Hand_Use_FollowsWhatTheHandHolds()
    {
        var left = new FoundationHandInput(right: false);
        var right = new FoundationHandInput(right: true);
        (left.Name, right.Name).ShouldBe(expected: ("left", "right"));
        EquipmentProjectionSubject archer = Subject(left: "IT-07", right: "IT-02");
        (left.Use(actor: archer), right.Use(actor: archer)).ShouldBe(expected: (HandUse.Draw, HandUse.Rest));
        EquipmentProjectionSubject mirrored = Subject(left: "IT-02", right: "IT-07");
        (left.Use(actor: mirrored), right.Use(actor: mirrored)).ShouldBe(expected: (HandUse.Rest, HandUse.Draw));
        EquipmentProjectionSubject loose = Subject(left: "IT-02", right: "IT-04");
        (left.Use(actor: loose), right.Use(actor: loose)).ShouldBe(expected: (HandUse.Ask, HandUse.Strike));
        EquipmentProjectionSubject without = Subject(left: "IT-07");
        (left.Use(actor: without), right.Use(actor: without)).ShouldBe(expected: (HandUse.Ask, HandUse.Strike));
        EquipmentProjectionSubject armed = Subject(left: "IT-03", right: "IT-25");
        (left.Use(actor: armed), right.Use(actor: armed)).ShouldBe(expected: (HandUse.Strike, HandUse.Strike));
        (left.Use(actor: null), right.Use(actor: null)).ShouldBe(expected: (HandUse.Ask, HandUse.Ask));
    }

    /// <summary>
    /// Each button asks for the attack of its own hand, also when both are pressed together. After one blow of both
    /// hands each held hand strikes again as soon as its own interval is over, while everybody still sees the blow.
    /// </summary>
    [Fact]
    public void Buttons_EachHand_AsksForItsOwnAttack()
    {
        (decimal at, decimal ready)? leftStrike = null;
        (decimal at, decimal ready)? rightStrike = null;
        var hands = new FoundationHandsInput(strike: right => right ? rightStrike : leftStrike);
        EquipmentProjectionSubject rest = Subject(left: "IT-03", right: "IT-04");
        hands.Fighting(now: 0).ShouldBeFalse();
        hands.Press(right: true, aim: (1, 2), actor: rest, now: 0).ShouldBe(expected: ("attack", "right", (1, 2)));
        hands.Press(right: false, aim: (3, 4), actor: rest, now: 5).ShouldBe(expected: ("attack", "left", (3, 4)));
        hands.Fighting(now: 100).ShouldBeTrue();
        EquipmentProjectionSubject together = Subject(left: "IT-03", right: "IT-04", strike: (0, 900), hand: "both");
        (leftStrike, rightStrike) = ((5, 500), (0, 900));
        foreach (bool right in new[] { true, false })
        {
            hands.Hold(right: right, held: true, aim: (5, 6), actor: together, elapsed: 100, now: 100)
                    .ShouldBeNull();
        }

        hands.Hold(right: false, held: true, aim: (5, 6), actor: together, elapsed: 499, now: 499).ShouldBeNull();
        hands.Hold(right: false, held: true, aim: (5, 6), actor: together, elapsed: 500, now: 500)
                .ShouldBe(expected: ("attack", "left", (5, 6)), customMessage: "the faster hand does not wait");
        hands.Hold(right: true, held: true, aim: (5, 6), actor: together, elapsed: 500, now: 500).ShouldBeNull();
        leftStrike = (500, 1000);
        hands.Hold(right: true, held: true, aim: (5, 6), actor: rest, elapsed: 900, now: 900)
                .ShouldBe(expected: ("attack", "right", (5, 6)));
        hands.Hold(right: false, held: false, aim: (5, 6), actor: rest, elapsed: 900, now: 900).ShouldBeNull();
        hands.Hold(right: false, held: true, aim: (5, 6), actor: rest, elapsed: 1050, now: 1050)
                .ShouldBeNull(customMessage: "a released button strikes again only after a new press");
        hands.Cancel().ShouldBeNull();
        hands.Fighting(now: 950).ShouldBeFalse();
        rightStrike = (900, 1800);
        hands.Hold(right: true, held: true, aim: (5, 6), actor: rest, elapsed: 2000, now: 2000).ShouldBeNull();
        var blind = new FoundationHandsInput();
        _ = blind.Press(right: true, aim: (1, 2), actor: rest, now: 0);
        blind.Hold(right: true, held: true, aim: (1, 2), actor: Subject(left: "IT-03", right: "IT-04",
                strike: (0, 900), hand: "right"), elapsed: 100, now: 100).ShouldBeNull();
        blind.Hold(right: true, held: true, aim: (1, 2), actor: rest, elapsed: 900, now: 900)
                .ShouldBeNull(customMessage: "without a status no strike is told");
    }

    /// <summary>
    /// A held hand strikes again by its own strike in the private status of the survivor. Everybody sees the latest
    /// strike only: that may be the strike of the other hand, or none at all when the update came late, and neither
    /// stops the hold. A strike of the other hand alone, or an older strike of this hand, is no answer to a press.
    /// </summary>
    [Fact]
    public void Hand_HeldBesideTheOtherHand_RepeatsItsOwnStrike()
    {
        var left = new FoundationHandInput(right: false);
        EquipmentProjectionSubject rest = Subject(left: "IT-03", right: "IT-04");
        EquipmentProjectionSubject other = Subject(left: "IT-03", right: "IT-04", strike: (100, 1000), hand: "right");
        left.Press(aim: (1, 2), actor: rest, now: 0).ShouldBe(expected: ("attack", "left", (1, 2)));
        left.Hold(held: true, aim: (1, 2), actor: other, elapsed: 150, now: 150, own: (0, 500)).ShouldBeNull();
        left.Hold(held: true, aim: (1, 2), actor: other, elapsed: 499, now: 499, own: (0, 500)).ShouldBeNull();
        left.Hold(held: true, aim: (3, 4), actor: other, elapsed: 500, now: 500, own: (0, 500))
                .ShouldBe(expected: ("attack", "left", (3, 4)));
        left.Hold(held: true, aim: (3, 4), actor: other, elapsed: 516, now: 516, own: (0, 500)).ShouldBeNull();
        left.Fighting(now: 516).ShouldBeTrue();
        left.Hold(held: true, aim: (3, 4), actor: rest, elapsed: 600, now: 600, own: (500, 1000)).ShouldBeNull();
        left.Hold(held: true, aim: (3, 4), actor: rest, elapsed: 1000, now: 1000, own: (500, 1000))
                .ShouldBe(expected: ("attack", "left", (3, 4)), customMessage: "nobody saw this strike in the view");
        var refused = new FoundationHandInput(right: false);
        _ = refused.Press(aim: (1, 2), actor: rest, now: 0);
        refused.Hold(held: true, aim: (1, 2), actor: other, elapsed: 200, now: 200).ShouldBeNull();
        refused.Hold(held: true, aim: (1, 2), actor: rest, elapsed: 1000, now: 1000).ShouldBeNull();
        refused.Fighting(now: 1000).ShouldBeFalse(customMessage: "only the other hand struck");
        var earlier = new FoundationHandInput(right: false);
        earlier.Hold(held: false, aim: (1, 2), actor: rest, elapsed: 2000, now: 2000, own: (0, 500)).ShouldBeNull();
        _ = earlier.Press(aim: (1, 2), actor: rest, now: 2010);
        earlier.Hold(held: true, aim: (1, 2), actor: rest, elapsed: 2700, now: 2700, own: (0, 500)).ShouldBeNull();
        earlier.Fighting(now: 2700).ShouldBeFalse(customMessage: "the strike before the press is no answer");
    }

    /// <summary>
    /// A slow hand that is held beside a fast one waits for its own interval also when the short strike of the fast
    /// hand has ended and the view shows no strike at all. It asks the host again only when its own strike is over,
    /// so the host refuses nothing and the hand goes on striking.
    /// </summary>
    [Fact]
    public void Hand_HeldAfterTheShorterStrikeOfTheOtherHand_WaitsForItsOwnInterval()
    {
        var left = new FoundationHandInput(right: false);
        EquipmentProjectionSubject rest = Subject(left: "IT-04", right: "IT-03");
        left.Press(aim: (1, 2), actor: rest, now: 0).ShouldBe(expected: ("attack", "left", (1, 2)));
        left.Hold(held: true, aim: (1, 2), actor: Subject(left: "IT-04", right: "IT-03", strike: (0, 900),
                hand: "left"), elapsed: 50, now: 50, own: (0, 900)).ShouldBeNull();
        left.Hold(held: true, aim: (1, 2), actor: Subject(left: "IT-04", right: "IT-03", strike: (100, 600),
                hand: "right"), elapsed: 300, now: 300, own: (0, 900)).ShouldBeNull();
        left.Hold(held: true, aim: (3, 4), actor: rest, elapsed: 600, now: 600, own: (0, 900)).ShouldBeNull();
        left.Fighting(now: 600).ShouldBeTrue();
        left.Hold(held: true, aim: (3, 4), actor: rest, elapsed: 899, now: 899, own: (0, 900)).ShouldBeNull();
        left.Hold(held: true, aim: (3, 4), actor: rest, elapsed: 900, now: 900, own: (0, 900))
                .ShouldBe(expected: ("attack", "left", (3, 4)));
        left.Hold(held: true, aim: (3, 4), actor: rest, elapsed: 916, now: 916, own: (0, 900)).ShouldBeNull();
    }

    /// <summary>
    /// A press while the hand still recovers from its strike before gets no strike: the host refuses it. The held
    /// button waits for the end of that strike, asks again and strikes on. When the host refuses that too, as for a
    /// tired survivor, the button asks no more. A press that the host took after all, because it came when the hand
    /// was just ready, costs one refused request, and the hold goes on by the strike that the host tells.
    /// </summary>
    [Fact]
    public void Hand_PressedBeforeItIsReady_StrikesWhenItsIntervalIsOver()
    {
        var left = new FoundationHandInput(right: false);
        EquipmentProjectionSubject rest = Subject(left: "IT-04");
        left.Hold(held: false, aim: (1, 2), actor: rest, elapsed: 1000, now: 1000, own: (900, 1800)).ShouldBeNull();
        left.Press(aim: (1, 2), actor: rest, now: 1100).ShouldBe(expected: ("attack", "left", (1, 2)));
        left.Hold(held: true, aim: (1, 2), actor: rest, elapsed: 1116, now: 1116, own: (900, 1800)).ShouldBeNull();
        left.Hold(held: true, aim: (3, 4), actor: rest, elapsed: 1799, now: 1799, own: (900, 1800)).ShouldBeNull();
        left.Fighting(now: 1799).ShouldBeTrue(customMessage: "the hand strikes as soon as it is ready");
        left.Hold(held: true, aim: (3, 4), actor: rest, elapsed: 1800, now: 1800, own: (900, 1800))
                .ShouldBe(expected: ("attack", "left", (3, 4)));
        left.Hold(held: true, aim: (3, 4), actor: rest, elapsed: 1816, now: 1816, own: (900, 1800)).ShouldBeNull();
        left.Hold(held: true, aim: (3, 4), actor: rest, elapsed: 1900, now: 1900, own: (1800, 2700)).ShouldBeNull();
        left.Hold(held: true, aim: (5, 6), actor: rest, elapsed: 2700, now: 2700, own: (1800, 2700))
                .ShouldBe(expected: ("attack", "left", (5, 6)));
        left.Hold(held: true, aim: (5, 6), actor: rest, elapsed: 3300, now: 3300, own: (1800, 2700))
                .ShouldBeNull(customMessage: "the host refused the last strike");
        left.Fighting(now: 3300).ShouldBeFalse();

        var tired = new FoundationHandInput(right: false);
        tired.Hold(held: false, aim: (1, 2), actor: rest, elapsed: 1000, now: 1000, own: (900, 1800)).ShouldBeNull();
        _ = tired.Press(aim: (1, 2), actor: rest, now: 1100);
        tired.Hold(held: true, aim: (1, 2), actor: rest, elapsed: 1116, now: 1116, own: (900, 1800)).ShouldBeNull();
        tired.Hold(held: true, aim: (1, 2), actor: rest, elapsed: 1800, now: 1800, own: (900, 1800))
                .ShouldBe(expected: ("attack", "left", (1, 2)));
        foreach (long time in new long[] { 1816, 2300, 2700, 3600 })
        {
            tired.Hold(held: true, aim: (1, 2), actor: rest, elapsed: time, now: time, own: (900, 1800))
                    .ShouldBeNull(customMessage: "one press asks once more, not again and again");
        }

        tired.Fighting(now: 2300).ShouldBeFalse();

        var tapped = new FoundationHandInput(right: false);
        tapped.Hold(held: false, aim: (1, 2), actor: rest, elapsed: 1000, now: 1000, own: (900, 1800)).ShouldBeNull();
        _ = tapped.Press(aim: (1, 2), actor: rest, now: 1100);
        tapped.Hold(held: true, aim: (1, 2), actor: rest, elapsed: 1116, now: 1116, own: (900, 1800)).ShouldBeNull();
        tapped.Hold(held: false, aim: (1, 2), actor: rest, elapsed: 1200, now: 1200, own: (900, 1800)).ShouldBeNull();
        tapped.Hold(held: true, aim: (1, 2), actor: rest, elapsed: 1800, now: 1800, own: (900, 1800))
                .ShouldBeNull(customMessage: "a released button strikes again only after a new press");

        var taken = new FoundationHandInput(right: false);
        taken.Hold(held: false, aim: (1, 2), actor: rest, elapsed: 1000, now: 1000, own: (900, 1800)).ShouldBeNull();
        _ = taken.Press(aim: (1, 2), actor: rest, now: 1790);
        taken.Hold(held: true, aim: (1, 2), actor: rest, elapsed: 1795, now: 1795, own: (900, 1800)).ShouldBeNull();
        taken.Hold(held: true, aim: (1, 2), actor: rest, elapsed: 1800, now: 1800, own: (900, 1800))
                .ShouldBe(expected: ("attack", "left", (1, 2)), customMessage: "the host refuses this one");
        taken.Hold(held: true, aim: (1, 2), actor: rest, elapsed: 1850, now: 1850, own: (1810, 2710)).ShouldBeNull();
        taken.Hold(held: true, aim: (1, 2), actor: rest, elapsed: 2709, now: 2709, own: (1810, 2710)).ShouldBeNull();
        taken.Hold(held: true, aim: (1, 2), actor: rest, elapsed: 2710, now: 2710, own: (1810, 2710))
                .ShouldBe(expected: ("attack", "left", (1, 2)));
    }

    /// <summary>
    /// The cancel button lets the string down without a shot. The button of the bow hand that is still held draws
    /// nothing and shoots nothing until it is pressed anew. A draw that only the host still shows ends too.
    /// </summary>
    [Fact]
    public void CancelShot_DrawnBow_LetsTheStringDownUntilANewPress()
    {
        var hands = new FoundationHandsInput();
        EquipmentProjectionSubject archer = Subject(left: "IT-07", right: "IT-02");
        hands.LetDown(actor: archer).ShouldBeNull();
        hands.Press(right: false, aim: (100, 200), actor: archer, now: 0)
                .ShouldBe(expected: ("draw", null, (100, 200)));
        hands.Drawing.ShouldBeTrue();
        hands.LetDown(actor: archer).ShouldBe(expected: ("draw", null, null));
        hands.Drawing.ShouldBeFalse();
        hands.Fighting(now: 10).ShouldBeFalse();
        hands.LetDown(actor: archer).ShouldBeNull();
        hands.Hold(right: false, held: true, aim: (900, 200), actor: archer, elapsed: 0, now: 500).ShouldBeNull();
        hands.Hold(right: false, held: false, aim: (900, 200), actor: archer, elapsed: 0, now: 600).ShouldBeNull();
        hands.Press(right: false, aim: (100, 200), actor: archer, now: 700)
                .ShouldBe(expected: ("draw", null, (100, 200)));
        hands.Hold(right: false, held: false, aim: (100, 200), actor: archer, elapsed: 0, now: 800)
                .ShouldBe(expected: ("attack", "left", (100, 200)));
        var forgotten = new FoundationHandsInput();
        forgotten.LetDown(actor: Subject(left: "IT-07", right: "IT-02", drawAt: 5))
                .ShouldBe(expected: ("draw", null, null));
        forgotten.LetDown(actor: null).ShouldBeNull();
        var striking = new FoundationHandsInput();
        EquipmentProjectionSubject armed = Subject(left: "IT-03");
        _ = striking.Press(right: false, aim: (1, 2), actor: armed, now: 0);
        striking.LetDown(actor: armed).ShouldBeNull();
        striking.Fighting(now: 10).ShouldBeTrue(customMessage: "the cancel button ends no strike");
    }

    /// <summary>
    /// While one hand draws the bow, the button of the hand with the arrows lets the string down, on either side.
    /// Without a draw that button does nothing: it asks the host for nothing, so no notice shows.
    /// </summary>
    [Fact]
    public void ArrowHand_Button_LetsTheStringDown()
    {
        foreach (bool bowRight in new[] { false, true })
        {
            var hands = new FoundationHandsInput();
            EquipmentProjectionSubject archer = bowRight ? Subject(left: "IT-02", right: "IT-07")
                    : Subject(left: "IT-07", right: "IT-02");
            hands.Press(right: bowRight, aim: (100, 200), actor: archer, now: 0)
                    .ShouldBe(expected: ("draw", null, (100, 200)));
            hands.Press(right: !bowRight, aim: (5, 6), actor: archer, now: 100)
                    .ShouldBe(expected: ("draw", null, null));
            hands.Drawing.ShouldBeFalse();
            foreach (bool right in new[] { true, false })
            {
                hands.Hold(right: right, held: true, aim: (900, 200), actor: archer, elapsed: 0, now: 500)
                        .ShouldBeNull();
            }

            hands.Hold(right: bowRight, held: false, aim: (900, 200), actor: archer, elapsed: 0, now: 600)
                    .ShouldBeNull();
            hands.Fighting(now: 600).ShouldBeFalse();
            hands.Press(right: !bowRight, aim: (5, 6), actor: archer, now: 700).ShouldBeNull();
            hands.Fighting(now: 700).ShouldBeFalse();
            hands.Hold(right: !bowRight, held: true, aim: (5, 6), actor: archer, elapsed: 0, now: 1300)
                    .ShouldBeNull();
            hands.Fighting(now: 1300).ShouldBeFalse();
        }
    }

    /// <summary>
    /// The hand with the arrows is a part of the bow: its button asks the host for nothing while the bow in the other
    /// hand is not drawn, however often it is pressed, also beside a bow that is broken or drawn by nobody. Arrows
    /// without a bow in the other hand, and every other thing that is no weapon, still ask the host, which answers
    /// with the notice that the hand holds no weapon.
    /// </summary>
    [Fact]
    public void ArrowHand_BesideABowThatIsNotDrawn_AsksForNothing()
    {
        foreach (bool bowRight in new[] { false, true })
        {
            var hands = new FoundationHandsInput();
            EquipmentProjectionSubject archer = bowRight ? Subject(left: "IT-02", right: "IT-07")
                    : Subject(left: "IT-07", right: "IT-02");
            for (long press = 0; press < 3; press++)
            {
                hands.Press(right: !bowRight, aim: (5, 6), actor: archer, now: press * 100).ShouldBeNull();
                hands.Hold(right: !bowRight, held: true, aim: (5, 6), actor: archer, elapsed: 0,
                        now: press * 100 + 50).ShouldBeNull();
            }

            (hands.Fighting(now: 300), hands.Drawing).ShouldBe(expected: (false, false));
            hands.Press(right: bowRight, aim: (100, 200), actor: archer, now: 400)
                    .ShouldBe(expected: ("draw", null, (100, 200)));
            hands.Press(right: !bowRight, aim: (5, 6), actor: archer, now: 500)
                    .ShouldBe(expected: ("draw", null, null));
            hands.Press(right: !bowRight, aim: (5, 6), actor: archer, now: 600).ShouldBeNull();
        }

        var beside = new FoundationHandsInput();
        EquipmentProjectionSubject broken = Subject(left: "IT-07", right: "IT-02", leftBroken: true);
        beside.Press(right: true, aim: (5, 6), actor: broken, now: 0).ShouldBeNull();
        beside.Press(right: false, aim: (5, 6), actor: broken, now: 0).ShouldBe(expected: ("attack", "left", (5, 6)));
        var alone = new FoundationHandsInput();
        alone.Press(right: true, aim: (5, 6), actor: Subject(right: "IT-02"), now: 0)
                .ShouldBe(expected: ("attack", "right", (5, 6)));
        alone.Press(right: false, aim: (7, 8), actor: Subject(left: "IT-02", right: "IT-04"), now: 100)
                .ShouldBe(expected: ("attack", "left", (7, 8)));
        alone.Press(right: true, aim: (9, 9), actor: Subject(left: "IT-07", right: "IT-27"), now: 200)
                .ShouldBe(expected: ("attack", "right", (9, 9)));
    }

    /// <summary>Losing the input ends both holds and lets the string down once.</summary>
    [Fact]
    public void Hands_LostInput_EndBothHolds()
    {
        var hands = new FoundationHandsInput();
        EquipmentProjectionSubject archer = Subject(left: "IT-07", right: "IT-02");
        _ = hands.Press(right: false, aim: (100, 200), actor: archer, now: 0);
        hands.Cancel().ShouldBe(expected: ("draw", null, null));
        hands.Cancel().ShouldBeNull();
        var mirrored = new FoundationHandsInput();
        _ = mirrored.Press(right: true, aim: (100, 200), actor: Subject(left: "IT-02", right: "IT-07"), now: 0);
        mirrored.Cancel().ShouldBe(expected: ("draw", null, null));
        mirrored.Drawing.ShouldBeFalse();
    }

    private static EquipmentProjectionSubject Subject(string left = "Empty", string right = "Empty",
            (double start, double end)? strike = null, string? hand = null, double? drawAt = null,
            bool leftBroken = false)
    {
        return new EquipmentProjectionSubject(id: "survivor-01", body: "CH-01", at: (0, 0), facing: 1,
                layers: [new EquipmentProjectionLayer(slot: "left", item: left, broken: leftBroken),
                    new EquipmentProjectionLayer(slot: "right", item: right, broken: false)], crowned: false,
                hostile: false, movement: "idle", strikeAt: strike?.start, strikeUntil: strike?.end,
                arrowReady: !leftBroken && (left, right) is ("IT-07", "IT-02") or ("IT-02", "IT-07"))
        {
            StrikeHand = hand,
            DrawAt = drawAt,
        };
    }
}
