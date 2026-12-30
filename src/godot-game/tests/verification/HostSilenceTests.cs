using System;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Foundation.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves when a guest reads that its host does not answer, and that the host holds nothing for it after that.
/// </summary>
[Trait("Tier", "1")]
public sealed class HostSilenceTests
{
    /// <summary>
    /// The connection stands and the host says nothing. 2,000 ms are no silence, 2,001 ms are one. The notice goes with
    /// the next state of the host.
    /// </summary>
    [Fact]
    public void Silence_OverTwoSeconds_IsToldUntilTheHostAnswers()
    {
        (NoticeRoom scene, FoundationCoordinator guest) = Playing();
        Wait(scene: scene, guest: guest, time: 2000);
        (guest.WaitingForHost, scene.Read(peer: 2).Length).ShouldBe(expected: (false, 0));
        Wait(scene: scene, guest: guest, time: 1);
        guest.WaitingForHost.ShouldBeTrue();
        scene.Read(peer: 2).ShouldBe(expected: [Silent]);
        Wait(scene: scene, guest: guest, time: 500);
        scene.Read(peer: 2).ShouldBe(expected: [Silent]);
        scene.Read().ShouldBeEmpty(customMessage: "the host itself reads nothing about it");
        scene.Pulse(elapsed: 16);
        guest.WaitingForHost.ShouldBeFalse();
        scene.Read(peer: 2).ShouldBeEmpty();
    }

    /// <summary>With the shortest limit for a loss the notice still comes first. It goes with the session.</summary>
    [Fact]
    public void Silence_WithTheShortestLimit_IsToldBeforeTheLoss()
    {
        (NoticeRoom scene, FoundationCoordinator guest) = Playing();
        guest.Lifetime.LossMilliseconds = 3000;
        Wait(scene: scene, guest: guest, time: 2001);
        scene.Read(peer: 2).ShouldBe(expected: [Silent]);
        Wait(scene: scene, guest: guest, time: 998);
        (guest.Finished, scene.Read(peer: 2).Length).ShouldBe(expected: (false, 1));
        Wait(scene: scene, guest: guest, time: 1);
        (guest.Finished, guest.End.Reason, guest.WaitingForHost).ShouldBe(expected: (true, SessionReason.HostLost,
                false));
        scene.Read(peer: 2).ShouldBeEmpty();
    }

    /// <summary>A transport that is gone shows in the same update, and nothing more is sent over it.</summary>
    [Fact]
    public void Silence_ClosedTransport_IsToldAtOnceAndSendsNothing()
    {
        (NoticeRoom scene, FoundationCoordinator guest) = Playing();
        guest.SubmitRunMotion(direction: 1, sprint: false, jump: false).ShouldBeTrue();
        scene.Pulse(elapsed: 16);
        long number = guest.Requests.Sequence;
        scene.Room.GuestPort(sender: 2).Close();
        guest.Update(elapsedMilliseconds: 0);
        guest.WaitingForHost.ShouldBeTrue();
        scene.Read(peer: 2).ShouldBe(expected: [Silent]);
        Wait(scene: scene, guest: guest, time: 2500);
        (Releases(scene: scene), guest.Requests.Sequence).ShouldBe(expected: (0, number));
    }

    /// <summary>
    /// The computer of the guest stood still for 3 s while messages of the host waited. The host was never silent, so
    /// nobody reads that, and the player keeps its drawn bow. The answer is the same before and after the update.
    /// </summary>
    [Fact]
    public void Silence_OfAStalledGuest_IsNone()
    {
        (NoticeRoom scene, FoundationCoordinator guest) = Playing();
        Hold(scene: scene, guest: guest, held: "bow");
        scene.Room.Receive(sender: 2, elapsed: 16);
        scene.Room.Time += 3000;
        guest.WaitingForHost.ShouldBeFalse();
        scene.Room.Send(sender: 2, guest: guest);
        guest.WaitingForHost.ShouldBeFalse();
        scene.Read(peer: 2).ShouldBeEmpty();
        Releases(scene: scene).ShouldBe(expected: 0);
        scene.Pulse(elapsed: 16);
        Held(scene: scene).ShouldBe(expected: "bow");
    }

