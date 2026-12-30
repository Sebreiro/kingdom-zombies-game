using System;
using System.Text.Json;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Population;
using KingdomZombies.Foundation;
using KingdomZombies.Foundation.Controls;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Foundation.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves what a press of a hand asks for while the button of the heavy blow is held, that such a press asks only once,
/// and how a held hand gets through a stagger and a fall.
/// </summary>
[Trait("Tier", "1")]
public sealed class HeavyPressTests
{
    /// <summary>
    /// Each hand asks for its own heavy blow once. The held button asks for nothing more, also long after the wait of
    /// the hand, and the normal repeat comes back with the next press.
    /// </summary>
    [Fact]
    public void HeavyPress_HeldButton_AsksOnlyOnce()
    {
        foreach (bool right in new[] { true, false })
        {
            (decimal at, decimal ready)? strike = null;
            var hands = new FoundationHandsInput(strike: side => side == right ? strike : null);
            string name = right ? "right" : "left";
            EquipmentProjectionSubject armed = FightActor.With(left: "IT-03", right: "IT-04");
            hands.Press(right: right, aim: (1, 2), actor: armed, now: 0, heavy: true)
                    .ShouldBe(expected: ("heavy", name, (1, 2)));
            hands.Fighting(now: 100).ShouldBeTrue();
            strike = (10, 1360);
            foreach (long time in new long[] { 50, 410, 1360, 1400, 3000 })
            {
                hands.Hold(right: right, held: true, aim: (1, 2), actor: armed, elapsed: time, now: time)
                        .ShouldBeNull(customMessage: $"{name} {time}");
            }

            hands.Fighting(now: 3000).ShouldBeFalse();
            hands.Hold(right: right, held: false, aim: (1, 2), actor: armed, elapsed: 3010, now: 3010).ShouldBeNull();
            hands.Press(right: right, aim: (3, 4), actor: armed, now: 3020)
                    .ShouldBe(expected: ("attack", name, (3, 4)));
            strike = (3025, 3925);
            hands.Hold(right: right, held: true, aim: (3, 4), actor: armed, elapsed: 3100, now: 3100).ShouldBeNull();
            hands.Hold(right: right, held: true, aim: (3, 4), actor: armed, elapsed: 3925, now: 3925)
                    .ShouldBe(expected: ("attack", name, (3, 4)));
        }
    }

    /// <summary>A bow draws and an empty bow asks as ever: only a hand that strikes has a heavy blow.</summary>
    [Fact]
    public void HeavyPress_OtherHands_ActAsBefore()
    {
        var bow = new FoundationHandInput(right: false);
        bow.Press(aim: (1, 2), actor: FightActor.With(left: "IT-07", right: "IT-02"), now: 0, heavy: true)
                .ShouldBe(expected: ("draw", null, (1, 2)));
        bow.Press(aim: (1, 2), actor: FightActor.With(left: "IT-07"), now: 0, heavy: true)
                .ShouldBe(expected: ("attack", "left", (1, 2)));
        var arrows = new FoundationHandInput(right: true);
        arrows.Press(aim: (1, 2), actor: FightActor.With(left: "IT-07", right: "IT-02"), now: 0, heavy: true)
                .ShouldBeNull();
        new FoundationHandInput(right: true).Press(aim: (1, 2), actor: FightActor.With(), now: 0, heavy: true)
                .ShouldBe(expected: ("heavy", "right", (1, 2)), customMessage: "a fist strikes too");
    }

    /// <summary>
    /// A hand that is held through a stagger or a fall asks again when the survivor can fight, and not before. A press
    /// during it is refused by the host, and the held button strikes at its end.
    /// </summary>
    [Fact]
    public void HeldHand_StaggerOrFall_StrikesOnAtItsEnd()
    {
        EquipmentProjectionSubject armed = FightActor.With(right: "IT-04");
        var hand = new FoundationHandInput(right: true);
        _ = hand.Press(aim: (1, 2), actor: armed, now: 0);
        hand.Hold(held: true, aim: (1, 2), actor: armed, elapsed: 50, now: 50, own: (0, 900)).ShouldBeNull();
        hand.Hold(held: true, aim: (1, 2), actor: armed, elapsed: 900, now: 900, own: (0, 900), free: 1200)
                .ShouldBeNull();
        hand.Hold(held: true, aim: (1, 2), actor: armed, elapsed: 1200, now: 1200, own: (0, 900))
                .ShouldBe(expected: ("attack", "right", (1, 2)));
        var pressed = new FoundationHandInput(right: true);
        _ = pressed.Press(aim: (1, 2), actor: armed, now: 0);
        pressed.Hold(held: true, aim: (1, 2), actor: armed, elapsed: 50, now: 50, free: 1000).ShouldBeNull();
        pressed.Hold(held: true, aim: (1, 2), actor: armed, elapsed: 999, now: 999, free: 1000).ShouldBeNull();
        pressed.Hold(held: true, aim: (1, 2), actor: armed, elapsed: 1000, now: 1000)
                .ShouldBe(expected: ("attack", "right", (1, 2)));
        var heavy = new FoundationHandInput(right: true);
        _ = heavy.Press(aim: (1, 2), actor: armed, now: 0, heavy: true);
        heavy.Hold(held: true, aim: (1, 2), actor: armed, elapsed: 50, now: 50, free: 1000).ShouldBeNull();
        heavy.Hold(held: true, aim: (1, 2), actor: armed, elapsed: 1000, now: 1000).ShouldBeNull();
    }

