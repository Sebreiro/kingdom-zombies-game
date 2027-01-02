using System;
using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using KingdomZombies.Core.Saves;
using KingdomZombies.Core.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves that every bad file has its reason. Each test takes one good file apart, changes one thing and puts it
/// together with right check sums, so the change is found by its own check.
/// </summary>
[Trait("Tier", "1")]
public sealed class SaveFileTests
{
    /// <summary>
    /// The file is cut at every length up to the first byte of the run, and in the middle and at the end of the run.
    /// Only a file whose header is whole shows its facts.
    /// </summary>
    [Fact]
    public void Check_EveryLength_NeverThrows()
    {
        byte[] file = Good;
        int body = file.Length - Parts(file: file).packed.Length;
        foreach (int length in Enumerable.Range(start: 0, count: body + 2).Append(element: (body + file.Length) / 2)
                .Append(element: file.Length - 1))
        {
            string message = length switch
            {
                0 => "SAVE_FILE_EMPTY",
                < 12 => "SAVE_FILE_SHORT",
                _ => length < body ? "SAVE_HEADER_CUT" : "SAVE_BODY_CUT",
            };
            Refused(file: file.AsMemory()[..length], reason: length == 0 ? SaveReason.Empty : SaveReason.Cut,
                    message: message, shown: length >= body);
        }
    }

    /// <summary>One changed byte in each part is found, and one byte more at the end too.</summary>
    [Fact]
    public void Check_OneChangedByte_IsFound()
    {
        byte[] file = Good;
        int body = file.Length - Parts(file: file).packed.Length;
        for (int index = 0; index < body; index++)
        {
            Changed(file: file, index: index).reason.ShouldBeOneOf(expected: [SaveReason.Changed, SaveReason.Cut]);
        }

        foreach (int index in new[] { body, (body + file.Length) / 2, file.Length - 1 })
        {
            Refused(file: Flipped(file: file, index: index), message: "SAVE_BODY_CHECK", shown: true);
        }

        Refused(file: Flipped(file: file, index: 0), message: "SAVE_FILE_MARK");
        Refused(file: Flipped(file: file, index: 8), message: "SAVE_HEADER_CHECK");
        Refused(file: Flipped(file: file, index: 20), message: "SAVE_HEADER_CHECK");
        Refused(file: Flipped(file: file, index: body - 1), message: "SAVE_HEADER_CHECK");
        Refused(file: (byte[])[.. file, 0], message: "SAVE_BODY_LONG", shown: true);
    }

    /// <summary>
    /// A file of 32 MB is still read, and one byte more is not. This file has no whole header, so it is damaged. With
    /// one it is from another release, see <see cref="Check_AboveALimit_IsAnotherRelease"/>.
    /// </summary>
    [Fact]
    public void Check_AboveTheLargestSizeWithoutAHeader_IsChanged()
    {
        byte[] file = new byte[SaveContainer.MaximumFileBytes + 1];
        "KZSAVE01"u8.CopyTo(destination: file);
        Refused(file: file, message: "SAVE_FILE_SIZE");
        Refused(file: file.AsMemory()[..^1], message: "SAVE_HEADER_LENGTH");
    }

    /// <summary>
    /// A later release may allow more. A file above a limit of this one, whose header is whole, is from that release.
    /// It shows its facts and is never called damaged. The same file with one wrong byte in the header is damaged.
    /// </summary>
    [Theory]
    [InlineData("file")]
    [InlineData("content")]
    [InlineData("header")]
    public void Check_AboveALimit_IsAnotherRelease(string part)
    {
        byte[] file = Edited(edit: header =>
        {
            if (part is "header")
            {
                header["later"] = new string(c: 'x', count: 65_536);
                return;
            }

            header[part is "file" ? "bodyLength" : "bodyLimit"] = part is "file" ? SaveContainer.MaximumFileBytes
                    : SaveContainer.MaximumBodyBytes + 1;
        });
        if (part is "file")
        {
            Array.Resize(array: ref file, newSize: SaveContainer.MaximumFileBytes + 1);
        }

        Refused(file: file, reason: SaveReason.Release, message: "SAVE_FILE_SIZE", shown: true);
        SaveHeader facts = SaveContainer.Check(file: file).header.ShouldNotBeNull();
        (facts.RunName, facts.Day, facts.Sequence).ShouldBe(expected: ("Second summer", 1, 1));
        Refused(file: Flipped(file: file, index: 20), message: "SAVE_");
    }