    /// <summary>
    /// The guest holds something, the host says nothing for 2,001 ms and goes on. The screen of the guest forgot what
    /// it held, so the host lets go of it too, and it stays so.
    /// </summary>
    [Theory]
    [InlineData("walk")]
    [InlineData("bow")]
    [InlineData("bag")]
    [InlineData("target windows page")]
    public void Silence_ThatEndsAgain_LeavesNothingHeldOnTheHost(string held)
    {
        (NoticeRoom scene, FoundationCoordinator guest) = Playing();
        Hold(scene: scene, guest: guest, held: held);
        Held(scene: scene).ShouldBe(expected: held);
        Wait(scene: scene, guest: guest, time: 2001);
        for (int exchange = 0; exchange < 11; exchange++)
        {
            scene.Pulse(elapsed: 16);
            Held(scene: scene).ShouldBe(expected: "", customMessage: "exchange " + exchange);
        }

        guest.WaitingForHost.ShouldBeFalse();
        guest.SubmitDraw(aim: (-20000, 1600)).ShouldNotBeNull();
        scene.Pulse(elapsed: 16);
        Held(scene: scene).ShouldBe(expected: "bow", customMessage: "a new press counts");
        guest.SubmitDraw(aim: null).ShouldNotBeNull();
        guest.SubmitBag(open: true).ShouldNotBeNull();
        scene.Pulse(elapsed: 16);
        Held(scene: scene).ShouldBe(expected: "bag");
    }

    /// <summary>
    /// A press was on its way when the host fell silent. Its player reads the answer to it afterwards, and no answer to
    /// the releases, which nobody pressed.
    /// </summary>
    [Fact]
    public void Silence_AfterAPress_KeepsTheAnswerToIt()
    {
        (NoticeRoom scene, FoundationCoordinator guest) = Playing();
        (long sequence, string status) press = guest.SubmitRunAction(kind: "food", request: JsonSerializer
                .SerializeToElement(value: new { Item = new { Id = 999999, Stamp = 1 }, QuickSlot = 1 }))
                .ShouldNotBeNull();
        Wait(scene: scene, guest: guest, time: 2001);
        scene.Pulse(times: 2, elapsed: 16);
        (long sequence, string kind, string status, bool replayed) answer = guest.RunActionFeedback.ShouldNotBeNull();
        (answer.sequence, answer.kind).ShouldBe(expected: (press.sequence, "food"));
        guest.SubmitBag(open: true).ShouldNotBeNull();
        scene.Pulse(elapsed: 16);
        guest.RunActionFeedback.ShouldNotBeNull().kind.ShouldBe(expected: "bag", customMessage: "a new press counts");
    }

    /// <summary>2,000 ms change nothing. A longer silence lets go once, and the next one again.</summary>
    [Fact]
    public void Silence_HoweverLong_LetsGoOnce()
    {
        (NoticeRoom scene, FoundationCoordinator guest) = Playing();
        Hold(scene: scene, guest: guest, held: "bow");
        Wait(scene: scene, guest: guest, time: 2000);
        Releases(scene: scene).ShouldBe(expected: 0);
        Wait(scene: scene, guest: guest, time: 1);
        int once = Releases(scene: scene);
        once.ShouldBeGreaterThan(expected: 0);
        Wait(scene: scene, guest: guest, time: 1000);
        Wait(scene: scene, guest: guest, time: 1000);
        Releases(scene: scene).ShouldBe(expected: once);
        scene.Pulse(times: 2, elapsed: 16);
        Releases(scene: scene).ShouldBe(expected: 0);
        Hold(scene: scene, guest: guest, held: "bow");
        Wait(scene: scene, guest: guest, time: 2001);
        Releases(scene: scene).ShouldBe(expected: once);
    }