    /// <summary>
    /// A fall lets the string of a drawn bow down, and the hand asks for nothing until a new press. A stagger keeps it
    /// drawn, and a released shot waits for its end.
    /// </summary>
    [Fact]
    public void DrawnBow_FallAndStagger_NeverShootsAtOnce()
    {
        EquipmentProjectionSubject archer = FightActor.With(left: "IT-07", right: "IT-02");
        var thrown = new FoundationHandInput(right: false);
        _ = thrown.Press(aim: (1, 2), actor: archer, now: 0);
        thrown.Hold(held: true, aim: (1, 2), actor: FightActor.With(left: "IT-07", right: "IT-02", fell: 90),
                elapsed: 100, now: 100, free: 1490).ShouldBeNull();
        thrown.Drawing.ShouldBeFalse();
        thrown.Hold(held: false, aim: (1, 2), actor: archer, elapsed: 1600, now: 1600).ShouldBeNull();
        var shaken = new FoundationHandInput(right: false);
        _ = shaken.Press(aim: (1, 2), actor: archer, now: 0);
        shaken.Hold(held: false, aim: (1, 2), actor: archer, elapsed: 100, now: 100, free: 400).ShouldBeNull();
        shaken.Hold(held: false, aim: (1, 2), actor: archer, elapsed: 400, now: 400)
                .ShouldBe(expected: ("attack", "left", (1, 2)));
    }

    /// <summary>
    /// A screen over the world takes the button of the heavy blow and the presses of the hands and of the shove. A
    /// button that was held before the screen counts again only after a new press.
    /// </summary>
    [Fact]
    public void FightButtons_UnderAPanel_StartNothing()
    {
        var input = new FoundationInput();
        input.Set(key: ControlButton.Ctrl, pressed: true);
        input.Held(action: ControlAction.HeavyBlow).ShouldBeTrue();
        input.Controls.Current.InWorld(code: 'F').ShouldBe(expected: ControlAction.Shove);
        input.SetContext(gameplay: false);
        input.Held(action: ControlAction.HeavyBlow).ShouldBeFalse();
        input.Mouse(pressed: true);
        input.TakeAction(world: true, button: ControlButton.LeftMouse).ShouldBeNull();
        input.Set(key: 'F', pressed: true);
        input.Held(action: ControlAction.Shove).ShouldBeFalse();
        input.SetContext(gameplay: true);
        input.Set(key: ControlButton.Ctrl, pressed: true);
        input.Held(action: ControlAction.HeavyBlow).ShouldBeFalse();
        input.Set(key: 'F', pressed: true);
        input.FreshPress.ShouldBeFalse();
        input.Set(key: ControlButton.Ctrl, pressed: false);
        input.Set(key: ControlButton.Ctrl, pressed: true);
        input.Held(action: ControlAction.HeavyBlow).ShouldBeTrue();
    }

    /// <summary>
    /// The host takes the request of a heavy press from its own player and from a guest, for the hand that was pressed.
    /// </summary>
    [Fact]
    public void HeavyRequest_HostAndGuest_BeginTheBlowOfTheHand()
    {
        var room = new SurvivorsPublicationTests.Room();
        FoundationCoordinator guest = room.Join(sender: 2);
        foreach ((FoundationCoordinator player, string hand, CombatHand expected) in new[] {
            (room.Host, "right", CombatHand.Right), (guest, "left", CombatHand.Left) })
        {
            (string kind, JsonElement body) = HandRequest.Of(kind: "heavy", hand: hand, aim: (0, 0));
            kind.ShouldBe(expected: "attack");
            player.SubmitRunAction(kind: kind, request: body).ShouldNotBeNull();
            room.Exchange(sender: 2, guest: guest, elapsed: 100);
            room.Exchange(sender: 2, guest: guest, elapsed: 100);
            player.RunActionFeedback.ShouldNotBeNull().status.ShouldBe(expected: "Accepted");
            RunSurvivor survivor = SurvivorsMeleeTests.Survivor(session: SurvivorsPublicationTests.Session(
                    coordinator: room.Host), id: player.LocalRunControl.ShouldNotBeNull().survivorId);
            survivor.HeavyHand.ShouldBe(expected: expected);
        }

        HandRequest.Of(kind: "attack", hand: "left", aim: (1, 2)).body.TryGetProperty(propertyName: "Heavy",
                value: out _).ShouldBeFalse();
        Should.Throw<ArgumentOutOfRangeException>(actual: () => HandRequest.Of(kind: "draw", hand: null,
                aim: (1, 2)));
    }
}