    /// <summary>
    /// A header length outside 1 to 65,536 without a whole header of this length behind it is damaged. A longer header
    /// that is whole is from another release, see <see cref="Check_AboveALimit_IsAnotherRelease"/>.
    /// </summary>
    [Theory]
    [InlineData(0u)]
    [InlineData(65_537u)]
    [InlineData(uint.MaxValue)]
    public void Check_HeaderLength_OutOfRange_IsChanged(uint length)
    {
        byte[] file = [.. Good];
        BinaryPrimitives.WriteUInt32LittleEndian(destination: file.AsSpan(start: 8), value: length);
        Refused(file: file, message: "SAVE_HEADER_LENGTH");
    }

    /// <summary>A header that is no record, or that has no usable version number, shows nothing.</summary>
    [Theory]
    [InlineData("{")]
    [InlineData("[]")]
    [InlineData("7")]
    [InlineData("{}")]
    [InlineData("""{"format":1}""")]
    [InlineData("""{"compatibility":1}""")]
    [InlineData("""{"format":1,"format":1,"compatibility":1}""")]
    [InlineData("""{"format":0,"compatibility":1}""")]
    [InlineData("""{"format":-1,"compatibility":1}""")]
    [InlineData("""{"format":1.5,"compatibility":1}""")]
    [InlineData("""{"format":"1","compatibility":1}""")]
    [InlineData("""{"format":1,"compatibility":0}""")]
    [InlineData("""{"format":1,"compatibility":null}""")]
    [InlineData("""{"format":1,"compatibility":1} {}""")]
    [InlineData("""{"\ud800ormat":1,"format":1}""")]
    public void Check_HeaderWithoutItsVersion_IsChanged(string header)
    {
        Refused(file: Joined(header: Encoding.UTF8.GetBytes(s: header), packed: Parts(file: Good).packed),
                message: "SAVE_HEADER_FORM");
    }

    /// <summary>
    /// A save of another release is refused with this reason, and its name, day and release are shown. Nobody has to
    /// read what stands behind the header.
    /// </summary>
    [Theory]
    [InlineData("format")]
    [InlineData("compatibility")]
    public void Check_OtherRelease_ShowsItsFacts(string field)
    {
        JsonObject header = Parts(file: Good).header;
        header[field] = 2;
        header["release"] = "2.0.0";
        header["kind"] = "quick";
        header["later"] = new JsonObject { ["deep"] = new JsonArray(1, 2) };
        byte[] file = Joined(header: Bytes(json: header), packed: "what a later game writes"u8.ToArray());
        Refused(file: file, reason: SaveReason.Release, message: "SAVE_RELEASE", shown: true);
        SaveHeader facts = SaveContainer.Check(file: file).header.ShouldNotBeNull();
        facts.RunName.ShouldBe(expected: "Second summer");
        facts.Release.ShouldBe(expected: "2.0.0");
        (facts.Day, facts.SavedAt, facts.Kind).ShouldBe(expected: (1, 1_800_000_000, SaveKind.Manual));
    }

