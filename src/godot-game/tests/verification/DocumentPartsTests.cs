using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>The rule files of a host on their way to a guest, and what a guest does with wrong ones.</summary>
[Trait("Tier", "1")]
public sealed class DocumentPartsTests
{
    /// <summary>The files of the game are 16 messages, and the guest gets the same bytes.</summary>
    [Fact]
    public void Parts_ShippedFiles_ComeInOrder()
    {
        using var room = new RulesRoom(rules: RunDocuments.Embedded);

        ImmutableArray<FoundationEnvelope> parts = room.Parts();
        parts.Select(selector: part => Field(part: part, name: "File").GetString())
                .ShouldBe(expected: RunDocuments.RulePaths);
        parts.All(predicate: part => Field(part: part, name: "Index").GetInt32() == 0
                && Field(part: part, name: "Count").GetInt32() == 1).ShouldBeTrue();
        room.HostPort.WireSent.ShouldAllBe(elementPredicate: sent => sent.Payload.Length < 32768);
        ImmutableDictionary<string, byte[]> files = Collect(parts: parts).ShouldNotBeNull();
        files.Count.ShouldBe(expected: 16);
        foreach (string path in RunDocuments.RulePaths)
        {
            files[key: path].ShouldBe(expected: Shipped(path: path));
        }
    }

    /// <summary>A file of the largest size that packs badly needs more than one message.</summary>
    [Fact]
    public void Parts_FileOfTheLargestSize_UsesSeveralParts()
    {
        byte[] large = Large(size: RunDocuments.MaximumDocumentBytes);
        using var room = new RulesRoom(rules: RunDocuments.Embedded.With(path: Combat, bytes: large));

        ImmutableArray<FoundationEnvelope> parts = room.Parts();
        ImmutableArray<FoundationEnvelope> combat = [.. parts.Where(predicate: part =>
                Field(part: part, name: "File").GetString() is Combat)];
        combat.Length.ShouldBeInRange(from: 2, to: DocumentParts.MaximumParts);
        combat.Select(selector: part => Field(part: part, name: "Index").GetInt32())
                .ShouldBe(expected: Enumerable.Range(start: 0, count: combat.Length));
        room.HostPort.WireSent.ShouldAllBe(elementPredicate: sent => sent.Payload.Length < 32768);
        Collect(parts: parts).ShouldNotBeNull()[key: Combat].ShouldBe(expected: large);
    }

    /// <summary>The guest says once that it is ready, and only with all files of the host.</summary>
    [Fact]
    public void Guest_Ack_WaitsForTheLastPart()
    {
        using var room = new RulesRoom(rules: RunDocuments.Embedded.With(path: Combat, bytes: Large(size: 9000)));
        ImmutableArray<FoundationEnvelope> parts = room.Parts();
        parts.Length.ShouldBe(expected: 16);

        room.Give(messages: [room.Baseline, .. parts.Take(count: 15)]);
        room.Acks().ShouldBe(expected: 0);
        room.Guest.Rules.ShouldBeNull();
        room.Give(messages: parts[^1]);
        room.Acks().ShouldBe(expected: 1);
        room.Guest.Rules.ShouldNotBeNull().Bytes(path: Combat, limit: RunDocuments.MaximumDocumentBytes)
                .ShouldBe(expected: Large(size: 9000));
        room.Give(messages: [.. parts]);
        room.Acks().ShouldBe(expected: 1);
        room.Guest.End.Reason.ShouldBe(expected: SessionReason.None);
    }

    /// <summary>
    /// A guest starts over with the first part of the first file, also in the middle of the files. Our host sends them
    /// only once for each visit, see <see cref="LanGuardTests.Greeting_SentAgain_BringsNoFilesAgain"/>.
    /// </summary>
    [Fact]
    public void Guest_FilesFromTheStart_AreTakenAgain()
    {
        using var room = new RulesRoom(rules: RunDocuments.Embedded);

        room.Give(messages: [room.Baseline, .. room.Parts().Take(count: 7), .. room.Parts()]);
        room.Acks().ShouldBe(expected: 1);
    }

    /// <summary>Files without a first message belong to no visit.</summary>
    [Fact]
    public void Guest_PartsWithoutABaseline_AreCounted()
    {
        using var room = new RulesRoom(rules: RunDocuments.Embedded);

        room.Give(messages: [.. room.Parts()]);
        room.Guest.RejectedPackets.ShouldBe(expected: 16);
        room.Acks().ShouldBe(expected: 0);
        room.Guest.End.Reason.ShouldBe(expected: SessionReason.None);
    }

