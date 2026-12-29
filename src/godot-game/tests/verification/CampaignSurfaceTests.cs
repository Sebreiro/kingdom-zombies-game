using System;
using System.Buffers.Binary;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves three things around the campaign screens that need no engine: what a guest reads who wants to join a lost
/// run, that the map stays open without the window focus, and that a broken picture pack names itself (AC-44, AC-46).
/// </summary>
[Trait("Tier", "1")]
public sealed class CampaignSurfaceTests
{
    /// <summary>
    /// A lost run takes no new player and says so, also when it is full. A full run that goes on still says that it is
    /// full.
    /// </summary>
    [Fact]
    public void Join_LostRun_SaysThatTheCampHasFallen()
    {
        const string Fallen = "The camp has fallen. Only the host can start a new run.";
        const string Full = "This session is full.";
        (bool full, bool lost, string reason, string text)[] cases =
        [
            (true, false, "full", Full), (false, true, "ended", Fallen), (true, true, "ended", Fallen),
        ];
        foreach ((bool full, bool lost, string reason, string text) in cases)
        {
            var port = new FoundationHarnessConnection();
            var host = new FoundationCoordinator(playerId: "host", label: "Host", connection: port);
            host.Start(host: true, read: CampCoherenceTests.Packaged);
            for (int sender = 2; full && sender <= 4; sender++)
            {
                Knock(host: host, port: port, sender: sender).Kind.ShouldBe(expected: "baseline");
            }

            FoundationSession session = host.Session.ShouldNotBeNull();
            if (lost)
            {
                CampDefeatTests.Batter(session: session, health: 0);
            }

            int before = session.Snapshot.Participants.Length;
            FoundationEnvelope answer = Knock(host: host, port: port, sender: 9);
            answer.Kind.ShouldBe(expected: "reject");
            (answer.Reason, answer.Label).ShouldBe(expected: (reason, ""));
            FoundationCopy.Reason(refusal: new SessionRefusal(reason: SessionRefusal.Read(word: answer.Reason)),
                    copy: CampClockTests.Copy(), own: PeerVersion.Unknown, joinSeconds: 30).ShouldBe(expected: text);
            session.Snapshot.Participants.Length.ShouldBe(expected: before);
        }
    }

    /// <summary>
    /// The map stays open while the frames show the same survivor and the same connection, however long that is. A
    /// frame without the connection closes it. That it also stays open while the window has no focus needs a
    /// window: the judge <c>mapKept</c> of campaign-window.cjs proves it in the window rows for LAN.
    /// </summary>
    [Fact]
    public void Map_SameSurvivorAndConnection_StaysOpen()
    {
        var workspace = new CampaignWorkspace(panels: new NoPanels(), interrupt: () => { });
        var frame = new CampaignViewFrame
        {
            World = new CampaignWorld { Exists = true },
            Survivor = "survivor-01",
            Generation = 7,
            Connected = true,
        };
        workspace.Observe(frame: frame);
        workspace.Handle(command: InputWorkspaceCommand.Map).ShouldBeTrue();
        for (int step = 1; step <= 100; step++)
        {
            workspace.Observe(frame: frame with { Now = step * 16 });
            workspace.MapOpen.ShouldBeTrue();
        }

        workspace.Observe(frame: frame with { Connected = false });
        workspace.MapOpen.ShouldBeFalse();
    }

    /// <summary>
    /// A broken pack stops the start with an error that names the pack, and the part if one is wrong. The three packs
    /// of the game pass with the real sizes of their pictures.
    /// </summary>
    [Fact]
    public void Art_BrokenPack_NamesPackAndPart()
    {
        const string Good = """{"key":"moon","atlasRect":[0,0,8,8]}""";
        (string json, string message)[] broken =
        [
            ("""{"atlas":""", "CAMPAIGN_ART world "),
            ("""{"parts":[]}""", "CAMPAIGN_ART world "),
            ("""{"atlas":{"path":"a.png"}}""", "CAMPAIGN_ART world "),
            (Pack(parts: """{"atlasRect":[0,0,8,8]}"""), "CAMPAIGN_ART world "),
            (Pack(parts: """{"key":"sun","atlasRect":[0,0,8]}"""), "CAMPAIGN_ART world "),
            (Pack(parts: """{"key":"sun","atlasRect":[0,0,0,8]}"""), "CAMPAIGN_ART_PART world sun"),
            (Pack(parts: """{"key":"sun","atlasRect":[9,0,8,8]}"""), "CAMPAIGN_ART_PART world sun"),
            (Pack(parts: """{"key":"sun","atlasRect":[0,-1,8,8]}"""), "CAMPAIGN_ART_PART world sun"),
            (Pack(parts: Good + "," + Good), "CAMPAIGN_ART_PART world moon"),
        ];
        foreach ((string json, string message) in broken)
        {
            Should.Throw<InvalidDataException>(actual: () => CampaignPack.Read(pack: "world",
                    data: Encoding.UTF8.GetBytes(s: json), size: _ => (16, 16)), customMessage: json).Message
                    .ShouldStartWith(expected: message, customMessage: json);
        }

        CampaignPack.Read(pack: "world", data: Encoding.UTF8.GetBytes(s: Pack(parts: Good)), size: _ => (8, 8))
                .AtlasPath.ShouldBe(expected: "res://a.png");
        foreach (string pack in new[] { "world", "player-identities", "effects-portals" })
        {
            byte[] data = File.ReadAllBytes(path: Game(file: "content/packs/" + pack + ".json"));
            var read = CampaignPack.Read(pack: pack, data: data, size: Size);
            read.Rows.Count.ShouldBe(expected: JsonNode.Parse(utf8Json: data)?["parts"]?.AsArray().Count ?? 0);
            read.Rows.Count.ShouldBeGreaterThan(expected: 0);
        }
    }

    private static string Pack(string parts)
    {
        return """{"atlas":{"path":"a.png"},"parts":[""" + parts + "]}";
    }

    private static string Game(string file)
    {
        return Path.Combine(path1: ProofProtocol.Root, path2: "src/godot-game/game", path3: file);
    }

    /// <summary>Gets the size of a picture of the game from the head of its PNG file.</summary>
    private static (int width, int height) Size(string path)
    {
        ReadOnlySpan<byte> head = File.ReadAllBytes(path: Game(file: path["res://".Length..])).AsSpan(start: 16,
                length: 8);
        return (BinaryPrimitives.ReadInt32BigEndian(source: head),
                BinaryPrimitives.ReadInt32BigEndian(source: head[4..]));
    }

    /// <summary>Lets somebody ask for a place in the session and gives the answer of the host.</summary>
    private static FoundationEnvelope Knock(FoundationCoordinator host, FoundationHarnessConnection port, int sender)
    {
        port.Enqueue(sender: sender, envelope: new FoundationEnvelope(kind: "hello", playerId: "p" + sender,
                label: "Guest", attemptId: "join-" + sender));
        host.Update(elapsedMilliseconds: 0);
        return port.Sent.Last(predicate: row => row.Peer == sender && row.Envelope.Kind is "baseline" or "reject")
                .Envelope;
    }

    private sealed class NoPanels : IInputWorkspace
    {
        public bool CapturesWorld => false;

        public bool Handle(InputWorkspaceCommand command)
        {
            return false;
        }
    }
}