    /// <summary>
    /// Each field is left out, has another type, and lies one step outside its limits. The wrong field is shown empty,
    /// and all others are shown.
    /// </summary>
    [Fact]
    public void Check_HeaderFieldOutsideItsLimit_IsChanged()
    {
        string digits = "".PadLeft(totalWidth: 64, paddingChar: '0');
        (string field, JsonNode?[] wrong)[] rows =
        [
            ("release", ["", new string(c: 'r', count: 33), 5]),
            ("runId", ["", digits[..31], digits[..33], digits[..31] + "A", digits[..31] + "g", 5]),
            ("runName", ["", new string(c: 'n', count: 257), 5]),
            ("kind", ["", "Manual", "quick", 0]),
            ("sequence", [0, 100_000_000, 1.5, "1"]),
            ("day", [0, 1_000_001, 1.5, "1"]),
            ("night", [0, "false"]),
            ("result", ["", "defeat", true]),
            ("savedAt", [-1, 253_402_300_800, 1.5, "1"]),
            ("elapsed", [-1, 1.5, "1"]),
            ("bodyLength", [0, -1, 1.5, "1"]),
            ("bodyLimit", [0, -1, 1.5, "1"]),
            ("bodySha256", ["", digits[..63], digits + "0", digits[..63] + "A", 5]),
        ];
        rows.Select(selector: row => row.field).Prepend(element: "compatibility").Prepend(element: "format").ShouldBe(
                expected: Parts(file: Good).header.Select(selector: member => member.Key));
        foreach ((string field, JsonNode?[] wrong) in rows)
        {
            foreach (JsonNode? value in wrong.Append(element: null))
            {
                Refused(file: Edited(edit: header => header[field] = value), message: "SAVE_HEADER_FIELD " + field,
                        shown: true);
            }

            byte[] file = Edited(edit: header => header.Remove(propertyName: field).ShouldBeTrue());
            if (field is "elapsed")
            {
                SaveContainer.Check(file: file).reason.ShouldBe(expected: SaveReason.None,
                        customMessage: "a save from before this field is good");
                continue;
            }

            Refused(file: file, message: "SAVE_HEADER_FIELD " + field, shown: true);
            JsonObject shown = Shown(file: file);
            JsonObject whole = Shown(file: Good);
            string.Join(separator: ' ', values: shown.Where(predicate: member => !JsonNode.DeepEquals(
                    node1: member.Value, node2: whole[member.Key])).Select(selector: member => member.Key))
                    .ShouldBeOneOf(expected: ["", field[..1].ToUpperInvariant() + field[1..], "Victory"]);
        }

        (_, byte[] packed) = Parts(file: Good);
        string half = Parts(file: Good).header.ToJsonString().Replace(oldValue: "Second summer",
                newValue: "\\ud800 summer", comparisonType: StringComparison.Ordinal);
        Refused(file: Joined(header: Encoding.UTF8.GetBytes(s: half), packed: packed),
                message: "SAVE_HEADER_FIELD runName", shown: true);
    }

    /// <summary>
    /// The largest and the smallest value of each fact is written and read. One step outside is no save at all.
    /// </summary>
    [Fact]
    public void Write_FactsOutsideTheirLimit_AreRefused()
    {
        SavedRun run = SaveContainer.Read(file: Good);
        SaveHeader facts = SaveContainer.Check(file: Good).header.ShouldNotBeNull();
        SaveHeader largest = facts with
        {
            Release = new string(c: 'r', count: 32),
            RunName = new string(c: '\u6620', count: 256),
            Sequence = 99_999_999,
            Day = 1_000_000,
            SavedAt = 253_402_300_799,
            Elapsed = long.MaxValue,
            Kind = SaveKind.Exit,
            Victory = true,
            Night = true,
        };
        SaveHeader smallest = facts with
        {
            Release = "r",
            RunName = "n",
            Sequence = 1,
            Day = 1,
            SavedAt = 0,
            Elapsed = 0,
        };
        foreach (SaveHeader header in new[] { largest, smallest })
        {
            (SaveHeader? read, SaveReason reason) = SaveContainer.Check(file: SaveContainer.Write(header: header,
                    run: run));
            reason.ShouldBe(expected: SaveReason.None);
            read.ShouldBe(expected: header);
        }

        foreach (SaveHeader header in new[]
        {
            facts with { Release = "" }, facts with { Release = largest.Release + "r" }, facts with { RunId = "../x" },
            facts with { RunName = "" }, facts with { RunName = largest.RunName + "n" },
            facts with { RunName = "half \ud800" }, facts with { Kind = (SaveKind)3 }, facts with { Sequence = 0 },
            facts with { Sequence = 100_000_000 }, facts with { Day = 0 }, facts with { Day = 1_000_001 },
            facts with { SavedAt = -1 }, facts with { SavedAt = 253_402_300_800 }, facts with { Elapsed = -1 },
        })
        {
            Should.Throw<SaveException>(actual: () => SaveContainer.Write(header: header, run: run)).Reason.ShouldBe(
                    expected: SaveReason.Write, customMessage: header.ToString());
        }
    }

