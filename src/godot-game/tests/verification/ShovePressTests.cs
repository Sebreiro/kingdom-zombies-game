using System;
using System.Collections.Generic;
using System.Text.Json;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Foundation.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves that a press of the shove button asks once with the aim of the mouse, and what a drawn bow does until the
/// host has answered it.
/// </summary>
[Trait("Tier", "1")]
public sealed class ShovePressTests
{
    /// <summary>One press asks once, and the hands that are held meanwhile keep their own requests.</summary>
    [Fact]
    public void Shove_OnePress_AsksOnce()
    {
        var hands = new FoundationHandsInput();
        EquipmentProjectionSubject armed = FightActor.With(left: "IT-03", right: "IT-04");
        hands.Shove(aim: (5, 6), now: 0).ShouldBe(expected: ("shove", null, (5, 6)));
        hands.Sent(sequence: 7);
        hands.Fighting(now: 100).ShouldBeTrue();
        hands.Hear(now: 100, status: _ => "Accepted").ShouldBeNull();
        foreach (bool right in new[] { true, false })
        {
            hands.Hold(right: right, held: false, aim: (5, 6), actor: armed, elapsed: 200, now: 200).ShouldBeNull();
        }

        hands.Fighting(now: 600).ShouldBeFalse();
        (string kind, JsonElement body) = HandRequest.Of(kind: "shove", hand: null, aim: (5, 6));
        (kind, body.GetRawText()).ShouldBe(expected: ("shove", "{\"AimX\":5,\"AimY\":6}"));
    }

    /// <summary>
    /// A drawn bow keeps still until the answer. An accepted shove has let the string down, a refused one lets the draw
    /// go on, and without an answer the string comes down.
    /// </summary>
    [Fact]
    public void Shove_DrawnBow_WaitsForTheAnswer()
    {
        EquipmentProjectionSubject archer = FightActor.With(left: "IT-07", right: "IT-02");
        foreach (string? answer in new[] { "Accepted", "Cooldown", "Pending", null })
        {
            var hands = new FoundationHandsInput();
            _ = hands.Press(right: false, aim: (100, 200), actor: archer, now: 0);
            _ = hands.Shove(aim: (100, 200), now: 1000);
            hands.Sent(sequence: 3);
            hands.Hear(now: 1100, status: _ => null).ShouldBeNull();
            hands.Hold(right: false, held: false, aim: (900, 200), actor: archer, elapsed: 1100, now: 1100)
                    .ShouldBeNull(customMessage: "no shot before the answer");
            hands.Drawing.ShouldBeTrue();
            (string kind, string? hand, (decimal x, decimal y)? aim)? told = hands.Hear(now: 1600, status: sequence =>
                    sequence == 3 ? answer : throw new InvalidOperationException(message: "SEQUENCE"));
            told.ShouldBe(expected: answer is null or "Pending" ? ("draw", null, null) : null);
            hands.Drawing.ShouldBe(expected: answer is "Cooldown", customMessage: answer);
            (string kind, string? hand, (decimal x, decimal y)? aim)? shot = hands.Hold(right: false, held: false,
                    aim: (900, 200), actor: archer, elapsed: 1700, now: 1700);
            shot.ShouldBe(expected: answer is "Cooldown" ? ("attack", "left", (900, 200)) : null);
        }
    }

    /// <summary>A lost world input forgets the shove, and the string comes down as ever.</summary>
    [Fact]
    public void Shove_LostInput_IsForgotten()
    {
        var hands = new FoundationHandsInput();
        _ = hands.Press(right: false, aim: (1, 2), actor: FightActor.With(left: "IT-07", right: "IT-02"), now: 0);
        _ = hands.Shove(aim: (1, 2), now: 10);
        hands.Cancel().ShouldBe(expected: ("draw", null, null));
        hands.Fighting(now: 20).ShouldBeFalse();
        List<long> asked = [];
        hands.Hear(now: 20, status: sequence =>
        {
            asked.Add(item: sequence);
            return null;
        }).ShouldBeNull();
        asked.ShouldBeEmpty();
    }

    /// <summary>The player of the host and a guest kick with the same request, and each sees the own answer.</summary>
    [Fact]
    public void ShoveRequest_HostAndGuest_IsAccepted()
    {
        var room = new SurvivorsPublicationTests.Room();
        FoundationCoordinator guest = room.Join(sender: 2);
        foreach (FoundationCoordinator player in new[] { room.Host, guest })
        {
            (string kind, JsonElement body) = HandRequest.Of(kind: "shove", hand: null, aim: (0, 0));
            long sequence = player.SubmitRunAction(kind: kind, request: body).ShouldNotBeNull().sequence;
            room.Exchange(sender: 2, guest: guest, elapsed: 100);
            room.Exchange(sender: 2, guest: guest, elapsed: 100);
            player.Requests.RecentReceipts.ShouldContain(elementPredicate: receipt => receipt.sequence == sequence
                    && receipt.kind == "shove" && receipt.status == "Accepted");
        }
    }
}