    /// <summary>Only a host may send rule files.</summary>
    [Fact]
    public void Host_ReceivesAPart_CountsIt()
    {
        using var room = new RulesRoom(rules: RunDocuments.Embedded);
        room.Give(messages: [room.Baseline, .. room.Parts()]);
        room.Admit();
        long before = room.Host.RejectedPackets;
        int events = room.Host.Events.Count;
        ImmutableArray<FoundationParticipantState> players = room.Host.Snapshot.ShouldNotBeNull().Participants;

        room.HostPort.Enqueue(sender: 2, envelope: room.Parts()[index: 0]);
        room.Host.Update(elapsedMilliseconds: 0);
        room.Host.RejectedPackets.ShouldBe(expected: before + 1);
        room.Host.Events.Skip(count: events).ShouldBe(expected: ["packet-rejected:host-only"]);
        room.Host.Snapshot.ShouldNotBeNull().Participants.AsEnumerable()
                .ShouldBe(expected: players);
    }

    /// <summary>
    /// A wrong part ends the join with the message of an ended attempt. The event names the check that refused it, so
    /// no case passes because a later check finds something else. The large part holds a whole and right file, which
    /// only the limit of a part refuses.
    /// </summary>
    [Theory]
    [InlineData("unknown name", "DOCUMENT_ORDER")]
    [InlineData("session file", "DOCUMENT_ORDER")]
    [InlineData("file twice", "DOCUMENT_ORDER")]
    [InlineData("wrong order", "DOCUMENT_ORDER")]
    [InlineData("index at count", "DOCUMENT_PART")]
    [InlineData("count 0", "DOCUMENT_PART")]
    [InlineData("count 6", "DOCUMENT_PART")]
    [InlineData("other count later", "DOCUMENT_ORDER")]
    [InlineData("part twice", "DOCUMENT_ORDER")]
    [InlineData("broken base64", "DOCUMENT_PART")]
    [InlineData("broken gzip", "DOCUMENT_PACKED")]
    [InlineData("large part", "DOCUMENT_PART")]
    [InlineData("one byte too large", "DOCUMENT_SIZE")]
    [InlineData("unpacks to 5 MB", "DOCUMENT_SIZE")]
    [InlineData("extra field", "WIRE_SHAPE")]
    [InlineData("rows", "DOCUMENT_FRAME")]
    public void Parts_Wrong_EndTheJoin(string fault, string message)
    {
        using var room = new RulesRoom(rules: RunDocuments.Embedded);
        ImmutableArray<FoundationEnvelope> parts = room.Parts();
        FoundationEnvelope next = parts[index: 1];
        string second = RunDocuments.RulePaths[index: 1];
        byte[] packed = Pack(bytes: Shipped(path: second));
        FoundationEnvelope[] wrong = fault switch
        {
            "unknown name" => [Part(like: next, file: "content/config/other.json", data: packed)],
            "session file" => [Part(like: next, file: RunDocuments.SessionPath, data: packed)],
            "file twice" => [next, next],
            "wrong order" => [parts[index: 2]],
            "index at count" => [Part(like: next, file: second, data: packed, index: 1)],
            "count 0" => [Part(like: next, file: second, data: packed, count: 0)],
            "count 6" => [Part(like: next, file: second, data: packed, count: 6)],
            "other count later" => [Part(like: next, file: second, data: packed[..10], count: 2),
                Part(like: next, file: second, data: packed[10..], index: 1, count: 3)],
            "part twice" => [Part(like: next, file: second, data: packed[..10], count: 2),
                Part(like: next, file: second, data: packed[..10], count: 2)],
            "broken base64" => [Part(like: next, file: second, data: packed, text: "*not base64*")],
            "broken gzip" => [Part(like: next, file: second, data: [1, 2, 3, 4])],
            "large part" => [Part(like: next, file: second, data: Loose(path: second))],
            "one byte too large" => Cut(like: next, file: second, packed: Pack(bytes: new byte[65537])),
            "unpacks to 5 MB" => Cut(like: next, file: second, packed: Pack(bytes: new byte[5_000_000])),
            "extra field" => [Part(like: next, file: second, data: packed, extra: true)],
            _ => [Part(like: next, file: second, data: packed, rows: true)],
        };

        room.Give(messages: [room.Baseline, parts[index: 0], .. wrong]);
        room.Guest.Events.Single(predicate: row => row.StartsWith(value: "rules-refused:",
                comparisonType: StringComparison.Ordinal)).ShouldStartWith(expected: "rules-refused:" + message);
        room.Guest.End.Reason.ShouldBe(expected: SessionReason.Closed);
        room.Guest.Rules.ShouldBeNull();
        room.Acks().ShouldBe(expected: 0);
        room.Guest.RejectedPackets.ShouldBe(expected: 0);
    }