    /// <summary>
    /// A run above 64 MB, and one that is above 32 MB when it is packed, are no save. Both get their size from one
    /// long name, which is random in the second one.
    /// </summary>
    [Fact]
    public void Write_RunAboveTheLargestSize_IsRefused()
    {
        SaveHeader facts = SaveContainer.Check(file: Good).header.ShouldNotBeNull();
        SavedRun run = SaveContainer.Read(file: Good);
        byte[] noise = new byte[35_000_000];
        new Random(Seed: 1).NextBytes(buffer: noise);
        foreach ((string label, string message) in new[]
        {
            ("".PadLeft(totalWidth: SaveContainer.MaximumBodyBytes, paddingChar: 'a'), "SAVE_BODY_SIZE"),
            (Convert.ToBase64String(inArray: noise).Replace(oldChar: '+', newChar: '-'),
                "SAVE_HEADER_FIELD bodyLength"),
        })
        {
            var large = new SavedRun(documents: run.Documents, settings: run.Settings, run: run.Run with
            {
                Participants = [run.Run.Participants[0] with { Label = label }],
            });
            SaveException error = Should.Throw<SaveException>(actual: () => SaveContainer.Write(header: facts,
                    run: large));
            (error.Reason, error.Message).ShouldBe(expected: (SaveReason.Write, message));
        }
    }

    /// <summary>
    /// The number of bytes after unpacking is wrong. A body that grows far beyond its number is stopped right there,
    /// so a small file never fills the memory.
    /// </summary>
    [Fact]
    public void Read_UnpackedSizeIsALie_IsChanged()
    {
        byte[] zeros = Packed(body: new byte[65 * 1024 * 1024]);
        zeros.Length.ShouldBeLessThan(expected: 100_000);
        foreach (int limit in new[] { 1000, SaveContainer.MaximumBodyBytes })
        {
            Refused(file: Rebuilt(packed: zeros, limit: limit), message: "SAVE_BODY_SIZE", shown: true, sound: true);
        }

        using var unpacked = new MemoryStream();
        Should.Throw<SaveException>(actual: () => SaveContainer.Unpack(packed: zeros, limit: 1000, body: unpacked));
        unpacked.Length.ShouldBeLessThanOrEqualTo(expected: 1000 + 65_536);
        (JsonObject header, byte[] packed) = Parts(file: Good);
        int size = header["bodyLimit"].ShouldNotBeNull().GetValue<int>();
        foreach (int limit in new[] { size - 1, size + 1 })
        {
            Refused(file: Rebuilt(packed: packed, limit: limit), message: "SAVE_BODY_SIZE", shown: true, sound: true);
        }
    }

    /// <summary>
    /// The run names an item, a building site and a clearing that the files in the save do not have. A player can be
    /// told this, and the log has the ID of the item.
    /// </summary>
    [Fact]
    public void Read_UnknownItem_NamesTheReason()
    {
        Refused(file: Rerun(edit: run => List(parent: run, "Inventory", "Items")[0].ShouldNotBeNull()["DefinitionId"]
                = "IT-999"), reason: SaveReason.UnknownContent, message: "RUN_SNAPSHOT_DEFINITION IT-999",
                shown: true, sound: true);
        Refused(file: Rerun(edit: run => List(parent: run, "Camp", "Sites", "Structures").First(predicate: row =>
                row.ShouldNotBeNull()["Id"].ShouldNotBeNull().GetValue<string>() is "right.wall.1")
                .ShouldNotBeNull()["Id"] = "right.wall.99"), reason: SaveReason.UnknownContent,
                message: "RUN_SNAPSHOT_CAMP_STRUCTURE_SITE", shown: true, sound: true);
        Refused(file: Rerun(edit: run =>
        {
            JsonNode clearing = List(parent: run, "Camp", "Territory", "Clearings")[0].ShouldNotBeNull();
            clearing["Id"] = "clearing.99";
            clearing["Cleared"] = false;
            clearing["Order"] = JsonNode.Parse(json: """
                    {"Kind":4,"TargetTier":1,"Paid":0,"WorkTotal":10,"WorkDone":0,"Contributors":[],"AcceptedAt":0}
                    """);
        }), reason: SaveReason.UnknownContent, message: "RUN_SNAPSHOT_CAMP_CLEARING_UNKNOWN", shown: true,
                sound: true);
    }

