using System;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Session;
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

    private const string Silent = "The host does not answer. Waiting\u2026";

    /// <summary>A host with one guest that has just heard from it and has a bow.</summary>
    private static (NoticeRoom scene, FoundationCoordinator guest) Playing()
    {
        var scene = new NoticeRoom();
        FoundationCoordinator guest = scene.Enter(sender: 2, name: "Ann");
        FoundationSession session = scene.Host.Session.ShouldNotBeNull();
        string survivor = guest.LocalRunControl.ShouldNotBeNull().survivorId;
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-07", slot: "left-hand", owner: survivor);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-02", slot: "right-hand", owner: survivor, quantity: 2);
        scene.Pass();
        scene.Pulse(times: 2, elapsed: 16);
        return (scene, guest);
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