    /// <summary>80 MB of the same byte pack into less than 5 parts. The guest stops right behind its limit.</summary>
    [Theory]
    [InlineData(65536, 65536)]
    [InlineData(65537, 65537)]
    [InlineData(80_000_000, 65537)]
    public void Unpack_AnySize_StopsBehindTheLimit(int size, int unpacked)
    {
        using var room = new RulesRoom(rules: RunDocuments.Embedded);
        var parts = new DocumentParts();
        FoundationEnvelope[] messages = Cut(like: room.Parts()[index: 0], file: RunDocuments.RulePaths[index: 0],
                packed: Pack(bytes: new byte[size]));

        Exception? error = Record.Exception(testCode: () =>
        {
            foreach (FoundationEnvelope message in messages)
            {
                parts.Offer(frame: message.Game.ShouldNotBeNull()).ShouldBeNull();
            }
        });
        if (size > RunDocuments.MaximumDocumentBytes)
        {
            error.ShouldBeOfType<InvalidDataException>().Message.ShouldBe(expected: "DOCUMENT_SIZE");
        }
        else
        {
            error.ShouldBeNull();
        }

        parts.MostUnpacked.ShouldBe(expected: unpacked);
    }

    /// <summary>Whole files that a new run would refuse: a number out of its range, and no JSON at all.</summary>
    [Theory]
    [InlineData("damage")]
    [InlineData("text")]
    public void Parts_WrongRules_EndTheJoin(string fault)
    {
        using var room = new RulesRoom(rules: RunDocuments.Embedded);
        byte[] wrong = fault is "text" ? Encoding.UTF8.GetBytes(s: "no document") : RuleSourceTests.Club(damage: -1);
        int combat = RunDocuments.RulePaths.IndexOf(item: Combat);
        ImmutableArray<FoundationEnvelope> parts = room.Parts();
        parts = parts.SetItem(index: combat, item: Part(like: parts[index: combat], file: Combat,
                data: Pack(bytes: wrong)));

        room.Give(messages: [room.Baseline, .. parts]);
        room.Guest.End.Reason.ShouldBe(expected: SessionReason.Closed);
        room.Guest.Rules.ShouldBeNull();
        room.Acks().ShouldBe(expected: 0);
    }

    /// <summary>The set takes the 16 rule files, no more, no less and no other ones.</summary>
    [Fact]
    public void WithRules_AnotherSetOfNames_IsRefused()
    {
        var files = RunDocuments.RulePaths.ToImmutableDictionary(keySelector: path => path, elementSelector: Shipped,
                keyComparer: StringComparer.Ordinal);

        RunDocuments.Embedded.WithRules(rules: files).Session.ShouldBe(expected: RunDocuments.Embedded.Session);
        Should.Throw<InvalidDataException>(actual: () => RunDocuments.Embedded.WithRules(
                rules: files.Remove(key: Combat)));
        Should.Throw<InvalidDataException>(actual: () => RunDocuments.Embedded.WithRules(
                rules: files.Add(key: RunDocuments.SessionPath, value: Shipped(path: RunDocuments.SessionPath))));
        Should.Throw<InvalidDataException>(actual: () => RunDocuments.Embedded.WithRules(
                rules: files.Remove(key: Combat).Add(key: "content/config/other.json", value: [1])));
    }

    /// <summary>
    /// Hands the 16 files behind the last baseline on to a guest that joins by hand, and checks their number and
    /// their order first.
    /// </summary>
    internal static void HandOn(FoundationHarnessConnection host, FoundationHarnessConnection guest)
    {
        List<FoundationEnvelope> sent = [.. host.Sent.Select(selector: row => row.Envelope)];
        int baseline = sent.FindLastIndex(match: envelope => envelope.Kind is "baseline");
        ImmutableArray<FoundationEnvelope> parts = [.. sent.Skip(count: baseline + 1).TakeWhile(predicate: envelope =>
                envelope.Kind is "document-part")];
        parts.Select(selector: part => Field(part: part, name: "File").GetString())
                .ShouldBe(expected: RunDocuments.RulePaths);
        foreach (FoundationEnvelope part in parts)
        {
            guest.Enqueue(sender: 1, envelope: part);
        }
    }