    /// <summary>
    /// The guest holds both buttons with a weapon in each hand, and both hands go on striking. Everything that it
    /// asked for has arrived. After 2,001 ms without the host its hands let go, as the world input lets them. The
    /// buttons are still down when the host answers again, and no hand strikes until its next press.
    /// </summary>
    [Fact]
    public void Silence_BothHandsHeld_StrikeOnlyAfterANewPress()
    {
        (NoticeRoom scene, FoundationCoordinator guest) = Playing(left: "IT-03", right: "IT-04");
        var hands = new FoundationHandsInput(strike: right => Turn(survivor: Own(scene: scene), right: right) is { }
                strike ? (strike.At, strike.ReadyAt) : null);
        Press(scene: scene, guest: guest, hands: hands);
        Frames(scene: scene, guest: guest, hands: hands, count: 30);
        scene.Pulse(times: 2, elapsed: 16);
        RunSurvivor before = Own(scene: scene);
        (before.LeftStrike?.Turn > 1, before.RightStrike?.Turn > 1).ShouldBe(expected: (true, true));
        Wait(scene: scene, guest: guest, time: 2001);
        guest.WaitingForHost.ShouldBeTrue();
        hands.Cancel().ShouldBeNull(customMessage: "no bow is drawn");
        Frames(scene: scene, guest: guest, hands: hands, count: 40);
        guest.WaitingForHost.ShouldBeFalse();
        Own(scene: scene).Strikes.ShouldBe(expected: before.Strikes);
        Press(scene: scene, guest: guest, hands: hands);
        Frames(scene: scene, guest: guest, hands: hands, count: 2);
        RunSurvivor after = Own(scene: scene);
        (after.LeftStrike?.Turn - before.LeftStrike?.Turn, after.RightStrike?.Turn - before.RightStrike?.Turn)
                .ShouldBe(expected: (1, 1));
    }

    private const string Silent = "The host does not answer. Waiting\u2026";

    /// <summary>A host with one guest that has just heard from it and has these things, else a bow.</summary>
    private static (NoticeRoom scene, FoundationCoordinator guest) Playing(string left = "IT-07",
            string right = "IT-02")
    {
        var scene = new NoticeRoom();
        FoundationCoordinator guest = scene.Enter(sender: 2, name: "Ann");
        FoundationSession session = scene.Host.Session.ShouldNotBeNull();
        string survivor = guest.LocalRunControl.ShouldNotBeNull().survivorId;
        _ = SurvivorsMeleeTests.Equip(session: session, id: left, slot: "left-hand", owner: survivor);
        _ = SurvivorsMeleeTests.Equip(session: session, id: right, slot: "right-hand", owner: survivor,
                quantity: right is "IT-02" ? 2 : 1);
        scene.Pass();
        scene.Pulse(times: 2, elapsed: 16);
        return (scene, guest);
    }

    private static RunSurvivor Own(NoticeRoom scene)
    {
        FoundationSession session = scene.Host.Session.ShouldNotBeNull();
        return SurvivorsMeleeTests.Survivor(session: session, id: session.Population.FindLivingControl(
                bindingId: scene.Host.Link.Peers[key: 2].BindingId).ShouldNotBeNull().SurvivorId);
    }

    private static HandStrike? Turn(RunSurvivor survivor, bool right)
    {
        return right ? survivor.RightStrike : survivor.LeftStrike;
    }

    /// <summary>Gets the survivor of the guest as its own screen shows it.</summary>
    private static (EquipmentProjectionSubject actor, long elapsed) Seen(NoticeRoom scene, FoundationCoordinator guest)
    {
        EquipmentProjectionFrame frame = FoundationEquipmentProjection.Read(revision: 1, world: guest.ReadRunRender()
                .ShouldNotBeNull().World.ShouldNotBeNull());
        return (frame.Actors.Single(predicate: actor => StringComparer.Ordinal.Equals(x: actor.Id,
                y: Own(scene: scene).Id)), frame.Elapsed);
    }

    /// <summary>Presses the buttons of both hands anew.</summary>
    private static void Press(NoticeRoom scene, FoundationCoordinator guest, FoundationHandsInput hands)
    {
        foreach (bool right in new[] { true, false })
        {
            Send(guest: guest, request: hands.Press(right: right, aim: (-20000, 1600), actor: Seen(scene: scene,
                    guest: guest).actor, now: scene.Room.Time));
        }
    }