    /// <summary>
    /// A file of rules inside the save is wrong. The error of its reader is the direct inner error, so a screen can
    /// name the file and the value.
    /// </summary>
    [Fact]
    public void Read_BrokenRuleFile_IsTheInnerError()
    {
        byte[] file = BrokenRules();
        InvalidDataException read = Should.Throw<InvalidDataException>(actual: () => SavedRun.FromBody(json: Unpacked(
                packed: Parts(file: file).packed)));
        SaveException error = Should.Throw<SaveException>(actual: () => SaveContainer.Read(file: file));
        error.Reason.ShouldBe(expected: SaveReason.Changed);
        error.Message.ShouldBe(expected: read.Message);
        InvalidDataException inner = error.InnerException.ShouldBeOfType<InvalidDataException>();
        inner.Message.ShouldStartWith(expected: "RUN_DEFINITION_INVALID content/config/time.json");
        inner.Message.ShouldBe(expected: read.Message);
        inner.InnerException.ShouldNotBeNull().Message.ShouldBe(
                expected: read.InnerException.ShouldNotBeNull().Message);
    }

    /// <summary>The body is no body of a run, or it is packed in no known way.</summary>
    [Fact]
    public void Read_BrokenBody_IsChanged()
    {
        Refused(file: Repacked(edit: body => Files(body: body).Remove(propertyName: TimePath).ShouldBeTrue()),
                message: "SAVED_RUN_DOCUMENTS " + TimePath, shown: true, sound: true);
        Refused(file: Repacked(edit: body => Files(body: body)[TimePath] = "{"),
                message: "RUN_DEFINITION_INVALID " + TimePath, shown: true, sound: true);
        Refused(file: Repacked(edit: body => body["run"].ShouldNotBeNull()["Version"] = 2),
                message: "RUN_SNAPSHOT_VERSION_OR_CLOCK", shown: true, sound: true);
        Refused(file: Repacked(edit: body => body["run"] = new JsonArray()),
                message: "The JSON value could not be converted", shown: true, sound: true);
        Refused(file: Repacked(edit: body => body["more"] = 1), message: "SAVED_RUN_BODY more", shown: true,
                sound: true);
        Refused(file: Rebuilt(packed: Packed(body: "no json"u8.ToArray()), limit: 7),
                message: "'no json' is an invalid JSON", shown: true, sound: true);
        byte[] broken = [.. Parts(file: Good).packed];
        broken.AsSpan(start: 0, length: 2).Clear();
        Refused(file: Rebuilt(packed: broken, limit: 1000),
                message: "The archive entry was compressed", shown: true, sound: true);
    }

    /// <summary>E-18: a file without a byte has its own reason.</summary>
    [Fact]
    public void Phase09_E018_EmptyFile_IsRefused()
    {
        Refused(file: Array.Empty<byte>(), reason: SaveReason.Empty, message: "SAVE_FILE_EMPTY");
    }

    /// <summary>E-19: a damaged save is loaded twice. Reason and message are the same, and no byte changes.</summary>
    [Fact]
    public void Phase09_E019_DamagedTwice_SameReason()
    {
        byte[] file = Flipped(file: Good, index: Good.Length - 5);
        byte[] before = [.. file];
        (SaveReason, string)[] errors = [.. Enumerable.Range(start: 0, count: 2).Select(selector: _ =>
        {
            SaveException error = Should.Throw<SaveException>(actual: () => SaveContainer.Read(file: file));
            return (error.Reason, error.Message);
        })];
        errors[0].ShouldBe(expected: (SaveReason.Changed, "SAVE_BODY_CHECK"));
        errors[1].ShouldBe(expected: errors[0]);
        file.ShouldBe(expected: before);
    }