    /// <summary>Makes the 16 messages for a guest whose host exists only in the test.</summary>
    internal static ImmutableArray<FoundationEnvelope> Crafted(FoundationEnvelope baseline)
    {
        return [.. DocumentParts.Of(documents: RunDocuments.Embedded).Select(selector: body => new FoundationEnvelope(
                kind: "document-part", sessionId: baseline.SessionId, playerId: baseline.PlayerId,
                actorId: baseline.ActorId, bindingId: baseline.BindingId, attemptId: baseline.AttemptId,
                game: new FoundationRunFrame { Body = body }))];
    }

    private const string Combat = "content/config/combat.json";

    /// <summary>
    /// Packs a right file with many spaces behind it and without making it smaller. The result unpacks to a file that
    /// the game takes, and is larger than one part may be.
    /// </summary>
    private static byte[] Loose(string path)
    {
        using var target = new MemoryStream();
        using (var gzip = new GZipStream(stream: target, compressionLevel: CompressionLevel.NoCompression))
        {
            gzip.Write(buffer: [.. Shipped(path: path), .. Enumerable.Repeat(element: (byte)' ', count: 16_001)]);
        }

        byte[] packed = target.ToArray();
        packed.Length.ShouldBeInRange(from: 16_001, to: 24_000);
        return packed;
    }

    private static JsonElement Field(FoundationEnvelope part, string name)
    {
        return part.Game.ShouldNotBeNull().Body.ShouldNotBeNull().GetProperty(propertyName: name);
    }

    private static byte[] Shipped(string path)
    {
        return RunDocuments.Embedded.Bytes(path: path, limit: RunDocuments.MaximumDocumentBytes).ShouldNotBeNull();
    }

    private static ImmutableDictionary<string, byte[]>? Collect(ImmutableArray<FoundationEnvelope> parts)
    {
        var collector = new DocumentParts();
        foreach (FoundationEnvelope part in parts[..^1])
        {
            collector.Offer(frame: part.Game.ShouldNotBeNull()).ShouldBeNull();
        }

        return collector.Offer(frame: parts[^1].Game.ShouldNotBeNull());
    }

    /// <summary>Makes a valid combat file of this size with a filling that packs badly.</summary>
    private static byte[] Large(int size)
    {
        JsonNode document = JsonNode.Parse(utf8Json: Shipped(path: Combat)).ShouldNotBeNull();
        byte[] small = Encoding.UTF8.GetBytes(s: document.ToJsonString());
        var random = new Random(Seed: 15);
        char[] filling = new char[size - small.Length];
        for (int index = 0; index < filling.Length; index++)
        {
            filling[index] = " \t\n\r"[index: random.Next(maxValue: 4)];
        }

        return [.. small, .. Encoding.ASCII.GetBytes(chars: filling)];
    }

    private static byte[] Pack(byte[] bytes)
    {
        using var target = new MemoryStream();
        using (var gzip = new GZipStream(stream: target, compressionLevel: CompressionLevel.SmallestSize))
        {
            gzip.Write(buffer: bytes, offset: 0, count: bytes.Length);
        }

        return target.ToArray();
    }

    /// <summary>Cuts packed bytes into as many parts as they need, at most 5.</summary>
    private static FoundationEnvelope[] Cut(FoundationEnvelope like, string file, byte[] packed)
    {
        byte[][] pieces = [.. packed.Chunk(size: DocumentParts.MaximumPartBytes)];
        pieces.Length.ShouldBeLessThanOrEqualTo(expected: DocumentParts.MaximumParts);
        return [.. pieces.Select(selector: (piece, index) => Part(like: like, file: file, data: piece, index: index,
                count: pieces.Length))];
    }

    private static FoundationEnvelope Part(FoundationEnvelope like, string file, byte[] data, int index = 0,
            int count = 1, string? text = null, bool extra = false, bool rows = false)
    {
        var body = new JsonObject
        {
            ["File"] = file,
            ["Index"] = index,
            ["Count"] = count,
            ["Data"] = text ?? Convert.ToBase64String(inArray: data),
        };
        if (extra)
        {
            body[propertyName: "Path"] = "C:/host";
        }

        return new FoundationEnvelope(kind: "document-part", sessionId: like.SessionId, playerId: like.PlayerId,
                actorId: like.ActorId, bindingId: like.BindingId, attemptId: like.AttemptId,
                game: new FoundationRunFrame
                {
                    Body = JsonSerializer.SerializeToElement(value: body),
                    Rows = rows ? [JsonSerializer.SerializeToElement(value: new { })] : [],
                });
    }
}