    /// <summary>Lets frames of 50 ms pass while the buttons of both hands stay down.</summary>
    private static void Frames(NoticeRoom scene, FoundationCoordinator guest, FoundationHandsInput hands, int count)
    {
        for (int frame = 0; frame < count; frame++)
        {
            scene.Pulse(elapsed: 50);
            (EquipmentProjectionSubject actor, long elapsed) = Seen(scene: scene, guest: guest);
            foreach (bool right in new[] { true, false })
            {
                Send(guest: guest, request: hands.Hold(right: right, held: true, aim: (-20000, 1600), actor: actor,
                        elapsed: elapsed, now: scene.Room.Time));
            }
        }
    }

    private static void Send(FoundationCoordinator guest, (string kind, string? hand, (decimal x, decimal y)? aim)?
            request)
    {
        if (request is (var kind, var hand, { } aim))
        {
            _ = guest.SubmitRunAction(kind: kind, request: JsonSerializer.SerializeToElement(value: new
            {
                AimX = aim.x,
                AimY = aim.y,
                Hand = hand,
            })).ShouldNotBeNull();
        }
    }

    /// <summary>Lets time pass for the guest. No message of the host arrives.</summary>
    private static void Wait(NoticeRoom scene, FoundationCoordinator guest, long time)
    {
        scene.Room.Time += time;
        guest.Update(elapsedMilliseconds: 0);
    }

    /// <summary>Gets how many requests of the guest are on their way.</summary>
    private static int Releases(NoticeRoom scene)
    {
        return scene.Room.GuestPort(sender: 2).WireSent.Count(predicate: packet =>
                ProtocolHead.Read(bytes: packet.Payload).Kind is "action");
    }

    private static void Hold(NoticeRoom scene, FoundationCoordinator guest, string held)
    {
        switch (held)
        {
            case "walk":
                guest.SubmitRunMotion(direction: 1, sprint: true, jump: false).ShouldBeTrue();
                break;
            case "bow":
                guest.SubmitDraw(aim: (-20000, 1600)).ShouldNotBeNull();
                break;
            case "bag":
                guest.SubmitBag(open: true).ShouldNotBeNull();
                break;
            default:
                guest.Submit(direction: 1).ShouldBeTrue();
                scene.Pulse(elapsed: 2000);
                guest.Submit(direction: 0).ShouldBeTrue();
                _ = guest.SubmitRunAction(kind: "select", request: JsonSerializer.SerializeToElement(value:
                        new { TargetKind = "Stash", TargetId = "foundation.stash" })).ShouldNotBeNull();
                guest.RequestRunWorkspace(own: [], external: [1]).ShouldBeTrue();
                guest.RequestNearbyPage(page: 2).ShouldBeTrue();
                break;
        }

        scene.Pulse(times: 2, elapsed: 16);
    }

    /// <summary>Gets what the host holds for the guest at this moment, or an empty text.</summary>
    private static string Held(NoticeRoom scene)
    {
        FoundationSession session = scene.Host.Session.ShouldNotBeNull();
        FoundationPeerBinding peer = scene.Host.Link.Peers[key: 2];
        RunSurvivor survivor = SurvivorsMeleeTests.Survivor(session: session, id: session.Population.FindLivingControl(
                bindingId: peer.BindingId).ShouldNotBeNull().SurvivorId);
        bool walks = session.Intents.TryGetValue(key: peer.BindingId, value: out (long generation,
                FoundationHeldIntent intent) motion) && (motion.intent.Direction != 0 || motion.intent.Sprint);
        bool windows = !peer.OwnWindows.IsEmpty || !peer.ExternalWindows.IsEmpty;
        return string.Join(separator: " ", values: new[] { walks ? "walk" : "", survivor.Draw is null ? "" : "bow",
            survivor.BagOpen ? "bag" : "", peer.RunViewFence.token > 0 ? "target" : "", windows ? "windows" : "",
            peer.NearbyPage == 1 ? "" : "page" }.Where(predicate: word => word.Length > 0));
    }
}