    /// <summary>
    /// N-01: a guest has joined, and no part of the save holds a network address. The rule is the one of
    /// <c>persistence-prohibitions.cjs</c>. The files inside the save are read as texts there and here: their names
    /// <c>remoteAccess</c> and <c>remoteAssignment</c> are rules of the camp. A copy with an address is found.
    /// </summary>
    [Fact]
    public void Save_WithAGuest_HoldsNoAddress()
    {
        FoundationSession session = SaveStoreTests.Started();
        session.AddParticipant(bindingId: "guest", playerId: "guest-player", actorId: "guest-actor", label: "Guest")
                .ShouldBeTrue();
        session.Step(elapsedMilliseconds: 1000);
        byte[] file = SaveContainer.Write(header: SaveStoreTests.Header(session: session) with { Sequence = 1 },
                run: SaveStoreTests.Pinned(session: session));
        (JsonObject header, byte[] packed) = Parts(file: file);
        JsonNode body = JsonNode.Parse(utf8Json: Unpacked(packed: packed)).ShouldNotBeNull();
        List(parent: body, "run", "Participants").Count.ShouldBe(expected: 2);
        Files(body: body.AsObject()).Count.ShouldBe(expected: 17);
        Address(node: header).ShouldBeNull();
        Address(node: body).ShouldBeNull();
        foreach (string label in new[] { "192.168.0.7", "at [fe80::1]:47778", "LocalHost", "home.example:47778" })
        {
            JsonNode copy = body.DeepClone();
            List(parent: copy, "run", "Participants")[1].ShouldNotBeNull()["Label"] = label;
            Address(node: copy).ShouldNotBeNull(customMessage: label);
        }

        body["remoteEndPoint"] = 1;
        Address(node: body).ShouldBe(expected: "remoteEndPoint");
    }

    /// <summary>
    /// The form of the file is a promise to every player with an old save. A change here needs a new format.
    /// </summary>
    [Fact]
    public void Format_OfToday_IsPinned()
    {
        const string Rule = "a new inner version or a new member of the body needs a new format and a conversion step";
        (JsonObject header, byte[] packed) = Parts(file: Good);
        header["bodyLength"] = 0;
        header["bodyLimit"] = 0;
        header["bodySha256"] = "";
        header.ToJsonString().ShouldBe(expected: """
                {"format":1,"compatibility":1,"release":"0.1.0","runId":"0123456789abcdef0123456789abcdef",
                "runName":"Second summer","kind":"manual","sequence":1,"day":1,"night":false,"result":"in-progress",
                "savedAt":1800000000,"elapsed":5000,"bodyLength":0,"bodyLimit":0,"bodySha256":""}
                """.ReplaceLineEndings(replacementText: ""), customMessage: Rule);
        JsonObject body = JsonNode.Parse(utf8Json: Unpacked(packed: packed)).ShouldNotBeNull().AsObject();
        body.Select(selector: member => member.Key).ShouldBe(expected: ["documents", "settings", "run"],
                customMessage: Rule);
        body["run"].ShouldNotBeNull()["Version"].ShouldNotBeNull().GetValue<int>().ShouldBe(expected: 3,
                customMessage: Rule);
        Files(body: body).Select(selector: member => member.Key["content/config/".Length..]).ShouldBe(expected:
        [
            "inventory.json", "survivors.json", "items.json", "run.json", "combat.json", "food-wildlife.json",
            "time.json", "jobs.json", "map-sites.json", "structures.json", "towers.json", "buildings.json",
            "zombies.json", "zombie-loot.json", "zombie-progression.json", "portals-assaults.json",
            "session-save.json",
        ], customMessage: Rule);
    }

    /// <summary>Gets a good file of an ordinary run after five seconds.</summary>
    internal static byte[] Good => _good.Value;

    /// <summary>Takes a file apart: its header, and its packed body.</summary>
    internal static (JsonObject header, byte[] packed) Parts(byte[] file)
    {
        int length = BinaryPrimitives.ReadInt32LittleEndian(source: file.AsSpan(start: 8));
        return (JsonNode.Parse(utf8Json: file.AsSpan(start: 12, length: length)).ShouldNotBeNull().AsObject(),
                file[(12 + length + 32)..]);
    }

