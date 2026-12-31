using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves that a guest has its own things, in whatever order the messages of the host come.</summary>
[Trait("Tier", "1")]
public sealed class ViewOrderTests
{
    /// <summary>
    /// A guest gets a new survivor, and the first packet with its own views is lost. The public state is not sent
    /// again and so comes first. The views come after it, and the guest takes them.
    /// </summary>
    [Fact]
    public void Respawn_PublicStateComesFirst_KeepsTheOwnThings()
    {
        SurvivorsPublicationTests.Room room = LateJoinBench.Camp(living: 3);
        FoundationSession session = room.Host.Session.ShouldNotBeNull();
        FoundationCoordinator guest = room.Join(sender: 2);
        CampDefeatTests.Slay(session: session, victims: guest.LocalRunControl.ShouldNotBeNull().survivorId);
        room.Exchange(sender: 2, guest: guest, elapsed: (long)session.Definitions.RespawnDelay);
        LateJoinBench.Pulse(room: room, senders: 2);
        guest.LocalRunControl.ShouldNotBeNull().survivorId.ShouldBeEmpty();
        _ = guest.SubmitRunAction(kind: "respawn", request: JsonSerializer.SerializeToElement(value: new object()))
                .ShouldNotBeNull();
        room.Receive(sender: 2, elapsed: 100);

        List<(int Peer, byte[] Payload, bool Reliable)> sent = room.HostPort.WireSent;
        (int Peer, byte[] Payload, bool Reliable)[] late = [.. sent.Where(predicate: row => row.Reliable)];
        late.ShouldNotBeEmpty();
        _ = sent.RemoveAll(match: row => row.Reliable);
        sent.ShouldNotBeEmpty();
        room.Send(sender: 2, guest: guest);
        sent.AddRange(collection: late);
        room.Send(sender: 2, guest: guest);

        string survivor = guest.LocalRunControl.ShouldNotBeNull().survivorId;
        survivor.ShouldNotBeEmpty();
        guest.ReadRunRender().ShouldNotBeNull().Views.ContainsKey(key: "own").ShouldBeTrue();
    }
}