    /// <summary>Puts a file together from a header and a packed body. The check sum of the header is right.</summary>
    internal static byte[] Joined(byte[] header, byte[] packed)
    {
        byte[] length = new byte[4];
        BinaryPrimitives.WriteInt32LittleEndian(destination: length, value: header.Length);
        return [.. "KZSAVE01"u8, .. length, .. header, .. SHA256.HashData(source: header), .. packed];
    }

    /// <summary>Gives a whole file whose night has no second. All check sums are right.</summary>
    internal static byte[] BrokenRules()
    {
        return Repacked(edit: body =>
        {
            JsonNode time = JsonNode.Parse(json: Files(body: body)[TimePath].ShouldNotBeNull().GetValue<string>())
                    .ShouldNotBeNull();
            time["nightSeconds"] = 0;
            Files(body: body)[TimePath] = time.ToJsonString();
        });
    }

    /// <summary>
    /// Gives the good file with these facts in its header, as if a store had written it. It costs almost nothing.
    /// </summary>
    internal static byte[] Named(string runId, long sequence, SaveKind kind, long savedAt, string name)
    {
        return Edited(edit: header =>
        {
            header["runId"] = runId;
            header["sequence"] = sequence;
            header["kind"] = _kinds[(int)kind];
            header["savedAt"] = savedAt;
            header["runName"] = name;
        });
    }

    /// <summary>Gives the good file with another run. The header fits to it.</summary>
    internal static byte[] Rerun(Action<JsonNode> edit)
    {
        return Repacked(edit: body => edit(obj: body["run"].ShouldNotBeNull()));
    }

    /// <summary>Gives the bytes of a run before they are packed.</summary>
    internal static byte[] Unpacked(byte[] packed)
    {
        using var stream = new GZipStream(stream: new MemoryStream(buffer: packed), mode: CompressionMode.Decompress);
        using var body = new MemoryStream();
        stream.CopyTo(destination: body);
        return body.ToArray();
    }

    /// <summary>Gives a list below a node.</summary>
    internal static JsonArray List(JsonNode parent, params string[] names)
    {
        return names.Aggregate(seed: parent, func: (node, name) => node[name].ShouldNotBeNull()).AsArray();
    }

    /// <summary>Finds the first network address below a node: as a text, or by the name of a field.</summary>
    internal static string? Address(JsonNode? node)
    {
        return node switch
        {
            JsonObject members => members.Select(selector: member => Matches(text: member.Key,
                    pattern: "address|endpoint|remote").FirstOrDefault() is not null ? member.Key
                    : AddressIn(text: member.Key) ?? Address(node: member.Value)).FirstOrDefault(
                            predicate: found => found is not null),
            JsonArray rows => rows.Select(selector: Address).FirstOrDefault(predicate: found => found is not null),
            JsonValue value when value.GetValueKind() is JsonValueKind.String => AddressIn(
                    text: value.GetValue<string>()),
            _ => null,
        };
    }

    private const string TimePath = "content/config/time.json";
    private static readonly string[] _kinds = ["manual", "dawn", "exit"];
    private static readonly Lazy<byte[]> _good = new(valueFactory: () =>
    {
        FoundationSession session = SaveStoreTests.Started();
        return SaveContainer.Write(header: SaveStoreTests.Header(session: session) with { Sequence = 1 },
                run: SaveStoreTests.Pinned(session: session));
    });


    /// <summary>
    /// Expects that a file is refused with this reason and message. A <paramref name="sound"/> file passes the checks
    /// of the list, and only a load finds what is wrong.
    /// </summary>
    private static void Refused(ReadOnlyMemory<byte> file, string message, SaveReason reason = SaveReason.Changed,
            bool shown = false, bool sound = false)
    {
        (SaveHeader? header, SaveReason found) = SaveContainer.Check(file: file);
        found.ShouldBe(expected: sound ? SaveReason.None : reason, customMessage: message);
        (header is not null).ShouldBe(expected: shown, customMessage: message);
        SaveException error = Should.Throw<SaveException>(actual: () => SaveContainer.Read(file: file));
        error.Message.ShouldStartWith(expected: message);
        error.Reason.ShouldBe(expected: reason, customMessage: error.Message);
        (error.InnerException is null || sound).ShouldBeTrue();
    }

    private static (SaveHeader? header, SaveReason reason) Changed(byte[] file, int index)
    {
        return SaveContainer.Check(file: Flipped(file: file, index: index));
    }

    private static byte[] Flipped(byte[] file, int index)
    {
        byte[] copy = [.. file];
        copy[index] ^= 1;
        return copy;
    }

    /// <summary>Gives the good file with another header.</summary>
    private static byte[] Edited(Action<JsonObject> edit)
    {
        (JsonObject header, byte[] packed) = Parts(file: Good);
        edit(obj: header);
        return Joined(header: Bytes(json: header), packed: packed);
    }

    /// <summary>Gives the good file with another body. The header fits to it.</summary>
    private static byte[] Repacked(Action<JsonObject> edit)
    {
        JsonObject body = JsonNode.Parse(utf8Json: Unpacked(packed: Parts(file: Good).packed)).ShouldNotBeNull()
                .AsObject();
        edit(obj: body);
        byte[] bytes = Bytes(json: body);
        return Rebuilt(packed: Packed(body: bytes), limit: bytes.Length);
    }


    /// <summary>Gives the good file with this packed body and this size after unpacking.</summary>
    private static byte[] Rebuilt(byte[] packed, int limit)
    {
        JsonObject header = Parts(file: Good).header;
        header["bodyLength"] = packed.Length;
        header["bodyLimit"] = limit;
        header["bodySha256"] = Convert.ToHexStringLower(inArray: SHA256.HashData(source: packed));
        return Joined(header: Bytes(json: header), packed: packed);
    }

    private static byte[] Packed(byte[] body)
    {
        using var packed = new MemoryStream();
        using (var stream = new GZipStream(stream: packed, compressionLevel: CompressionLevel.Optimal))
        {
            stream.Write(buffer: body);
        }

        return packed.ToArray();
    }


    private static byte[] Bytes(JsonNode json)
    {
        return JsonSerializer.SerializeToUtf8Bytes(value: json);
    }

    private static JsonObject Shown(byte[] file)
    {
        return JsonSerializer.SerializeToNode(value: SaveContainer.Check(file: file).header).ShouldNotBeNull()
                .AsObject();
    }

    private static JsonObject Files(JsonObject body)
    {
        return body["documents"].ShouldNotBeNull().AsObject();
    }


    private static string? AddressIn(string text)
    {
        string? numbers = Matches(text: text, pattern: @"(?<!\d)(?<!\d\.)\d{1,3}(?:\.\d{1,3}){3}(?!\d)(?!\.\d)")
                .FirstOrDefault(predicate: found => IPAddress.TryParse(ipString: found, address: out _));
        string? digits = Matches(text: text, pattern: "[0-9a-z:.%]+").SelectMany(selector: part => new[]
        {
            part,
            part[..^1],
        }).FirstOrDefault(predicate: LongAddress);
        string? name = Matches(text: text, pattern: @"\blocalhost\b").Concat(second: Matches(text: text,
                pattern: @"[\p{L}\p{N}][\p{L}\p{N}-]*(?:\.[\p{L}\p{N}-]+)+:\d{2,5}(?!\d)")).FirstOrDefault();
        return numbers ?? digits ?? name;
    }

    private static bool LongAddress(string text)
    {
        return text.Count(predicate: sign => sign is ':') > 1 && IPAddress.TryParse(ipString: text,
                address: out IPAddress? address) && address.AddressFamily is AddressFamily.InterNetworkV6;
    }

    private static string[] Matches(string text, string pattern)
    {
        return [.. Regex.Matches(input: text, pattern: pattern, options: RegexOptions.IgnoreCase
                | RegexOptions.CultureInvariant, matchTimeout: TimeSpan.FromSeconds(value: 1)).Select(
                        selector: match => match.Value)];
    }
}
